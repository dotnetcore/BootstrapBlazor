// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Web;

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">BootstrapInput 组件</para>
/// <para lang="en">BootstrapInput Component</para>
/// </summary>
public partial class BootstrapInput<TValue>
{
    /// <summary>
    /// <para lang="zh">获得/设置 是否为只读，默认为 false</para>
    /// <para lang="en">Gets or sets whether readonly. Default is false</para>
    /// </summary>
    [Parameter]
    public bool Readonly { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 用户删除后是否自动更改为默认值 0，默认为 false</para>
    /// <para lang="en">Gets or sets whether to automatically set default value when user deletes. Default is false</para>
    /// </summary>
    [Parameter]
    public bool AutoSetDefaultWhenNull { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示清空小按钮，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show clear button. Default is false</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请使用 IsClearable 参数；Deprecated, use the IsClearable parameter")]
    [ExcludeFromCodeCoverage]
    public bool Clearable { get => IsClearable; set => IsClearable = value; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示清空小按钮，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show clear button. Default is false</para>
    /// </summary>
    [Parameter]
    public bool IsClearable { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 清空文本框时的回调方法，默认为 null</para>
    /// <para lang="en">Gets or sets the callback method when clearing text box. Default is null</para>
    /// </summary>
    [Parameter]
    public Func<TValue, Task>? OnClear { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 清空小按钮图标，默认为 null</para>
    /// <para lang="en">Gets or sets the clear button icon. Default is null</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请使用 ClearIcon 参数；Deprecated, use the ClearIcon parameter")]
    [ExcludeFromCodeCoverage]
    public string? ClearableIcon { get => ClearIcon; set => ClearIcon = value; }

    /// <summary>
    /// <para lang="zh">获得/设置 清空小按钮图标，默认为 null</para>
    /// <para lang="en">Gets or sets the clear button icon. Default is null</para>
    /// </summary>
    [Parameter]
    public string? ClearIcon { get; set; }

    [Inject]
    [NotNull]
    private IIconTheme? IconTheme { get; set; }

    private string? ReadonlyString => Readonly ? "true" : null;

    private string? ClearableIconString => CssBuilder.Default("form-control-clear-icon")
        .AddClass(ClearIcon)
        .Build();

    private RenderFragment? _renderInput;

    private RenderFragment RenderInput => _renderInput ??= CreateRenderInput();

    private RenderFragment CreateRenderInput()
    {
        // Reuse the @bind callbacks, but read the current value and event name on every render.
        var binder = EventCallback.Factory.CreateBinder(this, value => CurrentValueAsString = value!, string.Empty);
        var onBlur = EventCallback.Factory.Create<FocusEventArgs>(this, OnBlur);
        return builder =>
        {
            builder.OpenElement(0, "input");
            builder.AddMultipleAttributes(1, AdditionalAttributes);
            builder.AddAttribute(2, "type", Type);
            builder.AddAttribute(3, "id", Id);
            builder.AddAttribute(4, "class", ClassName);
            builder.AddAttribute(5, "readonly", ReadonlyString);
            builder.AddAttribute(6, "disabled", Disabled);
            builder.AddAttribute(7, "placeholder", PlaceHolder);
            builder.AddAttribute(8, "onblur", onBlur);
            builder.AddAttribute(9, "value", CurrentValueAsString);
            builder.AddAttribute(10, EventString, binder);
            builder.SetUpdatesAttributeName("value");
            builder.CloseElement();
        };
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        ClearIcon ??= IconTheme.GetIconByKey(ComponentIcons.InputClearIcon);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="value"></param>
    /// <param name="result"></param>
    /// <param name="validationErrorMessage"></param>
    protected override bool TryParseValueFromString(string value, [MaybeNullWhen(false)] out TValue result, out string? validationErrorMessage)
    {
        bool ret;
        var v = IsTrim ? value.Trim() : value;
        if (AutoSetDefaultWhenNull && string.IsNullOrEmpty(v))
        {
            result = default!;
            validationErrorMessage = null;
            ret = true;
        }
        else
        {
            ret = base.TryParseValueFromString(v, out result, out validationErrorMessage);
        }
        return ret;
    }

    private async Task OnClickClear()
    {
        if (OnClear != null)
        {
            await OnClear(Value);
        }
        CurrentValueAsString = "";
    }
}
