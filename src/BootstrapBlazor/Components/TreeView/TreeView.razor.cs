// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Web.Virtualization;
using Microsoft.Extensions.Localization;

namespace BootstrapBlazor.Components;

/// <summary>
/// <para lang="zh">Tree 组件</para>
/// <para lang="en">Tree Component</para>
/// </summary>
[CascadingTypeParameter(nameof(TItem))]
public partial class TreeView<TItem> : IModelEqualityComparer<TItem>
{
    private string? ClassString => CssBuilder.Default("tree-view")
        .AddClassFromAttributes(AdditionalAttributes)
        .Build();

    private string? LoadingClassString => CssBuilder.Default("table-loading")
        .AddClassFromAttributes(AdditionalAttributes)
        .Build();

    private TreeViewItem<TItem>? _activeItem;

    [NotNull]
    private Virtualize<TreeViewItem<TItem>>? _virtualizeElement = default;

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示加载动画，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show the loading animation. Default is false</para>
    /// </summary>
    [Obsolete("已弃用，请删除；Deprecated, please delete")]
    [ExcludeFromCodeCoverage]
    public bool IsReset { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示树视图项的工具栏，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show the toolbar of tree view item. Default is false</para>
    /// </summary>
    [Parameter]
    public bool ShowToolbar { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 确定是否显示树视图项工具栏的回调方法</para>
    /// <para lang="en">Gets or sets the callback method that determines whether to show the toolbar of the tree view item</para>
    /// </summary>
    [Parameter]
    public Func<TreeViewItem<TItem>, Task<bool>>? ShowToolbarCallback { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 整个组件是否被禁用，默认为 false</para>
    /// <para lang="en">Gets or sets whether the entire component is disabled. Default is false</para>
    /// </summary>
    [Parameter]
    public bool IsDisabled { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 组件被禁用时，节点是否可以展开或折叠，默认为 false</para>
    /// <para lang="en">Gets or sets whether nodes can be expanded or collapsed when the component is disabled. Default is false</para>
    /// </summary>
    [Parameter]
    public bool CanExpandWhenDisabled { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 树视图是否具有手风琴行为，默认为 false。虚拟滚动模式不支持手风琴行为</para>
    /// <para lang="en">Gets or sets whether the tree view has accordion behavior. Default is false. Accordion behavior is not supported in virtual scrolling mode</para>
    /// </summary>
    [Parameter]
    public bool IsAccordion { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 点击节点是否展开或折叠其子节点，默认为 false</para>
    /// <para lang="en">Gets or sets whether clicking a node expands or collapses its children. Default is false</para>
    /// </summary>
    [Parameter]
    public bool ClickToggleNode { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 点击节点是否切换其复选框状态，默认为 false。仅在 ShowCheckbox 为 true 时有效</para>
    /// <para lang="en">Gets or sets whether clicking a node toggles its checkbox state. Default is false. Effective when ShowCheckbox is true</para>
    /// </summary>
    [Parameter]
    public bool ClickToggleCheck { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示加载骨架，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show the loading skeleton. Default is false</para>
    /// </summary>
    [Parameter]
    public bool ShowSkeleton { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示搜索栏，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show the search bar. Default is false</para>
    /// </summary>
    [Parameter]
    public bool ShowSearch { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示重置搜索按钮，默认为 true</para>
    /// <para lang="en">Gets or sets whether to show the reset search button. Default is true</para>
    /// </summary>
    [Parameter]
    public bool ShowResetSearchButton { get; set; } = true;

    /// <summary>
    /// <para lang="zh">获得/设置 搜索栏模板，默认为 null</para>
    /// <para lang="en">Gets or sets the search bar template. Default is null</para>
    /// </summary>
    [Parameter]
    public RenderFragment? SearchTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 搜索图标，默认未设置，使用内置主题图标</para>
    /// <para lang="en">Gets or sets the search icon. Default is not set, using the built-in theme icon</para>
    /// </summary>
    [Parameter]
    public string? SearchIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 清除搜索图标，默认未设置，使用内置主题图标</para>
    /// <para lang="en">Gets or sets the clear search icon. Default is not set, using the built-in theme icon</para>
    /// </summary>
    [Parameter]
    public string? ClearSearchIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 搜索回调方法，默认为 null。重置搜索时以 null 作为搜索条件再次调用</para>
    /// <para lang="en">Gets or sets the search callback method. Default is null. It is invoked again with a null search term when the search is reset</para>
    /// </summary>
    /// <remarks>
    /// <para lang="zh">搜索栏可通过 <see cref="ShowSearch"/> 显示，也可调用 <see cref="SearchAsync"/> 触发搜索。回调返回 null 时显示原始数据。匹配节点的勾选状态以 <see cref="Items"/> 为准；<see cref="GetCheckedItems()"/> 仅返回原始数据中的节点。</para>
    /// <para lang="en">Display the search bar with <see cref="ShowSearch"/> or call <see cref="SearchAsync"/> to trigger a search. The original data is displayed when the callback returns null. Matching nodes use the checked state from <see cref="Items"/>; <see cref="GetCheckedItems()"/> only returns nodes from the original data.</para>
    /// </remarks>
    [Parameter]
    public Func<string?, Task<List<TreeViewItem<TItem>>?>>? OnSearchAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 分层数据集合</para>
    /// <para lang="en">Gets or sets the hierarchical data collection</para>
    /// </summary>
    [Parameter]
    [NotNull]
    public List<TreeViewItem<TItem>>? Items { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示复选框，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show checkboxes. Default is false</para>
    /// </summary>
    [Parameter]
    public bool ShowCheckbox { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 最多选中项数</para>
    /// <para lang="en">Gets or sets the maximum number of selected items</para>
    /// </summary>
    [Parameter]
    public int MaxSelectedCount { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 超过最多选中项数时的回调方法</para>
    /// <para lang="en">Gets or sets the callback method when the maximum number of selected items is exceeded</para>
    /// </summary>
    [Parameter]
    public Func<Task>? OnMaxSelectedCountExceed { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否显示图标，默认为 false</para>
    /// <para lang="en">Gets or sets whether to show icons. Default is false</para>
    /// </summary>
    [Parameter]
    public bool ShowIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 树项被点击时的回调方法</para>
    /// <para lang="en">Gets or sets the callback method when a tree item is clicked</para>
    /// </summary>
    [Parameter]
    public Func<TreeViewItem<TItem>, Task>? OnTreeItemClick { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 点击节点前的回调方法</para>
    /// <para lang="en">Gets or sets the callback method before a tree item is clicked</para>
    /// </summary>
    [Parameter]
    public Func<TreeViewItem<TItem>, Task<bool>>? OnBeforeTreeItemClick { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 树项被选中时的回调方法</para>
    /// <para lang="en">Gets or sets the callback method when a tree item is checked</para>
    /// </summary>
    [Parameter]
    public Func<List<TreeViewItem<TItem>>, Task>? OnTreeItemChecked { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 节点展开时获取子数据的回调方法</para>
    /// <para lang="en">Gets or sets the callback method to get child data when a node is expanded</para>
    /// </summary>
    [Parameter]
    public Func<TreeViewItem<TItem>, Task<IEnumerable<TreeViewItem<TItem>>>>? OnExpandNodeAsync { get; set; }

    /// <summary>
    /// <inheritdoc cref="IModelEqualityComparer{TItem}.CustomKeyAttribute"/>
    /// </summary>
    [Parameter]
    public Type CustomKeyAttribute { get; set; } = typeof(KeyAttribute);

    /// <summary>
    /// <inheritdoc cref="IModelEqualityComparer{TItem}.ModelEqualityComparer"/>
    /// </summary>
    [Parameter]
    public Func<TItem, TItem, bool>? ModelEqualityComparer { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 树节点的加载图标</para>
    /// <para lang="en">Gets or sets the loading icon for tree nodes</para>
    /// </summary>
    [Parameter]
    public string? LoadingIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 树节点的图标</para>
    /// <para lang="en">Gets or sets the icon for tree nodes</para>
    /// </summary>
    [Parameter]
    public string? NodeIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 展开状态的树节点图标</para>
    /// <para lang="en">Gets or sets the icon for expanded tree nodes</para>
    /// </summary>
    [Parameter]
    public string? ExpandNodeIcon { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否启用键盘导航，默认为 false。 <para>ArrowLeft 收缩节点</para>
    /// <para>ArrowRight 展开节点</para>
    /// <para>ArrowUp 移动到上一个节点</para>
    /// <para>ArrowDown 移动到下一个节点</para>
    /// <para>Space 选择当前节点</para>
    ///</para>
    /// <para lang="en">Gets or sets whether to enable keyboard navigation. Default is false. <para>ArrowLeft collapses the node</para>
    /// <para>ArrowRight expands the node</para>
    /// <para>ArrowUp moves to the previous node</para>
    /// <para>ArrowDown moves to the next node</para>
    /// <para>Space selects the current node</para>
    ///</para>
    /// </summary>
    [Parameter]
    public bool EnableKeyboard { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否将 active 选中节点自动滚动到可视状态</para>
    /// <para lang="en">Gets or sets whether to automatically scroll the active selected node into the visible state.</para>
    /// </summary>
    [Parameter]
    public bool IsAutoScrollIntoView { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 键盘导航时的滚动至视图选项，默认为 null，使用 { behavior: "smooth", block: "nearest", inline: "start" }</para>
    /// <para lang="en">Gets or sets the scroll into view options for keyboard navigation. Default is null, using { behavior: "smooth", block: "nearest", inline: "start" }</para>
    /// </summary>
    [Parameter]
    public ScrollIntoViewOptions? ScrollIntoViewOptions { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否启用虚拟滚动，默认为 false</para>
    /// <para lang="en">Gets or sets whether to enable virtual scrolling. Default is false</para>
    /// </summary>
    [Parameter]
    public bool IsVirtualize { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 虚拟滚动时的行高，默认为 29f</para>
    /// <para lang="en">Gets or sets the row height for virtual scrolling. Default is 29f</para>
    /// </summary>
    /// <remarks>Effective when <see cref="IsVirtualize"/> is set to true.</remarks>
    [Parameter]
    public float RowHeight { get; set; } = 29f;

    /// <summary>
    /// <para lang="zh">获得/设置 虚拟滚动时的超扫描计数，默认为 10</para>
    /// <para lang="en">Gets or sets the overscan count for virtual scrolling. Default is 10</para>
    /// </summary>
    /// <remarks>Effective when <see cref="IsVirtualize"/> is set to true.</remarks>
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

    /// <summary>
    /// <para lang="zh">获得/设置 工具栏内容模板，默认为 null</para>
    /// <para lang="en">Gets or sets the toolbar content template. Default is null</para>
    /// </summary>
    [Parameter]
    public RenderFragment<TItem>? ToolbarTemplate { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 弹出窗口标题，默认为 null</para>
    /// <para lang="en">Gets or sets the title of the popup-window. Default is null</para>
    /// </summary>
    [Parameter]
    public string? ToolbarEditTitle { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 弹出窗口标签文本，默认为 null</para>
    /// <para lang="en">Gets or sets the title of the popup-window. Default is null</para>
    /// </summary>
    [Parameter]
    public string? ToolbarEditLabelText { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 更新树文本值的回调，默认为 null. 如果返回 true 则更新树文本值，否则不更新</para>
    /// <para lang="en">Gets or sets the update the tree text value callback. Default is null. If return true will update the tree text value, otherwise will not update</para>
    /// </summary>
    [Parameter]
    public Func<TItem, string?, Task<bool>>? OnUpdateCallbackAsync { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 节点状态变化时是否自动更新子节点状态 子节点状态与本节点保持一致，默认为 false</para>
    /// <para lang="en">Gets or sets whether to automatically update child nodes state when the node state changes. Child nodes keep the same state as this node. Default is false</para>
    /// </summary>
    [Parameter]
    public bool AutoCheckChildren { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 节点状态变化时是否自动更新父节点状态 父节点状态由子节点状态派生 全部选中时为选中 全部未选中时为未选中 否则为半选，默认为 false。由 true 更改为 false 时 半选节点将重置为未选中</para>
    /// <para lang="en">Gets or sets whether to automatically update parent nodes state when the node state changes. Parent state is derived from children: checked when all children are checked, unchecked when none are checked, otherwise indeterminate. Default is false. When changed from true to false, indeterminate nodes are reset to unchecked</para>
    /// </summary>
    [Parameter]
    public bool AutoCheckParent { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 <see cref="GetCheckedItems()"/> 方法返回的集合是否包含半选节点，默认为 false</para>
    /// <para lang="en">Gets or sets whether the collection returned by <see cref="GetCheckedItems()"/> includes indeterminate nodes. Default is false</para>
    /// <para><version>v10.10.2</version></para>
    /// </summary>
    [Parameter]
    public bool IsIncludeIndeterminateWhenGetCheckedItems { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 是否允许拖放操作，默认为 false</para>
    /// <para lang="en">Gets or sets a value indicating whether drag-and-drop operations are allowed. Default is false</para>
    /// </summary>
    [Parameter]
    public bool AllowDrag { get; set; }

    /// <summary>
    /// <para lang="zh">获得/设置 拖动标签页结束回调方法</para>
    /// <para lang="en">Gets or sets 拖动标签页结束callback method</para>
    /// </summary>
    [Parameter]
    public Func<TreeViewDragContext<TItem>, Task>? OnDragItemEndAsync { get; set; }

    [Inject]
    [NotNull]
    private IStringLocalizer<TreeView<TItem>>? Localizer { get; set; }

    [Inject]
    [NotNull]
    private IIconTheme? IconTheme { get; set; }

    private string? EnableKeyboardString => EnableKeyboard ? "true" : null;

    [NotNull]
    private string? NotSetOnTreeExpandErrorMessage { get; set; }

    [NotNull]
    private TreeNodeCache<TreeViewItem<TItem>, TItem>? _treeNodeStateCache = null;

    private string? _searchText;
    private bool _shouldRender = true;
    private bool _init;
    private bool _scrollIntoView = false;
    private List<TreeViewItem<TItem>>? _lastItems;
    private bool _lastShowCheckbox;
    private bool _lastAutoCheckParent;
    private bool _lastAutoCheckChildren;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        _treeNodeStateCache = new(this);
        NotSetOnTreeExpandErrorMessage = Localizer[nameof(NotSetOnTreeExpandErrorMessage)];
        ToolbarEditTitle ??= Localizer[nameof(ToolbarEditTitle)];
        ToolbarEditLabelText ??= Localizer[nameof(ToolbarEditLabelText)];
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnParametersSet()
    {
        base.OnParametersSet();

        NodeIcon ??= IconTheme.GetIconByKey(ComponentIcons.TreeViewNodeIcon);
        ExpandNodeIcon ??= IconTheme.GetIconByKey(ComponentIcons.TreeViewExpandNodeIcon);
        SearchIcon ??= IconTheme.GetIconByKey(ComponentIcons.TreeViewSearchIcon);
        ClearSearchIcon ??= IconTheme.GetIconByKey(ComponentIcons.TreeViewResetSearchIcon);
        LoadingIcon ??= IconTheme.GetIconByKey(ComponentIcons.TreeViewLoadingIcon);
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task OnParametersSetAsync()
    {
        _rows = null;
        if (Items != null)
        {
            if (Items.Count > 0)
            {
                _shouldRender = false;
                await CheckExpand(Items);
                _shouldRender = true;

                _rows = null;
            }

            // 仅在数据源引用或级联勾选相关参数变化时重算勾选状态 普通重渲染不重算 防止覆盖用户显式设置的节点状态
            if (ShowCheckbox && (AutoCheckParent || AutoCheckChildren) && IsCheckedParameterChanged())
            {
                _treeNodeStateCache.IsChecked(Items, AutoCheckParent);
            }

            // 关闭 AutoCheckParent 后半选状态失去派生来源 将半选节点重置为未选中
            if (ShowCheckbox && _lastAutoCheckParent && !AutoCheckParent)
            {
                ResetIndeterminateNodes();
            }

            if (_activeItem != null)
            {
                // 查找 Items 与 搜索数据集合
                _activeItem = _treeNodeStateCache.Find(Rows, _activeItem.Value, out _);
            }

            if (_init == false)
            {
                _activeItem ??= Items.FirstOrDefaultActiveItem();
                ExpandParentNodes(_activeItem);
                _init = true;
                _scrollIntoView = true;
            }
        }

        _lastItems = Items;
        _lastShowCheckbox = ShowCheckbox;
        _lastAutoCheckParent = AutoCheckParent;
        _lastAutoCheckChildren = AutoCheckChildren;
    }

    private bool IsCheckedParameterChanged() => !ReferenceEquals(_lastItems, Items)
        || _lastShowCheckbox != ShowCheckbox
        || _lastAutoCheckParent != AutoCheckParent
        || _lastAutoCheckChildren != AutoCheckChildren;

    private void ResetIndeterminateNodes()
    {
        foreach (var node in Items.GetAllItems())
        {
            if (node.CheckedState == CheckboxState.Indeterminate)
            {
                node.CheckedState = CheckboxState.UnChecked;
                _treeNodeStateCache.ToggleCheck(node);
            }
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    /// <param name="firstRender"></param>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (_keyboardArrowUpDownTrigger)
        {
            _scrollIntoView = false;
            _keyboardArrowUpDownTrigger = false;
            await InvokeVoidAsync("scroll", Id, ScrollIntoViewOptions);
        }

        if (!firstRender && AllowDrag)
        {
            await InvokeVoidAsync("resetTreeViewRow", Id);
        }

        if (IsAutoScrollIntoView && _scrollIntoView)
        {
            _scrollIntoView = false;
            await InvokeVoidAsync("scroll", Id, ScrollIntoViewOptions);
        }
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override bool ShouldRender() => _shouldRender;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override Task InvokeInitAsync() => InvokeVoidAsync("init", Id, new
    {
        Invoke = Interop,
        Method = nameof(TriggerKeyDown),
        AllowDrag,
        TriggerDragEnd = nameof(TriggerDragEnd)
    });

    private bool _keyboardArrowUpDownTrigger;

    /// <summary>
    /// <para lang="zh">Client-side user keyboard operation handler method called by JavaScript</para>
    /// <para lang="en">Client-side user keyboard operation handler method called by JavaScript</para>
    /// </summary>
    /// <param name="key"></param>
    [JSInvokable]
    public async ValueTask TriggerKeyDown(string key)
    {
        // Find sibling nodes through ActiveItem
        // If there are no sibling nodes, find the parent node
        if (_activeItem != null)
        {
            if (key == "ArrowUp" || key == "ArrowDown")
            {
                _keyboardArrowUpDownTrigger = true;
                await ActiveTreeViewItem(key, _activeItem);
            }
            else if (key == "ArrowLeft" || key == "ArrowRight")
            {
                await OnToggleNodeAsync(_activeItem);
            }
        }
    }

    /// <summary>
    /// <para lang="zh">Triggers the end of a drag-and-drop operation within the tree view</para>
    /// <para lang="en">Triggers the end of a drag-and-drop operation within the tree view</para>
    /// </summary>
    /// <remarks>This method is invoked via JavaScript interop to signal the completion of a drag-and-drop
    /// action. If a handler is assigned to <see cref="OnDragItemEndAsync"/>, it will be invoked with the drag
    /// context.</remarks>
    /// <param name="originIndex">The zero-based index of the item being dragged from its original position.</param>
    /// <param name="currentIndex">The zero-based index of the item's current position after the drag operation.</param>
    /// <param name="isChildren">A value indicating whether the drag operation involves child items.</param>
    [JSInvokable]
    public async ValueTask TriggerDragEnd(int originIndex, int currentIndex, bool isChildren)
    {
        if (OnDragItemEndAsync != null)
        {
            var context = new TreeViewDragContext<TItem>(
                source: Rows[originIndex],
                target: Rows[currentIndex],
                children: isChildren
            );
            await OnDragItemEndAsync(context);
        }
    }

    /// <summary>
    /// <para lang="zh">Client-side method to query the state of the specified row checkbox, called by JavaScript</para>
    /// <para lang="en">Client-side method to query the state of the specified row checkbox, called by JavaScript</para>
    /// </summary>
    /// <param name="items"></param>
    [JSInvokable]
    public Task<List<CheckboxState>> GetParentsState(List<int> items)
    {
        var rows = Rows;
        var result = items.Select(i =>
        {
            // 客户端回调期间数据源可能已更新 索引越界或无子节点时不重算 返回值数量与请求保持一一对应
            var item = i >= 0 && i < rows.Count ? rows[i] : null;
            if (item == null)
            {
                return CheckboxState.UnChecked;
            }
            if (_searchItems != null || item.Items.Count == 0)
            {
                return item.CheckedState;
            }

            var checkedState = item.Items[0].CheckedState;
            if (item.Items.Any(s => s.CheckedState != checkedState))
            {
                checkedState = CheckboxState.Indeterminate;
            }
            item.CheckedState = checkedState;
            _treeNodeStateCache.ToggleCheck(item);
            return checkedState;
        }).ToList();
        return Task.FromResult(result);
    }

    private static bool IsExpand(TreeViewItem<TItem> item) => item is { IsExpand: true, Items.Count: > 0 };

    private List<TreeViewItem<TItem>> GetItems(TreeViewItem<TItem> item) => item.Parent?.Items ?? GetTreeItems();

    private async Task ActiveTreeViewItem(string key, TreeViewItem<TItem> item)
    {
        var items = GetItems(item);
        var index = items.IndexOf(item);

        if (key == "ArrowUp")
        {
            index--;
            if (index >= 0)
            {
                var currentItem = items[index];
                if (IsExpand(currentItem))
                {
                    await OnClick(currentItem.Items[^1]);
                }
                else
                {
                    await OnClick(currentItem);
                }
            }
            else if (item.Parent != null)
            {
                await OnClick(item.Parent);
            }
        }
        else if (key == "ArrowDown")
        {
            if (IsExpand(item))
            {
                await OnClick(item.Items[0]);
            }
            else
            {
                index++;
                if (index < items.Count)
                {
                    await OnClick(items[index]);
                }
                else if (item.Parent != null)
                {
                    await ActiveParentTreeViewItem(item.Parent);
                }
            }
        }
    }

    private async Task ActiveParentTreeViewItem(TreeViewItem<TItem> item)
    {
        var items = GetItems(item);
        var index = items.IndexOf(item);

        index++;
        if (index < items.Count)
        {
            await OnClick(items[index]);
        }
        else if (item.Parent != null)
        {
            await ActiveParentTreeViewItem(item.Parent);
        }
    }

    private async Task<bool> OnBeforeStateChangedCallback(TreeViewItem<TItem> item, CheckboxState state)
    {
        var ret = true;
        if (MaxSelectedCount > 0)
        {
            if (state == CheckboxState.Checked)
            {
                var items = GetCheckedItems().Where(static i => i.HasChildren == false).ToList();
                var count = items.Count + item.GetAllTreeSubItems().Count();
                ret = count < MaxSelectedCount;
            }

            if (!ret && OnMaxSelectedCountExceed != null)
            {
                await OnMaxSelectedCountExceed();
            }
        }
        return ret;
    }

    async Task CheckExpand(IEnumerable<TreeViewItem<TItem>> nodes)
    {
        foreach (var node in nodes)
        {
            await _treeNodeStateCache.CheckExpandAsync(node, GetChildrenRowAsync);

            if (node.Items.Count > 0)
            {
                await CheckExpand(node.Items);
            }
        }
    }

    private async Task<IEnumerable<IExpandableNode<TItem>>> GetChildrenRowAsync(TreeViewItem<TItem> node)
    {
        if (OnExpandNodeAsync == null)
        {
            throw new InvalidOperationException(NotSetOnTreeExpandErrorMessage);
        }

        await InvokeVoidAsync("toggleLoading", Id, Rows.IndexOf(node), true);
        var ret = await OnExpandNodeAsync(node);
        await InvokeVoidAsync("toggleLoading", Id, Rows.IndexOf(node), false);
        return ret;
    }

    private async Task OnClick(TreeViewItem<TItem> item)
    {
        var confirm = true;
        if (OnBeforeTreeItemClick != null)
        {
            confirm = await OnBeforeTreeItemClick(item);
        }

        if (confirm)
        {
            _activeItem = item;
            if (ClickToggleNode)
            {
                await OnToggleNodeAsync(item);
            }

            if (OnTreeItemClick != null)
            {
                await OnTreeItemClick(item);
            }

            if (ShowCheckbox && ClickToggleCheck)
            {
                var state = ToggleCheckState(item.CheckedState);
                await OnCheckStateChanged(item, state);
            }

            StateHasChanged();
        }
    }

    private async Task OnEnterAsync(string? searchText)
    {
        _searchText = searchText;
        await OnClickSearch();
    }

    private Task OnEscAsync(string? searchText) => OnClickResetSearch();

    private List<TreeViewItem<TItem>>? _searchItems;

    private async Task OnClickSearch()
    {
        var searchItems = OnSearchAsync == null ? null : await OnSearchAsync(_searchText);
        if (searchItems == null && _searchItems != null && Items != null)
        {
            await CheckExpand(Items);
        }
        _searchItems = searchItems;
        _rows = null;
        if (_activeItem != null)
        {
            var item = Rows.FirstOrDefault(i => Equals(i.Value, _activeItem.Value));
            if (item != null)
            {
                SetActiveItem(item);
                return;
            }
        }

        StateHasChanged();
    }

    private async Task OnClickResetSearch()
    {
        _searchText = null;
        await OnClickSearch();
    }

    /// <summary>
    /// <para lang="zh">设置活动节点</para>
    /// <para lang="en">Set the active node</para>
    /// </summary>
    public void SetActiveItem(TreeViewItem<TItem>? item)
    {
        _activeItem = item;
        ExpandParentNodes(_activeItem);
        _rows = null;
        _scrollIntoView = true;
        StateHasChanged();
    }

    /// <summary>
    /// <para lang="zh">向上级联展开祖先节点并同步节点缓存状态 防止缓存中的收缩状态覆盖此处的展开状态</para>
    /// <para lang="en">Cascade expand ancestor nodes upwards and synchronize the node cache state to prevent the collapsed state in the cache from overriding the expanded state set here</para>
    /// </summary>
    /// <param name="item"></param>
    private void ExpandParentNodes(TreeViewItem<TItem>? item)
    {
        var parent = item?.Parent;
        while (parent is TreeViewItem<TItem> p)
        {
            _treeNodeStateCache.ExpandNode(p);
            parent = p.Parent;
        }
    }

    /// <summary>
    /// <para lang="zh">使用指定条件触发搜索并刷新树节点</para>
    /// <para lang="en">Triggers a search with the specified term and refreshes the tree nodes.</para>
    /// <para><version>11.2.1</version></para>
    /// </summary>
    /// <param name="searchText">搜索条件；传入 null 可通知回调重置搜索 / The search term; pass null to notify the callback to reset the search.</param>
    /// <returns>表示搜索操作的异步任务 / A task representing the asynchronous search operation.</returns>
    /// <remarks>
    /// <para lang="zh">通过 <see cref="OnSearchAsync"/> 提供搜索结果；未设置回调或回调返回 null 时显示原始数据。</para>
    /// <para lang="en">Use <see cref="OnSearchAsync"/> to provide search results. The original data is displayed if the callback is not set or returns null.</para>
    /// </remarks>
    public Task SearchAsync(string? searchText) => OnEnterAsync(searchText);

    /// <summary>
    /// <para lang="zh">设置数据集方法</para>
    /// <para lang="en">Set the data source method</para>
    /// </summary>
    public void SetItems(List<TreeViewItem<TItem>> items)
    {
        Items = items;
        _rows = null;
        StateHasChanged();
    }

    /// <summary>
    /// <para lang="zh">设置活动节点</para>
    /// <para lang="en">Set the active node</para>
    /// </summary>
    public void SetActiveItem(TItem item)
    {
        var val = Rows.GetAllItems().FirstOrDefault(i => Equals(i.Value, item));
        SetActiveItem(val);
    }

    private static CheckboxState ToggleCheckState(CheckboxState state) => state switch
    {
        CheckboxState.Checked => CheckboxState.UnChecked,
        _ => CheckboxState.Checked
    };

    /// <summary>
    /// <para lang="zh">Toggle node expand collapse state method</para>
    /// <para lang="en">Toggle node expand collapse state method</para>
    /// </summary>
    /// <param name="node"></param>
    private async Task OnToggleNodeAsync(TreeViewItem<TItem> node)
    {
        // 手风琴效果逻辑
        node.IsExpand = !node.IsExpand;

        // 展开节点无子项时将触发懒加载 新增子节点后需要同步级联勾选状态
        var lazyLoad = node.IsExpand && node.HasChildren && node.Items.Count == 0;

        if (IsAccordion && !IsVirtualize)
        {
            await _treeNodeStateCache.ToggleNodeAsync(node, GetChildrenRowAsync);

            // 展开此节点关闭其他同级节点
            if (node.IsExpand)
            {
                var nodes = GetItems(node);
                foreach (var n in nodes.Where(n => n != node))
                {
                    // 收缩同级节点
                    n.IsExpand = false;
                    await _treeNodeStateCache.ToggleNodeAsync(n, GetChildrenRowAsync);
                }
            }
            _rows = null;
        }
        else
        {
            // 重建缓存 并且更改节点展开状态
            await _treeNodeStateCache.ToggleNodeAsync(node, GetChildrenRowAsync);
            _rows = null;
        }

        // 仅在懒加载新增子节点后同步级联勾选状态 普通展开/折叠不重算 防止覆盖用户显式设置的节点状态
        if (ShowCheckbox && lazyLoad && node.Items.Count > 0 && ReferenceEquals(GetCheckedStateItem(node), node))
        {
            if (AutoCheckChildren)
            {
                // 新增子节点继承本节点勾选状态
                node.SetChildrenCheck(_treeNodeStateCache);
            }
            if (AutoCheckParent)
            {
                // 由新增子节点状态派生本节点及其祖先节点状态
                node.Items[0].SetParentCheck(_treeNodeStateCache);
            }
        }
        StateHasChanged();
    }

    private async Task OnCheckStateChanged(TreeViewItem<TItem> item, CheckboxState state)
    {
        var node = GetCheckedStateItem(item);
        node.CheckedState = state;
        _treeNodeStateCache.ToggleCheck(node);

        if (AutoCheckChildren && state != CheckboxState.Indeterminate)
        {
            // 向下级联操作
            node.SetChildrenCheck(_treeNodeStateCache);
            if (_searchItems == null)
            {
                _ = InvokeVoidAsync("setChildrenState", Id, Rows.IndexOf(item), state);
            }
        }

        if (AutoCheckParent)
        {
            // 向上级联操作
            node.SetParentCheck(_treeNodeStateCache);
            if (_searchItems == null)
            {
                _ = InvokeVoidAsync("setParentState", Id, Interop, nameof(GetParentsState), Rows.IndexOf(item));
            }
        }

        if (_searchItems != null)
        {
            _rows = null;
            StateHasChanged();
        }

        if (OnTreeItemChecked != null)
        {
            await OnTreeItemChecked([.. GetCheckedItems()]);
        }
    }

    private TreeViewItem<TItem> GetCheckedStateItem(TreeViewItem<TItem> item) =>
        _searchItems != null && Items != null && _treeNodeStateCache.TryFind(Items, item.Value, out var sourceItem) ? sourceItem : item;

    private void CopyCheckedStateToSearchItems()
    {
        if (_searchItems is not { Count: > 0 } || Items is not { Count: > 0 })
        {
            return;
        }

        var sourceItems = ModelEqualityComparer == null
            ? Items.Concat(Items.GetAllSubItems()).ToLookup(static item => item.Value, new ModelHashSetComparer<TItem>(this))
            : null;
        foreach (var item in _searchItems.GetAllItems())
        {
            var sourceItem = sourceItems == null ? GetCheckedStateItem(item) : sourceItems[item.Value].FirstOrDefault();
            item.CheckedState = sourceItem?.CheckedState ?? item.CheckedState;
        }
    }

    /// <summary>
    /// <para lang="zh">清除所有选中的节点</para>
    /// <para lang="en">Clear all selected nodes</para>
    /// </summary>
    public void ClearCheckedItems()
    {
        if (Items != null)
        {
            foreach (var item in Items.Concat(_searchItems ?? []).GetAllItems())
            {
                item.CheckedState = CheckboxState.UnChecked;
                _treeNodeStateCache.ToggleCheck(item);
            }
            StateHasChanged();
        }
    }

    /// <summary>
    /// <para lang="zh">获得所有选中的节点集合</para>
    /// <para lang="en">Gets all selected node collections</para>
    /// </summary>
    public IEnumerable<TreeViewItem<TItem>> GetCheckedItems() => Items.Aggregate(new List<TreeViewItem<TItem>>(), static (t, item) =>
    {
        t.Add(item);
        t.AddRange(item.GetAllSubItems().OfType<TreeViewItem<TItem>>());
        return t;
    }).Where(GetCheckedItems);


    private bool GetCheckedItems(TreeViewItem<TItem> item) => IsIncludeIndeterminateWhenGetCheckedItems ? item.CheckedState != CheckboxState.UnChecked : item.CheckedState == CheckboxState.Checked;

    /// <summary>
    /// <para lang="zh">检查数据是否相同</para>
    /// <para lang="en">Check if the data is the same</para>
    /// </summary>
    /// <param name="x"></param>
    /// <param name="y"></param>
    public bool Equals(TItem? x, TItem? y) => this.Equals<TItem>(x, y);

    private List<TreeViewItem<TItem>>? _rows = null;

    private List<TreeViewItem<TItem>> Rows
    {
        get
        {
            if (_rows == null)
            {
                CopyCheckedStateToSearchItems();
                _rows = GetTreeItems().ToFlat();
            }
            return _rows;
        }
    }

    private List<TreeViewItem<TItem>> GetTreeItems() => _searchItems ?? Items;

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

    private bool GetActive(TreeViewItem<TItem> item) => _activeItem != null && this.Equals<TItem>(_activeItem.Value, item.Value);

    private int GetIndex(TreeViewItem<TItem> item) => Rows.IndexOf(item);
}
