// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.JSInterop;
using System.Globalization;
using System.Net;

namespace BootstrapBlazor.Server.Components.Samples.Speeches;

/// <summary>
/// 语音合成组件示例代码
/// </summary>
public partial class Synthesizers : IAsyncDisposable
{
    [Inject, NotNull]
    private IStringLocalizer<Synthesizers>? Localizer { get; set; }

    [Inject, NotNull]
    private ISynthesizerProvider? SynthesizerProvider { get; set; }

    [Inject, NotNull]
    private ToastService? ToastService { get; set; }

    [Inject, NotNull]
    private ILogger<Synthesizers>? Logger { get; set; }

    private bool Start { get; set; }

    private string? InputText { get; set; } = "我是一段文本，稍后由语音合成并朗读";

    private string ButtonText => Localizer[Start ? "SynthesizerStop" : "SynthesizerStart"];

    private SynthesizerService? _synthesizerService;

    private string _language = string.Empty;

    private async Task OnStart()
    {
        if (Start)
        {
            await CloseAsync();
        }
        else
        {
            await SynthesizerAsync();
        }
    }

    private async Task SynthesizerAsync()
    {
        if (string.IsNullOrEmpty(InputText))
        {
            return;
        }

        var language = CultureInfo.CurrentUICulture.Name == "zh-CN" ? "zh-CN" : "en-US";
        _language = language;
        Start = true;
        try
        {
            _synthesizerService ??= SynthesizerProvider.CreateSynthesizer() as SynthesizerService
                ?? throw new InvalidOperationException("The configured speech synthesizer does not support error callbacks.");
            await _synthesizerService.SynthesizerOnceAsync(InputText, language,
                (status, error) => OnSynthesisAsync(language, status, error));
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unable to start speech synthesis.");
            await ShowErrorAsync(language, ex.Message);
        }
    }

    private async Task CloseAsync()
    {
        Start = false;
        try
        {
            if (_synthesizerService != null)
            {
                await _synthesizerService.CloseAsync();
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Unable to stop speech synthesis.");
            await ShowErrorAsync(_language, ex.Message);
        }
    }

    private Task OnSynthesisAsync(string language, SynthesizerStatus status, string? error) => InvokeAsync(async () =>
    {
        if (status is SynthesizerStatus.Finished or SynthesizerStatus.Cancel or SynthesizerStatus.Error)
        {
            Start = false;
            StateHasChanged();
        }
        if (status == SynthesizerStatus.Error)
        {
            await ShowErrorAsync(language, error);
        }
    });

    private Task ShowErrorAsync(string language, string? error) =>
        ToastService.Error(Localizer["SynthesizerErrorTitle"],
            Localizer["SynthesizerErrorMessage", WebUtility.HtmlEncode(language),
                WebUtility.HtmlEncode(string.IsNullOrWhiteSpace(error) ? Localizer["SynthesizerErrorUnknown"].Value : error)]);

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_synthesizerService is not null)
        {
            try
            {
                await _synthesizerService.CloseAsync();
            }
            catch (JSDisconnectedException ex)
            {
                Logger.LogDebug(ex, "The browser disconnected while closing speech synthesis.");
            }
        }
        GC.SuppressFinalize(this);
    }
}
