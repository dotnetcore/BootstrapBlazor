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
    /// <para lang="zh">按指定语言、超时和回调配置启动一次语音识别。</para>
    /// <para lang="en">Starts a single speech recognition operation using the specified language, timeout, and callback options.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    Task RecognizeOnceAsync(string speechRecognitionLanguage, string targetLanguage);

    /// <summary>
    /// <para lang="zh">关闭当前语音识别，状态通过最近配置的回调返回。</para>
    /// <para lang="en">Closes the current recognition operation and reports its status through the most recently configured callback.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    /// <returns><para lang="zh">表示关闭操作的任务。</para><para lang="en">A task representing the close operation.</para></returns>
    Task CloseAsync();
}
