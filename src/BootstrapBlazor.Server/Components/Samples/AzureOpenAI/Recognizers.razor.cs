// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Text;

namespace BootstrapBlazor.Server.Components.Samples.AzureOpenAI;

/// <summary>
/// 语音识别组件示例代码
/// </summary>
public partial class Recognizers : IAsyncDisposable
{
    private const string AzureSpeechKey = "BootstrapBlazor.AzureSpeech";
    private const string BaiduSpeechKey = "BootstrapBlazor.BaiduSpeech";

    [Inject, NotNull]
    private IStringLocalizer<Recognizers>? Localizer { get; set; }

    [Inject, NotNull]
    private IServiceProvider? ServiceProvider { get; set; }

    [Inject, NotNull]
    private ToastService? ToastService { get; set; }

    [Inject, NotNull]
    private ILogger<Recognizers>? Logger { get; set; }

    private string _providerKey = AzureSpeechKey;

    private List<SelectedItem> _providers = [];

    private IRecognizerService? _recognizer;

    private string? _recognizerProviderKey;

    private bool _start;

    private bool _isStopping;

    private string? _result;

    private string ButtonText => _start ? Localizer["RecognizerStop"] : Localizer["RecognizerStart"];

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

        if (_start)
        {
            await Stop();
        }
        else
        {
            await Start();
        }
    }

    private async Task Stop()
    {
        // 结束语音识别逻辑
        _isStopping = true;
        if (_recognizer is not null)
        {
            await _recognizer.CloseAsync();
        }
    }

    private async Task Start()
    {
        // 开始语音识别逻辑
        _start = true;
        _result = null;
        var finalText = new StringBuilder();
        try
        {
            if (_recognizer is not null && _recognizerProviderKey != _providerKey)
            {
                var oldRecognizer = _recognizer;
                _recognizer = null;
                _recognizerProviderKey = null;
                await oldRecognizer.DisposeAsync();
            }

            if (_isStopping)
            {
                return;
            }

            if (_recognizer is null)
            {
                var provider = ServiceProvider.GetRequiredKeyedService<IRecognizerProvider>(_providerKey);
                _recognizer = provider.CreateRecognizer();
                _recognizerProviderKey = _providerKey;
            }

            await foreach (var (text, isFinal) in _recognizer.RecognizeContinuousAsync("zh-CN"))
            {
                if (isFinal)
                {
                    finalText.Append(text);
                }
                _result = isFinal ? finalText.ToString() : $"{finalText}{text}";
                await InvokeAsync(StateHasChanged);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Speech recognition failed.");
            await ToastService.Error("", $"{Localizer["RecognizerError"]}: {ex.Message}");
        }
        finally
        {
            _result = finalText.ToString();
            _start = false;
            _isStopping = false;
            await InvokeAsync(StateHasChanged);
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_recognizer is not null)
        {
            await _recognizer.DisposeAsync();
        }
        GC.SuppressFinalize(this);
    }
}
