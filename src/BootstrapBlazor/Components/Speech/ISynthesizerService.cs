// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">语音合成服务</para>
/// <para lang="en">Speech Synthesis Service</para>
/// </summary>
public interface ISynthesizerService : IAsyncDisposable
{
    /// <summary>
    /// <para lang="zh">启动语音合成和播放，并通过回调返回状态和错误。</para>
    /// <para lang="en">Starts speech synthesis and playback, reporting status and errors through a callback.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    /// <param name="inputText">待合成文本 / Text to synthesize.</param>
    /// <param name="speechSynthesisLanguage">合成语言代码 / Synthesis language code.</param>
    /// <param name="callback">接收状态和可选错误详情的回调，可为 null / Callback receiving the status and optional error details; may be null.</param>
    /// <returns>表示启动操作的任务，不等待播放结束 / A task representing startup; it does not wait for playback to finish.</returns>
    Task SynthesizerOnceAsync(string inputText, string speechSynthesisLanguage, Func<SynthesizerStatus, string?, Task>? callback);

    /// <summary>
    /// <para lang="zh">停止当前合成和播放。</para>
    /// <para lang="en">Stops the current synthesis and playback.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    Task CloseAsync();
}
