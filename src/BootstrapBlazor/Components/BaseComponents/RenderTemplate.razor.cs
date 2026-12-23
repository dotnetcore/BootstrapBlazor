// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">RenderTemplate 组件</para>
/// <para lang="en">RenderTemplate component</para>
/// </summary>
public partial class RenderTemplate : ComponentBase
{
    /// <summary>
    /// <para lang="zh">获得/设置 子组件内容</para>
    /// <para lang="en">Gets or sets the child component</para>
    /// </summary>
    [Parameter]
    public RenderFragment? ChildContent { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 渲染子组件前回调委托</para>
    /// <para lang="en">Gets or sets the callback delegate before rendering child content</para>
    /// </summary>
    [Parameter]
    public Func<Task>? OnBeforeRenderAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 首次渲染回调委托</para>
    /// <para lang="en">Gets or sets the callback delegate for the first load</para>
    /// </summary>
    [Parameter]
    public Func<bool, Task>? OnRenderAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得或设置是否重新渲染子内容的回调方法</para>
    /// <para lang="en">Gets or sets the callback that determines whether child content should be rendered</para>
    /// <para><version>v11.2.3</version></para>
    /// </summary>
    [Parameter]
    public Func<bool>? ShouldRenderCallback { get; set; }

    // 控制是否渲染子组件内容
    private bool _renderChildContent = true;

    // 是否已经渲染过子组件内容
    private bool _renderedChildContent = true;

    private bool _hasRenderedChildContent;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override bool ShouldRender() => ShouldRenderCallback?.Invoke() ?? true;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task OnParametersSetAsync()
    {
        if (OnBeforeRenderAsync == null)
        {
            _renderChildContent = true;
        }
        else
        {
            _renderChildContent = false;
            await OnBeforeRenderAsync();
            _renderChildContent = true;
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="firstRender"></param>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (!_renderedChildContent)
        {
            return;
        }

        if (OnRenderAsync != null)
        {
            var firstChildRender = !_hasRenderedChildContent;
            _hasRenderedChildContent = true;
            await OnRenderAsync(firstChildRender);
        }
    }

    /// <summary>
    /// <para lang="zh">触发组件重新渲染</para>
    /// <para lang="en">Render method</para>
    /// </summary>
    public void Render()
    {
        StateHasChanged();
    }
}
