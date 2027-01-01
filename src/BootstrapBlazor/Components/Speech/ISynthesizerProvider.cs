// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">创建语音合成服务的工厂接口。</para>
/// <para lang="en">Factory interface for creating speech synthesis services.</para>
/// </summary>
public interface ISynthesizerProvider
{
    /// <summary>
    /// <para lang="zh">创建语音合成服务。</para>
    /// <para lang="en">Creates a speech synthesis service.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    ISynthesizerService CreateSynthesizer();

    /// <summary>
    /// <para lang="zh">语音合成回调方法</para>
    /// <para lang="en">Speech Synthesis Callback Method</para>
    /// </summary>
    [Obsolete]
    Task InvokeAsync(SynthesizerOption option);
}
