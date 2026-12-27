// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Globalization;
using System.Net;

namespace BootstrapBlazor.Server.Components.Samples.AzureOpenAI;

/// <summary>
/// 语音合成组件示例代码
/// </summary>
public partial class Synthesizers : IAsyncDisposable
{
    private const string AzureSpeechKey = "BootstrapBlazor.AzureSpeech";
    private const string BaiduSpeechKey = "BootstrapBlazor.BaiduSpeech";

    [Inject, NotNull]
    private IStringLocalizer<Synthesizers>? Localizer { get; set; }

    [Inject, NotNull]
    private IServiceProvider? ServiceProvider { get; set; }

    [Inject, NotNull]
    private ToastService? ToastService { get; set; }

    [Inject, NotNull]
    private ILogger<Synthesizers>? Logger { get; set; }

    private string _providerKey = AzureSpeechKey;

    private List<SelectedItem> _providers = [];

    private bool Start { get; set; }

    private bool _isStopping;

    private string? InputText { get; set; } = "我是一段文本，稍后由语音合成并朗读";

    private string ButtonText => Localizer[Start ? "SynthesizerStop" : "SynthesizerStart"];

    private ISynthesizerService? _synthesizerService;

    private string? _synthesizerProviderKey;

    private string _language = string.Empty;

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        base.OnInitialized();

        _providers =
        [
            new(AzureSpeechKey, Localizer["AzureSpeech"]),
            new(BaiduSpeechKey, Localizer["BaiduSpeech"])
        ];
    }

    private async Task OnStart()
    {
        if (_isStopping) return;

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
            if (_synthesizerService is not null && _synthesizerProviderKey != _providerKey)
            {
                var oldService = _synthesizerService;
                _synthesizerService = null;
                _synthesizerProviderKey = null;
                await oldService.DisposeAsync();
            }

            if (_isStopping || !Start)
            {
                return;
            }

            if (_synthesizerService is null)
            {
                var provider = ServiceProvider.GetRequiredKeyedService<ISynthesizerProvider>(_providerKey);
                _synthesizerService = provider.CreateSynthesizer();
                _synthesizerProviderKey = _providerKey;
            }

            await _synthesizerService.SynthesizerOnceAsync(InputText, language,
                (status, error) => OnSynthesisCallbackAsync(language, status, error));
        }
        catch (Exception ex)
        {
            Start = false;
            Logger.LogError(ex, "Unable to start speech synthesis.");
            await ShowErrorAsync(language, ex.Message);
        }
    }

    private async Task CloseAsync()
    {
        _isStopping = true;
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
        finally
        {
            Start = false;
            _isStopping = false;
        }
    }

    private Task OnSynthesisCallbackAsync(string language, SynthesizerStatus status, string? error) => InvokeAsync(async () =>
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
            await _synthesizerService.DisposeAsync();
        }
        GC.SuppressFinalize(this);
    }
}
