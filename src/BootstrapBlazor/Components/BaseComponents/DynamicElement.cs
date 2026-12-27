// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">动态元素组件</para>
/// <para lang="en">Dynamic element component</para>
/// </summary>
public class DynamicElement : BootstrapComponentBase
{
    /// <summary>
    /// <para lang="zh">获得/设置 TagName 属性 默认为 div</para>
    /// <para lang="en">Gets or sets the TagName property. Default is div</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? TagName { get; set; } = "div";

    /// <summary>
    /// <para lang="zh">获得/设置 是否触发 Click 事件 默认 true</para>
    /// <para lang="en">Gets or sets whether to trigger Click event. Default is true</para>
    /// </summary>
    [Parameter]
    public bool TriggerClick { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否阻止默认行为 默认 false</para>
    /// <para lang="en">Gets or sets whether to prevent default behavior. Default is false</para>
    /// </summary>
    [Parameter]
    public bool PreventDefault { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否事件冒泡 默认为 false</para>
    /// <para lang="en">Gets or sets whether to stop event propagation. Default is false</para>
    /// </summary>
    [Parameter]
    public bool StopPropagation { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 Click 回调委托</para>
    /// <para lang="en">Gets or sets the Click callback delegate</para>
    /// </summary>
    [Parameter]
    public Func<Task>? OnClick { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否触发 DoubleClick 事件 默认 true</para>
    /// <para lang="en">Gets or sets whether to trigger DoubleClick event. Default is true</para>
    /// </summary>
    [Parameter]
    public bool TriggerDoubleClick { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 DoubleClick 回调委托</para>
    /// <para lang="en">Gets or sets the DoubleClick callback delegate</para>
    /// </summary>
    [Parameter]
    public Func<Task>? OnDoubleClick { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 OnContextMenu 回调委托</para>
    /// <para lang="en">Gets or sets the OnContextMenu callback delegate</para>
    /// </summary>
    [Parameter]
    public Func<MouseEventArgs, Task>? OnContextMenu { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否触发 OnContextMenu 事件 默认 false</para>
    /// <para lang="en">Gets or sets whether to trigger OnContextMenu event. Default is false</para>
    /// </summary>
    [Parameter]
    public bool TriggerContextMenu { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 OnTouchStart 回调委托</para>
    /// <para lang="en">Gets or sets the OnTouchStart callback delegate</para>
    /// </summary>
    [Parameter]
    public Func<TouchEventArgs, Task>? OnTouchStart { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 OnTouchEnd 回调委托</para>
    /// <para lang="en">Gets or sets the OnTouchEnd callback delegate</para>
    /// </summary>
    [Parameter]
    public Func<TouchEventArgs, Task>? OnTouchEnd { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否触发 OnTouchStart 事件 默认 false</para>
    /// <para lang="en">Gets or sets whether to trigger OnTouchStart events. Default is false</para>
    /// </summary>
    [Parameter]
    public bool TriggerTouchStart { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否触发 OnTouchEnd 事件 默认 false</para>
    /// <para lang="en">Gets or sets whether to trigger OnTouchEnd events. Default is false</para>
    /// </summary>
    [Parameter]
    public bool TriggerTouchEnd { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内容组件</para>
    /// <para lang="en">Gets or sets the child content</para>
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否生成指定 Tag 元素 默认 true 生成</para>
    /// <para lang="en">Gets or sets whether to generate the specified Tag element. Default is true</para>
    /// </summary>
    [Parameter]
    public bool GenerateElement { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 元素唯一标识 Key 默认 null</para>
    /// <para lang="en">Gets or sets the unique key of the element. Default null</para>
    /// </summary>
    [Parameter]
    public object? Key { get; set; }

    private EventCallback<MouseEventArgs>? _onClickCallback;
    private EventCallback<MouseEventArgs>? _onDoubleClickCallback;
    private EventCallback<MouseEventArgs>? _onContextMenuCallback;
    private EventCallback<TouchEventArgs>? _onTouchStartCallback;
    private EventCallback<TouchEventArgs>? _onTouchEndCallback;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="builder"></param>
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var triggerClick = IsTriggerClick();
        var triggerDoubleClick = IsTriggerDoubleClick();
        var triggerContextMenu = IsTriggerContextMenu();
        var triggerTouchStart = IsTriggerTouchStart();
        var triggerTouchEnd = IsTriggerTouchEnd();
        var generateElement = GenerateElement || triggerClick || triggerDoubleClick || triggerContextMenu || triggerTouchStart || triggerTouchEnd;

        if (generateElement)
        {
            builder.OpenElement(0, TagName);

            if (Key != null)
            {
                builder.SetKey(Key);
            }
            if (AdditionalAttributes != null)
            {
                builder.AddMultipleAttributes(1, AdditionalAttributes);
            }
        }

        if (triggerClick)
        {
            _onClickCallback ??= EventCallback.Factory.Create<MouseEventArgs>(this, OnTriggerClick);
            builder.AddAttribute(2, "onclick", _onClickCallback.Value);
            if (PreventDefault)
            {
                builder.AddEventPreventDefaultAttribute(3, "onclick", true);
            }
            if (StopPropagation)
            {
                builder.AddEventStopPropagationAttribute(4, "onclick", true);
            }
        }

        if (triggerDoubleClick)
        {
            _onDoubleClickCallback ??= EventCallback.Factory.Create<MouseEventArgs>(this, OnTriggerDoubleClick);
            builder.AddAttribute(5, "ondblclick", _onDoubleClickCallback.Value);
            if (PreventDefault)
            {
                builder.AddEventPreventDefaultAttribute(6, "ondblclick", true);
            }
            if (StopPropagation)
            {
                builder.AddEventStopPropagationAttribute(7, "ondblclick", true);
            }
        }

        if (triggerContextMenu)
        {
            _onContextMenuCallback ??= EventCallback.Factory.Create<MouseEventArgs>(this, OnTriggerContextMenu);
            builder.AddAttribute(8, "oncontextmenu", _onContextMenuCallback.Value);
            builder.AddEventPreventDefaultAttribute(9, "oncontextmenu", true);
        }

        if (triggerTouchStart)
        {
            _onTouchStartCallback ??= EventCallback.Factory.Create<TouchEventArgs>(this, OnTriggerTouchStart);
            builder.AddAttribute(10, "ontouchstart", _onTouchStartCallback.Value);
        }

        if (triggerTouchEnd)
        {
            _onTouchEndCallback ??= EventCallback.Factory.Create<TouchEventArgs>(this, OnTriggerTouchEnd);
            builder.AddAttribute(11, "ontouchend", _onTouchEndCallback.Value);
        }

        builder.AddContent(12, ChildContent);

        if (generateElement)
        {
            builder.CloseElement();
        }
    }

    private bool IsTriggerClick() => TriggerClick && OnClick != null;

    private bool IsTriggerDoubleClick() => TriggerDoubleClick && OnDoubleClick != null;

    private bool IsTriggerContextMenu() => TriggerContextMenu && OnContextMenu != null;

    private bool IsTriggerTouchStart() => TriggerTouchStart && OnTouchStart != null;

    private bool IsTriggerTouchEnd() => TriggerTouchEnd && OnTouchEnd != null;

    private async Task OnTriggerClick()
    {
        if (OnClick != null)
        {
            await OnClick();
        }
    }

    private async Task OnTriggerDoubleClick()
    {
        if (OnDoubleClick != null)
        {
            await OnDoubleClick();
        }
    }

    private async Task OnTriggerContextMenu(MouseEventArgs e)
    {
        if (OnContextMenu != null)
        {
            await OnContextMenu(e);
        }
    }

    private async Task OnTriggerTouchStart(TouchEventArgs e)
    {
        if (OnTouchStart != null)
        {
            await OnTouchStart(e);
        }
    }

    private async Task OnTriggerTouchEnd(TouchEventArgs e)
    {
        if (OnTouchEnd != null)
        {
            await OnTouchEnd(e);
        }
    }
}
