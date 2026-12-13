// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Runtime.CompilerServices;

namespace UnitTest.Components;

public class SpeechWaveTest : BootstrapBlazorTestBase
{
    [Fact]
    public void SpeechWave_Show_Test()
    {
        var cut = Context.Render<SpeechWave>(pb =>
        {
            pb.Add(a => a.Show, false);
        });
        cut.Contains("speech-wave invisible");

        cut.Render(pb =>
        {
            pb.Add(a => a.Show, true);
            pb.Add(a => a.TotalTime, 60000);
        });
        cut.Contains("speech-wave");
        cut.Contains("01:00");

        SetUsedTimeSpan(cut.Instance) = TimeSpan.FromHours(2);
        cut.Render(pb =>
        {
            pb.Add(a => a.Show, true);
        });
        cut.Contains("02:00:00");
    }

    [Fact]
    public void SpeechWave_ShowUsedTime_Test()
    {
        var cut = Context.Render<SpeechWave>(pb =>
        {
            pb.Add(a => a.ShowUsedTime, false);
        });
        cut.DoesNotContain("speech-wave-time");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3000)]
    public void SpeechWave_BeforeTimeout_Test(int totalTime)
    {
        var timeout = false;
        var cut = Context.Render<SpeechWave>(pb =>
        {
            pb.Add(a => a.Show, true);
            pb.Add(a => a.TotalTime, totalTime);
            pb.Add(a => a.OnTimeout, () =>
            {
                timeout = true;
                return Task.CompletedTask;
            });
        });

        cut.WaitForAssertion(() => Assert.Equal("00:01", cut.Find(".used-time").TextContent), TimeSpan.FromSeconds(5));
        Assert.True(cut.Instance.Show);
        Assert.False(timeout);
        cut.Render(pb => pb.Add(a => a.Show, false));
    }

    [Fact]
    public async Task SpeechWave_OnTimeout_Test()
    {
        var timeout = false;
        var cut = Context.Render<SpeechWave>(pb =>
        {
            pb.Add(a => a.Show, true);
            pb.Add(a => a.TotalTime, 1);
            pb.Add(a => a.OnTimeout, new Func<Task>(() =>
            {
                timeout = true;
                return Task.CompletedTask;
            }));
        });

        await Task.Delay(1200, CancellationToken.None);
        Assert.True(timeout);

        cut.Render(pb =>
        {
            pb.Add(a => a.Show, true);
            pb.Add(a => a.ShowUsedTime, false);
        });
        await Task.Delay(1200, CancellationToken.None);

        cut.Render(pb =>
        {
            pb.Add(a => a.Show, false);
        });
    }

    [Fact]
    public void Token_Ok()
    {
        var cut = Context.Render<SpeechWave>(pb =>
        {
            pb.Add(a => a.Show, true);
        });
        var token = GetToken(cut.Instance);
        var shown = GetShow(cut.Instance);
        Assert.True(shown);

        GetToken(cut.Instance) = null;
        shown = GetShow(cut.Instance);
        Assert.False(shown);
    }

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_token")]
    static extern ref CancellationTokenSource? GetToken(SpeechWave @this);

    [UnsafeAccessor(UnsafeAccessorKind.Method, Name = "get_IsShow")]
    static extern bool GetShow(SpeechWave @this);

    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_usedTimeSpan")]
    static extern ref TimeSpan SetUsedTimeSpan(SpeechWave @this);
}
