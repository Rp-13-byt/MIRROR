using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Mirror.Core.Interfaces;
using Mirror.Core.Models;

namespace Mirror_App.ViewModels;

public sealed partial class DiagnosticsViewModel : ObservableObject
{
    private readonly IInferenceBackendManager _inferenceManager;
    private readonly Mirror.LLM.Copilot.IAiHubModelRuntime? _llmRuntime;
    private readonly DispatcherQueue? _dispatcherQueue;

    [ObservableProperty]
    private string _activeBackendName = "Detecting...";

    [ObservableProperty]
    private string _tensorShape = "[1, 60, 10] -> [1, 5] (float32)";

    [ObservableProperty]
    private string _quantizationType = "FP32 / Static QDQ INT8 (7 QuantizeLinear, 15 DequantizeLinear)";

    [ObservableProperty]
    private string _lastInferenceLatency = "Not measured";

    [ObservableProperty]
    private long _totalInferences = 0;

    [ObservableProperty]
    private string _memoryFootprint = "0 MB";

    [ObservableProperty]
    private string _databaseSize = "0 KB";

    [ObservableProperty]
    private string _walModeStatus = "WAL Mode Active (PRAGMA synchronous = NORMAL)";

    [ObservableProperty]
    private string _layer2ModelName = "Not loaded (Deterministic grounded fallback active)";

    [ObservableProperty]
    private string _layer2Quantization = "N/A (No local SLM weights installed)";

    [ObservableProperty]
    private string _socArchitecture = "Detecting...";

    [ObservableProperty]
    private string _networkStatus = "Offline-first (zero networking APIs in app source; runtime socket scan not executed)";

    [ObservableProperty]
    private string _speedupComparison = "NPU vs CPU speedup: Not measured on this device (requires Snapdragon hardware).";

    [ObservableProperty]
    private string _benchmarkResults = "Ready to execute live on-device benchmark.";

    [ObservableProperty]
    private bool _isBenchmarking = false;

    public DiagnosticsViewModel(
        IInferenceBackendManager inferenceManager,
        Mirror.LLM.Copilot.IAiHubModelRuntime? llmRuntime = null)
    {
        _inferenceManager = inferenceManager;
        _llmRuntime = llmRuntime;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        RefreshDiagnostics();
    }

    private void RunOnUiThread(Action action)
    {
        if (_dispatcherQueue != null && !_dispatcherQueue.HasThreadAccess)
        {
            _dispatcherQueue.TryEnqueue(() => action());
        }
        else
        {
            action();
        }
    }

    [RelayCommand]
    public void RefreshDiagnostics()
    {
        ActiveBackendName = _inferenceManager.IsInitialized
            ? _inferenceManager.ActiveBackendName
            : "Unavailable (no initialized ONNX backend)";

        bool isArm64 = RuntimeInformation.ProcessArchitecture == Architecture.Arm64 ||
                       RuntimeInformation.OSArchitecture == Architecture.Arm64;
        SocArchitecture = isArm64
            ? $"ARM64 Host ({RuntimeInformation.OSArchitecture}) — QNN verification pending"
            : $"x86_64 Host ({RuntimeInformation.ProcessArchitecture}) — No Snapdragon NPU";

        if (!string.IsNullOrWhiteSpace(_inferenceManager.FallbackReason))
        {
            SpeedupComparison = $"Active fallback reason: {_inferenceManager.FallbackReason}";
        }

        if (_llmRuntime != null)
        {
            var st = _llmRuntime.GetModelStatus();
            Layer2ModelName = st.IsInstalled
                ? $"{st.ModelName} ({st.StatusLabel})"
                : $"{st.StatusLabel} (Deterministic grounded engine active)";
            Layer2Quantization = st.IsInstalled
                ? $"{st.ModelFormat} • {st.ExecutionDevice}"
                : $"Runtime: {st.RuntimeName}";
        }

        using var proc = Process.GetCurrentProcess();
        double memMb = Math.Round(proc.WorkingSet64 / (1024.0 * 1024.0), 1);
        MemoryFootprint = $"{memMb} MB";

        string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string dbPath = Path.Combine(localApp, "Mirror", "mirror.db");
        if (File.Exists(dbPath))
        {
            var info = new FileInfo(dbPath);
            DatabaseSize = $"{Math.Round(info.Length / 1024.0, 1)} KB";
        }
        else
        {
            DatabaseSize = "Materializing on first write";
        }
    }

    [RelayCommand]
    public async Task RunBenchmarkAsync()
    {
        RunOnUiThread(() =>
        {
            IsBenchmarking = true;
            BenchmarkResults = "Executing live on-device benchmark (100 iterations)...";
        });

        await Task.Run(async () =>
        {
            try
            {
                if (!_inferenceManager.IsInitialized)
                {
                    RunOnUiThread(() =>
                    {
                        BenchmarkResults = "Benchmark skipped: inference backend is not initialized.";
                    });
                    return;
                }

                var seq = new FeatureSequence();
                int passes = 100;

                // Warmup
                for (int i = 0; i < 10; i++)
                {
                    await _inferenceManager.PredictAsync(seq).ConfigureAwait(false);
                }

                // Active Backend Measurement
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < passes; i++)
                {
                    await _inferenceManager.PredictAsync(seq).ConfigureAwait(false);
                }
                sw.Stop();

                double avgMs = sw.Elapsed.TotalMilliseconds / passes;
                double qps = passes / sw.Elapsed.TotalSeconds;
                string backendLabel = _inferenceManager.ActiveBackendName;
                string fallbackNote = _inferenceManager.FallbackReason ?? "None";

                RunOnUiThread(() =>
                {
                    LastInferenceLatency = $"{avgMs:F3} ms";
                    TotalInferences += passes;
                    ActiveBackendName = backendLabel;
                    BenchmarkResults =
                        $"Completed {passes} iterations on {backendLabel}.\n" +
                        $"• Average End-to-End Pipeline Latency: {avgMs:F3} ms\n" +
                        $"• Steady-State Throughput: {qps:F0} inferences/sec\n" +
                        $"• Power Draw: Not measured (no hardware power instrumentation)\n" +
                        $"• Fallback Reason: {fallbackNote}";
                });
            }
            catch (Exception ex)
            {
                RunOnUiThread(() =>
                {
                    BenchmarkResults = $"Benchmark error: {ex.Message}";
                });
            }
            finally
            {
                RunOnUiThread(() =>
                {
                    IsBenchmarking = false;
                });
            }
        });
    }
}
