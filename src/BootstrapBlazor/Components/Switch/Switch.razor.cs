// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.Extensions.Localization;

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">Switch 组件</para>
/// <para lang="en">Switch Component</para>
/// </summary>
public partial class Switch
{
    private string? ClassName => CssBuilder.Default("switch")
        .AddClass("is-checked", Value)
        .AddClass("disabled", IsDisabled)
        .AddClassFromAttributes(AdditionalAttributes)
        .Build();

    private string? CoreClassName => CssBuilder.Default("switch-core")
        .AddClass($"border-{OnColor.ToDescriptionString()}", OnColor != Color.None && Value)
        .AddClass($"bg-{OnColor.ToDescriptionString()}", OnColor != Color.None && Value)
        .AddClass($"border-{OffColor.ToDescriptionString()}", OffColor != Color.None && !Value)
        .AddClass($"bg-{OffColor.ToDescriptionString()}", OffColor != Color.None && !Value)
        .Build();

    private string? GetInnerText()
    {
        string? ret = null;
        if (ShowInnerText)
        {
            ret = Value ? OnInnerText : OffInnerText;
        }

        return ret;
    }

    private string? Text => Value ? OnText : OffText;

    private string? SwitchStyleName => CssBuilder.Default()
        .AddClass($"--bb-switch-min-width: {Width}px;", Width > 0)
        .AddStyleFromAttributes(AdditionalAttributes)
        .Build();

    private string? StyleName => CssBuilder.Default()
        .AddClass($"--bb-switch-core-width: {Width}px;", Width > 0)
        .AddClass($"--bb-switch-core-height: {Height}px;", Height.HasValue)
        .Build();

    /// <summary>
    /// <para lang="zh">获得/设置 开颜色</para>
    /// <para lang="en">Gets or sets On Color</para>
    /// </summary>
    [Parameter]
    public Color OnColor { get; set; } = Color.Success;

    /// <summary>
    /// <para lang="zh">获得/设置 关颜色</para>
    /// <para lang="en">Gets or sets Off Color</para>
    /// </summary>
    [Parameter]
    public Color OffColor { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 控件高度默认 20px</para>
    /// <para lang="en">Gets or sets Component Height. Default 20px</para>
    /// </summary>
    [Parameter]
    public int? Height { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 组件 On 时内置显示文本</para>
    /// <para lang="en">Gets or sets On Inner Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? OnInnerText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 组件 Off 时内置显示文本</para>
    /// <para lang="en">Gets or sets Off Inner Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? OffInnerText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示内置文字 默认 false 显示</para>
    /// <para lang="en">Gets or sets Whether to show inner text. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowInnerText { get; set; }

    [Inject]
    [NotNull]
    private IStringLocalizer<Switch>? Localizer { get; set; }

    /// <summary>
    /// <para lang="zh">OnInitialized 方法</para>
    /// <para lang="en">OnInitialized Method</para>
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        OnInnerText ??= Localizer[nameof(OnInnerText)];
        OffInnerText ??= Localizer[nameof(OffInnerText)];
    }

    /// <summary>
    /// <para lang="zh">点击控件时触发此方法</para>
    /// <para lang="en">Method triggered when clicking the control</para>
    /// </summary>
    private Task OnClick() => UpdateValueAsync(!Value);

    private Task OnChange(ChangeEventArgs args)
    {
        if (args.Value is not bool value)
        {
            throw new InvalidOperationException("The switch checkbox value must be a boolean.");
        }

        return UpdateValueAsync(value);
    }

    private async Task UpdateValueAsync(bool value)
    {
        if (!IsDisabled)
        {
            Value = value;

            if (ValueChanged.HasDelegate)
            {
                await ValueChanged.InvokeAsync(Value);
            }

            // 回调 OnValueChanged 再调用 EventCallback
            if (OnValueChanged != null)
            {
                await OnValueChanged(Value);
            }
        }
    }
}
