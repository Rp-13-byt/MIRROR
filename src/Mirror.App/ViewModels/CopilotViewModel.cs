using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Mirror.LLM.Copilot;
using Windows.ApplicationModel.DataTransfer;

namespace Mirror_App.ViewModels;

public sealed partial class CopilotMessageItem : ObservableObject
{
    public Guid RequestId { get; init; }
    public bool IsUser { get; init; }
    public string Text { get; init; } = string.Empty;
    public string FormattedTime { get; init; } = DateTime.Now.ToString("HH:mm");
    public string BackendDisplayName { get; init; } = string.Empty;
    public double LatencyMs { get; init; }
    public bool ShowSafetyNotice { get; init; }
    public string SafetyNoticeText { get; init; } = string.Empty;
    public IReadOnlyList<CopilotFact> EvidenceFacts { get; init; } = Array.Empty<CopilotFact>();
    public string EvidenceFooterText { get; init; } = string.Empty;
    public IReadOnlyList<CopilotAction> SuggestedActions { get; init; } = Array.Empty<CopilotAction>();

    public Visibility UserVisibility => IsUser ? Visibility.Visible : Visibility.Collapsed;
    public Visibility CopilotVisibility => !IsUser ? Visibility.Visible : Visibility.Collapsed;
    public Visibility RefusalVisibility => ShowSafetyNotice ? Visibility.Visible : Visibility.Collapsed;
    public Visibility EvidenceButtonVisibility => !IsUser && EvidenceFacts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(EvidenceVisibility))]
    private bool _isEvidenceVisible = false;

    public Visibility EvidenceVisibility => IsEvidenceVisible ? Visibility.Visible : Visibility.Collapsed;

    public string GroundedFactsSummary
    {
        get
        {
            if (EvidenceFacts == null || EvidenceFacts.Count == 0)
                return "No local facts attached to this response.";

            return string.Join("\n", EvidenceFacts.Select(f =>
            {
                string val = f.NumericValue.HasValue
                    ? $"{f.NumericValue.Value} {f.Unit}".Trim()
                    : (f.TextValue ?? string.Empty);
                string entity = string.IsNullOrEmpty(f.Entity) ? string.Empty : $" ({f.Entity})";
                string timeWindow = f.StartTime.HasValue && f.EndTime.HasValue
                    ? $" [{f.StartTime.Value:t} - {f.EndTime.Value:t}]"
                    : string.Empty;
                return $"• {f.MetricType}{entity}: {val}{timeWindow}  [Source: {f.Source}]";
            }));
        }
    }

    [RelayCommand]
    public void ToggleEvidence()
    {
        IsEvidenceVisible = !IsEvidenceVisible;
    }

    [RelayCommand]
    public void CopyText()
    {
        try
        {
            var pkg = new DataPackage();
            pkg.SetText(Text);
            Clipboard.SetContent(pkg);
        }
        catch
        {
            // Ignore clipboard errors in non-packaged or locked contexts
        }
    }
}

public sealed partial class CopilotViewModel : ObservableObject
{
    private readonly IMirrorCopilotService _copilotService;
    private readonly IAiHubModelRuntime? _runtime;
    private readonly DispatcherQueue? _dispatcherQueue;
    private readonly SemaphoreSlim _requestLock = new(1, 1);
    private CancellationTokenSource? _activeCts;
    private int _conversationEpoch;

    [ObservableProperty]
    private string _inputQuestion = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LoadingVisibility))]
    private bool _isLoading = false;

    public Visibility LoadingVisibility => IsLoading ? Visibility.Visible : Visibility.Collapsed;

    [ObservableProperty]
    private string _activeBackend = "Local Grounded Mode (Model Not Installed)";

    [ObservableProperty]
    private string _modelStatusSummary = "Model not installed • Using deterministic grounded Q&A";

    [ObservableProperty]
    private bool _isHistorySaved = false;

    [ObservableProperty]
    private string _privacyNotice = "100% On-Device • Zero Network Requests • Chat Not Saved To Disk";

    public ObservableCollection<CopilotMessageItem> Messages { get; } = new();

    public CopilotViewModel(IMirrorCopilotService copilotService, IAiHubModelRuntime? runtime = null)
    {
        _copilotService = copilotService;
        _runtime = runtime;
        _dispatcherQueue = DispatcherQueue.GetForCurrentThread();
        RefreshModelStatus();
        AddGreeting();
    }

    public void RefreshModelStatus()
    {
        if (_runtime != null)
        {
            var st = _runtime.GetModelStatus();
            ActiveBackend = _runtime.ActiveBackendName;
            ModelStatusSummary = st.IsInstalled
                ? $"{st.StatusLabel} • {st.ModelName} ({st.ExecutionDevice})"
                : $"{st.StatusLabel} • Intent-grounded deterministic engine active";
        }
    }

    private void AddGreeting()
    {
        Messages.Add(new CopilotMessageItem
        {
            RequestId = Guid.NewGuid(),
            IsUser = false,
            Text = "Hello! I am Mirror Copilot, your offline digital activity assistant. Ask me to summarize today, compare with yesterday, find your longest session, check late-night usage, or explain how Mirror stores and protects your data.",
            BackendDisplayName = ActiveBackend,
            LatencyMs = 0,
            ShowSafetyNotice = false
        });
    }

    [RelayCommand]
    public async Task SendAsync()
    {
        if (string.IsNullOrWhiteSpace(InputQuestion)) return;
        string query = InputQuestion.Trim();
        InputQuestion = string.Empty;
        await ExecuteQueryAsync(query, explicitIntent: null);
    }

    [RelayCommand]
    public async Task QuickAskAsync(string parameter)
    {
        if (string.IsNullOrWhiteSpace(parameter)) return;

        // Format: "IntentName|DisplayQuestion" or plain text
        CopilotIntent? explicitIntent = null;
        string displayQuestion = parameter;
        int sep = parameter.IndexOf('|');
        if (sep > 0)
        {
            string intentPart = parameter[..sep];
            displayQuestion = parameter[(sep + 1)..];
            if (Enum.TryParse<CopilotIntent>(intentPart, out var parsed))
            {
                explicitIntent = parsed;
            }
        }

        await ExecuteQueryAsync(displayQuestion, explicitIntent);
    }

    private async Task ExecuteQueryAsync(string query, CopilotIntent? explicitIntent)
    {
        if (IsLoading) return;

        int epochAtStart = _conversationEpoch;
        var cts = new CancellationTokenSource();
        _activeCts = cts;

        Messages.Add(new CopilotMessageItem
        {
            RequestId = Guid.NewGuid(),
            IsUser = true,
            Text = query
        });

        IsLoading = true;
        await _requestLock.WaitAsync(cts.Token);
        try
        {
            CopilotAnswer answer = explicitIntent.HasValue
                ? await _copilotService.AskExplicitIntentAsync(explicitIntent.Value, query, null, cts.Token)
                : await _copilotService.AskAsync(query, null, cts.Token);

            if (epochAtStart != _conversationEpoch || cts.IsCancellationRequested)
                return;

            RunOnUiThread(() =>
            {
                ActiveBackend = answer.BackendDisplayName;
                Messages.Add(new CopilotMessageItem
                {
                    RequestId = answer.RequestId,
                    IsUser = false,
                    Text = answer.AnswerText,
                    BackendDisplayName = answer.BackendDisplayName,
                    LatencyMs = answer.LatencyMs,
                    ShowSafetyNotice = answer.ShowSafetyNotice,
                    SafetyNoticeText = answer.SafetyNotice ?? string.Empty,
                    EvidenceFacts = answer.EvidenceFacts,
                    EvidenceFooterText = answer.Context.DatabaseEncryptionStatus,
                    SuggestedActions = answer.SuggestedActions
                });
            });
        }
        catch (OperationCanceledException)
        {
            // Cancelled cleanly by user
        }
        catch (Exception ex)
        {
            if (epochAtStart == _conversationEpoch)
            {
                RunOnUiThread(() =>
                {
                    Messages.Add(new CopilotMessageItem
                    {
                        RequestId = Guid.NewGuid(),
                        IsUser = false,
                        Text = $"Local inference error: {ex.Message}",
                        BackendDisplayName = "Local Runtime Error",
                        LatencyMs = 0,
                        ShowSafetyNotice = false
                    });
                });
            }
        }
        finally
        {
            _requestLock.Release();
            RunOnUiThread(() => IsLoading = false);
            if (_activeCts == cts) _activeCts = null;
            cts.Dispose();
        }
    }

    [RelayCommand]
    public void CancelGeneration()
    {
        _activeCts?.Cancel();
    }

    [RelayCommand]
    public void ClearChat()
    {
        Interlocked.Increment(ref _conversationEpoch);
        _activeCts?.Cancel();
        _copilotService.ResetConversation();
        Messages.Clear();
        AddGreeting();
    }

    private void RunOnUiThread(Action action)
    {
        if (_dispatcherQueue != null && !_dispatcherQueue.HasThreadAccess)
            _dispatcherQueue.TryEnqueue(() => action());
        else
            action();
    }
}
