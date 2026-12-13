// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Globalization;

namespace BootstrapBlazor.Server.Components.Samples.Tutorials;

/// <summary>
/// Speeches 示例
/// </summary>
public partial class Speech : IDisposable
{
    [Inject, NotNull]
    private IRecognizerProvider? RecognizerProvider { get; set; }

    [Inject, NotNull]
    private ISynthesizerProvider? SynthesizerProvider { get; set; }

    [Inject, NotNull]
    private ILogger<Speech>? Logger { get; set; }

    [Inject]
    [NotNull]
    private IStringLocalizer<Speech>? Localizer { get; set; }

    private List<ConsoleMessageItem> ConsoleMessages { get; } = [];

    private const string NugetPackageName = "BootstrapBlazor.AzureSpeech";

    private readonly CancellationTokenSource _lifetime = new();

    private bool _busy;

    private bool Show { get; set; }

    private async Task OnStart()
    {
        if (_busy) return;

        _busy = true;
        var token = _lifetime.Token;
        var language = CultureInfo.CurrentUICulture.Name == "zh-CN" ? "zh-CN" : "en-US";
        try
        {
            var command = await ListenAsync(language, token);
            if (command is null) return;
            var matched = language == "zh-CN"
                ? command.Contains('灯') && command.Contains("打开")
                : command.Contains("turn on", StringComparison.OrdinalIgnoreCase) && command.Contains("light", StringComparison.OrdinalIgnoreCase);
            if (!matched)
            {
                WriteMessage(Localizer["SpeechUnknownCommand"], Color.Warning);
                return;
            }

            await SpeakAsync(Localizer["SpeechPrompt"], language, token);
            var answer = await ListenAsync(language, token);
            if (answer is null) return;
            if (!string.Equals(answer.Trim().TrimEnd('。', '.', '！', '!', '？', '?'), Localizer["SpeechConfirm"].Value, StringComparison.OrdinalIgnoreCase))
            {
                WriteMessage(Localizer["SpeechCancelled"], Color.Warning);
                return;
            }

            WriteMessage(Localizer["SpeechSending"], Color.Warning);
            //模拟后台执行任务
            await Task.Delay(2000, token);
            await SpeakAsync(Localizer["SpeechCompleted"], language, token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // The component has been disposed.
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Speech command failed.");
            WriteMessage(Localizer["SpeechFailed"], Color.Danger);
        }
        finally
        {
            _busy = false;
        }
    }

    private async Task<string?> ListenAsync(string language, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        await using var recognizer = RecognizerProvider.CreateRecognizer();
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        Show = true;
        StateHasChanged();
        try
        {
            await foreach (var (text, isFinal) in recognizer.RecognizeContinuousAsync(language, timeout.Token))
            {
                if (!isFinal || string.IsNullOrWhiteSpace(text)) continue;
                WriteMessage(text, Color.Success);
                return text;
            }
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !token.IsCancellationRequested)
        {
            Logger.LogDebug("Speech recognition timed out.");
        }
        finally
        {
            Show = false;
            if (!token.IsCancellationRequested) StateHasChanged();
        }
        token.ThrowIfCancellationRequested();
        WriteMessage(Localizer["SpeechNoMatch"], Color.Warning);
        return null;
    }

    private async Task SpeakAsync(string text, string language, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        WriteMessage(text, Color.Success);
        await using var synthesizer = SynthesizerProvider.CreateSynthesizer();
        var playback = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await synthesizer.SynthesizerOnceAsync(text, language, (status, error) =>
        {
            switch (status)
            {
                case SynthesizerStatus.Finished:
                    playback.TrySetResult();
                    break;
                case SynthesizerStatus.Cancel:
                    playback.TrySetCanceled();
                    break;
                case SynthesizerStatus.Error:
                    playback.TrySetException(new InvalidOperationException(error));
                    break;
            }
            return Task.CompletedTask;
        });
        await playback.Task.WaitAsync(TimeSpan.FromSeconds(30), token);
    }

    private void WriteMessage(string message, Color color)
    {
        ConsoleMessages.Add(new ConsoleMessageItem { Message = message, Color = color });
        StateHasChanged();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
        GC.SuppressFinalize(this);
    }
}
