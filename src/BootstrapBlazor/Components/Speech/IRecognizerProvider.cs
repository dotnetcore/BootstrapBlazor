// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">IRecognizerProvider 服务接口定义</para>
/// <para lang="en">IRecognizerProvider Interface Definition</para>
/// </summary>
public interface IRecognizerProvider
{
    /// <summary>
    /// <para lang="zh">创建或获取语音识别服务。调用方应在使用结束后异步释放服务。</para>
    /// <para lang="en">Creates or retrieves a speech recognition service. The caller should asynchronously dispose the service after use.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    /// <returns><para lang="zh">语音识别服务。</para><para lang="en">The speech recognition service.</para></returns>
    /// <exception cref="NotSupportedException"><para lang="zh">提供程序不支持创建识别服务。</para><para lang="en">The provider does not support creating recognition services.</para></exception>
    IRecognizerService CreateRecognizer();
}
