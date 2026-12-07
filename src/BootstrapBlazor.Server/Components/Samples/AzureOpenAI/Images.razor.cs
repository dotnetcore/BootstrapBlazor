// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.ClientModel;
using System.Collections.Concurrent;
using System.Diagnostics;

namespace BootstrapBlazor.Server.Components.Samples.AzureOpenAI;

/// <summary>
/// <para lang="zh">文字生成图片示例。</para>
/// <para lang="en">Text-to-image generation example.</para>
/// <para><version>11.2.1</version></para>
/// </summary>
public partial class Images
{
    [Inject, NotNull]
    private ILogger<Images>? Logger { get; set; }

    [Inject, NotNull]
    private IAzureOpenAIImageService? ImageService { get; set; }

    [Inject, NotNull]
    private IConfiguration? Configuration { get; set; }

    [Inject, NotNull]
    private IStringLocalizer<Images>? Localizer { get; set; }

    [Inject, NotNull]
    private IBrowserFingerService? BrowserFingerService { get; set; }

    [Inject, NotNull]
    private DownloadService? DownloadService { get; set; }

    [Inject, NotNull]
    private ToastService? ToastService { get; set; }

    private string _prompt = string.Empty;

    private List<string> ImageSources { get; } = [];

    private string? ErrorMessage { get; set; }

    private const int TotalCount = 4;
    private static readonly ConcurrentDictionary<string, int> Cache = new();

    private string _code = "BootstrapBlazor";
    private int _currentCount;
    private bool _isDisabled;
    private bool _isGenerating;
    private string? _timer;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        _prompt = Localizer["DefaultPrompt"];
        var option = Configuration.GetSection("Image:AzureOpenAIOption").Get<AzureOpenAIOption>();
        if (option != null)
        {
            ImageService.SetOption(option);
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();

        _code = await BrowserFingerService.GetFingerCodeAsync() ?? "BootstrapBlazor";
        _currentCount = Cache.GetOrAdd(_code, _ => TotalCount);
        _isDisabled = _currentCount < 1;
    }

    private void ClearPrompt()
    {
        _prompt = string.Empty;
        ErrorMessage = null;
    }

    private async Task GenerateAsync()
    {
        if (_isDisabled || _isGenerating)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(_prompt))
        {
            ErrorMessage = Localizer["PromptRequired"];
            return;
        }

        while (true)
        {
            var remaining = Cache.GetOrAdd(_code, _ => TotalCount);
            if (remaining < 1)
            {
                _currentCount = 0;
                _isDisabled = true;
                return;
            }
            if (Cache.TryUpdate(_code, remaining - 1, remaining))
            {
                _currentCount = remaining - 1;
                _isDisabled = _currentCount < 1;
                break;
            }
        }

        var prompt = _prompt.Trim();
        _isGenerating = true;
        var stopwatch = Stopwatch.StartNew();
        _timer = FormatElapsed(stopwatch.Elapsed);
        ErrorMessage = null;
        try
        {
            Logger.LogInformation("Starting Azure OpenAI image generation");
            var imageTask = ImageService.GenerateImageAsync(prompt);
            while (!imageTask.IsCompleted)
            {
                await Task.WhenAny(imageTask, Task.Delay(TimeSpan.FromSeconds(1)));
                if (!imageTask.IsCompleted)
                {
                    _timer = FormatElapsed(stopwatch.Elapsed);
                    await InvokeAsync(StateHasChanged);
                }
            }
            var image = await imageTask;
            string imageSource;
            if (image.ImageBytes is not null)
            {
                imageSource = $"data:image/png;base64,{Convert.ToBase64String(image.ImageBytes.ToArray())}";
            }
            else if (image.ImageUri is { Scheme: "https" or "http" } uri)
            {
                imageSource = uri.ToString();
            }
            else
            {
                throw new InvalidOperationException("Azure OpenAI returned no usable image.");
            }
            ImageSources.Add(imageSource);
        }
        catch (Exception ex)
        {
            _currentCount = Cache.AddOrUpdate(_code, _ => 1, (_, count) => Math.Min(TotalCount, count + 1));
            _isDisabled = _currentCount < 1;
            Logger.LogError(ex, "Azure OpenAI image generation failed");
            if (ex is ClientResultException clientEx && clientEx.Status == 400)
            {
                await Handle400Exception(clientEx);
            }
            else
            {
                await ToastService.Error(Localizer["Title"], Localizer["Error"]);
            }
        }
        finally
        {
            _isGenerating = false;
            _timer = null;
        }
    }

    private async Task Handle400Exception(ClientResultException ex)
    {
        if (ex.Message.Contains("moderation_blocked", StringComparison.OrdinalIgnoreCase))
        {
            await ToastService.Error(Localizer["Title"], Localizer["ModerationBlocked"]);
        }
        else if (ex.Message.Contains("OperationNotSupported", StringComparison.OrdinalIgnoreCase))
        {
            await ToastService.Error(Localizer["Title"], Localizer["OperationNotSupported"]);
        }
        else
        {
            await ToastService.Error(Localizer["Title"], Localizer["Error"]);
        }
    }

    private string FormatElapsed(TimeSpan elapsed) => Localizer["ElapsedTime", $"{elapsed:mm\\:ss}"];

    private async Task DownloadAsync(string imageSource)
    {
        if (_isGenerating)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            await DownloadService.DownloadFromUrlAsync("ai-image.png", imageSource);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Azure OpenAI image download failed");
            ErrorMessage = Localizer["DownloadError"];
        }
    }
}
