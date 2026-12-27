// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">语音识别服务。</para>
/// <para lang="en">Speech recognition service.</para>
/// <para><version>11.2.1</version></para>
/// </summary>
public interface IRecognizerService : IAsyncDisposable
{
    /// <summary>
    /// <para lang="zh">使用指定的识别语言和目标语言启动一次语音识别，并通过回调报告状态和识别结果。</para>
    /// <para lang="en">Starts a single speech recognition operation for the specified recognition and target languages, reporting status and results through the callback.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    /// <param name="speechRecognitionLanguage">识别语音使用的语言代码 / Language code used for speech recognition.</param>
    /// <param name="targetLanguage">识别结果的目标语言代码 / Target language code for the recognized speech.</param>
    /// <param name="callback">接收识别状态和结果的回调 / Callback receiving recognition status and results.</param>
    /// <param name="cancellationToken">取消识别操作的令牌 / Token to cancel the recognition operation.</param>
    /// <returns>表示识别操作的任务 / A task representing the recognition operation.</returns>
    Task RecognizeOnceAsync(string speechRecognitionLanguage, string targetLanguage, Func<RecognizerStatus, string?, Task> callback, CancellationToken cancellationToken = default);

    /// <summary>
    /// <para lang="zh">以异步流持续识别指定语言的语音，逐条返回识别文本及其是否为最终结果。</para>
    /// <para lang="en">Continuously recognizes speech in the specified language, yielding recognized text and whether each result is final.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    /// <param name="speechRecognitionLanguage">识别语音使用的语言代码 / Language code used for speech recognition.</param>
    /// <param name="cancellationToken">取消识别操作的令牌 / Token to cancel the recognition operation.</param>
    /// <returns>包含识别文本及最终结果标记的异步流 / An async stream of recognized text and a flag indicating whether each result is final.</returns>
    IAsyncEnumerable<(string Text, bool IsFinal)> RecognizeContinuousAsync(string speechRecognitionLanguage, CancellationToken cancellationToken = default);

    /// <summary>
    /// <para lang="zh">关闭当前语音识别操作。</para>
    /// <para lang="en">Closes the current speech recognition operation.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    /// <returns><para lang="zh">表示关闭操作的任务。</para><para lang="en">A task representing the close operation.</para></returns>
    Task CloseAsync();
}
