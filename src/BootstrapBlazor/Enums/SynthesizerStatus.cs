// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Text.Json.Serialization;

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">语音合成状态枚举</para>
/// <para lang="en">Speech synthesis status.</para>
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum SynthesizerStatus
{
    /// <summary>
    /// <para lang="zh">语音合成完成，播放可能尚未结束。</para>
    /// <para lang="en">Speech synthesis has completed; playback may still be in progress.</para>
    /// </summary>
    Synthesizer,

    /// <summary>
    /// <para lang="zh">语音播放完毕。</para>
    /// <para lang="en">Speech playback has finished.</para>
    /// </summary>
    Finished,

    /// <summary>
    /// <para lang="zh">语音合成或播放已取消。</para>
    /// <para lang="en">Speech synthesis or playback was canceled.</para>
    /// </summary>
    Cancel,

    /// <summary>
    /// <para lang="zh">语音合成或播放发生错误。</para>
    /// <para lang="en">An error occurred during speech synthesis or playback.</para>
    /// </summary>
    Error
}
