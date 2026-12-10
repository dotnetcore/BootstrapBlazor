// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Collections.Concurrent;
using System.Diagnostics;

namespace BootstrapBlazor.Server.Components.Samples.AzureOpenAI;

/// <summary>
/// AI 聊天示例
/// </summary>
public partial class Chats
{
    [Inject]
    [NotNull]
    private IAzureOpenAIFactory? AzureOpenAIFactory { get; set; }

    [Inject]
    [NotNull]
    private ILogger<Chats>? Logger { get; set; }

    [Inject]
    [NotNull]
    private IStringLocalizer<Chats>? Localizer { get; set; }

    [Inject]
    [NotNull]
    private IBrowserFingerService? BrowserFingerService { get; set; }

    [Inject]
    [NotNull]
    private IConfiguration? Configuration { get; set; }

    private string? _context;

    private string _chatModel = "gpt-6.1-sol";
    private readonly List<SelectedItem> _chatModels =
    [
        new("gpt-6-luna", "gpt-6-luna"),
        new("gpt-6.1-sol", "gpt-6.1-sol")
    ];

    private List<AzureOpenAIChatMessage> Messages { get; } = [];

    private static string? GetStackClass(ChatRole role) => CssBuilder.Default("msg-stack")
        .AddClass("msg-stack-assistant", role == ChatRole.Assistant)
        .Build();

    private const int TotalCount = 20;
    private static readonly ConcurrentDictionary<string, int> Cache = new();
    private string? _code;
    private int _currentCount;
    private bool _isDisabled;
    private bool _isGenerating;
    private string? _timer;
    private AzureOpenAIChatMessage? _timerMessage;
    private CancellationTokenSource? _cts;
    private bool _disposed;

    private IAzureOpenAIChatService? _chatService;
    private string? _chatServiceModel;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <returns></returns>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _context = Localizer["ChatDefaultPrompt"];
        _code = await GetFingerCodeAsync();
        _currentCount = Cache.GetOrAdd(_code, static key => TotalCount);
        _isDisabled = _currentCount < 1;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!firstRender)
        {
            await InvokeVoidAsync("scroll", Id);
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <returns></returns>
    protected override Task InvokeInitAsync() => InvokeVoidAsync("init", Id);

    private async Task GetCompletionsAsync()
    {
        if (_isDisabled || _isGenerating)
        {
            return;
        }

        _context = _context?.TrimEnd('\n') ?? string.Empty;
        if (!string.IsNullOrEmpty(_context))
        {
            _isGenerating = true;
            var context = _context;
            _context = string.Empty;
            Messages.Add(new AzureOpenAIChatMessage() { Role = ChatRole.User, Content = context });
            var chatContext = string.Join(Environment.NewLine, Messages.Select(message => $"{message.Role}: {message.Content}"));
            var msg = new AzureOpenAIChatMessage()
            {
                Role = ChatRole.Assistant,
                Content = Localizer["ChatThinking"]
            };
            Messages.Add(msg);

            var stopwatch = Stopwatch.StartNew();
            _cts?.Dispose();
            var cts = new CancellationTokenSource();
            _cts = cts;
            _timerMessage = msg;
            _timer = FormatElapsed(stopwatch.Elapsed);
            var timerTask = UpdateTimerAsync(stopwatch, cts.Token);
            await Task.Yield();

            try
            {
                bool first = true;
                if (_chatService is null || _chatServiceModel != _chatModel)
                {
                    _chatService = AzureOpenAIFactory.CreateChatService(_chatModel);
                    _chatServiceModel = _chatModel;
                }
                await foreach (var chatMessage in _chatService.GetChatCompletionsStreamingAsync(chatContext, cts.Token))
                {
                    if (first)
                    {
                        first = false;
                        msg.Content = string.Empty;
                    }

                    await Task.Delay(50, cts.Token);
                    if (!string.IsNullOrEmpty(chatMessage.Content))
                    {
                        msg.Content += chatMessage.Content;
                        await InvokeAsync(StateHasChanged);
                    }
                }
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Azure OpenAI chat request failed");
                msg.Content = Localizer["ChatError"];
                return;
            }
            finally
            {
                cts.Cancel();
                await timerTask;
                _isGenerating = false;
                _timer = FormatElapsed(stopwatch.Elapsed);
                if (_cts == cts)
                {
                    _cts = null;
                }
                cts.Dispose();
                if (!_disposed)
                {
                    await InvokeAsync(StateHasChanged);
                }
            }

            if (_disposed)
            {
                return;
            }

            _ = Task.Run(async () =>
            {
                await Task.Delay(100);
                if (!string.IsNullOrEmpty(_code))
                {
                    _currentCount = Cache.AddOrUpdate(_code, key => TotalCount, (key, number) => number - 1);
                    _isDisabled = _currentCount < 1;
                }
                else
                {
                    _isDisabled = true;
                }
                await InvokeAsync(StateHasChanged);
            });
        }
    }

    private async Task UpdateTimerAsync(Stopwatch stopwatch, CancellationToken token)
    {
        try
        {
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(1000, token);
                _timer = FormatElapsed(stopwatch.Elapsed);
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (OperationCanceledException)
        {
        }
    }

    private string FormatElapsed(TimeSpan elapsed) => Localizer["ElapsedTime", $"{elapsed:mm\\:ss}"];

    private async Task<string> GetFingerCodeAsync()
    {
        var code = await BrowserFingerService.GetFingerCodeAsync();
        code ??= "BootstrapBlazor";
        return code;
    }

    private void CreateNewTopic()
    {
        _context = null;
        _chatService?.CreateNewTopic();
        Messages.Clear();
        _timerMessage = null;
        _timer = null;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="disposing"></param>
    protected override async ValueTask DisposeAsync(bool disposing)
    {
        if (disposing)
        {
            _disposed = true;
            _cts?.Cancel();
        }

        await base.DisposeAsync(disposing);
    }
}
