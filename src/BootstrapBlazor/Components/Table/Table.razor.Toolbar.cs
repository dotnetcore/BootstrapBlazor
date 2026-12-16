// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Forms;

namespace BootstrapBlazor.Components;

public partial class Table<TItem>
{
    /// <summary>
    /// <para lang="zh">获得/设置 首次加载是否显示加载骨架屏 默认 false 不显示 使用 <see cref="ShowLoadingInFirstRender" /> 参数值</para>
    /// <para lang="en">Gets or sets Whether to show skeleton when first loading. Default false. Use <see cref="ShowLoadingInFirstRender" /> parameter value</para>
    /// </summary>
    [Parameter]
    public bool ShowSkeleton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 首次加载是否显示加载动画 默认 true 显示 设置 <see cref="ShowSkeleton"/> 值优先级高于此参数，优先显示骨架屏</para>
    /// <para lang="en">Gets or sets Whether to show loading animation when first loading. Default true. The value of <see cref="ShowSkeleton"/> takes precedence over this parameter, showing the skeleton screen first</para>
    /// </summary>
    [Parameter]
    public bool ShowLoadingInFirstRender { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示按钮列 默认为 true</para>
    /// <para lang="en">Gets or sets Whether to show Button Column. Default true</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">本属性设置为 true，<see cref="ShowAddButton"/>、<see cref="ShowEditButton"/>、<see cref="ShowDeleteButton"/> 等按钮设置为 false 可单独控制每个按钮是否显示</para>
    /// <para lang="en">When this property is true, buttons like <see cref="ShowAddButton"/>, <see cref="ShowEditButton"/>, <see cref="ShowDeleteButton"/> set to false can individually control button visibility</para>
    /// </remarks>
    [Parameter]
    public bool ShowDefaultButtons { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示新建按钮 默认为 true 显示</para>
    /// <para lang="en">Gets or sets Whether to show Add Button. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowAddButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示「保存并新增」按钮 默认为 false 仅在 <see cref="EditMode.Popup"/> 弹窗与 <see cref="EditMode.Drawer"/> 抽屉模式下的新建界面中生效</para>
    /// <para lang="en">Gets or sets whether to show the "Save and Add" button. Default false. Only works for the add dialog/drawer in <see cref="EditMode.Popup"/> and <see cref="EditMode.Drawer"/> modes</para>
    /// <para><version>v11.0.1</version></para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">
    ///     <para>开启后新建编辑弹窗/抽屉的 Footer 中会显示「保存并新增」按钮，点击时先保存当前数据，保存成功后保持编辑界面打开并调用 <see cref="OnKeepAddingAsync"/> 创建下一条数据继续录入</para>
    ///     <para>未设置 <see cref="OnKeepAddingAsync"/> 时使用 <see cref="OnAddAsync"/> 创建下一条数据</para>
    /// </para>
    /// <para lang="en">
    ///     <para>When enabled, a "Save and Add" button is shown in the Footer of the add edit dialog/drawer. Clicking it saves the current item, keeps the edit UI open and calls <see cref="OnKeepAddingAsync"/> to create the next item for continuous input</para>
    ///     <para>Use <see cref="OnAddAsync"/> to create the next item when <see cref="OnKeepAddingAsync"/> is not set</para>
    /// </para>
    /// </remarks>
    [Parameter]
    public bool ShowKeepAddingButton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 「保存并新增」按钮文本 默认 null 读取资源文件设置文本</para>
    /// <para lang="en">Gets or sets the "Save and Add" button text. Default null (Read from resource file)</para>
    /// <para><version>v11.0.1</version></para>
    /// </summary>
    [Parameter]
    public string? KeepAddingButtonText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 「保存并新增」按钮图标 默认 null 使用当前主题图标</para>
    /// <para lang="en">Gets or sets the "Save and Add" button icon. Default null (Use current theme icon)</para>
    /// <para><version>v11.0.1</version></para>
    /// </summary>
    [Parameter]
    public string? KeepAddingButtonIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 「保存并新增」按钮颜色 默认 <see cref="Color.Info"/></para>
    /// <para lang="en">Gets or sets the "Save and Add" button color. Default is <see cref="Color.Info"/></para>
    /// <para><version>v11.0.1</version></para>
    /// </summary>
    [Parameter]
    public Color KeepAddingButtonColor { get; set; } = Color.Info;

    /// <summary>
    /// <para lang="zh">获得/设置 连续新增时创建下一个编辑模型的回调方法 参数为刚刚保存成功的模型实例 默认 null 未设置时使用 <see cref="OnAddAsync"/> 创建</para>
    /// <para lang="en">Gets or sets the callback which creates the next edit model when keep adding. The parameter is the model saved just now. Default null, use <see cref="OnAddAsync"/> when it is not set</para>
    /// <para><version>v11.0.1</version></para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">
    ///     <para>仅在 <see cref="ShowKeepAddingButton"/> 为 true 时生效，可基于上一条已保存数据预填下一条数据，例如数量递增、沿用上一次的类别等</para>
    ///     <para>参数为刚刚保存成功的模型实例，如需修改请克隆或者新建实例，避免直接修改该实例以免影响已保存的数据</para>
    ///     <para>回调必须返回非空模型实例，返回 null 时表单内容将被清空</para>
    /// </para>
    /// <para lang="en">
    ///     <para>Only works when <see cref="ShowKeepAddingButton"/> is true. It can prefill the next item from the saved one, such as increasing the count or reusing the previous category</para>
    ///     <para>The parameter is the model saved just now. Please clone it or create a new instance if you want to modify it, in case the saved data is affected</para>
    ///     <para>The callback must return a non-null model, otherwise the form content is cleared</para>
    /// </para>
    /// </remarks>
    [Parameter]
    public Func<TItem, Task<TItem>>? OnKeepAddingAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示编辑按钮 默认为 true 行内是否显示请使用 <see cref="ShowExtendEditButton"/> 与 <see cref="ShowExtendEditButtonCallback" /></para>
    /// <para lang="en">Gets or sets Whether to show Edit Button. Default true. Use <see cref="ShowExtendEditButton"/> and <see cref="ShowExtendEditButtonCallback" /> for in-row display</para>
    /// </summary>
    [Parameter]
    public bool ShowEditButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示删除按钮 默认为 true 行内是否显示请使用 <see cref="ShowExtendDeleteButton"/> 与 <see cref="ShowExtendDeleteButtonCallback" /></para>
    /// <para lang="en">Gets or sets Whether to show Delete Button. Default true. Use <see cref="ShowExtendDeleteButton"/> and <see cref="ShowExtendDeleteButtonCallback" /> for in-row display</para>
    /// </summary>
    [Parameter]
    public bool ShowDeleteButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示导出按钮 默认为 false 不显示</para>
    /// <para lang="en">Gets or sets Whether to show Export Button. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowExportButton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示 Excel 导出按钮 默认为 true 显示</para>
    /// <para lang="en">Gets or sets Whether to show Export Excel Button. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowExportExcelButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示 Csv 导出按钮 默认为 false 显示</para>
    /// <para lang="en">Gets or sets Whether to show Export Csv Button. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowExportCsvButton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示 Pdf 导出按钮 默认为 false 显示</para>
    /// <para lang="en">Gets or sets Whether to show Export Pdf Button. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowExportPdfButton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 导出按钮图标</para>
    /// <para lang="en">Gets or sets Export Button Icon</para>
    /// </summary>
    [Parameter]
    public string? ExportButtonIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内置导出 Csv 按钮图标</para>
    /// <para lang="en">Gets or sets Default Export Csv Button Icon</para>
    /// </summary>
    [Parameter]
    public string? CsvExportIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内置导出 Excel 按钮图标</para>
    /// <para lang="en">Gets or sets Default Export Excel Button Icon</para>
    /// </summary>
    [Parameter]
    public string? ExcelExportIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内置导出 Pdf 按钮图标</para>
    /// <para lang="en">Gets or sets Default Export Pdf Button Icon</para>
    /// </summary>
    [Parameter]
    public string? PdfExportIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 导出数据前是否弹出 Toast 提示框 默认 true</para>
    /// <para lang="en">Gets or sets Whether to show Toast before export. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowToastBeforeExport { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 导出数据后是否弹出 Toast 提示框 默认 true</para>
    /// <para lang="en">Gets or sets Whether to show Toast after export. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowToastAfterExport { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 导出数据前回调方法 默认 null</para>
    /// <para lang="en">Gets or sets Before Export Callback. Default null</para>
    /// </summary>
    [Parameter]
    public Func<Task>? BeforeExportCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 导出数据后回调方法 默认 null</para>
    /// <para lang="en">Gets or sets After Export Callback. Default null</para>
    /// </summary>
    [Parameter]
    public Func<bool, Task>? AfterExportCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 导出按钮下拉菜单模板 默认 null</para>
    /// <para lang="en">Gets or sets Export Button Dropdown Template. Default null</para>
    /// </summary>
    [Parameter]
    public RenderFragment<ITableExportContext<TItem>>? ExportButtonDropdownTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内置导出微软 Csv 按钮文本 默认 null 读取资源文件</para>
    /// <para lang="en">Gets or sets Export Microsoft Csv Button Text. Default null (Read from resource file)</para>
    /// </summary>
    [Parameter]
    public string? ExportCsvDropdownItemText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内置导出微软 Excel 按钮文本 默认 null 读取资源文件</para>
    /// <para lang="en">Gets or sets Export Microsoft Excel Button Text. Default null (Read from resource file)</para>
    /// </summary>
    [Parameter]
    public string? ExportExcelDropdownItemText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 内置导出 Pdf 按钮文本 默认 null 读取资源文件</para>
    /// <para lang="en">Gets or sets Export Pdf Button Text. Default null (Read from resource file)</para>
    /// </summary>
    [Parameter]
    public string? ExportPdfDropdownItemText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示扩展按钮 默认为 false</para>
    /// <para lang="en">Gets or sets Whether to show Extension Button. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowExtendButtons { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否自动收缩工具栏按钮 默认 true</para>
    /// <para lang="en">Gets or sets Whether to auto collapse toolbar buttons. Default true</para>
    /// </summary>
    [Parameter]
    public bool IsAutoCollapsedToolbarButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 工具栏按钮收缩后是否继承原先按钮的颜色样式和中空化 默认 false</para>
    /// <para lang="en">Gets or sets Whether to inherit button style when toolbar buttons collapsed. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowColorWhenToolbarButtonsCollapsed { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 工具栏移动端按钮图标</para>
    /// <para lang="en">Gets or sets Toolbar Mobile Button Icon</para>
    /// </summary>
    [Parameter]
    public string? GearIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 扩展按钮是否在前面 默认 false 在行尾</para>
    /// <para lang="en">Gets or sets Whether extension buttons are in front. Default false (At the end)</para>
    /// </summary>
    [Parameter]
    public bool IsExtendButtonsInRowHeader { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 行内操作列宽度 默认为 130</para>
    /// <para lang="en">Gets or sets Extension Column Width. Default 130</para>
    /// </summary>
    [Parameter]
    public int ExtendButtonColumnWidth { get; set; } = 130;

    /// <summary>
    /// <para lang="zh">获得/设置 行内操作列对齐方式 默认 center</para>
    /// <para lang="en">Gets or sets Extension Column Alignment. Default center</para>
    /// </summary>
    [Parameter]
    public Alignment ExtendButtonColumnAlignment { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示行内扩展编辑按钮 默认 true 显示</para>
    /// <para lang="en">Gets or sets Whether to show inline extension edit button. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowExtendEditButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示行内扩展编辑按钮 默认为 null 未设置时使用 <see cref="ShowExtendEditButton"/> 值</para>
    /// <para lang="en">Gets or sets Whether to show inline extension edit button. Default null. use <see cref="ShowExtendEditButton"/> value if not set</para>
    /// </summary>
    [Parameter]
    public Func<TItem, bool>? ShowExtendEditButtonCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否禁用行内扩展编辑按钮 默认 false 不禁用</para>
    /// <para lang="en">Gets or sets Whether to disable inline extension edit button. Default false</para>
    /// </summary>
    [Parameter]
    public bool DisableExtendEditButton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否禁用行内扩展编辑按钮 默认为 null 未设置时使用 <see cref="DisableExtendEditButton"/> 值</para>
    /// <para lang="en">Gets or sets Whether to disable inline extension edit button. Default null. use <see cref="DisableExtendEditButton"/> value if not set</para>
    /// </summary>
    [Parameter]
    public Func<TItem, bool>? DisableExtendEditButtonCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否禁用行内扩展删除按钮 默认 false 不禁用</para>
    /// <para lang="en">Gets or sets Whether to disable inline extension delete button. Default false</para>
    /// </summary>
    [Parameter]
    public bool DisableExtendDeleteButton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否禁用行内扩展删除按钮 默认为 null 未设置时使用 <see cref="DisableExtendDeleteButton"/> 值</para>
    /// <para lang="en">Gets or sets Whether to disable inline extension delete button. Default null. use <see cref="DisableExtendDeleteButton"/> value if not set</para>
    /// </summary>
    [Parameter]
    public Func<TItem, bool>? DisableExtendDeleteButtonCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示行内扩展编辑按钮 默认为 null 未设置时使用 <see cref="ShowExtendEditButton"/> 值</para>
    /// <para lang="en">Gets or sets Whether to show inline extension edit button. Default null. use <see cref="ShowExtendEditButton"/> value if not set</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请使用 ShowExtendEditButtonCallback 参数. Deprecated, use ShowExtendEditButtonCallback instead.")]
    [ExcludeFromCodeCoverage]
    public Func<TItem, bool>? ShowEditButtonCallback
    {
        get => ShowExtendEditButtonCallback;
        set => ShowExtendEditButtonCallback = value;
    }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示行内扩展删除按钮 默认 true 显示</para>
    /// <para lang="en">Gets or sets Whether to show inline extension delete button. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowExtendDeleteButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示行内扩展删除按钮 默认为 null 未设置时使用 <see cref="ShowExtendDeleteButton"/> 值</para>
    /// <para lang="en">Gets or sets Whether to show inline extension delete button. Default null. use <see cref="ShowExtendDeleteButton"/> value if not set</para>
    /// </summary>
    [Parameter]
    public Func<TItem, bool>? ShowExtendDeleteButtonCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示行内扩展删除按钮 默认为 null 未设置时使用 <see cref="ShowExtendDeleteButton"/> 值</para>
    /// <para lang="en">Gets or sets Whether to show inline extension delete button. Default null. use <see cref="ShowExtendDeleteButton"/> value if not set</para>
    /// </summary>
    [Parameter]
    [Obsolete("已弃用，请使用 ShowExtendDeleteButtonCallback 参数. Deprecated, use ShowExtendDeleteButtonCallback instead.")]
    [ExcludeFromCodeCoverage]
    public Func<TItem, bool>? ShowDeleteButtonCallback
    {
        get => ShowExtendDeleteButtonCallback;
        set => ShowExtendDeleteButtonCallback = value;
    }

    /// <summary>
    /// <para lang="zh">获得/设置 是否固定扩展按钮列 默认为 false 不固定</para>
    /// <para lang="en">Gets or sets Whether to fix Extension Button Column. Default false</para>
    /// </summary>
    [Parameter]
    public bool FixedExtendButtonsColumn { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否固定多选列 默认为 false 不固定</para>
    /// <para lang="en">Gets or sets Whether to fix Multiple Select Column. Default false</para>
    /// </summary>
    [Parameter]
    public bool FixedMultipleColumn { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否固定明细行 Header 列 默认为 false 不固定</para>
    /// <para lang="en">Gets or sets Whether to fix Detail Row Header Column. Default false</para>
    /// </summary>
    [Parameter]
    public bool FixedDetailRowHeaderColumn { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否固定 LineNo 列 默认为 false 不固定</para>
    /// <para lang="en">Gets or sets Whether to fix LineNo Column. Default false</para>
    /// </summary>
    [Parameter]
    public bool FixedLineNoColumn { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示刷新按钮 默认为 true</para>
    /// <para lang="en">Gets or sets Whether to show Refresh Button. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowRefresh { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示视图按钮 默认为 false <see cref="IsExcel"/> 模式下此设置无效</para>
    /// <para lang="en">Gets or sets Whether to show Card View Button. Default false. Not effective in <see cref="IsExcel"/> mode</para>
    /// </summary>
    [Parameter]
    public bool ShowCardView { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示列选择下拉框 默认为 false 不显示 点击下拉框内列控制是否显示后触发 <see cref="OnColumnVisibleChanged"/> 回调方法</para>
    /// <para lang="en">Gets or sets Whether to show Column List Dropdown. Default false. Trigger <see cref="OnColumnVisibleChanged"/> when column visible changed</para>
    /// </summary>
    [Parameter]
    public bool ShowColumnList { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列选择下拉框中是否显示控制功能按钮默认为 false 不显示</para>
    /// <para lang="en">Gets or sets Whether to show control buttons in Column List Dropdown. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowColumnListControls { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 列选择下拉框图标</para>
    /// <para lang="en">Gets or sets Column List Dropdown Icon</para>
    /// </summary>
    [Parameter]
    public string? ColumnListButtonIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 保存、删除失败后是否显示 Toast 提示框 默认为 true 显示</para>
    /// <para lang="en">Gets or sets Whether to show Toast when save or delete failed. Default true</para>
    /// </summary>
    [Parameter]
    public bool ShowToastAfterSaveOrDeleteModel { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示工具栏 默认 false 不显示</para>
    /// <para lang="en">Gets or sets Whether to show toolbar. Default false</para>
    /// </summary>
    [Parameter]
    public bool ShowToolbar { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 表格 Toolbar 工具栏模板</para>
    /// <para lang="en">Gets or sets the table toolbar template, content appears center of toolbar</para>
    /// </summary>
    [Parameter]
    public RenderFragment? ToolbarTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 表格 Toolbar 工具栏左侧按钮模板，模板中内容出现在默认按钮前面</para>
    /// <para lang="en">Gets or sets the table toolbar left-side button template, content appears before the default buttons</para>
    /// </summary>
    [Parameter]
    public RenderFragment? TableToolbarBeforeTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 表格 Toolbar 工具栏左侧按钮模板，模板中内容出现在默认按钮后面</para>
    /// <para lang="en">Gets or sets the table toolbar left-side button template, content appears after the default buttons</para>
    /// </summary>
    [Parameter]
    public RenderFragment? TableToolbarTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 表格 Toolbar 工具栏右侧按钮模板，模板中内容出现在默认按钮前面</para>
    /// <para lang="en">Gets or sets the table toolbar right-side button template, content appears before the default buttons</para>
    /// </summary>
    [Parameter]
    public RenderFragment? TableExtensionToolbarBeforeTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 表格 Toolbar 工具栏右侧按钮模板，模板中内容出现在默认按钮后面</para>
    /// <para lang="en">Gets or sets the table toolbar right-side button template, content appears after the default buttons</para>
    /// </summary>
    [Parameter]
    public RenderFragment? TableExtensionToolbarTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 新建按钮回调方法 用于补充模型字段值</para>
    /// <para lang="en">Gets or sets Add Button Callback. Used to populate model field values</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">有些场景下新建模型有些属性字段默认值需要更改为默认业务值，或者该属性数据库中设置不可为空，新建模型默认值为空时，可通过此回调进行属性值补充更新</para>
    /// <para lang="en">In some scenarios, the default value of some attribute fields of the new model needs to be changed to the default business value, or the attribute cannot be null in the database. When the default value of the new model is null, this callback can be used to update the attribute value</para>
    /// </remarks>
    [Parameter]
    public Func<Task<TItem>>? OnAddAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑按钮回调方法</para>
    /// <para lang="en">Gets or sets Edit Button Callback</para>
    /// </summary>
    [Parameter]
    public Func<TItem, Task>? OnEditAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 保存按钮异步回调方法</para>
    /// <para lang="en">Gets or sets Save Button Async Callback</para>
    /// </summary>
    [Parameter]
    public Func<TItem, ItemChangedType, Task<bool>>? OnSaveAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 删除按钮异步回调方法</para>
    /// <para lang="en">Gets or sets Delete Button Async Callback</para>
    /// </summary>
    [Parameter]
    public Func<IEnumerable<TItem>, Task<bool>>? OnDeleteAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 导出按钮异步回调方法</para>
    /// <para lang="en">Gets or sets Export Button Async Callback</para>
    /// </summary>
    [Parameter]
    public Func<ITableExportDataContext<TItem>, Task<bool>>? OnExportAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 保存弹窗中的保存按钮显示文本 默认为资源文件中的 保存</para>
    /// <para lang="en">Gets or sets Save Button Text in Edit Dialog. Default "Save" in resource file</para>
    /// </summary>
    [Parameter]
    public string? EditDialogSaveButtonText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 保存弹窗中的保存按钮图标 默认 null 使用当前主题图标</para>
    /// <para lang="en">Gets or sets Save Button Icon in Edit Dialog. Default null (Use current theme icon)</para>
    /// </summary>
    [Parameter]
    public string? EditDialogSaveButtonIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 保存弹窗中的关闭按钮显示文本 默认为资源文件中的 关闭</para>
    /// <para lang="en">Gets or sets Close Button Text in Edit Dialog. Default "Close" in resource file</para>
    /// </summary>
    [Parameter]
    public string? EditDialogCloseButtonText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 保存弹窗中的关闭按钮图标 默认 null 使用当前主题图标</para>
    /// <para lang="en">Gets or sets Close Button Icon in Edit Dialog. Default null (Use current theme icon)</para>
    /// </summary>
    [Parameter]
    public string? EditDialogCloseButtonIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 导出数据弹窗 Title 默认为资源文件 导出数据</para>
    /// <para lang="en">Gets or sets Export Dialog Title. Default "Export Data" in resource file</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? ExportToastTitle { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 导出数据提示内容 默认为资源文件</para>
    /// <para lang="en">Gets or sets Export Toast Content. Default in resource file</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? ExportToastContent { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 正在导出数据提示内容 默认为资源文件</para>
    /// <para lang="en">Gets or sets Export In Progress Toast Content. Default in resource file</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public string? ExportToastInProgressContent { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑弹窗配置类扩展回调方法 新建/编辑弹窗弹出前回调此方法用于设置弹窗配置信息</para>
    /// <para lang="en">Gets or sets Edit Dialog Option Callback. Called before showing Add/Edit Dialog to configure options</para>
    /// </summary>
    [Parameter]
    public Action<ITableEditDialogOption<TItem>>? BeforeShowEditDialogCallback { get; set; }

    /// <summary>
    /// <para lang="zh">ToastService 服务实例</para>
    /// <para lang="en">ToastService Instance</para>
    /// </summary>
    [Inject]
    [NotNull]
    protected ToastService? Toast { get; set; }

    /// <summary>
    /// <para lang="zh">DialogService 服务实例</para>
    /// <para lang="en">DialogService Instance</para>
    /// </summary>
    [Inject]
    [NotNull]
    protected DialogService? DialogService { get; set; }

    /// <summary>
    /// <para lang="zh">DrawerService 服务实例</para>
    /// <para lang="en">DrawerService Instance</para>
    /// </summary>
    [Inject]
    [NotNull]
    protected DrawerService? DrawerService { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 抽屉打开之前回调方法 用于设置 <see cref="DrawerOption"/> 抽屉配置信息</para>
    /// <para lang="en">Gets or sets Before Show Drawer Callback. Used to configure <see cref="DrawerOption"/></para>
    /// </summary>
    [Parameter]
    public Func<DrawerOption, Task>? OnBeforeShowDrawer { get; set; }

    [Inject]
    [NotNull]
    private ITableExport? TableExport { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 各列是否显示状态集合</para>
    /// <para lang="en">Gets or sets Columns Visibility Status Collection</para>
    /// </summary>
    private List<TableColumnState> _tableColumnStates => _tableColumnStateCache.Columns;

    private List<ITableColumn> _visibleColumnsCache = [];

    /// <summary>
    /// <para lang="zh">获得当前可见列集合</para>
    /// <para lang="en">Get Visible Columns Collection</para>
    /// </summary>
    public List<ITableColumn> GetVisibleColumns() => _visibleColumnsCache;

    private bool GetColumnsListState(TableColumnState item)
    {
        var items = _tableColumnStates.Where(i => i.Visible).Select(a => a.Name).ToHashSet();
        return items.Contains(item.Name) && items.Count == 1;
    }

    private bool ShowAddForm { get; set; }

    private bool EditInCell { get; set; }

    private bool AddInCell { get; set; }

    private bool InCellMode => AddInCell || EditInCell;

    /// <summary>
    /// <para lang="zh">获得 InCell 模式下的 ValidateForm 实例</para>
    /// <para lang="en">Get ValidateForm Instance in InCell Mode</para>
    /// </summary>
    private ValidateForm _inCellValidateForm = default!;

    /// <summary>
    /// <para lang="zh">新建按钮方法</para>
    /// <para lang="en">Add Button Method</para>
    /// </summary>
    public async Task AddAsync()
    {
        await ToggleLoading(true);
        try
        {
            if (DynamicContext != null)
            {
                // <para lang="zh">数据源为 DataTable 新建后重建行与列</para>
                // <para lang="en">Data source is DataTable, rebuild rows and columns after adding</para>
                await DynamicContext.AddAsync(SelectedRows.OfType<IDynamicObject>());

                // 重新查询数据
                await QueryAsync(false);

                if (!IsKeepSelectedRowAfterAdd)
                {
                    SelectedRows.Clear();
                    await OnSelectedRowsChanged();
                }
            }
            else if (IsExcel)
            {
                await InternalOnAddAsync();
                await QueryAsync(false);
                await OnSelectedRowsChanged();
            }
            else
            {
                await InternalOnAddAsync();
                EditModalTitleString = AddModalTitle;
                if (EditMode == EditMode.Popup)
                {
                    await ShowEditDialog(ItemChangedType.Add);
                }
                else if (EditMode == EditMode.EditForm)
                {
                    ShowAddForm = true;
                    ShowEditForm = false;
                }
                else if (EditMode == EditMode.InCell)
                {
                    AddInCell = true;
                    EditInCell = false;
                    SelectedRows.Add(EditModel);
                }
                else if (EditMode == EditMode.Drawer)
                {
                    await ShowEditDrawer(ItemChangedType.Add);
                }
                await OnSelectedRowsChanged();
            }
        }
        finally
        {
            await ToggleLoading(false);
        }
    }

    private bool ShowEditForm { get; set; }

    /// <summary>
    /// <para lang="zh">编辑按钮方法</para>
    /// <para lang="en">Edit Button Method</para>
    /// </summary>
    public async Task EditAsync()
    {
        if (SelectedRows.Count == 1)
        {
            if (ProhibitEdit())
            {
                await ShowToastAsync(EditButtonToastTitle, EditButtonToastReadonlyContent);
            }
            else
            {
                await ToggleLoading(true);
                try
                {
                    // 复制对象给编辑模型
                    EditModel = GetEditModel(SelectedRows[0]);
                    if (OnEditAsync != null)
                    {
                        await OnEditAsync(EditModel);
                    }
                    else
                    {
                        var d = DataService ?? InjectDataService;
                        if (d is IEntityFrameworkCoreDataService ef)
                        {
                            await ef.EditAsync(EditModel);
                        }
                    }
                    EditModalTitleString = EditModalTitle;

                    if (EditMode == EditMode.Popup)
                    {
                        await ShowEditDialog(ItemChangedType.Update);
                    }
                    else if (EditMode == EditMode.EditForm)
                    {
                        ShowEditForm = true;
                        ShowAddForm = false;
                        StateHasChanged();
                    }
                    else if (EditMode == EditMode.InCell)
                    {
                        AddInCell = false;
                        EditInCell = true;
                        StateHasChanged();
                    }
                    else if (EditMode == EditMode.Drawer)
                    {
                        await ShowEditDrawer(ItemChangedType.Update);
                    }
                }
                finally
                {
                    await ToggleLoading(false);
                }
            }
        }
        else
        {
            var content = SelectedRows.Count == 0 ? EditButtonToastNotSelectContent : EditButtonToastMoreSelectContent;
            await ShowToastAsync(EditButtonToastTitle, content);
        }
    }

    private TItem GetEditModel(TItem item) => IsTracking ? item : Utility.Clone(item);

    private async Task ShowToastAsync(string title, string content, ToastCategory category = ToastCategory.Information)
    {
        var option = GetToastOption(title);
        option.Category = category;
        option.Content = content;
        await Toast.Show(option);
    }

    private async Task ShowDeleteToastAsync(string title, string content, ToastCategory category = ToastCategory.Information)
    {
        var option = GetToastOption(title);
        option.Category = category;
        option.Content = string.Format(content, Math.Ceiling(option.Delay / 1000.0));
        await Toast.Show(option);
    }

    /// <summary>
    /// <para lang="zh">取消保存方法</para>
    /// <para lang="en">Cancel Save Method</para>
    /// </summary>
    protected async Task CancelSave()
    {
        if (EditMode == EditMode.EditForm)
        {
            ShowAddForm = false;
            ShowEditForm = false;
        }
        else if (EditMode == EditMode.InCell)
        {
            SelectedRows.Clear();
            AddInCell = false;
            EditInCell = false;
        }

        if (OnAfterCancelSaveAsync != null)
        {
            await OnAfterCancelSaveAsync();
        }
    }

    /// <summary>
    /// <para lang="zh">保存数据方法</para>
    /// <para lang="en">Save Data Method</para>
    /// </summary>
    /// <param name="context"></param>
    /// <param name="changedType"></param>
    protected async Task<bool> SaveModelAsync(EditContext context, ItemChangedType changedType)
    {
        bool valid;
        if (DynamicContext != null)
        {
            await DynamicContext.SetValue(context.Model);
            _rowsCache = null;
            valid = true;
        }
        else
        {
            valid = await InternalOnSaveAsync((TItem)context.Model, changedType);
        }

        // <para lang="zh">回调外部自定义方法</para>
        // <para lang="en">Callback external custom method</para>
        if (OnAfterSaveAsync != null)
        {
            await OnAfterSaveAsync((TItem)context.Model);
        }
        if (OnAfterModifyAsync != null)
        {
            await OnAfterModifyAsync();
        }
        if (ShowToastAfterSaveOrDeleteModel)
        {
            var option = GetToastOption(SaveButtonToastTitle);
            option.Category = valid ? ToastCategory.Success : ToastCategory.Error;
            option.Content = string.Format(SaveButtonToastResultContent, valid ? SuccessText : FailText, Math.Ceiling(option.Delay / 1000.0));
            await Toast.Show(option);
        }
        return valid;
    }

    /// <summary>
    /// <para lang="zh">保存数据</para>
    /// <para lang="en">Save Data</para>
    /// </summary>
    /// <param name="context"></param>
    /// <param name="changedType"></param>
    protected async Task SaveAsync(EditContext context, ItemChangedType changedType)
    {
        await ToggleLoading(true);
        try
        {
            if (await SaveModelAsync(context, changedType))
            {
                if (EditMode == EditMode.EditForm)
                {
                    ShowEditForm = false;
                    if (ShowAddForm)
                    {
                        ShowAddForm = false;
                        if (IsTracking)
                        {
                            var index = InsertRowMode == InsertRowMode.First ? 0 : Rows.Count;
                            Rows.Insert(index, EditModel);
                            await InvokeItemsChanged();
                        }
                        else
                        {
                            await QueryAsync();
                        }
                    }

                    // TODO: 如果有双绑时（bind-SelectedRow）其实这里不需要手动更新，多刷新一次
                    StateHasChanged();
                }
                else if (EditMode == EditMode.InCell)
                {
                    EditInCell = false;
                    AddInCell = false;

                    // 通过 EditModel 恢复 编辑数据
                    if (changedType == ItemChangedType.Add)
                    {
                        var index = InsertRowMode == InsertRowMode.First ? 0 : Rows.Count;
                        Rows.Insert(index, EditModel);
                    }
                    else
                    {
                        var index = Rows.IndexOf(SelectedRows[0]);
                        Rows.RemoveAt(index);
                        Rows.Insert(index, EditModel);
                    }
                    SelectedRows.Clear();
                    if (ItemsChanged.HasDelegate)
                    {
                        await ItemsChanged.InvokeAsync(Rows);
                    }
                    else
                    {
                        await QueryAsync();
                    }
                }
            }
        }
        finally
        {
            await ToggleLoading(false);
        }
    }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑框的大小 默认值 <see cref="Size.ExtraExtraLarge"/></para>
    /// <para lang="en">Gets or sets the Edit Dialog Size. Default is <see cref="Size.ExtraExtraLarge"/></para>
    /// </summary>
    [Parameter]
    public Size EditDialogSize { get; set; } = Size.ExtraExtraLarge;

    /// <summary>
    /// <para lang="zh">获得/设置 编辑框是否可以拖拽 默认 false 不可以拖拽，参数 <see cref="EditDialogShowMaximizeButton"/> 值为 false 时此参数才生效</para>
    /// <para lang="en">Gets or sets Whether to drag the edit dialog. Default false. This parameter takes effect only when <see cref="EditDialogShowMaximizeButton"/> is false</para>
    /// </summary>
    [Parameter]
    public bool EditDialogIsDraggable { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑框 FullScreenSize 参数 默认 none</para>
    /// <para lang="en">Gets or sets Edit Dialog FullScreenSize Parameter. Default none</para>
    /// </summary>
    [Parameter]
    public FullScreenSize EditDialogFullScreenSize { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑框是否显示最大化按钮 默认 true 显示，此时 <see cref="EditDialogIsDraggable"/> 参数无效</para>
    /// <para lang="en">Gets or sets Whether to show maximize button on edit dialog. Default true. When true, <see cref="EditDialogIsDraggable"/> parameter is invalid</para>
    /// </summary>
    [Parameter]
    public bool EditDialogShowMaximizeButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 未分组编辑项布局位置 默认 false 在尾部</para>
    /// <para lang="en">Gets or sets Layout position of ungrouped edit items. Default false (At the end)</para>
    /// </summary>
    [Parameter]
    public bool ShowUnsetGroupItemsOnTop { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 弹窗 Footer</para>
    /// <para lang="en">Gets or sets Dialog Footer</para>
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? EditFooterTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑弹窗关闭前回调方法</para>
    /// <para lang="en">Gets or sets Before Close Edit Dialog Callback</para>
    /// </summary>
    [Parameter]
    public Func<TItem, bool, Task>? EditDialogCloseAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 编辑弹窗 Dialog, 可避免弹窗中 Table 再次弹窗时隐藏原表格问题</para>
    /// <para lang="en">Gets or sets Edit Dialog. To avoid hiding the original table when the table popup again in the popup window</para>
    /// </summary>
    [Parameter]
    public Dialog? EditDialog { get; set; }

    private async Task AddItem(EditContext context)
    {
        var index = InsertRowMode == InsertRowMode.First ? 0 : Rows.Count;
        Rows.Insert(index, (TItem)context.Model);
        await UpdateRow();
    }

    private async Task EditItem(EditContext context)
    {
        var entity = Rows.FirstOrDefault(i => this.Equals<TItem>(i, (TItem)context.Model));
        if (entity != null)
        {
            var index = Rows.IndexOf(entity);
            Rows.RemoveAt(index);
            Rows.Insert(index, (TItem)context.Model);
            await UpdateRow();
        }
    }

    private async Task UpdateRow()
    {
        if (ItemsChanged.HasDelegate)
        {
            await InvokeItemsChanged();
        }
        else
        {
            Items = Rows;
        }
    }

    private void AppendOptions(ITableEditDialogOption<TItem> option, ItemChangedType changedType)
    {
        option.ShowLoading = ShowLoading;
        option.Model = EditModel;
        // 模板列不参与编辑，不生成编辑表单项
        // Template columns do not participate in editing and do not generate edit form items
        option.Items = Columns.Where(i => i is not TableTemplateColumn<TItem> && !i.GetIgnore() && !string.IsNullOrEmpty(i.GetFieldName()));
        option.SaveButtonIcon = EditDialogSaveButtonIcon;
        option.SaveButtonText = EditDialogSaveButtonText;
        option.CloseButtonIcon = EditDialogCloseButtonIcon;
        option.CloseButtonText = EditDialogCloseButtonText;
        option.DialogBodyTemplate = EditTemplate;
        option.RowType = EditDialogRowType;
        option.ItemsPerRow = EditDialogItemsPerRow;
        option.LabelAlign = EditDialogLabelAlign;
        option.ItemChangedType = changedType;
        option.ShowUnsetGroupItemsOnTop = ShowUnsetGroupItemsOnTop;
        option.DisableAutoSubmitFormByEnter = DisableAutoSubmitFormByEnter;
        option.IsTracking = IsTracking;
        option.LabelWidth = EditDialogLabelWidth;
        option.DialogFooterTemplate = EditFooterTemplate;

        BeforeShowEditDialogCallback?.Invoke(option);
    }

    /// <summary>
    /// <para lang="zh">弹出编辑对话框方法</para>
    /// <para lang="en">Show Edit Dialog Method</para>
    /// </summary>
    protected async Task ShowEditDialog(ItemChangedType changedType)
    {
        var saved = false;

        // 用于判断是否未保存数据直接点击关闭取消数据保存操作
        var triggerFromSave = false;
        var option = new EditDialogOption<TItem>()
        {
            Class = "modal-dialog-table",
            IsScrolling = ScrollingDialogContent,
            IsKeyboard = IsKeyboard,
            Title = EditModalTitleString,
            Size = EditDialogSize,
            IsDraggable = EditDialogIsDraggable,
            ShowMaximizeButton = EditDialogShowMaximizeButton,
            FullScreenSize = EditDialogFullScreenSize,
            ShowConfirmCloseSwal = ShowCloseConfirm,
            CloseConfirmTitle = CloseConfirmTitle,
            CloseConfirmContent = CloseConfirmContent,
            OnCloseAsync = async () =>
            {
                if (triggerFromSave == false && OnAfterCancelSaveAsync != null)
                {
                    await OnAfterCancelSaveAsync();
                }
                await OnCloseEditDialogCallbackAsync(saved);
            },
            OnEditAsync = async context =>
            {
                saved = await OnSaveEditCallbackAsync(context, changedType);

                // 已保存数据
                triggerFromSave = saved;
                return saved;
            }
        };
        AppendOptions(option, changedType);

        AppendKeepAddingOptions(option, changedType, () =>
        {
            saved = false;
            triggerFromSave = false;
        });
        await DialogService.ShowEditDialog(option, EditDialog);
    }

    /// <summary>
    /// <para lang="zh">追加「保存并新增」相关配置 仅在新建弹窗/抽屉中生效</para>
    /// <para lang="en">Appends the "Save and Add" related options. Only works for the add dialog/drawer</para>
    /// </summary>
    /// <param name="option">
    ///   <para lang="zh">编辑配置类实例</para>
    ///   <para lang="en">Edit option instance</para>
    /// </param>
    /// <param name="changedType">
    ///   <para lang="zh">编辑类型</para>
    ///   <para lang="en">Item changed type</para>
    /// </param>
    /// <param name="notifyKeepAdding">
    ///   <para lang="zh">创建下一条数据之前的回调方法 用于复位是否已保存标记</para>
    ///   <para lang="en">Callback invoked before the next item is created, used to reset the saved flag</para>
    /// </param>
    private void AppendKeepAddingOptions(ITableEditDialogOption<TItem> option, ItemChangedType changedType, Action notifyKeepAdding)
    {
        option.ShowKeepAddingButton = ShowKeepAddingButton && changedType == ItemChangedType.Add;
        if (option.ShowKeepAddingButton)
        {
            option.KeepAddingButtonText = KeepAddingButtonText;
            option.KeepAddingButtonIcon = KeepAddingButtonIcon;
            option.KeepAddingButtonColor = KeepAddingButtonColor;
            option.OnKeepAddingAsync = async lastModel =>
            {
                notifyKeepAdding();
                return await CreateNextEditModelAsync(lastModel);
            };
        }
    }

    /// <summary>
    /// <para lang="zh">连续新增时创建下一条编辑模型 未设置 <see cref="OnKeepAddingAsync"/> 时回退使用 <see cref="OnAddAsync"/> 回调创建</para>
    /// <para lang="en">Creates the next edit model for keep adding. Falls back to the <see cref="OnAddAsync"/> callback when <see cref="OnKeepAddingAsync"/> is not set</para>
    /// </summary>
    /// <param name="lastModel">上一条已保存成功的模型实例</param>
    private async Task<TItem> CreateNextEditModelAsync(TItem lastModel)
    {
        var model = default(TItem);
        if (OnKeepAddingAsync != null)
        {
            SelectedRows.Clear();
            model = await OnKeepAddingAsync(lastModel);
        }
        else
        {
            await InternalOnAddAsync();
            model = EditModel ?? throw new InvalidOperationException($"{nameof(OnAddAsync)} must return a non-null model.");
        }

        await OnSelectedRowsChanged();
        return model;
    }

    /// <summary>
    /// <para lang="zh">弹出编辑抽屉方法</para>
    /// <para lang="en">Show Edit Drawer Method</para>
    /// </summary>
    protected async Task ShowEditDrawer(ItemChangedType changedType)
    {
        var saved = false;
        var editOption = new TableEditDrawerOption<TItem>()
        {
            ShowConfirmCloseSwal = ShowCloseConfirm,
            CloseConfirmTitle = CloseConfirmTitle,
            CloseConfirmContent = CloseConfirmContent,
            OnCloseAsync = async () =>
            {
                if (OnAfterCancelSaveAsync != null)
                {
                    await OnAfterCancelSaveAsync();
                }
                await OnCloseEditDialogCallbackAsync(saved);
            },
            OnEditAsync = async context =>
            {
                saved = await OnSaveEditCallbackAsync(context, changedType);
                return saved;
            }
        };
        AppendOptions(editOption, changedType);

        AppendKeepAddingOptions(editOption, changedType, () => saved = false);

        var option = new DrawerOption()
        {
            Class = "drawer-table-edit",
            Placement = Placement.Right,
            AllowResize = true,
            IsBackdrop = true,
            Width = "600px"
        };
        if (OnBeforeShowDrawer != null)
        {
            await OnBeforeShowDrawer(option);
        }
        await DrawerService.ShowEditDrawer(editOption, option);
    }

    private async Task OnCloseEditDialogCallbackAsync(bool saved)
    {
        if (EditDialogCloseAsync != null)
        {
            await EditDialogCloseAsync(EditModel, saved);
        }

        if (!saved)
        {
            var dataService = DataService ?? InjectDataService;
            if (dataService is IEntityFrameworkCoreDataService ef)
            {
                // EFCore
                await ToggleLoading(true);
                try
                {
                    await ef.CancelAsync();
                }
                finally
                {
                    await ToggleLoading(false);
                }
            }
        }
    }

    private async Task<bool> OnSaveEditCallbackAsync(EditContext context, ItemChangedType changedType)
    {
        bool saved;
        await ToggleLoading(true);
        try
        {
            if (IsTracking)
            {
                saved = true;
                if (changedType == ItemChangedType.Add)
                {
                    var index = InsertRowMode == InsertRowMode.First ? 0 : Rows.Count;
                    Rows.Insert(index, EditModel);
                }
                await InvokeItemsChanged();
            }
            else
            {
                saved = await SaveModelAsync(context, changedType);
                if (saved)
                {
                    if (Items != null)
                    {
                        if (changedType == ItemChangedType.Add)
                        {
                            await AddItem(context);
                        }
                        else if (changedType == ItemChangedType.Update)
                        {
                            await EditItem(context);
                        }
                    }
                    else
                    {
                        await QueryAsync();
                    }
                }
            }
        }
        finally
        {
            await ToggleLoading(false);
        }
        return saved;
    }

    /// <summary>
    /// <para lang="zh">确认删除按钮方法</para>
    /// <para lang="en">Confirm Delete Button Method</para>
    /// </summary>
    protected async Task<bool> ConfirmDelete()
    {
        var ret = false;
        if (SelectedRows.Count == 0)
        {
            await ShowDeleteToastAsync(DeleteButtonToastTitle, DeleteButtonToastContent);
        }
        else if (ProhibitDelete())
        {
            await ShowDeleteToastAsync(DeleteButtonToastTitle, DeleteButtonToastCanNotDeleteContent);
        }
        else
        {
            ret = true;
        }
        return ret;
    }

    private bool ProhibitEdit() => (ShowExtendEditButtonCallback != null && !ShowExtendEditButtonCallback(SelectedRows[0]))
            || (DisableExtendEditButtonCallback != null && DisableExtendEditButtonCallback(SelectedRows[0]))
            || DisableExtendEditButton;

    private bool ProhibitDelete() => (ShowExtendDeleteButtonCallback != null && SelectedRows.Any(i => !ShowExtendDeleteButtonCallback(i)))
            || (DisableExtendDeleteButtonCallback != null && SelectedRows.Any(x => DisableExtendDeleteButtonCallback(x)))
            || DisableExtendDeleteButton;

    /// <summary>
    /// <para lang="zh">删除数据方法</para>
    /// <para lang="en">Delete Data Method</para>
    /// </summary>
    protected async Task DeleteAsync()
    {
        await ToggleLoading(true);
        try
        {
            if (DynamicContext != null)
            {
                await DynamicContext.DeleteAsync(SelectedRows.OfType<IDynamicObject>());

                // 触发删除回调方法
                await TriggerDeleteCallback();

                // 重新查询数据
                await QueryAsync(SelectedRowsChanged.HasDelegate);

                SelectedRows.Clear();
                await OnSelectedRowsChanged();
            }
            else if (IsExcel)
            {
                await InternalOnDeleteAsync();

                // 触发删除回调方法
                await TriggerDeleteCallback();

                await QueryAsync();
            }
            else
            {
                var ret = await DeleteItemsAsync();

                if (ShowToastAfterSaveOrDeleteModel)
                {
                    var option = GetToastOption(DeleteButtonToastTitle);
                    option.Category = ret ? ToastCategory.Success : ToastCategory.Error;
                    option.Content = string.Format(DeleteButtonToastResultContent, ret ? SuccessText : FailText, Math.Ceiling(option.Delay / 1000.0));
                    await Toast.Show(option);
                }
            }
        }
        finally
        {
            await ToggleLoading(false);
        }

        async Task<bool> DeleteItemsAsync()
        {
            var ret = await InternalOnDeleteAsync();
            if (ret)
            {
                if (Items != null)
                {
                    SelectedRows.ForEach(i => Rows.Remove(i));
                    if (ItemsChanged.HasDelegate)
                    {
                        await InvokeItemsChanged();
                    }
                }
                else
                {
                    if (IsPagination)
                    {
                        // https://gitee.com/LongbowEnterprise/BootstrapBlazor/issues/I1UJSL
                        PageIndex = GetSafePageIndex();
                        var items = PageItemsSource.Where(item => item >= (TotalCount - SelectedRows.Count)).ToList();
                        if (items.Count > 0)
                        {
                            _pageItems = Math.Min(_pageItems, items.Min());
                        }
                    }
                }

                // 触发删除回调方法
                await TriggerDeleteCallback();

                // 清空选中行
                SelectedRows.Clear();
                await QueryAsync();
            }
            return ret;
        }
    }

    private async Task TriggerDeleteCallback()
    {
        if (OnAfterDeleteAsync != null)
        {
            await OnAfterDeleteAsync(SelectedRows);
        }
        if (OnAfterModifyAsync != null)
        {
            await OnAfterModifyAsync();
        }
    }

    private void ResetDynamicContext()
    {
        if (DynamicContext != null)
        {
            AutoGenerateColumns = false;

            var cols = DynamicContext.GetColumns();
            Columns.Clear();
            Columns.AddRange(cols.OrderFunc());

            FirstFixedColumnCache.Clear();
            LastFixedColumnCache.Clear();

            var queryOption = BuildQueryPageOptions();
            QueryDynamicItems(queryOption, DynamicContext);
        }
    }

    private void QueryDynamicItems(QueryPageOptions queryOption, IDynamicObjectContext? context, bool isAutoQuery = true)
    {
        if (isAutoQuery)
        {
            _rowsCache = null;
            if (context != null)
            {
                var items = context.GetItems();
                if (context.OnFilterCallback != null)
                {
                    items = context.OnFilterCallback(queryOption, items);
                }
                if (IsPagination)
                {
                    TotalCount = items.Count();
                    PageCount = (int)Math.Ceiling(TotalCount * 1.0 / Math.Max(1, _pageItems));
                    PageIndex = GetSafePageIndex();
                    items = items.Skip((PageIndex - 1) * _pageItems).Take(_pageItems);
                }
                QueryItems = items.Cast<TItem>().ToList();

                ResetSelectedRows(QueryItems);
            }
        }
    }

    private int GetSafePageIndex() => Math.Max(1, Math.Min(PageIndex, (int)Math.Ceiling((TotalCount - SelectedRows.Count) * 1.0 / _pageItems)));

    private async Task ExecuteExportAsync(Func<Task<bool>> callback)
    {
        if (BeforeExportCallback != null)
        {
            await BeforeExportCallback();
        }
        else if (ShowToastBeforeExport)
        {
            var option = GetToastOption(ExportToastTitle);
            option.Category = ToastCategory.Information;
            option.Content = string.Format(ExportToastInProgressContent, Math.Ceiling(option.Delay / 1000.0));
            await Toast.Show(option);
        }

        var ret = await callback();

        if (AfterExportCallback != null)
        {
            await AfterExportCallback(ret);
        }
        else if (ShowToastAfterExport)
        {
            var option = GetToastOption(ExportToastTitle);
            option.Category = ret ? ToastCategory.Success : ToastCategory.Error;
            option.Content = string.Format(ExportToastContent, ret ? SuccessText : FailText, Math.Ceiling(option.Delay / 1000.0));
            await Toast.Show(option);
        }
    }

    private ToastOption GetToastOption(string title)
    {
        var option = new ToastOption()
        {
            Title = title,
        };
        if (Options.CurrentValue.ToastDelay > 0)
        {
            option.Delay = Options.CurrentValue.ToastDelay;
        }
        return option;
    }

    private Task ExportAsync() => ExecuteExportAsync(() => OnExportAsync != null
        ? OnExportAsync(new TableExportDataContext<TItem>(TableExportType.Unknown, Rows, GetExportColumns(), BuildQueryPageOptions()))
        : TableExport.ExportAsync(Rows, GetExportColumns()));

    private Task ExportCsvAsync() => ExecuteExportAsync(() => OnExportAsync != null
        ? OnExportAsync(new TableExportDataContext<TItem>(TableExportType.Csv, Rows, GetExportColumns(), BuildQueryPageOptions()))
        : TableExport.ExportCsvAsync(Rows, GetExportColumns()));

    private Task ExportPdfAsync() => ExecuteExportAsync(() => OnExportAsync != null
        ? OnExportAsync(new TableExportDataContext<TItem>(TableExportType.Pdf, Rows, GetExportColumns(), BuildQueryPageOptions()))
        : TableExport.ExportPdfAsync(Rows, GetExportColumns()));

    private Task ExportExcelAsync() => ExecuteExportAsync(() => OnExportAsync != null
        ? OnExportAsync(new TableExportDataContext<TItem>(TableExportType.Excel, Rows, GetExportColumns(), BuildQueryPageOptions()))
        : TableExport.ExportExcelAsync(Rows, GetExportColumns()));

    /// <summary>
    /// <para lang="zh">获得 the export column 集合</para>
    /// <para lang="en">Gets the export column collection</para>
    /// </summary>
    public List<ITableColumn> GetExportColumns() => [.. GetVisibleColumns().Where(i => i.IgnoreWhenExport is not true)];

    /// <summary>
    /// <para lang="zh">获取当前 Table 选中的所有行数据</para>
    /// <para lang="en">Get user selected rows</para>
    /// </summary>
    protected IEnumerable<TItem> GetSelectedRows() => SelectedRows;

    /// <summary>
    /// <para lang="zh">是否显示行内编辑按钮</para>
    /// <para lang="en">Whether to show inline edit button</para>
    /// </summary>
    protected bool GetShowExtendEditButton(TItem item) => ShowExtendEditButtonCallback?.Invoke(item) ?? ShowExtendEditButton;

    /// <summary>
    /// <para lang="zh">是否显示行内删除按钮</para>
    /// <para lang="en">Whether to show inline delete button</para>
    /// </summary>
    protected bool GetShowExtendDeleteButton(TItem item) => ShowExtendDeleteButtonCallback?.Invoke(item) ?? ShowExtendDeleteButton;
}
