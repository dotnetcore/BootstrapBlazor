// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.Web.Virtualization;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">Table 组件基类</para>
/// <para lang="en">Table Component Base Class</para>
/// </summary>
[CascadingTypeParameter(nameof(TItem))]
public partial class Table<TItem> : ITable, IModelEqualityComparer<TItem> where TItem : class
{
    /// <summary>
    /// <para lang="zh">获得/设置 模糊搜索栏输入时是否自动搜索 默认值 false</para>
    /// <para lang="en">Gets or sets whether to auto search on fuzzy search bar input. Default false</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请删除；Deprecated, please delete")]
    [ExcludeFromCodeCoverage]
    public bool AutoSearchOnInput { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 不支持过滤类型提示信息 默认 null 读取资源文件内容</para>
    /// <para lang="en">Gets or sets Not Supported Column Filter Message. Default null (Read from resource file)</para>
    /// </summary>
    [Parameter]
    public string? NotSupportedColumnFilterMessage { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 Loading 模板</para>
    /// <para lang="en">Gets or sets Loading Template</para>
    /// </summary>
    [Parameter]
    public RenderFragment? LoadingTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列工具栏图标 fa-solid fa-gear</para>
    /// <para lang="en">Gets or sets Column Toolbox Icon fa-solid fa-gear</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? ColumnToolboxIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 默认固定列宽度 默认 200 单位 px</para>
    /// <para lang="en">Gets or sets Default Fixed Column Width. Default 200 px</para>
    /// </summary>
    [Parameter]
    public int DefaultFixedColumnWidth { get; set; } = 200;

    /// <summary>
    /// <para lang="zh">获得/设置 是否使用按钮组显示行内扩展按钮 默认 true</para>
    /// <para lang="en">Gets or sets Whether to use button group for extend buttons. Default true</para>
    /// </summary>
    [Parameter]
    public bool IsGroupExtendButtons { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否启用复杂属性值表达式 默认 null 未设置 优先使用 BootstrapBlazorOptions.TableSettings.EnableComplexProperty</para>
    /// <para lang="en">Gets or sets whether to enable complex property value expression. Default is null (use BootstrapBlazorOptions.TableSettings.EnableComplexProperty if not set)</para>
    /// <para><version>v11.0.2</version></para>
    /// </summary>
    [Parameter]
    public bool? EnableComplexProperty { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内置虚拟化组件实例</para>
    /// <para lang="en">Gets or sets Internal Virtualize Component Instance</para>
    /// </summary>
    [NotNull]
    private Virtualize<TItem>? _virtualizeElement = null;

#if NET11_0_OR_GREATER
    private IEqualityComparer<TItem> VirtualizeItemComparer => _virtualizeItemComparer ??= new ModelHashSetComparer<TItem>(this);

    private IEqualityComparer<TItem>? _virtualizeItemComparer;
#endif

    /// <summary>
    /// <para lang="zh">获得 Table 组件样式表</para>
    /// <para lang="en">Get Table Component CSS Class</para>
    /// </summary>
    private string? ClassName => CssBuilder.Default("table-container")
        .AddClassFromAttributes(AdditionalAttributes)
        .Build();

    private string? StyleString => CssBuilder.Default()
        .AddClass($"height: {Height}px;", IsFixedHeader && Height.HasValue)
        .AddStyleFromAttributes(AdditionalAttributes)
        .Build();

    /// <summary>
    /// <para lang="zh">获得 Table 组件样式表</para>
    /// <para lang="en">Get Table Component CSS Class</para>
    /// </summary>
    private string? TableClassName => CssBuilder.Default("table")
        .AddClass("table-sm", TableSize == TableSize.Compact)
        .AddClass("table-excel", IsExcel)
        .AddClass("table-bordered", IsBordered)
        .AddClass("table-striped table-hover", IsStriped)
        .AddClass("table-layout-fixed", IsFixedHeader)
        .AddClass("table-draggable", AllowDragColumn)
        .Build();

    private bool _renderSelectionRowsOnly;
    private readonly List<TItem> _selectionChangedRows = [];

    internal bool ShouldRenderTableRow(TItem item)
    {
        if (!_renderSelectionRowsOnly || RowTemplate != null)
        {
            return true;
        }

        for (var i = 0; i < _selectionChangedRows.Count; i++)
        {
            if (Equals(_selectionChangedRows[i], item))
            {
                return true;
            }
        }

        return false;
    }

    private void RenderSelectionRows(IEnumerable<TItem> items)
    {
        if (InCellMode || ShowEditForm || SelectedRowsChanged.HasDelegate)
        {
            ResetSelectionRowRendering();
            return;
        }

        _selectionChangedRows.Clear();
        _selectionChangedRows.AddRange(items);
        _renderSelectionRowsOnly = true;
    }

    private void ResetSelectionRowRendering()
    {
        _renderSelectionRowsOnly = false;
        _selectionChangedRows.Clear();
    }

    /// <summary>
    /// <para lang="zh">获得 wrapper 样式表集合</para>
    /// <para lang="en">Get wrapper CSS Class</para>
    /// </summary>
    protected string? WrapperClassName => CssBuilder.Default()
        .AddClass("table-shim", ActiveRenderMode == TableRenderMode.Table)
        .AddClass("table-card scroll", ActiveRenderMode == TableRenderMode.CardView)
        .AddClass("table-wrapper", IsBordered)
        .AddClass("is-clickable", ClickToSelect || DoubleClickToEdit || OnClickRowCallback != null || OnDoubleClickRowCallback != null)
        .AddClass("table-scroll scroll", !IsFixedHeader || FixedColumn)
        .AddClass("table-fixed", IsFixedHeader)
        .AddClass("table-fixed-column", FixedColumn)
        .AddClass("table-resize", AllowResizing)
        .AddClass("table-fixed-body", RenderMode == TableRenderMode.CardView && IsFixedHeader)
        .AddClass("table-striped table-hover", ActiveRenderMode == TableRenderMode.CardView && IsStriped)
        .Build();

    private string? FooterClassString => CssBuilder.Default("table-footer")
        .AddClass("table-footer-fixed", IsFixedFooter)
        .Build();

    private bool FixedColumn => FixedExtendButtonsColumn || FixedMultipleColumn || FixedDetailRowHeaderColumn || FixedLineNoColumn || Columns.Any(static c => c.Fixed);

    /// <summary>
    /// <para lang="zh">获得 Body 内行样式</para>
    /// <para lang="en">Get Body Row CSS Class</para>
    /// </summary>
    /// <param name="item"></param>
    /// <param name="css"></param>
    protected string? GetRowClassString(TItem item, string? css = null)
    {
        if (css == null && SetRowClassFormatter == null && !ShowDetails() && !ClickToSelect && !DoubleClickToEdit && !EditInCell)
        {
            return CheckActive(item) ? "active" : null;
        }

        return CssBuilder.Default(css)
            .AddClass(SetRowClassFormatter?.Invoke(item))
            .AddClass("active", CheckActive(item))
            .AddClass("is-master", ShowDetails())
            .AddClass("is-click", ClickToSelect)
            .AddClass("is-dblclick", DoubleClickToEdit)
            .AddClass("is-edit", EditInCell)
            .Build();
    }

    /// <summary>
    /// <para lang="zh">获得 Body 内行内联样式</para>
    /// <para lang="en">Get Body Row Inline Style</para>
    /// </summary>
    protected string? GetRowStyleString(TItem item) => SetRowStyleFormatter == null
        ? null
        : CssBuilder.Default()
            .AddClass(SetRowStyleFormatter(item))
            .Build();

    /// <summary>
    /// <para lang="zh">明细行首小图标单元格样式</para>
    /// <para lang="en">Detail Row Icon Cell CSS Class</para>
    /// </summary>
    protected string? GetDetailBarClassString(TItem item) => CssBuilder.Default("table-cell is-bar")
        .AddClass("is-load", DetailRows.Contains(item))
        .Build();

    private string? CopyColumnButtonIconString => CssBuilder.Default("col-copy")
        .AddClass(CopyColumnButtonIcon)
        .Build();

    /// <summary>
    /// <para lang="zh">获得明细行样式</para>
    /// <para lang="en">Get Detail Row CSS Class</para>
    /// </summary>
    /// <param name="item"></param>
    protected string? GetDetailRowClassString(TItem item) => CssBuilder.Default("is-detail")
        .AddClass("show", ExpandRows.Contains(item))
        .Build();

    /// <summary>
    /// <para lang="zh">获得明细行小图标样式</para>
    /// <para lang="en">Get Detail Row Icon CSS Class</para>
    /// </summary>
    /// <param name="item"></param>
    protected string? GetDetailCaretClassString(TItem item) => CssBuilder.Default("node-icon")
        .AddClass(TreeIcon, !ExpandRows.Contains(item))
        .AddClass(TreeExpandIcon, ExpandRows.Contains(item))
        .Build();

    private string? LineCellClassString => CssBuilder.Default("table-cell")
        .AddClass("col-line-no")
        .AddClass(LineNoColumnAlignment.ToDescriptionString())
        .Build();

    private string? ExtendButtonsCellClassString => CssBuilder.Default("table-cell")
        .AddClass(ExtendButtonColumnAlignment.ToDescriptionString())
        .Build();

    private string? ExtendButtonGroupClassString => CssBuilder.Default()
        .AddClass("btn-group", IsGroupExtendButtons)
        .AddClass("btn-separate", !IsGroupExtendButtons)
        .Build();

    private string GetSortTooltip(ITableColumn col) => SortName != col.GetFieldName()
        ? UnsetText
        : SortOrder switch
        {
            SortOrder.Asc => SortAscText,
            SortOrder.Desc => SortDescText,
            _ => UnsetText
        };

    private static string? GetColSpan(int colSpan) => colSpan > 1 ? colSpan.ToString() : null;

    private bool IsShowFooter => ShowFooter && (Rows.Count > 0 || !IsHideFooterWhenNoData);

    private int PageStartIndex => Rows.Count > 0 ? (PageIndex - 1) * _pageItems + 1 : 0;

    private string PageInfoLabelString => Localizer[nameof(PageInfoText), PageStartIndex, (PageIndex - 1) * _pageItems + Rows.Count, TotalCount];

    private static string? GetColWidthString(int? width) => (width.HasValue && width.Value > 0) ? $"width: {width.Value}px;" : null;

    private string? GetHeaderStyleString(ITableColumn col, int margin = 0)
    {
        var fixedStyle = GetFixedCellStyleString(col, margin);
        var widthStyle = col.Width is > 0
            ? AllowResizing
                ? $"width: {col.Width}px;"
                : $"width: {col.Width}px; min-width: {col.Width}px;"
            : null;
        if (fixedStyle == null)
        {
            return widthStyle;
        }

        return widthStyle == null ? fixedStyle : $"{fixedStyle} {widthStyle}";
    }

    /// <summary>
    /// <para lang="zh">获得/设置 滚动条宽度 默认 null 未设置使用 <see cref="ScrollOptions"/> 配置类中的 <see cref="ScrollOptions.ScrollWidth"/></para>
    /// <para lang="en">Gets or sets Scroll Width. Default null (Use <see cref="ScrollOptions.ScrollWidth"/>)</para>
    /// </summary>
    [Parameter]
    public int? ScrollWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 滚动条 hover 状态下宽度 默认 null 未设置使用 <see cref="ScrollOptions"/> 配置类中的 <see cref="ScrollOptions.ScrollHoverWidth"/></para>
    /// <para lang="en">Gets or sets Scroll Hover Width. Default null (Use <see cref="ScrollOptions.ScrollHoverWidth"/>)</para>
    /// </summary>
    [Parameter]
    public int? ScrollHoverWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列调整提示前缀文字 默认 null 未设置使用资源文件中文字</para>
    /// <para lang="en">Gets or sets Column Resize Tooltip Prefix. Default null (Read from resource file)</para>
    /// </summary>
    [Parameter]
    public string? ColumnWidthTooltipPrefix { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示列宽提示信息，默认 false 显示</para>
    /// <para lang="en">Gets or sets Whether to show column width tooltip. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowColumnWidthTooltip { get; set; }

    private string ScrollWidthString => $"width: {ActualScrollWidth}px;";

    private string? GetScrollStyleString(bool condition) => condition
        ? $"--bb-scroll-width: {ActualScrollWidth}px; --bb-scroll-hover-width: {ActualScrollHoverWidth}px;"
        : null;

    private int ActualScrollWidth => ScrollWidth ?? Options.CurrentValue.ScrollOptions.ScrollWidth;

    private int ActualScrollHoverWidth => ScrollHoverWidth ?? Options.CurrentValue.ScrollOptions.ScrollHoverWidth;

    /// <summary>
    /// <para lang="zh">获得/设置 Table 高度 默认为 null</para>
    /// <para lang="en">Gets or sets Table Height. Default null</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">开启固定表头功能时生效 <see cref="IsFixedHeader"/></para>
    /// <para lang="en">Effective when <see cref="IsFixedHeader"/> is true</para>
    /// </remarks>
    [Parameter]
    public int? Height { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 固定表头 默认 false</para>
    /// <para lang="en">Gets or sets Fixed Header. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsFixedHeader { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 固定 Footer 默认 false</para>
    /// <para lang="en">Gets or sets Fixed Footer. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsFixedFooter { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 多表头模板</para>
    /// <para lang="en">Gets or sets Multi Header Template</para>
    /// </summary>
    [Parameter]
    public RenderFragment? MultiHeaderTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列拷贝 Tooltip 文字</para>
    /// <para lang="en">Gets or sets Copy Column Tooltip Text</para>
    /// </summary>
    [Parameter]
    public string? CopyColumnTooltipText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列拷贝完毕后 Tooltip 文字</para>
    /// <para lang="en">Gets or sets Copy Column Copied Tooltip Text</para>
    /// </summary>
    [Parameter]
    public string? CopyColumnCopiedTooltipText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 CopyColumn Tooltip 默认 true</para>
    /// <para lang="en">Gets or sets CopyColumn Tooltip. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowCopyColumnTooltip { get; set; } = true;

    /// <summary>
    /// <para lang="zh">明细行集合用于数据懒加载</para>
    /// <para lang="en">明细行collection用于data懒加载</para>
    /// </summary>
    protected List<TItem> ExpandRows { get; } = [];

    /// <summary>
    /// <para lang="zh">获得/设置 组件工作模式为 Excel 模式 默认 false</para>
    /// <para lang="en">Gets or sets Excel Mode. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsExcel { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否启用 Excel 模式下的键盘导航功能 默认 true</para>
    /// <para lang="en">Gets or sets Enable Keyboard Navigation in Excel Mode. Default true</para>
    /// </summary>
    [Parameter]
    public bool EnableKeyboardNavigationCell { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示明细行 默认为 null 为空时使用 <see cref="DetailRowTemplate" /> 进行逻辑判断</para>
    /// <para lang="en">Gets or sets Whether to show detail row. Default null (Check <see cref="DetailRowTemplate" />)</para>
    /// </summary>
    [Parameter]
    public bool? IsDetails { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 无数据时是否隐藏表格 Footer 默认为 false 不隐藏</para>
    /// <para lang="en">Gets or sets Whether to hide footer when no data. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsHideFooterWhenNoData { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑弹窗每行显示组件数量 默认为 2</para>
    /// <para lang="en">Gets or sets Items per row in Edit Dialog. Default 2</para>
    /// </summary>
    [Parameter]
    public int EditDialogItemsPerRow { get; set; } = 2;

    /// <summary>
    /// <para lang="zh">获得/设置 设置行内组件布局格式 默认 Inline 布局</para>
    /// <para lang="en">Gets or sets Row Layout Format. Default Inline</para>
    /// </summary>
    [Parameter]
    public RowType EditDialogRowType { get; set; } = RowType.Inline;

    /// <summary>
    /// <para lang="zh">获得/设置 设置 <see cref="EditDialogRowType" /> Inline 模式下标签对齐方式 默认 None 等效于 Left 左对齐</para>
    /// <para lang="en">Gets or sets Label Alignment in Inline Mode. Default None (Left)</para>
    /// </summary>
    [Parameter]
    public Alignment EditDialogLabelAlign { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑弹窗标签宽度 默认为 null 使用样式默认值 120</para>
    /// <para lang="en">Gets or sets Edit Dialog Label Width. Default is null use css variable default 120</para>
    /// </summary>
    [Parameter]
    public int? EditDialogLabelWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否禁用表单内回车自动提交功能 默认 null 未设置</para>
    /// <para lang="en">Gets or sets Whether to disable auto submit form by enter. Default null</para>
    /// </summary>
    [Parameter]
    public bool? DisableAutoSubmitFormByEnter { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 明细行 Row Header 宽度 默认 24</para>
    /// <para lang="en">Gets or sets Detail Row Header Width. Default 24</para>
    /// </summary>
    [Parameter]
    public int DetailColumnWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 显示文字的复选框列宽度 默认 80</para>
    /// <para lang="en">Gets or sets Show Checkbox Text Column Width. Default 80</para>
    /// </summary>
    [Parameter]
    public int ShowCheckboxTextColumnWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 复选框宽度 默认 36</para>
    /// <para lang="en">Gets or sets Checkbox Column Width. Default 36</para>
    /// </summary>
    [Parameter]
    public int CheckboxColumnWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 紧凑模式下复选框宽度 默认 28</para>
    /// <para lang="en">Gets or sets Compact Checkbox Column Width. Default 28</para>
    /// </summary>
    [Parameter]
    public int CheckboxColumnCompactWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 行号列宽度 默认 60</para>
    /// <para lang="en">Gets or sets Line No Column Width. Default 60</para>
    /// </summary>
    [Parameter]
    public int LineNoColumnWidth { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 行号内容位置</para>
    /// <para lang="en">Gets or sets Line No Column Alignment</para>
    /// </summary>
    [Parameter]
    public Alignment LineNoColumnAlignment { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 呈现每行之前的回调</para>
    /// <para lang="en">Gets or sets Callback before render row</para>
    /// </summary>
    [Parameter]
    public Action<TItem>? OnBeforeRenderRow { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 Table 组件渲染完毕回调</para>
    /// <para lang="en">Gets or sets Callback after Table rendered</para>
    /// </summary>
    [Parameter]
    public Func<Table<TItem>, bool, Task>? OnAfterRenderCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否自动将选中行滚动到可视区域 默认 false</para>
    /// <para lang="en">Gets or sets Whether to auto scroll last selected row to view. Default false</para>
    /// </summary>
    [Parameter]
    public bool AutoScrollLastSelectedRowToView { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 选中行滚动到可视区域对齐方式 默认 ScrollToViewAlign.Center</para>
    /// <para lang="en">Gets or sets Alignment for auto scroll selected row. Default ScrollToViewAlign.Center</para>
    /// </summary>
    [Parameter]
    public ScrollToViewAlign AutoScrollVerticalAlign { get; set; } = ScrollToViewAlign.Center;

    /// <summary>
    /// <para lang="zh">获得/设置 滚动行为，默认值为 <see cref="ScrollIntoViewBehavior.Smooth"/></para>
    /// <para lang="en">Gets or sets the scroll behavior. The default is <see cref="ScrollIntoViewBehavior.Smooth"/></para>
    /// <para><version>v10.6.1</version></para>
    /// </summary>
    [Parameter]
    public ScrollIntoViewBehavior ScrollIntoViewBehavior { get; set; } = ScrollIntoViewBehavior.Smooth;

    /// <summary>
    /// <para lang="zh">获得/设置 双击单元格回调委托</para>
    /// <para lang="en">Gets or sets Double Click Cell Callback</para>
    /// </summary>
    [Parameter]
    public Func<string, TItem, object?, Task>? OnDoubleClickCellCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 展开收起明细行回调方法 第二个参数 true 时表示展开 false 时表示收起</para>
    /// <para lang="en">Gets or sets Callback for toggle detail row. Second param true for expand, false for collapse</para>
    /// </summary>
    [Parameter]
    public Func<TItem, bool, Task>? OnToggleDetailRowCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 行的渲染键回调。默认仅在 SortableList 中使用行数据对象；键应稳定且在同级行中唯一，返回 null 时不设置键。</para>
    /// <para lang="en">Gets or sets the row render key callback. By default, the row data object is used only inside a SortableList. Keys should be stable and unique among sibling rows; a null result leaves the row unkeyed.</para>
    /// <para><version>v11.2.3</version></para>
    /// </summary>
    [Parameter]
    public Func<TItem, object?>? OnSetRowKeyCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 工具栏下拉框按钮是否 IsPopover 默认 false</para>
    /// <para lang="en">Gets or sets Whether toolbar dropdown button is Popover. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsPopoverToolbarDropdownButton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 数据滚动模式</para>
    /// <para lang="en">Gets or sets Scroll Mode</para>
    /// </summary>
    [Parameter]
    public ScrollMode ScrollMode { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 虚拟滚动行高 默认为 38</para>
    /// <para lang="en">Gets or sets Virtual Scroll Row Height. Default 38</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">需要设置 <see cref="ScrollMode"/> 值为 Virtual 时生效</para>
    /// <para lang="en">Effective when <see cref="ScrollMode"/> is Virtual</para>
    /// </remarks>
    [Parameter]
    public float RowHeight { get; set; } = 38f;

    /// <summary>
    /// <para lang="zh">获得/设置 the overscan count for virtual scrolling. 默认为 10</para>
    /// <para lang="en">Gets or sets the overscan count for virtual scrolling. Default is 10</para>
    /// </summary>
    /// <remarks>Effective when <see cref="ScrollMode"/> is set to <see cref="ScrollMode.Virtual"/>.</remarks>
    [Parameter]
    public int OverscanCount { get; set; } = 10;

#if NET11_0_OR_GREATER
    /// <summary>
    /// <para lang="zh">获得/设置首次交互式渲染时滚动到的虚拟项索引，默认为 0</para>
    /// <para lang="en">Gets or sets the virtual item index to scroll to on first interactive render. Default is 0.</para>
    /// </summary>
    [Parameter]
    public int InitialItemIndex { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置虚拟滚动锚定模式，默认为 <see cref="VirtualizeAnchorMode.Start"/></para>
    /// <para lang="en">Gets or sets the virtual scrolling anchor mode. Default is <see cref="VirtualizeAnchorMode.Start"/>.</para>
    /// </summary>
    [Parameter]
    public VirtualizeAnchorMode AnchorMode { get; set; } = VirtualizeAnchorMode.Start;
#endif

    [Inject]
    [NotNull]
    private IOptionsMonitor<BootstrapBlazorOptions>? Options { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 组件是否采用 Tracking 模式对编辑项进行直接更新 默认 false</para>
    /// <para lang="en">Gets or sets Whether to use Tracking mode. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsTracking { get; set; }

    private string ToggleDropdownString => IsPopoverToolbarDropdownButton ? "bb.dropdown" : "dropdown";

    [Inject]
    [NotNull]
    private ILookupService? InjectLookupService { get; set; }

    private TableColumnClientStatus _tableColumnStateCache = new();
    private BreakPoint _screenSize;
    private string? _clientTableName;
    private bool _lastIsPopoverToolbarDropdownButtonValue;
    private bool _resetTable;
    private bool _resetColumnListPopover;
    private bool _resetColumns;
    private bool _measureColumnMinWidth;
    private bool _updateSortTooltip;
    private bool _shouldScrollTop;
    private bool _invoke;

    private async Task OnBreakPointChanged(BreakPoint size)
    {
        if (size != _screenSize)
        {
            _screenSize = size;
            _resetTable = true;
            _invoke = true;
            StateHasChanged();
        }
    }

    private bool ShowDetails() => IsDetails == null
        ? DetailRowTemplate != null
        : IsDetails.Value && DetailRowTemplate != null;

    /// <summary>
    /// <para lang="zh">获得/设置 明细行手风琴效果 默认 false</para>
    /// <para lang="en">Gets or sets Accordion for detail rows. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsAccordion { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列最小宽度 默认 null 未设置 可通过 <see cref="TableSettings.ColumnMinWidth"/> 统一设置</para>
    /// <para lang="en">Gets or sets Column Min Width. Default null</para>
    /// </summary>
    [Parameter]
    public int? ColumnMinWidth { get; set; }

    /// <summary>
    /// <para lang="zh">明细行功能中切换行状态时调用此方法</para>
    /// <para lang="en">Method called when toggling detail row</para>
    /// </summary>
    /// <param name="item"></param>
    public async Task ExpandDetailRow(TItem item)
    {
        // 展开明细行回调方法
        if (OnToggleDetailRowCallback != null)
        {
            await OnToggleDetailRowCallback(item, !ExpandRows.Contains(item));
        }
        if (!DetailRows.Contains(item))
        {
            DetailRows.Add(item);
        }
        if (!ExpandRows.Remove(item))
        {
            if (IsAccordion)
            {
                ExpandRows.Clear();
            }

            ExpandRows.Add(item);
        }
    }

    /// <summary>
    /// <para lang="zh">明细行集合用于数据懒加载</para>
    /// <para lang="en">Detail Rows Collection for Lazy Load</para>
    /// </summary>
    protected List<TItem> DetailRows { get; } = [];

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public List<ITableColumn> Columns { get; } = [with(50)];

    /// <summary>
    /// <para lang="zh">获得/设置 明细行模板 <see cref="IsDetails" /></para>
    /// <para lang="en">Gets or sets Detail Row Template <see cref="IsDetails" /></para>
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? DetailRowTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 行模板</para>
    /// <para lang="en">Gets or sets Row Template</para>
    /// </summary>
    [Parameter]
    public RenderFragment<TableRowContext<TItem>>? RowTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 行内容模板</para>
    /// <para lang="en">Gets or sets Row Content Template</para>
    /// </summary>
    [Parameter]
    public RenderFragment<TableRowContext<TItem>>? RowContentTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 TableHeader 实例</para>
    /// <para lang="en">Gets or sets TableHeader Instance</para>
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? TableColumns { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 TableFooter 实例</para>
    /// <para lang="en">Gets or sets TableFooter Instance</para>
    /// </summary>
    [Parameter]
    public RenderFragment<IEnumerable<TItem>>? TableFooter { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 Table Footer 模板</para>
    /// <para lang="en">Gets or sets Table Footer Template</para>
    /// </summary>
    [Parameter]
    public RenderFragment<IEnumerable<TItem>>? FooterTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 数据集合，适用于无功能仅做数据展示使用，高级功能时请使用 <see cref="OnQueryAsync"/> 回调委托</para>
    /// <para lang="en">Gets or sets Items. Use <see cref="OnQueryAsync"/> for advanced features</para>
    /// </summary>
    [Parameter]
    public IEnumerable<TItem>? Items { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 数据集合回调方法</para>
    /// <para lang="en">Gets or sets Items Changed Callback</para>
    /// </summary>
    [Parameter]
    public EventCallback<IEnumerable<TItem>> ItemsChanged { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 表格组件大小 默认为 Normal 正常模式</para>
    /// <para lang="en">Gets or sets Table Size. Default Normal</para>
    /// </summary>
    [Parameter]
    public TableSize TableSize { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 无数据时显示模板 默认 null</para>
    /// <para lang="en">Gets or sets Empty Template. Default null</para>
    /// </summary>
    [Parameter]
    public RenderFragment? EmptyTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 无数据时显示文本 默认取资源文件 英文 NoData 中文 无数据</para>
    /// <para lang="en">Gets or sets Empty Text. Default null (Read from resource file)</para>
    /// </summary>
    [Parameter]
    public string? EmptyText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 无数据时显示图片路径 默认 null 未设置</para>
    /// <para lang="en">Gets or sets Empty Image Path. Default null</para>
    /// </summary>
    [Parameter]
    public string? EmptyImage { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示无数据空记录 默认 false 不显示</para>
    /// <para lang="en">Gets or sets Whether to show empty record. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowEmpty { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示过滤表头 默认 false 不显示</para>
    /// <para lang="en">Gets or sets Whether to show filter header. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowFilterHeader { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示过滤表头 默认 false 不显示</para>
    /// <para lang="en">Gets or sets Whether to show multi filter header. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowMultiFilterHeader { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示表脚 默认为 false</para>
    /// <para lang="en">Gets or sets Whether to show footer. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowFooter { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否允许列宽度调整 默认 false 设置 <see cref="IsFixedHeader"/> 时此属性生效</para>
    /// <para lang="en">Gets or sets Whether to allow resizing column width. Default false (Effective when <see cref="IsFixedHeader"/> is true)</para>
    /// </summary>
    [Parameter]
    public bool AllowResizing { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否表头允许折行 默认 false 不折行 此设置为 true 时覆盖 <see cref="ITableColumn.HeaderTextWrap"/> 参数值</para>
    /// <para lang="en">Gets or sets Whether header text wrap. Default false</para>
    /// </summary>
    [Parameter]
    public bool HeaderTextWrap { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否斑马线样式 默认为 false</para>
    /// <para lang="en">Gets or sets Striped Style. Default false</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">此参数在 <see cref="IsExcel"/> 模式下不生效</para>
    /// <para lang="en">Not effective in <see cref="IsExcel"/> mode</para>
    /// </remarks>
    [Parameter]
    public bool IsStriped { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 首次加载时是否自动查询数据 默认 true <see cref="Items"/> 模式下此参数不起作用</para>
    /// <para lang="en">Gets or sets Whether to auto query on first render. Default true</para>
    /// </summary>
    [Parameter]
    public bool IsAutoQueryFirstRender { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否带边框样式 默认为 false</para>
    /// <para lang="en">Gets or sets Bordered Style. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsBordered { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否自动刷新表格 默认为 false</para>
    /// <para lang="en">Gets or sets Whether to auto refresh. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsAutoRefresh { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 自动刷新时间间隔 默认 2000 毫秒</para>
    /// <para lang="en">Gets or sets Auto Refresh Interval. Default 2000 ms</para>
    /// </summary>
    [Parameter]
    public int AutoRefreshInterval { get; set; } = 2000;

    /// <summary>
    /// <para lang="zh">获取/设置 表格 thead 样式 <see cref="TableHeaderStyle"/>，默认为浅色<see cref="TableHeaderStyle.None"/></para>
    /// <para lang="en">Gets or sets Table Header Style. Default <see cref="TableHeaderStyle.None"/></para>
    /// </summary>
    [Parameter]
    public TableHeaderStyle HeaderStyle { get; set; } = TableHeaderStyle.None;

    /// <summary>
    /// <para lang="zh">获得/设置 单击行回调委托方法</para>
    /// <para lang="en">Gets or sets On Click Row Callback</para>
    /// </summary>
    [Parameter]
    public Func<TItem, Task>? OnClickRowCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 双击行回调委托方法</para>
    /// <para lang="en">Gets or sets On Double Click Row Callback</para>
    /// </summary>
    [Parameter]
    public Func<TItem, Task>? OnDoubleClickRowCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示每行的明细行展开图标</para>
    /// <para lang="en">Gets or sets Whether to show detail row expand icon</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">此参数在 <see cref="IsExcel"/> 模式下不生效</para>
    /// <para lang="en">Not effective in <see cref="IsExcel"/> mode</para>
    /// </remarks>
    [Parameter]
    public Func<TItem, bool>? ShowDetailRow { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 动态数据上下文实例</para>
    /// <para lang="en">Gets or sets Dynamic Data Context Instance</para>
    /// </summary>
    [Parameter]
    public IDynamicObjectContext? DynamicContext { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 未设置排序时 tooltip 显示文字 默认点击升序</para>
    /// <para lang="en">Gets or sets Unset Sort Tooltip Text. Default Click to Asc</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? UnsetText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 升序排序时 tooltip 显示文字 默认点击降序</para>
    /// <para lang="en">Gets or sets Asc Sort Tooltip Text. Default Click to Desc</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? SortAscText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 降序排序时 tooltip 显示文字 默认取消排序</para>
    /// <para lang="en">Gets or sets Desc Sort Tooltip Text. Default Cancel Sort</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? SortDescText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列创建时回调委托方法</para>
    /// <para lang="en">Gets or sets On Column Creating Callback</para>
    /// </summary>
    [Parameter]
    public Func<List<ITableColumn>, Task>? OnColumnCreating { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 自定义列排序规则 默认 null 未设置 使用内部排序机制 1 2 3 0 -3 -2 -1 顺序</para>
    /// <para lang="en">Gets or sets Custom Column Order Callback. Default null</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">如果设置 <see cref="AllowDragColumn"/> 并且设置 <see cref="ClientTableName"/> 开启客户端持久化后本回调不生效</para>
    /// <para lang="en">Not effective if <see cref="AllowDragColumn"/> and <see cref="ClientTableName"/> are set</para>
    /// </remarks>
    [Parameter]
    public Func<IEnumerable<ITableColumn>, IEnumerable<ITableColumn>>? ColumnOrderCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 数据主键标识标签 默认为 <see cref="KeyAttribute"/><code><br /></code>用于判断数据主键标签，如果模型未设置主键时可使用 <see cref="ModelEqualityComparer"/> 参数自定义判断 <code><br /></code>数据模型支持联合主键</para>
    /// <para lang="en">Gets or sets Data Primary Key Attribute. Default <see cref="KeyAttribute"/></para>
    /// </summary>
    [Parameter]
    [NotNull]
    public Type? CustomKeyAttribute { get; set; } = typeof(KeyAttribute);

    /// <summary>
    /// <para lang="zh">获得/设置 比较数据是否相同回调方法 默认为 null 提供此回调方法时忽略 <see cref="CustomKeyAttribute"/> 属性</para>
    /// <para lang="en">Gets or sets Model Equality Comparer. Default null Ignore <see cref="CustomKeyAttribute"/> if this callback is provided</para>
    /// </summary>
    [Parameter]
    public Func<TItem, TItem, bool>? ModelEqualityComparer { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 获得高级搜索条件回调方法 默认 null</para>
    /// <para lang="en">Gets or sets Get Advanced Search Filter Callback. Default null</para>
    /// </summary>
    [Parameter]
    public Func<PropertyInfo, TItem, List<SearchFilterAction>?>? GetAdvancedSearchFilterCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 客户端表格名称 默认 null 用于客户端列宽与列顺序持久化功能</para>
    /// <para lang="en">Gets or sets Client Table Name. Default null</para>
    /// </summary>
    [Parameter]
    public string? ClientTableName { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 左对齐显示文本</para>
    /// <para lang="en">Gets or sets Align Left Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? AlignLeftText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置左对齐提示信息文本</para>
    /// <para lang="en">Gets or sets Align Left Tooltip Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? AlignLeftTooltipText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 居中对齐显示文本</para>
    /// <para lang="en">Gets or sets Align Center Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? AlignCenterText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 居中对齐提示信息文本</para>
    /// <para lang="en">Gets or sets Align Center Tooltip Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? AlignCenterTooltipText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 右对齐显示文本</para>
    /// <para lang="en">Gets or sets Align Right Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? AlignRightText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 右对齐提示信息文本</para>
    /// <para lang="en">Gets or sets Align Right Tooltip Text</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? AlignRightTooltipText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 新建按钮是否禁用回调方法 默认 null 未设置</para>
    /// <para lang="en">Gets or sets Disable Add Button Callback. Default null</para>
    /// </summary>
    [Parameter]
    public Func<List<TItem>, bool>? DisableAddButtonCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 删除按钮是否禁用回调方法 默认 null 未设置</para>
    /// <para lang="en">Gets or sets Disable Delete Button Callback. Default null</para>
    /// </summary>
    [Parameter]
    public Func<List<TItem>, bool>? DisableDeleteButtonCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑按钮是否禁用回调方法 默认 null 未设置</para>
    /// <para lang="en">Gets or sets Disable Edit Button Callback. Default null</para>
    /// </summary>
    [Parameter]
    public Func<List<TItem>, bool>? DisableEditButtonCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 翻页时是否自动滚动到顶部 默认 false</para>
    /// <para lang="en">Gets or sets Whether to scroll to top when paging. Default false</para>
    /// </summary>
    [Parameter]
    public bool IsAutoScrollTopWhenClickPage { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否支持表头右键菜单 默认 false</para>
    /// <para lang="en">Gets or sets whether to enable the header context menu. Default false</para>
    /// <para><version>v11.2.1</version></para>
    /// </summary>
    [Parameter]
    public bool ShowHeaderContextMenu { get; set; }

    [CascadingParameter]
    private ContextMenuZone? ContextMenuZone { get; set; }

    [CascadingParameter]
    private ISortableList? SortableList { get; set; }

    [Inject]
    [NotNull]
    private IIconTheme? IconTheme { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 自动刷新 CancellationTokenSource 实例</para>
    /// <para lang="en">Gets or sets Auto Refresh CancellationTokenSource Instance</para>
    /// </summary>
    protected CancellationTokenSource? AutoRefreshCancelTokenSource { get; set; }

    private string? DropdownListClassString => CssBuilder.Default("dropdown-menu dropdown-menu-end shadow")
        .AddClass("dropdown-menu-controls", ShowColumnListControls)
        .AddClass("dropdown-menu-popover", IsPopoverToolbarDropdownButton)
        .Build();

    private bool _firstRender = true;

    private bool IsDataTableDynamicContext => DynamicContext is DataTableDynamicContext;

    private readonly List<ITableColumn> _columns = [];

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        // 初始化节点缓存
        TreeNodeCache ??= new(this);

        // 初始化本地化资源
        OnInitializeLocalization();

        // 设置 OnSort 回调方法
        InternalOnSortAsync = (sortName, sortOrder) =>
        {
            // 调用 OnSort 回调方法
            if (OnSort != null)
            {
                SortString = OnSort(sortName, SortOrder);
            }

            // 重新查询
            return QueryAsync();
        };

        // 设置 OnFilter 回调方法
        OnFilterAsync = () =>
        {
            PageIndex = 1;
            TotalCount = 0;
            if (ScrollMode == ScrollMode.Virtual)
            {
                _shouldScrollTop = true;
                _invoke = true;
            }
            return QueryAsync();
        };

        // 如果设置了 UseSearchForm 为 true 则将 SearchFormItems 转换为 _searchFilter
        if (UseSearchForm)
        {
            _searchFilter = SearchFormItems.ToFilter();
        }
        _lastSearchItems = SearchItems;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        if (IsTree && Items != null && TreeNodeConverter != null)
        {
            TreeRows.AddRange(await TreeNodeConverter(Items));
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        ResetSelectionRowRendering();
        _selectedRowLookup = null;
        _columnRenderStyles = null;

        if (ScrollMode == ScrollMode.Virtual && IsTree)
        {
            throw new InvalidOperationException($"{GetType()} does not support virtual scrolling in tree mode. ${GetType()} 目前不支持虚拟滚动模式下设置 IsTree=\"true\"");
        }

        if (Items != null && OnQueryAsync != null)
        {
            throw new InvalidOperationException($"{GetType()} can only accept one item source from its parameters. Do not supply both '{nameof(Items)}' and '{nameof(OnQueryAsync)}'.");
        }

        // 加载配置文件中的参数值
        LoadParameterFromOptions();

        // 加载主题图标
        LoadIconFromTheme();

        PageItemsSource ??= [20, 50, 100, 200, 500, 1000];

        if (_originPageItems != PageItems)
        {
            _originPageItems = PageItems;
            _pageItems = 0;
        }

        if (_pageItems == 0)
        {
            // 如果未设置 PageItems 取默认值第一个
            _pageItems = _originPageItems ?? PageItemsSource.First();
        }

        if (ExtendButtonColumnAlignment == Alignment.None)
        {
            ExtendButtonColumnAlignment = Alignment.Center;
        }

        if (LineNoColumnAlignment == Alignment.None)
        {
            LineNoColumnAlignment = Alignment.Center;
        }

        SearchModel ??= CreateSearchModel();

        if (ScrollMode == ScrollMode.Virtual)
        {
            IsFixedHeader = true;
            RenderMode = TableRenderMode.Table;
            IsPagination = false;
        }

        // 重置渲染行缓存
        _rowsCache = null;

        // 重置搜索表单条件
        _searchItems = null;

        // 未提供 SearchItems 时，仅在参数变为 null 后重建过滤条件。
        if (!_firstRender && UseSearchForm && (SearchItems is not null || !ReferenceEquals(_lastSearchItems, SearchItems)))
        {
            var filter = SearchFormItems.ToFilter();
            if (_advanceSearchFilter is not null)
            {
                _searchFilter = null;
                _advanceSearchFilter = filter;
            }
            else
            {
                _searchFilter = filter.Filters.Count > 0 ? filter : null;
            }
        }
        _lastSearchItems = SearchItems;

        if (IsExcel)
        {
            IsStriped = false;
            IsMultipleSelect = true;
            IsTree = false;
        }

        // 如果 TItem 是动态数据类型添加到自动清理任务中
        if (IsDataTableDynamicContext)
        {
            ChangeDetectionCleanTask.Register(this);
        }

        if (!_firstRender)
        {
            // 动态列模式
            ResetDynamicContext();
        }

        // 检查状态变化
        OnParameterCheckChanged();
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="firstRender"></param>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (firstRender)
        {
            // 首次渲染结束
            _firstRender = false;

            // 读取浏览器持久化列状态配置
            await LoadTableColumnStates();

            // 构建列信息
            await BuildTableColumnsAsync();

            // set default sortName
            var col = Columns.Find(static i => i is { Sortable: true, DefaultSort: true });
            if (col != null)
            {
                SortName = col.GetFieldName();
                SortOrder = col.DefaultSortOrder;
            }

            if (ScrollMode == ScrollMode.None || DynamicContext != null)
            {
                // 调用查询方法渲染 UI
                await QueryAsync(true, 1, false, true, IsAutoQueryFirstRender);
            }
            else
            {
                StateHasChanged();
            }
            return;
        }

        ResetSelectionRowRendering();

        if (_invoke)
        {
            var resetColumnListPopover = _resetColumnListPopover;
            var resetTable = _resetTable;
            var resetColumns = _resetColumns;
            var measureColumnMinWidth = _measureColumnMinWidth;
            var updateSortTooltip = _updateSortTooltip;
            var scrollToTop = _shouldScrollTop;

            _invoke = false;
            _resetColumnListPopover = false;
            _resetTable = false;
            _resetColumns = false;
            _measureColumnMinWidth = false;
            _updateSortTooltip = false;
            _shouldScrollTop = false;

            await InvokeVoidAsync("updateTableState", Id, new
            {
                TableName = ClientTableName,
                ResetColumnListPopover = resetColumnListPopover,
                ResetTable = resetTable,
                ResetColumns = resetColumns,
                MeasureColumnMinWidth = measureColumnMinWidth,
                ColumnStates = _tableColumnStates,
                AllowDragColumn,
                UpdateSortTooltip = updateSortTooltip,
                AutoScrollLastSelectedRowToView,
                AutoScrollVerticalAlign = AutoScrollVerticalAlign.ToDescriptionString(),
                ScrollIntoViewBehavior = ScrollIntoViewBehavior.ToDescriptionString(),
                ScrollToTop = scrollToTop
            });
        }

        // 增加去重保护 _loop 为 false 时执行
        if (!_loop && IsAutoRefresh && AutoRefreshInterval > 500)
        {
            _loop = true;
            try
            {
                await LoopQueryAsync();
            }
            finally
            {
                _loop = false;
            }
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task InvokeInitAsync()
    {
        // 首次加载检测屏幕宽度
        _screenSize = await InvokeAsync<BreakPoint>("getResponsive");
    }

    private void LoadParameterFromOptions()
    {
        var op = Options.CurrentValue;
        if (ShowCheckboxTextColumnWidth == 0)
        {
            ShowCheckboxTextColumnWidth = op.TableSettings.ShowCheckboxTextColumnWidth;
        }

        if (DetailColumnWidth == 0)
        {
            DetailColumnWidth = op.TableSettings.DetailColumnWidth;
        }

        if (LineNoColumnWidth == 0)
        {
            LineNoColumnWidth = op.TableSettings.LineNoColumnWidth;
        }

        if (CheckboxColumnWidth == 0)
        {
            CheckboxColumnWidth = op.TableSettings.CheckboxColumnWidth;
        }

        if (CheckboxColumnCompactWidth == 0)
        {
            CheckboxColumnCompactWidth = op.TableSettings.CheckboxColumnCompactWidth;
        }

        if (op.TableSettings.TableRenderMode != null && RenderMode == TableRenderMode.Auto)
        {
            RenderMode = op.TableSettings.TableRenderMode.Value;
        }
    }

    private void LoadIconFromTheme()
    {
        SortIconAsc ??= IconTheme.GetIconByKey(ComponentIcons.TableSortIconAsc);
        SortIconDesc ??= IconTheme.GetIconByKey(ComponentIcons.TableSortDesc);
        SortIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableSortIcon);
        FilterIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableFilterIcon);
        ExportButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableExportButtonIcon);
        ColumnToolboxIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableColumnToolboxIcon);

        AddButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableAddButtonIcon);
        EditButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableEditButtonIcon);
        DeleteButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableDeleteButtonIcon);
        MoreButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableMoreButtonIcon);
        RefreshButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableRefreshButtonIcon);
        CardViewButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableCardViewButtonIcon);
        ColumnListButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableColumnListButtonIcon);
        CsvExportIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableExportCsvIcon);
        ExcelExportIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableExportExcelIcon);
        PdfExportIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableExportPdfIcon);
        SearchButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableSearchButtonIcon);
        ResetSearchButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableResetSearchButtonIcon);
        CloseButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableCloseButtonIcon);
        SaveButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableSaveButtonIcon);
        AdvanceButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableAdvanceButtonIcon);
        CancelButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableCancelButtonIcon);
        CopyColumnButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableCopyColumnButtonIcon);
        GearIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableGearIcon);

        TreeIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableTreeIcon);
        TreeExpandIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableTreeExpandIcon);
        TreeNodeLoadingIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableTreeNodeLoadingIcon);
        AdvancedSortButtonIcon ??= IconTheme.GetIconByKey(ComponentIcons.TableAdvancedSortButtonIcon);
    }

    private void OnParameterCheckChanged()
    {
        // 首次加载保存状态值副本
        if (_firstRender)
        {
            _clientTableName = ClientTableName;
            _lastIsPopoverToolbarDropdownButtonValue = IsPopoverToolbarDropdownButton;
            return;
        }

        if (_clientTableName != ClientTableName)
        {
            _clientTableName = ClientTableName;
            _resetTable = true;
            _invoke = true;
            return;
        }

        // 检查 ColumnList 显示状态是否改变如果改变重置 ColumnList 渲染模式
        if (_lastIsPopoverToolbarDropdownButtonValue != IsPopoverToolbarDropdownButton)
        {
            // 如果 ColumnList 显示状态改变重置 ColumnList 渲染模式
            _lastIsPopoverToolbarDropdownButtonValue = IsPopoverToolbarDropdownButton;
            _resetColumnListPopover = true;
            _invoke = true;
        }
    }

    private List<ITableColumn> GetTableColumns()
    {
        // 动态列模式
        var cols = new List<ITableColumn>();
        if (DynamicContext != null && typeof(TItem).IsAssignableTo(typeof(IDynamicObject)))
        {
            cols.AddRange(DynamicContext.GetColumns());
        }
        else if (AutoGenerateColumns)
        {
            cols.AddRange(Utility.GetTableColumns<TItem>(_columns));
        }
        else
        {
            cols.AddRange(_columns);
        }

        if (ColumnOrderCallback != null)
        {
            cols = [.. ColumnOrderCallback(cols)];
        }

        return cols;
    }

    private async Task BuildTableColumnsAsync()
    {
        // 构建列信息
        var cols = GetTableColumns();

        // 触发列创建事件
        if (OnColumnCreating != null)
        {
            await OnColumnCreating(cols);
        }

        Columns.Clear();
        Columns.AddRange(cols.OrderFunc());
        EnsureTemplateColumnFieldNames();

        // 加载客户端持久化列状态
        ResetTableColumns();
    }

    private void EnsureTemplateColumnFieldNames()
    {
        const string prefix = "bb_template_column_";

        // 非模板列的 FieldName 参与取值/编辑，不能更改，优先占位
        var fieldNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var col in Columns)
        {
            if (col is not TableTemplateColumn<TItem>)
            {
                var name = col.GetFieldName();
                if (!string.IsNullOrEmpty(name))
                {
                    fieldNames.Add(name);
                }
            }
        }

        // 模板列的 FieldName 仅作为列的唯一标识（列状态持久化、排序、拖拽等），不参与取值
        // 因此未设置 FieldName 或与其他列冲突（含多个模板列设置了相同 FieldName）时自动生成唯一字段名
        var index = 0;
        foreach (var col in Columns)
        {
            if (col is TableTemplateColumn<TItem> templateColumn)
            {
                var fieldName = col.GetFieldName();

                // 首次出现且未与其他列冲突时保留用户设置的 FieldName
                if (!string.IsNullOrEmpty(fieldName) && fieldNames.Add(fieldName))
                {
                    continue;
                }

                do
                {
                    fieldName = $"{prefix}{index++}";
                }
                while (!fieldNames.Add(fieldName));

                templateColumn.SetFieldName(fieldName);
            }
        }
    }

    private async Task LoadTableColumnStates()
    {
        if (!string.IsNullOrEmpty(ClientTableName))
        {
            var state = await InvokeAsync<TableColumnClientStatus>("getColumnStates", ClientTableName);
            if (state != null)
            {
                _tableColumnStateCache = state;
            }
        }
        else if (OnLoadTableColumnClientStatus != null)
        {
            // 恢复持久化列状态配置
            _tableColumnStateCache = await OnLoadTableColumnClientStatus();
        }
    }

    private readonly HashSet<string> _duplicateColumnKeys = [with(StringComparer.Ordinal)];

    private void ResetTableColumns()
    {
        var visibleColumnNames = _visibleColumnsCache.Select(static col => col.GetFieldName()).ToArray();
        _visibleColumnsCache.Clear();
        FirstFixedColumnCache.Clear();
        LastFixedColumnCache.Clear();
        _columnRenderStyles = null;

        if (_tableColumnStates.Count == 0)
        {
            // 重建缓存
            for (var index = 0; index < Columns.Count; index++)
            {
                var col = Columns[index];
                if (col.GetIgnore())
                {
                    continue;
                }

                var state = CreateTableColumnState(col);
                _tableColumnStates.Add(state);

                if (col.GetVisible(_screenSize))
                {
                    _visibleColumnsCache.Add(col);
                }
            }
        }
        else
        {
            // 过滤掉 Columns 中不存在或被忽略的列
            // 注意由于多语言导致的相同列显示名称不同的情况
            // 通过字典缓存避免 Columns.Exists / _tableColumnStates.Find 的二次嵌套循环 O(N*M)
            var columnMap = new Dictionary<string, ITableColumn>(Columns.Count, StringComparer.Ordinal);
            foreach (var col in Columns)
            {
                if (!col.GetIgnore())
                {
                    columnMap[col.GetFieldName()] = col;
                }
            }

            var columnsChanged = false;
            var stateMap = new Dictionary<string, TableColumnState>(_tableColumnStates.Count, StringComparer.Ordinal);
            for (var i = _tableColumnStates.Count - 1; i >= 0; i--)
            {
                var item = _tableColumnStates[i];

                // 移除不合格的列状态项
                if (string.IsNullOrEmpty(item.Name))
                {
                    _tableColumnStates.RemoveAt(i);
                    columnsChanged = true;
                    continue;
                }

                if (columnMap.ContainsKey(item.Name))
                {
                    stateMap[item.Name] = item;
                }
                else
                {
                    _tableColumnStates.RemoveAt(i);
                    columnsChanged = true;
                }
            }

            // 未匹配到状态的列按其在 Columns 中的相对位置插入而不是追加到末尾
            // 防止多语言切换等场景列字段名变化导致仅部分列匹配时列顺序错乱
            var insertIndex = 0;
            foreach (var col in Columns)
            {
                if (col.GetIgnore())
                {
                    continue;
                }

                var name = col.GetFieldName();
                if (stateMap.TryGetValue(name, out var item))
                {
                    item.DisplayName = col.GetDisplayName();
                    insertIndex = _tableColumnStates.IndexOf(item) + 1;
                }
                else
                {
                    item = CreateTableColumnState(col);
                    _tableColumnStates.Insert(insertIndex, item);
                    insertIndex++;
                    columnsChanged = true;
                }
            }

            if (columnsChanged && _tableColumnStateCache.TableWidth > 0)
            {
                RecalculateTableWidth();
            }

            // 根据 _tableColumnStates 顺序重建可见列顺序
            for (var index = 0; index < _tableColumnStates.Count; index++)
            {
                var item = _tableColumnStates[index];
                var col = columnMap[item.Name];
                if (item.Visible)
                {
                    // 增加到可见列缓存集合
                    _visibleColumnsCache.Add(col);
                }
            }
        }

        _duplicateColumnKeys.Clear();
        var columnKeys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var col in _visibleColumnsCache)
        {
            var key = col.GetFieldName();
            if (!columnKeys.Add(key))
            {
                _duplicateColumnKeys.Add(key);
            }
        }

        if (!visibleColumnNames.SequenceEqual(_visibleColumnsCache.Select(static col => col.GetFieldName())))
        {
            _resetColumns = true;
            _invoke = true;
        }
    }

    private TableColumnState CreateTableColumnState(ITableColumn col) => new()
    {
        DisplayName = col.GetDisplayName(),
        Name = col.GetFieldName(),
        Width = col.Fixed && !col.Width.HasValue ? DefaultFixedColumnWidth : col.Width,
        Visible = col.GetVisible(_screenSize)
    };

    private async Task OnTableRenderAsync(bool firstRender)
    {
        _selectedRowLookup = null;
        _columnRenderStyles = null;
        if (firstRender)
        {
            await InvokeVoidAsync("init", Id, Interop, new
            {
                TableName = ClientTableName,
                DragColumnCallback = nameof(DragColumnCallback),
                FitColumnWidthIncludeHeader,
                ResizeColumnCallback = nameof(ResizeColumnCallback),
                ColumnMinWidth = ColumnMinWidth ?? Options.CurrentValue.TableSettings.ColumnMinWidth,
                ColumnStates = _tableColumnStates,
                ScrollWidth = ActualScrollWidth,
                ShowColumnWidthTooltip,
                ColumnWidthTooltipPrefix,
                ColumnToolboxContent = new List<object>()
                {
                    new
                    {
                        Key = "align-left",
                        Icon = "fa-solid fa-align-left",
                        Text = Localizer["AlignLeftText"].Value,
                        Tooltip = Localizer["AlignLeftTooltipText"].Value
                    },
                    new
                    {
                        Key = "align-center",
                        Icon = "fa-solid fa-align-center",
                        Text = Localizer["AlignCenterText"].Value,
                        Tooltip = Localizer["AlignCenterTooltipText"].Value
                    },
                    new
                    {
                        Key = "align-right",
                        Icon = "fa-solid fa-align-right",
                        Text = Localizer["AlignRightText"].Value,
                        Tooltip = Localizer["AlignRightTooltipText"].Value
                    }
                },
                EnableKeyboardNavigationCell
            });
        }

        if (OnAfterRenderCallback != null)
        {
            await OnAfterRenderCallback(this, firstRender);
        }
    }

    private string? GetTableStyleString(bool hasHeader)
    {
        if (_tableColumnStateCache.TableWidth <= 0)
        {
            return null;
        }

        // 计算实际宽度
        var width = _tableColumnStateCache.TableWidth;
        var hasAutoColumn = false;
        var visibleColsWidth = 0;
        var minColumnWidth = Math.Max(0, ColumnMinWidth ?? Options.CurrentValue.TableSettings.ColumnMinWidth);
        foreach (var col in _tableColumnStates)
        {
            if (!col.Visible)
            {
                continue;
            }

            if (col.Width is > 0)
            {
                visibleColsWidth += col.Width.Value;
            }
            else
            {
                hasAutoColumn = true;
                visibleColsWidth += minColumnWidth;
            }
        }

        var totalWidth = visibleColsWidth + GetExtraColumnsWidth();
        if (hasAutoColumn)
        {
            width = Math.Max(width, totalWidth);
        }
        else if (visibleColsWidth > 0 && width > totalWidth)
        {
            // 所有可见列均设置了固定列宽时，表宽不能超过列宽总和，避免 table-layout: fixed 按比例拉伸 fixed-scroll 导致表头与表体错位
            width = totalWidth;
        }

        var tableWidth = hasHeader ? width : width - ActualScrollWidth;

        return $"width: {tableWidth}px;";
    }

    /// <summary>
    /// <para lang="zh">设置 列可见方法</para>
    /// <para lang="en">Set Column Visible Method</para>
    /// </summary>
    /// <param name="columns"></param>
    public void ResetVisibleColumns(IReadOnlyCollection<TableColumnState> columns)
    {
        foreach (var col in columns)
        {
            var column = _tableColumnStates.Find(i => i.Name == col.Name);
            if (column != null)
            {
                column.Visible = col.Visible;

                if (col.Width.HasValue)
                {
                    column.Width = col.Width;
                }
            }
        }

        if (_tableColumnStateCache.TableWidth > 0)
        {
            RecalculateTableWidth();
        }

        _resetColumns = true;
        _invoke = true;
        StateHasChanged();
    }

    /// <summary>
    /// <para lang="zh">周期性查询方法</para>
    /// <para lang="en">Periodic Query Method</para>
    /// </summary>
    protected async Task LoopQueryAsync()
    {
        try
        {
            AutoRefreshCancelTokenSource ??= new();
            await Task.Delay(AutoRefreshInterval, AutoRefreshCancelTokenSource.Token);

            // 等待期间 IsAutoRefresh 可能被关闭，此时放弃本次已排队的自动刷新
            if (IsAutoRefresh)
            {
                await QueryAsync();
                StateHasChanged();
            }
        }
        catch (TaskCanceledException) { }
    }

    private bool _loop;

    private IEnumerable<TItem> QueryItems { get; set; } = [];

    [NotNull]
    private List<TItem>? _rowsCache = null;

    /// <summary>
    /// <para lang="zh">获得 当前表格所有 Rows 集合</para>
    /// <para lang="en">Get current table all Rows collection</para>
    /// </summary>
    public List<TItem> Rows
    {
        get
        {
            // https://gitee.com/LongbowEnterprise/BootstrapBlazor/issues/I5JG5D
            // 如果 QueryItems 无默认值
            // 页面 OnInitializedAsync 二刷再 OnAfterRender 过程中导致 QueryItems 变量为空 ToList 报错
            _rowsCache ??= IsTree ? TreeRows.GetAllItems() : [.. (Items ?? QueryItems)];
            return _rowsCache;
        }
    }

    #region Generate Row Method
    /// <summary>
    /// <para lang="zh">获得 指定单元格数据方法</para>
    /// <para lang="en">Get specified cell data method</para>
    /// </summary>
    /// <param name="col"></param>
    /// <param name="item"></param>
    protected RenderFragment GetValue(ITableColumn col, TItem item) => builder => RenderCellValue(builder, col, item);

    private static void RenderCellValue(RenderTreeBuilder builder, ITableColumn col, TItem item)
    {
        if (col.Template != null)
        {
            builder.AddContent(50, col.Template(item));
        }
        else if (col.ComponentType == typeof(ColorPicker))
        {
            // 自动化处理 ColorPicker 组件
            col.RenderColor(builder, item);
        }
        else
        {
            col.RenderValue(builder, item);
        }
    }
    #endregion

    private readonly record struct TableColumnRenderStyle(
        string? ColumnKey,
        string? FixedCellClass,
        string? FixedCellStyle,
        string? CellClass,
        string? CellStyle);

    private TableColumnRenderStyle[]? _columnRenderStyles;

    private TableColumnRenderStyle[] GetColumnRenderStyles(List<ITableColumn> columns)
    {
        var styles = _columnRenderStyles;
        if (styles != null && styles.Length == columns.Count)
        {
            return styles;
        }

        styles = new TableColumnRenderStyle[columns.Count];
        for (var i = 0; i < columns.Count; i++)
        {
            var col = columns[i];
            styles[i] = new TableColumnRenderStyle(
                GetColumnKey(col),
                GetFixedCellClassString(col),
                GetFixedCellStyleString(col),
                GetCellClassString(col, false, false),
                GetCellStyleString(col));
        }
        _columnRenderStyles = styles;
        return styles;
    }

    private void RenderContentRow(RenderTreeBuilder builder, TItem item)
    {
        var columns = GetVisibleColumns();
        var styles = GetColumnRenderStyles(columns);
        var colspan = 0;
        var isInCell = InCellMode && SelectedRows.FirstOrDefault() == item;

        for (var i = 0; i < columns.Count; i++)
        {
            if (colspan > 1)
            {
                // 合并单元格情况
                colspan--;
                continue;
            }

            var col = columns[i];

            // 获得单元格参数
            colspan = 0;
            string? cellClass = null;
            string? value = null;
            RenderFragment? valueTemplate = null;
            if (col.OnCellRender is { } onCellRender)
            {
                var cellArgs = new TableCellArgs { Row = item, ColumnName = col.GetFieldName() };
                onCellRender(cellArgs);
                colspan = cellArgs.Colspan;
                cellClass = cellArgs.Class;
                value = cellArgs.Value;
                valueTemplate = cellArgs.ValueTemplate;
            }

            // 获得树节点信息
            var (isTreeCol, degree, isExpand, hasChildren) = GetTreeInfo(item, i);
            var hasTreeChildren = isTreeCol && hasChildren;

            var context = new TableContentCellContext<TItem>()
            {
                Item = item,
                Col = col,
                Colspan = colspan,
                CellClass = cellClass,
                Value = value,
                ValueTemplate = valueTemplate,
                HasTreeChildren = hasTreeChildren,
                IsInCell = isInCell,
                Degree = degree,
                IsExpand = isExpand,
                IsFirstColOfTree = isTreeCol
            };

            // Render directly into the same region so all keyed cells share one region without extra Region frames.
            RenderContentCell(builder, context, styles[i]);
        }
    }

    private void RenderContentCell(RenderTreeBuilder builder, in TableContentCellContext<TItem> context, in TableColumnRenderStyle style)
    {
        builder.OpenElement(15, "td");
        builder.SetKey(style.ColumnKey);
        builder.AddAttribute(16, "colspan", GetColSpan(context.Colspan));
        builder.AddAttribute(17, "class", context.CellClass == null
            ? style.FixedCellClass
            : GetFixedCellClassString(context.Col, context.CellClass));
        builder.AddAttribute(18, "style", style.FixedCellStyle);

        if (context.IsFirstColOfTree)
        {
            RenderTreeContentCell(builder, context, style);
        }
        else
        {
            builder.OpenElement(30, "div");
            builder.AddAttribute(31, "class", context.IsInCell
                ? GetCellClassString(context.Col, false, true)
                : style.CellClass);
            builder.AddAttribute(32, "style", style.CellStyle);
            RenderContentCellBody(builder, context);
            builder.CloseElement();
        }

        builder.CloseElement();
    }

    private void RenderTreeContentCell(RenderTreeBuilder builder, in TableContentCellContext<TItem> context, in TableColumnRenderStyle style)
    {
        builder.OpenComponent<DynamicElement>(20);
        builder.AddAttribute(21, nameof(DynamicElement.TagName), "div");
        builder.AddAttribute(22, nameof(DynamicElement.TriggerClick), context.HasTreeChildren);
        builder.AddAttribute(23, nameof(DynamicElement.OnClick), context.HasTreeChildren ? ToggleTreeRow(context.Item) : null);
        builder.AddAttribute(24, nameof(DynamicElement.StopPropagation), true);
        builder.AddAttribute(25, "class", context.HasTreeChildren || context.IsInCell
            ? GetCellClassString(context.Col, context.HasTreeChildren, context.IsInCell)
            : style.CellClass);
        builder.AddAttribute(26, "style", style.CellStyle);
        var cellContext = context;
        builder.AddAttribute(27, nameof(DynamicElement.ChildContent), (RenderFragment)(b => RenderContentCellBody(b, cellContext)));
        builder.CloseComponent();
    }

    private void RenderContentCellBody(RenderTreeBuilder builder, in TableContentCellContext<TItem> context)
    {
        if (context.IsFirstColOfTree)
        {
            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "is-node");
            builder.AddAttribute(2, "style", GetTreeStyleString(context.Degree));
            if (context.HasTreeChildren)
            {
                builder.OpenElement(3, "i");
                builder.AddAttribute(4, "class", GetTreeClassString(context.IsExpand));
                builder.CloseElement();
            }
            builder.CloseElement();
        }

        if (IsExcel)
        {
            builder.AddContent(10, RenderExcelCell(context.Col, context.Item, ItemChangedType.Update));
        }
        else if (context.IsInCell)
        {
            builder.AddContent(20, RenderCell(context.Col, EditModel, AddInCell ? ItemChangedType.Add : ItemChangedType.Update));
        }
        else if (OnDoubleClickCellCallback != null)
        {
            RenderDoubleClickContentCell(builder, context);
        }
        else
        {
            RenderContentCellValue(builder, context);
        }
    }

    private void RenderDoubleClickContentCell(RenderTreeBuilder builder, in TableContentCellContext<TItem> context)
    {
        builder.OpenComponent<DynamicElement>(30);
        builder.AddAttribute(31, nameof(DynamicElement.TagName), "div");
        builder.AddAttribute(32, nameof(DynamicElement.TriggerDoubleClick), true);
        builder.AddAttribute(33, nameof(DynamicElement.GenerateElement), false);
        builder.AddAttribute(34, nameof(DynamicElement.OnDoubleClick), TriggerDoubleClickCell(context.Col, context.Item));
        builder.AddAttribute(35, nameof(DynamicElement.StopPropagation), true);
        builder.AddAttribute(36, "class", GetDoubleClickCellClassString(true));
        var cellContext = context;
        builder.AddAttribute(37, nameof(DynamicElement.ChildContent), (RenderFragment)(b => RenderContentCellValue(b, cellContext)));
        builder.CloseComponent();
    }

    private static void RenderContentCellValue(RenderTreeBuilder builder, in TableContentCellContext<TItem> context)
    {
        if (context.ValueTemplate != null)
        {
            builder.AddContent(40, context.ValueTemplate);
        }
        else if (context.Value != null)
        {
            builder.AddContent(41, context.Value);
        }
        else
        {
            RenderCellValue(builder, context.Col, context.Item);
        }
    }

    private (bool isFirstColOfTree, int degree, bool isExpand, bool hasChildren) GetTreeInfo(TItem item, int index)
    {
        var isFirstColOfTree = IsTree && index == 0;
        if (!isFirstColOfTree)
        {
            return (false, 0, false, false);
        }

        var treeItem = TreeNodeCache.Find(TreeRows, item, out var degree);
        var isExpand = false;
        var hasChildren = false;
        if (treeItem != null)
        {
            isExpand = treeItem.IsExpand;
            hasChildren = treeItem.HasChildren;
        }
        return (isFirstColOfTree, degree, isExpand, hasChildren);
    }

    /// <summary>
    /// <para lang="zh">渲染单元格方法</para>
    /// <para lang="en">Render Cell Method</para>
    /// </summary>
    /// <param name="col"></param>
    /// <param name="item"></param>
    /// <param name="changedType"></param>
    protected RenderFragment RenderCell(ITableColumn col, TItem item, ItemChangedType changedType)
    {
        return col.CanWrite(typeof(TItem), changedType) ? RenderEditTemplate() : RenderTemplate();

        RenderFragment RenderTemplate() => col.Template == null
            ? new RenderFragment(builder => builder.CreateDisplayByFieldType(col, item))
            : col.Template(item);

        RenderFragment RenderEditTemplate() => col.EditTemplate == null
            ? new RenderFragment(builder => builder.CreateComponentByFieldType(this, col, item, changedType, isSearch: false, col.GetLookupService(InjectLookupService), skipValidate: false, Options.CurrentValue.GetEnableComplexProperty(EnableComplexProperty)))
            : col.EditTemplate(item);
    }

    /// <summary>
    /// <para lang="zh">渲染 Excel 单元格方法</para>
    /// <para lang="en">Render Excel Cell Method</para>
    /// </summary>
    /// <param name="col"></param>
    /// <param name="item"></param>
    /// <param name="changedType"></param>
    protected RenderFragment RenderExcelCell(ITableColumn col, TItem item, ItemChangedType changedType)
    {
        col.PlaceHolder ??= "";
        col.IsPopover = true;

        // 可编辑列未设置模板
        if (col.IsEditable(changedType) && col.EditTemplate == null)
        {
            if (DynamicContext != null)
            {
                SetDynamicEditTemplate();
            }
            else
            {
                SetEditTemplate();
            }
        }
        return RenderCell(col, item, changedType);

        void SetDynamicEditTemplate()
        {
            col.EditTemplate = row => builder =>
            {
                var d = (IDynamicObject)row;
                var onValueChanged = Utility.GetOnValueChangedInvoke<IDynamicObject>(col.PropertyType);
                if (DynamicContext.OnValueChanged != null)
                {
                    var parameters = col.ComponentParameters?.ToList() ?? [];
                    parameters.Add(new(nameof(ValidateBase<>.OnValueChanged), onValueChanged.Invoke(d, col, (model, column, val) => DynamicContext.OnValueChanged(model, column, val))));
                    col.ComponentParameters = parameters;
                }
                builder.CreateComponentByFieldType(this, col, row, changedType, false, col.GetLookupService(InjectLookupService), skipValidate: true, Options.CurrentValue.GetEnableComplexProperty(EnableComplexProperty));
            };
        }

        void SetEditTemplate()
        {
            var onValueChanged = Utility.GetOnValueChangedInvoke<TItem>(col.PropertyType);
            var parameters = col.ComponentParameters?.ToList() ?? [];
            parameters.Add(new(nameof(ValidateBase<>.OnValueChanged), onValueChanged(item, col, (model, column, val) => InternalOnSaveAsync(model, ItemChangedType.Update))));
            col.ComponentParameters = parameters;
        }
    }

    #region Filter
    /// <summary>
    /// <para lang="zh">获得/设置 表头过滤时回调方法</para>
    /// <para lang="en">Gets or sets Filter Callback</para>
    /// </summary>
    public Func<Task>? OnFilterAsync { get; private set; }

    /// <summary>
    /// <para lang="zh">获得 过滤集合</para>
    /// <para lang="en">Get Filter Collection</para>
    /// </summary>
    public Dictionary<string, IFilterAction> Filters { get; } = [];
    #endregion

    private bool isFirstQuery = true;
    private async ValueTask<ItemsProviderResult<TItem>> LoadItems(ItemsProviderRequest request)
    {
        StartIndex = _shouldScrollTop ? 0 : request.StartIndex;
        _pageItems = request.Count;

        await ToggleLoading(true);
        await QueryData(triggerByPagination: false, firstQuery: isFirstQuery);
        isFirstQuery = false;
        await ToggleLoading(false);

        return new ItemsProviderResult<TItem>(QueryItems, TotalCount);
    }

    private RenderFragment RenderVirtualizeByProvider() => VirtualizeHelper.Render(LoadItems, RenderRow, RenderPlaceholderRow, RowHeight, OverscanCount,
#if NET11_0_OR_GREATER
        InitialItemIndex, AnchorMode,
        VirtualizeItemComparer,
#endif
        element => _virtualizeElement = element);

    private RenderFragment RenderVirtualizeByItems() => VirtualizeHelper.Render(Rows, RenderRow, RowHeight, OverscanCount,
#if NET11_0_OR_GREATER
        InitialItemIndex, AnchorMode,
#endif
        element => _virtualizeElement = element);

#if NET11_0_OR_GREATER
    /// <summary>
    /// <para lang="zh">滚动到指定索引的虚拟项</para>
    /// <para lang="en">Scrolls to the virtual item at the specified index.</para>
    /// </summary>
    /// <param name="itemIndex"><para lang="zh">从零开始的虚拟项索引</para><para lang="en">The zero-based virtual item index.</para></param>
    /// <param name="cancellationToken"><para lang="zh">取消令牌</para><para lang="en">The cancellation token.</para></param>
    public async Task ScrollToIndexAsync(int itemIndex, CancellationToken cancellationToken = default)
    {
        if (_virtualizeElement != null)
        {
            await _virtualizeElement.ScrollToItemAsync(itemIndex, cancellationToken);
        }
    }
#endif

    private Func<Task> TriggerDoubleClickCell(ITableColumn col, TItem item) => async () =>
    {
        if (OnDoubleClickCellCallback != null)
        {
            var val = col.GetItemValue(item);
            await OnDoubleClickCellCallback(col.GetFieldName(), item, val);
        }
    };

    private static string? GetDoubleClickCellClassString(bool trigger) => CssBuilder.Default()
        .AddClass("is-dbcell", trigger)
        .Build();

    private bool IsShowEmpty => ShowEmpty && Rows.Count == 0;

    private int GetColumnCount()
    {
        var colSpan = GetVisibleColumns().Count;
        if (IsMultipleSelect)
        {
            colSpan++;
        }

        if (ShowLineNo)
        {
            colSpan++;
        }

        if (ShowExtendButtons)
        {
            colSpan++;
        }
        return colSpan;
    }

    private int GetEmptyColumnCount() => ShowDetails() ? GetColumnCount() + 1 : GetColumnCount();

    private bool GetShowHeader()
    {
        var ret = true;
        if (MultiHeaderTemplate != null)
        {
            ret = ShowMultiFilterHeader;
        }
        return ret;
    }

    private int GetLineNo(TItem item) => Rows.IndexOf(item) + 1 + ((ScrollMode == ScrollMode.Virtual && Items == null) ? StartIndex : (PageIndex - 1) * _pageItems);

    /// <summary>
    /// <para lang="zh">重置所有列过滤条件方法</para>
    /// <para lang="en">Reset all Columns Filter</para>
    /// </summary>
    public async Task ResetFilters()
    {
        foreach (var column in Columns)
        {
            column.Filter?.FilterAction.Reset();
        }
        Filters.Clear();

        if (OnFilterAsync != null)
        {
            await OnFilterAsync();
        }
    }

    /// <summary>
    /// <para lang="zh">重置所有列排序方法</para>
    /// <para lang="en">Reset all Columns Sort</para>
    /// </summary>
    public async Task ResetSortAsync()
    {
        SortName = null;
        SortOrder = SortOrder.Unset;

        await QueryAsync();
    }

    private bool GetAddButtonStatus() => DisableAddButtonCallback?.Invoke(SelectedRows) ?? false;

    private bool GetEditButtonStatus() => ShowAddForm || AddInCell || (DisableEditButtonCallback?.Invoke(SelectedRows) ?? SelectedRows.Count != 1);

    private bool GetDeleteButtonStatus() => ShowAddForm || AddInCell || (DisableDeleteButtonCallback?.Invoke(SelectedRows) ?? SelectedRows.Count == 0);

    private async Task InvokeItemsChanged()
    {
        if (ItemsChanged.HasDelegate)
        {
            await ItemsChanged.InvokeAsync(Rows);
        }
    }

    private bool CanTriggerHeaderContextMenu => CanTriggerContextMenu && ShowHeaderContextMenu;

    private bool CanTriggerContextMenu => ContextMenuZone != null;

    private Task OnContextMenuAsync(MouseEventArgs e, object item) =>
        ContextMenuZone?.OnContextMenu(e, item) ?? Task.CompletedTask;

    /// <summary>
    /// <para lang="zh">获得/设置 是否允许拖放标题栏更改栏位顺序，默认为 false</para>
    /// <para lang="en">Gets or sets Whether to allow dragging column header to change column order. Default false</para>
    /// </summary>
    [Parameter]
    public bool AllowDragColumn { get; set; }

    private string? GetDraggableString(ITableColumn col) => AllowDragColumn && !col.Fixed ? "true" : null;

    /// <summary>
    /// <para lang="zh">获得/设置 拖动列结束回调方法，默认 null 可存储数据库用于服务器端保持列顺序</para>
    /// <para lang="en">Gets or sets Drag Column End Callback. Default null</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请使用 OnTableColumnClientStatusChanged；Deprecated, please use OnTableColumnClientStatusChanged")]
    [ExcludeFromCodeCoverage]
    public Func<string, IEnumerable<ITableColumn>, Task>? OnDragColumnEndAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 设置列宽回调方法</para>
    /// <para lang="en">Gets or sets Resize Column Callback</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请使用 OnTableColumnClientStatusChanged；Deprecated, please use OnTableColumnClientStatusChanged")]
    [ExcludeFromCodeCoverage]
    public Func<string, float, Task>? OnResizeColumnAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 自动调整列宽回调方法</para>
    /// <para lang="en">Gets or sets Auto Fit Column Width Callback</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请使用 OnTableColumnClientStatusChanged；Deprecated, please use OnTableColumnClientStatusChanged")]
    [ExcludeFromCodeCoverage]
    public Func<string, float, Task<float>>? OnAutoFitContentAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 表格客户端状态调整回调方法</para>
    /// <para lang="en">Gets or sets Table Column Client Status Changed Callback</para>
    /// <para lang="zh">第一个参数为发生变化的列名称；调用 <see cref="FitAllColumnWidth"/> 批量调整时为 "*"，第二个参数包含完整列状态。</para>
    /// <para lang="en">The first argument is the changed column name, or "*" for a batch update by <see cref="FitAllColumnWidth"/>. The second argument contains the full column state.</para>
    /// <para><version>v10.6.1</version></para>
    /// </summary>
    [Parameter]
    public Func<string, TableColumnClientStatus, Task>? OnTableColumnClientStatusChanged { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 加载表格客户端状态回调方法，组件会在首次渲染时调用该方法获取列状态用于初始化表格显示状态</para>
    /// <para lang="en">Gets or sets Load Table Column Client Status Callback. The component will call this method on the first render to get the column status for initializing the table display state.</para>
    /// <para><version>v10.6.1</version></para>
    /// </summary>
    [Parameter]
    public Func<Task<TableColumnClientStatus>>? OnLoadTableColumnClientStatus { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列宽自适应时是否包含表头 默认 true</para>
    /// <para lang="en">Gets or sets Whether to include header when auto fit column width. Default true</para>
    /// </summary>
    [Parameter]
    public bool FitColumnWidthIncludeHeader { get; set; } = true;

    /// <summary>
    /// <para lang="zh">列宽自适应方法</para>
    /// <para lang="en">Fit All Column Width Method</para>
    /// <para lang="zh">启用 <see cref="AllowResizing"/> 时，按当前已渲染内容调整所有可见数据列的宽度；发生调整后统一保存列状态、触发一次回调。</para>
    /// <para lang="en">When <see cref="AllowResizing"/> is enabled, fits all visible data columns to their currently rendered content, then saves the column state and invokes the callback once if widths were fitted.</para>
    /// </summary>
    public async Task FitAllColumnWidth()
    {
        await InvokeVoidAsync("fitAllColumnWidth", Id);
    }

    /// <summary>
    /// <para lang="zh">清除表格列客户端状态实例方法</para>
    /// <para lang="en">clear table column client status instance method</para>
    /// <para><version>v10.6.1</version></para>
    /// </summary>
    public async Task ClearTableColumnClientStatus()
    {
        if (!string.IsNullOrEmpty(ClientTableName))
        {
            // 如果启用了 ClientTableName 则清除浏览器持久化列状态
            await InvokeVoidAsync("clearColumnStates", ClientTableName);
        }

        // 清除缓存的列状态
        _tableColumnStateCache.Clear();

        StateHasChanged();
    }

    /// <summary>
    /// <para lang="zh">重置列方法 由 JavaScript 脚本调用</para>
    /// <para lang="en">Reset Column Method called by JavaScript</para>
    /// </summary>
    /// <param name="originIndex"></param>
    /// <param name="currentIndex"></param>
    [JSInvokable]
    public async Task DragColumnCallback(int originIndex, int currentIndex)
    {
        if (!AllowDragColumn || originIndex == currentIndex)
        {
            return;
        }

        var draggableColumnNames = GetVisibleColumns().Where(i => !i.Fixed).Select(i => i.GetFieldName()).ToList();
        var sourceName = draggableColumnNames.ElementAtOrDefault(originIndex);
        var targetName = draggableColumnNames.ElementAtOrDefault(currentIndex);
        if (string.IsNullOrEmpty(sourceName) || string.IsNullOrEmpty(targetName))
        {
            return;
        }

        // 更新缓存数据中列顺序
        var firstColumn = _tableColumnStates.Find(i => i.Name == sourceName);
        if (firstColumn != null)
        {
            var targetState = _tableColumnStates.Find(i => i.Name == targetName);
            if (targetState != null)
            {
                _tableColumnStates.Remove(firstColumn);
                var pos = _tableColumnStates.IndexOf(targetState);
                _tableColumnStates.Insert(pos, firstColumn);

                if (OnTableColumnClientStatusChanged != null)
                {
                    await OnTableColumnClientStatusChanged(firstColumn.Name, _tableColumnStateCache);
                }

                _resetColumns = true;
                _invoke = true;

                StateHasChanged();
            }
        }
    }

    /// <summary>
    /// <para lang="zh">设置列宽方法 由 JavaScript 脚本调用</para>
    /// <para lang="en">Resize Column Method called by JavaScript</para>
    /// </summary>
    [JSInvokable]
    public async Task ResizeColumnCallback(string name, TableColumnClientStatus columnState)
    {
        UpdateTableColumnState(columnState);

        // 触发回调
        if (OnTableColumnClientStatusChanged != null)
        {
            await OnTableColumnClientStatusChanged(name, _tableColumnStateCache);
        }

        StateHasChanged();
    }

    /// <summary>
    /// <para lang="zh">列宽自适应回调方法 由 JavaScript 脚本调用</para>
    /// <para lang="en">Auto Fit Column Width Callback called by JavaScript</para>
    /// </summary>
    [JSInvokable]
    [Obsolete("已弃用，请使用 ResizeColumnCallback 代替；Deprecated, please use ResizeColumnCallback instead.")]
    [ExcludeFromCodeCoverage]
    public Task AutoFitColumnWidthCallback(string fieldName, TableColumnClientStatus columnState) => ResizeColumnCallback(fieldName, columnState);

    private void UpdateTableColumnState(TableColumnClientStatus columnState)
    {
        // 更新缓存数据中列宽度
        foreach (var item in _tableColumnStateCache.Columns)
        {
            var colState = columnState.Columns.Find(i => i.Name == item.Name);
            if (colState != null)
            {
                item.Width = colState.Width;
            }
        }
        _tableColumnStateCache.TableWidth = columnState.TableWidth;
    }

    private int GetExtraColumnsWidth()
    {
        var width = 0;
        if (IsMultipleSelect)
        {
            width += MultiColumnWidth;
        }

        if (ShowLineNo)
        {
            width += LineNoColumnWidth;
        }

        if (ShowDetails())
        {
            width += DetailColumnWidth;
        }

        if (ShowExtendButtons)
        {
            width += ExtendButtonColumnWidth;
        }

        if (IsFixedHeader)
        {
            width += ActualScrollWidth;
        }

        return width;
    }

    private void RecalculateTableWidth(bool resetAutoWidth = false)
    {
        var tableWidth = 0;
        foreach (var column in _tableColumnStates)
        {
            if (!column.Visible)
            {
                continue;
            }

            if (column.Width is not > 0)
            {
                // 单列切换时恢复自适应，其他场景保留持久化宽度用于计算最小表宽
                if (resetAutoWidth)
                {
                    _tableColumnStateCache.TableWidth = 0;
                }
                return;
            }

            tableWidth += column.Width.Value;
        }

        _tableColumnStateCache.TableWidth = tableWidth > 0
            ? tableWidth + GetExtraColumnsWidth()
            : 0;
    }

    /// <summary>
    /// <para lang="zh">是否触摸</para>
    /// <para lang="en">Is Touch</para>
    /// </summary>
    private bool TouchStart { get; set; }

    /// <summary>
    /// <para lang="zh">触摸定时器工作指示</para>
    /// <para lang="en">Touch timer work indicator</para>
    /// </summary>
    private bool IsBusy { get; set; }

    private async Task OnTouchStart(TouchEventArgs e, TItem item)
    {
        if (!IsBusy && ContextMenuZone != null)
        {
            IsBusy = true;
            TouchStart = true;

            // 延时保持 TouchStart 状态
            var delay = Options.CurrentValue.ContextMenuOptions.OnTouchDelay;
            await Task.Delay(delay);
            if (TouchStart)
            {
                var args = new MouseEventArgs()
                {
                    ClientX = e.Touches[0].ClientX,
                    ClientY = e.Touches[0].ClientY,
                    ScreenX = e.Touches[0].ScreenX,
                    ScreenY = e.Touches[0].ScreenY,
                };
                // 弹出关联菜单
                await OnContextMenuAsync(args, item);

                //延时防止重复激活菜单功能
                await Task.Delay(delay);
            }
            IsBusy = false;
        }
    }

    private Task OnTouchEnd(TouchEventArgs e)
    {
        TouchStart = false;
        return Task.CompletedTask;
    }

    private readonly ConditionalWeakTable<TItem, TableRowEventCache> _rowEventCache = [];
    private NonRenderingEventReceiver? _eventReceiver;
    private EventCallback<TouchEventArgs>? _onRowTouchEndCallback;

    private NonRenderingEventReceiver EventReceiver => _eventReceiver ??= new(() => ErrorLogger);

    private TableRowEventCache? AddRowEventAttributes(RenderTreeBuilder builder, TItem item)
    {
        TableRowEventCache? cache = null;
        if (ClickToSelect || OnClickRowCallback != null)
        {
            cache ??= _rowEventCache.GetOrCreateValue(item);
            cache.OnClick ??= CreateRowClickCallback(item);
            builder.AddAttribute(3, "onclick", cache.OnClick.Value);
        }

        if (DoubleClickToEdit || OnDoubleClickRowCallback != null)
        {
            cache ??= _rowEventCache.GetOrCreateValue(item);
            cache.OnDoubleClick ??= CreateRowDoubleClickCallback(item);
            builder.AddAttribute(4, "ondblclick", cache.OnDoubleClick.Value);
        }

        if (CanTriggerContextMenu)
        {
            cache ??= _rowEventCache.GetOrCreateValue(item);
            cache.OnContextMenu ??= CreateRowContextMenuCallback(item);
            builder.AddAttribute(5, "oncontextmenu", cache.OnContextMenu.Value);
            builder.AddEventPreventDefaultAttribute(6, "oncontextmenu", true);

            cache.OnTouchStart ??= CreateRowTouchStartCallback(item);
            builder.AddAttribute(7, "ontouchstart", cache.OnTouchStart.Value);

            _onRowTouchEndCallback ??= EventReceiver.CreateCallback<TouchEventArgs>(OnTouchEnd);
            builder.AddAttribute(8, "ontouchend", _onRowTouchEndCallback.Value);
        }

        return cache;
    }

    private EventCallback<MouseEventArgs> CreateRowClickCallback(TItem item) =>
        EventReceiver.CreateCallback<MouseEventArgs>(_ => ClickRow(item));

    private EventCallback<MouseEventArgs> CreateRowDoubleClickCallback(TItem item) =>
        EventReceiver.CreateCallback<MouseEventArgs>(_ => DoubleClickRow(item));

    private EventCallback<MouseEventArgs> CreateRowContextMenuCallback(TItem item) =>
        EventReceiver.CreateCallback<MouseEventArgs>(e => OnContextMenuAsync(e, item));

    private EventCallback<TouchEventArgs> CreateRowTouchStartCallback(TItem item) =>
        EventReceiver.CreateCallback<TouchEventArgs>(e => OnTouchStart(e, item));

    private EventCallback<MouseEventArgs> CreateExpandDetailCallback(TItem item) =>
        EventCallback.Factory.Create<MouseEventArgs>(this, () => ExpandDetailRow(item));

    private EventCallback<ChangeEventArgs> CreateRowCheckCallback(TItem item) =>
        EventReceiver.CreateCallback<ChangeEventArgs>(e => OnRowCheckboxChangedAsync(item, e));

    private static readonly object BoxedTrue = true;

    private RenderFragment? _renderTableBodyRows;
    private RenderFragment RenderTableBodyRows => _renderTableBodyRows ??= RenderTableBodyRowsCore;

    private RenderFragment? _renderCardViewRows;
    private RenderFragment RenderCardViewRows => _renderCardViewRows ??= RenderCardViewRowsCore;

    private RenderFragment<TItem> RenderRow => item => builder => RenderDefaultRowCore(builder, item, GetKeyByITem(item));

    private bool CanRenderGroupedTableRows => SelectedRowsChanged.HasDelegate
        && RowTemplate == null
        && DetailRowTemplate == null
        && EditMode != EditMode.EditForm
        && OnBeforeRenderRow == null
        && OnSetRowKeyCallback == null
        && SortableList == null;

    private int? _rowGroupSize;

    private int GetRowGroupSize()
    {
        var framesPerRow = 16;
        for (var i = 0; i < Columns.Count; i++)
        {
            var col = Columns[i];
            framesPerRow += col.GetShowTips() && col.GetTooltipTextCallback == null ? 10 : 4;
        }
        return Math.Clamp(960 / framesPerRow, 1, 24);
    }

    private void RenderTableBodyRowsCore(RenderTreeBuilder builder)
    {
        var rows = Rows;
        if (rows.Count > 0 && CanRenderGroupedTableRows)
        {
            // Target ~1,024 frames per group. Keep boundaries stable so column changes don't move cell state between rows.
            var groupSize = _rowGroupSize ??= GetRowGroupSize();
            for (var start = 0; start < rows.Count; start += groupSize)
            {
                builder.OpenComponent<TableRowRenderer<TItem>>(0);
                builder.AddAttribute(1, TableRowRenderer<TItem>.TableParameter, this);
                builder.AddAttribute(2, TableRowRenderer<TItem>.StartIndexParameter, start);
                builder.AddAttribute(3, TableRowRenderer<TItem>.CountParameter, Math.Min(groupSize, rows.Count - start));
                builder.CloseComponent();
            }
            return;
        }

        _rowGroupSize = null;
        foreach (var item in rows)
        {
            OnBeforeRenderRow?.Invoke(item);
            builder.OpenComponent<TableRowRenderer<TItem>>(10);
            builder.AddAttribute(11, TableRowRenderer<TItem>.TableParameter, this);
            builder.AddAttribute(12, TableRowRenderer<TItem>.ItemParameter, item);
            builder.SetKey(GetKeyByITem(item));
            builder.CloseComponent();
        }
    }

    private void RenderCardViewRowsCore(RenderTreeBuilder builder)
    {
        foreach (var item in Rows)
        {
            OnBeforeRenderRow?.Invoke(item);
            var key = GetKeyByITem(item);
            builder.OpenComponent<TableRowRenderer<TItem>>(0);
            builder.AddAttribute(1, TableRowRenderer<TItem>.TableParameter, this);
            builder.AddAttribute(2, TableRowRenderer<TItem>.ItemParameter, item);
            builder.AddAttribute(3, TableRowRenderer<TItem>.RowKeyParameter, key);
            builder.AddAttribute(4, TableRowRenderer<TItem>.IsCardViewParameter, BoxedTrue);
            builder.SetKey(key);
            builder.CloseComponent();
        }
    }

    internal void RenderDefaultRowRangeCore(RenderTreeBuilder builder, int startIndex, int count)
    {
        var rows = Rows;
        var end = Math.Min(startIndex + count, rows.Count);
        for (var i = startIndex; i < end; i++)
        {
            RenderDefaultRowCore(builder, rows[i]);
        }
    }

    internal void RenderTableBodyRowCore(RenderTreeBuilder builder, TItem item)
    {
        if (RowTemplate != null)
        {
            builder.AddContent(60, RowTemplate(new(item, GetVisibleColumns(), ActiveRenderMode)));
        }
        else
        {
            RenderDefaultRowCore(builder, item);
            if (ShowDetails())
            {
                builder.AddContent(100, RenderDetailRow(item));
            }
        }

        if (!IsExcel && EditMode == EditMode.EditForm && ShowEditForm && SelectedRows.LastOrDefault() == item)
        {
            builder.AddContent(200, RenderEditForm((EditModel, ItemChangedType.Update)));
        }
    }

    internal void RenderCardViewRowCore(RenderTreeBuilder builder, TItem item, object? key)
    {
        if (RowTemplate != null)
        {
            builder.AddContent(0, RowTemplate(new(item, GetVisibleColumns(), ActiveRenderMode)));
        }
        else
        {
            builder.AddContent(10, RenderCardViewRow(item, key));
        }
    }

    internal void RenderDefaultRowCore(RenderTreeBuilder builder, TItem item, object? key = null)
    {
        builder.OpenElement(0, "tr");
        if (key != null)
        {
            builder.SetKey(key);
        }
        builder.AddAttribute(1, "class", GetRowClassString(item));
        builder.AddAttribute(2, "style", GetRowStyleString(item));

        var cache = AddRowEventAttributes(builder, item);

        if (ShowDetails())
        {
            builder.OpenElement(10, "td");
            builder.AddAttribute(11, "class", DetailColumnClassString);
            builder.AddAttribute(12, "style", DetailColumnStyleString);
            builder.OpenElement(13, "div");
            builder.AddAttribute(14, "class", GetDetailBarClassString(item));
            if (ShowDetailRow == null || ShowDetailRow(item))
            {
                cache ??= _rowEventCache.GetOrCreateValue(item);
                cache.OnExpandDetail ??= CreateExpandDetailCallback(item);
                builder.OpenElement(15, "i");
                builder.AddAttribute(16, "class", GetDetailCaretClassString(item));
                builder.AddAttribute(17, "onclick", cache.OnExpandDetail.Value);
                builder.AddEventStopPropagationAttribute(18, "onclick", true);
                builder.CloseElement();
            }
            builder.CloseElement();
            builder.CloseElement();
        }

        if (IsMultipleSelect)
        {
            builder.OpenElement(20, "td");
            builder.AddAttribute(21, "class", MultiColumnClassString);
            builder.AddAttribute(22, "style", MultiColumnStyleString);
            builder.OpenElement(23, "div");
            builder.AddAttribute(24, "class", "table-cell");
            if (GetShowRowCheckbox(item))
            {
                RenderRowCheckboxCore(builder, item, ref cache, stopClickOnWrapper: true);
            }
            builder.CloseElement();
            builder.CloseElement();
        }

        if (ShowLineNo)
        {
            builder.OpenElement(35, "td");
            builder.AddAttribute(36, "class", LineNoColumnClassString);
            builder.AddAttribute(37, "style", LineNoColumnStyleString);
            builder.OpenElement(38, "div");
            builder.AddAttribute(39, "class", LineCellClassString);
            builder.AddContent(40, GetLineNo(item));
            builder.CloseElement();
            builder.CloseElement();
        }

        if (ShowExtendButtons && IsExtendButtonsInRowHeader)
        {
            builder.AddContent(45, RenderRowExtendButtons(item));
        }

        builder.OpenRegion(50);
        RenderRowCellCore(builder, item);
        builder.CloseRegion();

        builder.CloseElement();
    }

    private RenderFragment RenderRowCheckbox(TItem item) => builder =>
    {
        TableRowEventCache? cache = null;
        RenderRowCheckboxCore(builder, item, ref cache);
    };

    private void RenderRowCheckboxCore(RenderTreeBuilder builder, TItem item, ref TableRowEventCache? cache, bool stopClickOnWrapper = false)
    {
        cache ??= _rowEventCache.GetOrCreateValue(item);
        cache.OnCheck ??= CreateRowCheckCallback(item);

        builder.OpenElement(25, "div");
        builder.AddAttribute(26, "class", "form-check");
        if (stopClickOnWrapper)
        {
            builder.AddEventStopPropagationAttribute(27, "onclick", true);
        }
        builder.OpenElement(28, "input");
        builder.AddAttribute(29, "class", "form-check-input");
        builder.AddAttribute(30, "type", "checkbox");
        if (!stopClickOnWrapper)
        {
            builder.AddEventStopPropagationAttribute(31, "onclick", true);
        }
        builder.AddAttribute(32, "checked", RowCheckState(item) == CheckboxState.Checked);
        builder.AddAttribute(33, "onchange", cache.OnCheck.Value);
        builder.SetUpdatesAttributeName("checked");
        builder.CloseElement();
        builder.CloseElement();
    }

    private void RenderRowCellCore(RenderTreeBuilder builder, TItem item)
    {
        var isInCellEditRow = InCellMode && SelectedRows.FirstOrDefault() == item;
        if (isInCellEditRow)
        {
            builder.AddContent(0, RenderRowContentWithValidateForm(item));
        }
        else
        {
            RenderRowContentCore(builder, item);
        }
    }

    private RenderFragment RenderRowContent(TItem item) => builder => RenderRowContentCore(builder, item);

    private void RenderRowContentCore(RenderTreeBuilder builder, TItem item)
    {
        if (RowContentTemplate != null)
        {
            var columns = GetVisibleColumns();
            builder.AddContent(10, RowContentTemplate(new(item, columns, ActiveRenderMode)));
        }
        else
        {
            RenderContentRow(builder, item);
        }
        if (ShowExtendButtons && !IsExtendButtonsInRowHeader)
        {
            builder.AddContent(20, RenderRowExtendButtons(item));
        }
    }

    private object? GetKeyByITem(TItem item) => OnSetRowKeyCallback is not null
        ? OnSetRowKeyCallback(item)
        : (SortableList != null ? item : null);

    private string? GetColumnKey(ITableColumn column)
    {
        var key = column.GetFieldName();
        return string.IsNullOrEmpty(key) || _duplicateColumnKeys.Contains(key) ? null : key;
    }

    private sealed class HeaderEventCache
    {
        internal EventCallback<MouseEventArgs>? OnClick;
        internal EventCallback<MouseEventArgs>? OnContextMenu;
    }

    private readonly ConditionalWeakTable<ITableColumn, HeaderEventCache> _headerEvents = [];

    private EventCallback<MouseEventArgs> GetHeaderClick(ITableColumn col) =>
        _headerEvents.GetOrCreateValue(col).OnClick ??= new EventCallback<MouseEventArgs>(EventReceiver, OnClickHeader(col));

    private EventCallback<MouseEventArgs> GetHeaderContextMenu(ITableColumn col) =>
        _headerEvents.GetOrCreateValue(col).OnContextMenu ??= CreateHeaderContextMenuCallback(col);

    private EventCallback<MouseEventArgs> CreateHeaderContextMenuCallback(ITableColumn col) =>
        EventReceiver.CreateCallback<MouseEventArgs>(e => OnContextMenuAsync(e, col));

    private readonly ConditionalWeakTable<TableColumnState, Func<Task>> _columnListClicks = [];
    private ConditionalWeakTable<TableColumnState, Func<Task>>.CreateValueCallback? _createColumnListClick;
    private RenderFragment? _renderColumnList;

    private RenderFragment RenderColumnList => _renderColumnList ??= builder =>
    {
        var onlyVisibleName = GetOnlyVisibleColumnName();
        for (var index = 0; index < _tableColumnStates.Count; index++)
        {
            var column = _tableColumnStates[index];
            var isDisabled = column.Name == onlyVisibleName;
            var hasLabel = !string.IsNullOrEmpty(column.DisplayName);
            var inputId = $"{Id}_col_{index}";
            var onClick = _columnListClicks.GetValue(column, _createColumnListClick ??= CreateColumnListClick);

            builder.OpenElement(0, "div");
            builder.AddAttribute(1, "class", "dropdown-item");
            builder.OpenElement(2, "div");
            builder.AddAttribute(3, "class", GetColumnListCheckClass(hasLabel, isDisabled));
            builder.OpenElement(4, "input");
            builder.AddAttribute(5, "type", "checkbox");
            builder.AddAttribute(6, "id", inputId);
            builder.AddAttribute(7, "class", isDisabled ? "form-check-input disabled" : "form-check-input");
            builder.AddAttribute(8, "disabled", isDisabled);
            builder.AddAttribute(9, "checked", column.Visible);
            builder.AddAttribute(10, "onclick", new EventCallback<MouseEventArgs>(EventReceiver, onClick));
            builder.SetUpdatesAttributeName("checked");
            builder.CloseElement();
            if (hasLabel)
            {
                builder.OpenElement(11, "label");
                builder.AddAttribute(12, "class", "form-check-label");
                builder.AddAttribute(13, "for", inputId);
                builder.AddContent(14, column.DisplayName);
                builder.CloseElement();
            }
            builder.CloseElement();
            builder.CloseElement();
        }
    };

    private static string GetColumnListCheckClass(bool hasLabel, bool isDisabled) => (hasLabel, isDisabled) switch
    {
        (true, true) => "form-check is-label disabled",
        (true, false) => "form-check is-label",
        (false, true) => "form-check disabled",
        _ => "form-check"
    };

    private Func<Task> CreateColumnListClick(TableColumnState column) => () =>
    {
        if (column.Name == GetOnlyVisibleColumnName() || !_tableColumnStates.Contains(column))
        {
            // 连续点击时，恢复浏览器已切换的勾选状态。
            StateHasChanged();
            return Task.CompletedTask;
        }
        return OnToggleColumnVisible(column, !column.Visible);
    };

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="disposing"></param>
    protected override async ValueTask DisposeAsync(bool disposing)
    {
        if (disposing)
        {
            // 缓存的回调捕获当前组件，行或列可能由外部长期持有。
            _rowEventCache.Clear();
            _headerEvents.Clear();
            _columnListClicks.Clear();

            if (IsDataTableDynamicContext)
            {
                ChangeDetectionCleanTask.UnRegister(this);
            }

            AutoRefreshCancelTokenSource?.Cancel();
            AutoRefreshCancelTokenSource?.Dispose();
            AutoRefreshCancelTokenSource = null;
        }

        await base.DisposeAsync(disposing);
    }
}
