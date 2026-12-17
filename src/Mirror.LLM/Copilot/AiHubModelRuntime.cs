using System.Diagnostics;
using System.Text;
using LLama;
using LLama.Common;

namespace Mirror.LLM.Copilot;

public enum CopilotExecutionBackend
{
    QualcommSnapdragonNpu,
    DirectMlGpu,
    CpuFallback
}

public enum LocalLlmStatus
{
    Unavailable,
    DeterministicFallback,
    Available,
    Loading,
    RunningOnCpu,
    RunningOnGpu,
    RunningOnVerifiedQnn
}

public record CopilotInferenceResult
{
    public string GeneratedText { get; init; } = string.Empty;
    public CopilotExecutionBackend ActiveBackend { get; init; }
    public LocalLlmStatus LlmStatus { get; init; } = LocalLlmStatus.DeterministicFallback;
    public GenerationMode Mode { get; init; } = GenerationMode.DeterministicGrounded;
    public string BackendDisplayName { get; init; } = string.Empty;
    public double LatencyMs { get; init; }
    public double? TtftMs { get; init; }
    public int PromptTokens { get; init; }
    public int GeneratedTokens { get; init; }
    public bool IsDeterministicEngine { get; init; }
    public string? ModelName { get; init; }
}

public interface IAiHubModelRuntime
{
    bool IsModelAvailable { get; }
    CopilotExecutionBackend ActiveBackend { get; }
    LocalLlmStatus CurrentStatus { get; }
    string ActiveBackendName { get; }
    string? LastError { get; }
    LocalModelStatusInfo GetModelStatus();
    void SetModelDirectory(string? directoryPath);
    Task<bool> TryLoadModelAsync(CancellationToken ct = default);
    Task<CopilotInferenceResult> GenerateAsync(string prompt, MirrorCopilotContext context, CancellationToken ct = default);
}

public sealed class AiHubModelRuntime : IAiHubModelRuntime, IDisposable
{
    private readonly DeterministicResponseGenerator _deterministic = new();
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private string? _modelDirectory;
    private string? _resolvedGgufPath;
    private LLamaWeights? _weights;
    private ModelParams? _modelParams;
    private LocalLlmStatus _status = LocalLlmStatus.DeterministicFallback;

    public bool IsModelAvailable => !string.IsNullOrEmpty(_resolvedGgufPath) && File.Exists(_resolvedGgufPath);
    public CopilotExecutionBackend ActiveBackend => CopilotExecutionBackend.CpuFallback;
    public LocalLlmStatus CurrentStatus => _status;
    public string? LastError { get; private set; }

    public string ActiveBackendName => _weights != null
        ? $"Local LLM · CPU ({Path.GetFileNameWithoutExtension(_resolvedGgufPath)})"
        : (IsModelAvailable
            ? $"Local LLM Ready ({Path.GetFileNameWithoutExtension(_resolvedGgufPath)})"
            : "Local Grounded Mode (Model Not Installed)");

    public AiHubModelRuntime(string? modelPathOrDirectory = null)
    {
        SetModelDirectory(modelPathOrDirectory);
    }

    public void SetModelDirectory(string? directoryPath)
    {
        _weights?.Dispose();
        _weights = null;
        _modelParams = null;
        LastError = null;

        if (!string.IsNullOrWhiteSpace(directoryPath))
        {
            if (File.Exists(directoryPath) && directoryPath.EndsWith(".gguf", StringComparison.OrdinalIgnoreCase))
            {
                _modelDirectory = Path.GetDirectoryName(directoryPath);
                _resolvedGgufPath = directoryPath;
            }
            else if (Directory.Exists(directoryPath))
            {
                _modelDirectory = directoryPath;
                _resolvedGgufPath = Directory.GetFiles(directoryPath, "*.gguf", SearchOption.TopDirectoryOnly).FirstOrDefault();
            }
            else
            {
                _modelDirectory = directoryPath;
                _resolvedGgufPath = null;
            }
        }
        else
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string defaultDir = Path.Combine(localApp, "Mirror", "Models", "Copilot");
            _modelDirectory = defaultDir;
            _resolvedGgufPath = Directory.Exists(defaultDir)
                ? Directory.GetFiles(defaultDir, "*.gguf", SearchOption.TopDirectoryOnly).FirstOrDefault()
                : null;
        }

        _status = IsModelAvailable ? LocalLlmStatus.Available : LocalLlmStatus.DeterministicFallback;
        if (!IsModelAvailable)
        {
            LastError = $"No GGUF model found in '{_modelDirectory}'. Run scripts/download-copilot-model.ps1 or select a local GGUF folder.";
        }
    }

    public LocalModelStatusInfo GetModelStatus()
    {
        long? sizeBytes = IsModelAvailable ? new FileInfo(_resolvedGgufPath!).Length : null;
        return new LocalModelStatusInfo(
            IsInstalled: IsModelAvailable,
            StatusLabel: _weights != null ? "Local model ready (loaded)" : (IsModelAvailable ? "Model installed (lazy load)" : "Model not installed"),
            ModelName: IsModelAvailable ? Path.GetFileName(_resolvedGgufPath!) : null,
            ModelFormat: IsModelAvailable ? "GGUF (LLamaSharp)" : null,
            ModelDirectory: _modelDirectory,
            ModelSizeBytes: sizeBytes,
            RuntimeName: "LLamaSharp 0.30.0 (CPU) + Deterministic Grounded Engine",
            ExecutionDevice: _weights != null ? "CPU (x64/ARM64)" : "Deterministic C# Engine",
            LastError: LastError);
    }

    public async Task<bool> TryLoadModelAsync(CancellationToken ct = default)
    {
        if (!IsModelAvailable) return false;
        if (_weights != null) return true;

        await _loadLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            if (_weights != null) return true;
            _status = LocalLlmStatus.Loading;

            var parameters = new ModelParams(_resolvedGgufPath!)
            {
                ContextSize = 1024,
                GpuLayerCount = 0,
                Threads = Math.Max(1, Environment.ProcessorCount / 2)
            };

            _weights = await Task.Run(() => LLamaWeights.LoadFromFile(parameters), ct).ConfigureAwait(false);
            _modelParams = parameters;
            _status = LocalLlmStatus.RunningOnCpu;
            LastError = null;
            return true;
        }
        catch (Exception ex)
        {
            LastError = $"Failed to load GGUF model: {ex.Message}";
            _weights?.Dispose();
            _weights = null;
            _status = LocalLlmStatus.Unavailable;
            return false;
        }
        finally
        {
            _loadLock.Release();
        }
    }

    public async Task<CopilotInferenceResult> GenerateAsync(
        string prompt,
        MirrorCopilotContext context,
        CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();

        // Privacy, greeting, unsupported, and clarification intents are always deterministic
        bool preferDeterministic = context.ResolvedIntent is
            CopilotIntent.PrivacyExplanation or
            CopilotIntent.DataLocation or
            CopilotIntent.EncryptionExplanation or
            CopilotIntent.DataDeletionHelp or
            CopilotIntent.OfflineExplanation or
            CopilotIntent.Greeting or
            CopilotIntent.UnsupportedQuestion or
            CopilotIntent.AmbiguousQuestion;

        if (!preferDeterministic && IsModelAvailable && await TryLoadModelAsync(ct).ConfigureAwait(false) && _weights != null && _modelParams != null)
        {
            try
            {
                double? ttftMs = null;
                int genTokens = 0;
                var sb = new StringBuilder();

                using var llamaContext = _weights.CreateContext(_modelParams);
                var executor = new StatelessExecutor(_weights, _modelParams);
                var inferenceParams = new InferenceParams
                {
                    MaxTokens = 160,
                    AntiPrompts = new[] { "<|im_end|>", "<|endoftext|>", "\nUser:" }
                };

                await foreach (var token in executor.InferAsync(prompt, inferenceParams, ct).ConfigureAwait(false))
                {
                    ttftMs ??= Math.Round(sw.Elapsed.TotalMilliseconds, 1);
                    sb.Append(token);
                    genTokens++;
                }

                sw.Stop();
                string rawOutput = sb.ToString().Trim();
                if (!string.IsNullOrWhiteSpace(rawOutput))
                {
                    return new CopilotInferenceResult
                    {
                        GeneratedText = rawOutput,
                        ActiveBackend = CopilotExecutionBackend.CpuFallback,
                        LlmStatus = LocalLlmStatus.RunningOnCpu,
                        Mode = GenerationMode.LocalLlmCpu,
                        BackendDisplayName = $"Local LLM · CPU ({Path.GetFileNameWithoutExtension(_resolvedGgufPath)})",
                        LatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 1),
                        TtftMs = ttftMs,
                        PromptTokens = Math.Max(1, prompt.Length / 4),
                        GeneratedTokens = genTokens,
                        IsDeterministicEngine = false,
                        ModelName = Path.GetFileName(_resolvedGgufPath)
                    };
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                LastError = $"LLM inference error (falling back to deterministic engine): {ex.Message}";
            }
        }

        // Intent-specific deterministic grounded response (zero artificial delay)
        string fallbackText = _deterministic.Generate(context);
        sw.Stop();

        return new CopilotInferenceResult
        {
            GeneratedText = fallbackText,
            ActiveBackend = CopilotExecutionBackend.CpuFallback,
            LlmStatus = IsModelAvailable ? LocalLlmStatus.Unavailable : LocalLlmStatus.DeterministicFallback,
            Mode = IsModelAvailable ? GenerationMode.DeterministicFallback : GenerationMode.DeterministicGrounded,
            BackendDisplayName = preferDeterministic ? "Local grounded answer" : (IsModelAvailable ? "Deterministic fallback" : "Local grounded answer"),
            LatencyMs = Math.Round(sw.Elapsed.TotalMilliseconds, 3),
            PromptTokens = Math.Max(1, prompt.Length / 4),
            GeneratedTokens = Math.Max(1, fallbackText.Length / 4),
            IsDeterministicEngine = true,
            ModelName = null
        };
    }

    public void Dispose()
    {
        _weights?.Dispose();
        _weights = null;
        _loadLock.Dispose();
    }
}
