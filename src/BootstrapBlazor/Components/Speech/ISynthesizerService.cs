// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">语音合成服务</para>
/// <para lang="en">Speech Synthesis Service</para>
/// </summary>
public interface ISynthesizerService
{
    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>

    Task SynthesizerOnceAsync(string inputText, string speechSynthesisLanguage);

    /// <summary>
    /// 
    /// </summary>
    /// <returns></returns>
    Task CloseAsync();
}
