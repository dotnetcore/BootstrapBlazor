// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Collections.Concurrent;

namespace BootstrapBlazor.Server.Components.Samples.AzureOpenAI;

/// <summary>
/// AI 聊天示例
/// </summary>
public partial class Chats
{
    [Inject]
    [NotNull]
    private IAzureOpenAIChatService? ChatService { get; set; }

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

    private List<AzureOpenAIChatMessage> Messages { get; } = [];

    private static string? GetStackClass(ChatRole role) => CssBuilder.Default("msg-stack")
        .AddClass("msg-stack-assistant", role == ChatRole.Assistant)
        .Build();

    private const int TotalCount = 20;
    private static readonly ConcurrentDictionary<string, int> Cache = new();
    private string? _code;
    private int _currentCount;
    private bool _isDisabled;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        _context = Localizer["ChatDefaultPrompt"];
        var option = Configuration.GetSection("Chat:AzureOpenAIOption").Get<AzureOpenAIOption>();
        if (option != null)
        {
            ChatService.SetOption(option);
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <returns></returns>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _code = await GetFingerCodeAsync();
        _currentCount = Cache.GetOrAdd(_code, key => TotalCount);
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
        _context = _context?.TrimEnd('\n') ?? string.Empty;
        if (!string.IsNullOrEmpty(_context))
        {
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
            await Task.Yield();

            try
            {
                bool first = true;
                await foreach (var chatMessage in ChatService.GetChatCompletionsStreamingAsync(chatContext))
                {
                    if (first)
                    {
                        first = false;
                        msg.Content = string.Empty;
                    }

                    await Task.Delay(50);
                    if (!string.IsNullOrEmpty(chatMessage.Content))
                    {
                        msg.Content += chatMessage.Content;
                        await InvokeAsync(StateHasChanged);
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.LogError(ex, "Azure OpenAI chat request failed");
                msg.Content = Localizer["ChatError"];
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

    private async Task<string> GetFingerCodeAsync()
    {
        var code = await BrowserFingerService.GetFingerCodeAsync();
        code ??= "BootstrapBlazor";
        return code;
    }

    private void CreateNewTopic()
    {
        _context = null;
        ChatService.CreateNewTopic();
        Messages.Clear();
    }
}
