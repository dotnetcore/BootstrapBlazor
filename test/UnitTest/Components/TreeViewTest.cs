// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace UnitTest.Components;

public class TreeViewTest : BootstrapBlazorTestBase
{
    [Fact]
    public async Task Items_Ok()
    {
        var cut = Context.Render<TreeView<TreeFoo>>();
        cut.DoesNotContain("tree-root");

        // 由于 Items 为空不生成 TreeItem 显示 loading
        cut.Contains("table-loading");
        cut.DoesNotContain("li");

        cut.Render(pb => pb.Add(a => a.ShowSkeleton, true));
        cut.Contains("skeleton tree");

        // 设置 Items
        cut.Render(pb =>
        {
            pb.Add(a => a.Items, TreeFoo.GetTreeItems());
        });
        var items = cut.FindAll(".tree-content");
        Assert.Equal(9, items.Count);

        cut.Render(pb =>
        {
            pb.Add(a => a.Items, null);
            pb.Add(a => a.ShowSkeleton, false);
        });
        Assert.Equal("", cut.Markup);

        // SetItems
        await cut.InvokeAsync(() => cut.Instance.SetItems(
        [
            new TreeViewItem<TreeFoo>(new TreeFoo() { Text = "Test1" }) { Text = "Test1" },
            new TreeViewItem<TreeFoo>(new TreeFoo() { Text = "Test2" }) { Text = "Test2" }
        ]));

        items = cut.FindAll(".tree-content");
        Assert.Equal(2, items.Count);
    }

    //[Fact]
    //public void FlatItems_Ok()
    //{
    //    var cut = Context.Render<TreeView<TreeFoo>>(pb =>
    //    {
    //        pb.Add(a => a.FlatItems, TreeFoo.GetFlatItems());
    //    });
    //    cut.WaitForElement(".tree-view");

    //    // 验证树形结构正确生成
    //    var nodes = cut.FindAll(".tree-content");
    //    Assert.Equal(3, nodes.Count);

    //    // 验证父子关系
    //    var parentNode = cut.Find("[data-item-id='1']");
    //    Assert.NotNull(parentNode);
    //    var childNode = cut.Find("[data-item-id='2']");
    //    Assert.NotNull(childNode);
    //    Assert.Contains("tree-children", childNode.ParentElement?.ClassName);

    //    cut.Render(pb =>
    //    {
    //        pb.Add(a => a.FlatItems, null);
    //    });
    //    Assert.Equal("", cut.Markup);
    //}

    [Fact]
    public void Items_Disabled()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].IsDisabled = true;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.Items, items);
        });

        var content = cut.FindAll(".tree-content");
        Assert.Contains("form-check disabled", content[0].InnerHtml);
        Assert.Contains("tree-node disabled", content[0].InnerHtml);
        Assert.Contains("form-check-input disabled", content[0].InnerHtml);

        cut.Render(pb =>
        {
            pb.Add(a => a.IsDisabled, true);
        });
        content = cut.FindAll(".tree-content");
        Assert.Contains("tree-node disabled", content[1].InnerHtml);

        cut.Render(pb =>
        {
            pb.Add(a => a.CanExpandWhenDisabled, true);
        });
        content = cut.FindAll(".tree-content");
        Assert.Contains("node-icon fa-solid fa-caret-right", content[0].InnerHtml);
        Assert.Contains("form-check-input disabled", content[0].InnerHtml);
        Assert.Contains("tree-node disabled", content[0].InnerHtml);
    }

    [Fact]
    public void Items_IsActive()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].IsActive = true;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });

        var nodes = cut.FindAll(".tree-content");
        Assert.Equal(3, nodes.Count);
        Assert.Equal("tree-content active", nodes[0].ClassName);
    }

    [Fact]
    public async Task Items_SetActive()
    {
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });

        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(items[0]));

        var node = cut.Find(".active .tree-node-text");
        Assert.Equal("Navigation one", node.TextContent);

        var activeItem = items[1].Items[0].Value;
        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(activeItem));

        cut.Render(pb =>
        {
            pb.Add(a => a.ModelEqualityComparer, (x, y) => x.Id == y.Id);
        });
        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(activeItem));
        node = cut.Find(".active .tree-node-text");
        Assert.Equal("Sub menu 1", node.TextContent);

        activeItem = new TreeFoo();
        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(activeItem));
    }

    [Fact]
    public async Task Items_KeepActiveItem()
    {
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb => pb.Add(a => a.Items, items));

        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(items[0]));
        Assert.Equal("Navigation one", cut.Find(".active .tree-node-text").TextContent);

        var newItems = TreeFoo.GetTreeItems();
        cut.Render(pb => pb.Add(a => a.Items, newItems));

        Assert.Equal("Navigation one", cut.Find(".active .tree-node-text").TextContent);
    }

    [Fact]
    public async Task SetActiveItem_ExpandCollapsedParent()
    {
        // https://github.com/dotnetcore/BootstrapBlazor/issues/8185
        // 手动收缩父节点后再设置激活子节点 祖先节点应重新展开
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });

        // 初始激活节点为 Sub Menu Three 祖先节点 Navigation two 处于展开状态
        // 手动收缩 Navigation two 节点
        await cut.InvokeAsync(() => cut.FindAll(".node-icon.visible")[0].Click());
        Assert.DoesNotContain("Sub menu 1", cut.Markup);

        // 设置激活节点为 Navigation two 的子节点 Sub menu 1 祖先节点应重新展开
        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(items[1].Items[0].Value));
        Assert.Contains("Sub menu 1", cut.Markup);

        // 模拟父组件重新渲染 缓存中的收缩状态不应覆盖程序设置的展开状态
        cut.Render();
        var node = cut.Find(".active .tree-node-text");
        Assert.Equal("Sub menu 1", node.TextContent);

        // 再次渲染 确认展开状态稳定 不出现展开收缩循环切换
        cut.Render();
        node = cut.Find(".active .tree-node-text");
        Assert.Equal("Sub menu 1", node.TextContent);

        // 再次手动收缩激活节点的祖先节点后重新渲染 保持用户手动设置的收缩状态
        await cut.InvokeAsync(() => cut.FindAll(".node-icon.visible")[0].Click());
        cut.Render();
        Assert.DoesNotContain("Sub menu 1", cut.Markup);
    }

    [Fact]
    public void AppendNode_Ok()
    {
        var items = TreeFoo.GetAccordionItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });
        var contents = cut.FindAll(".tree-content");
        Assert.Equal(2, contents.Count);

        items.Add(new TreeViewItem<TreeFoo>(new TreeFoo()) { Text = "append-text" });
        cut.Render();
        contents = cut.FindAll(".tree-content");
        Assert.Equal(3, contents.Count);
    }

    [Fact]
    public async Task OnClick_Checkbox_Ok()
    {
        var tcs = new TaskCompletionSource<bool>();
        CheckboxState itemChecked = CheckboxState.UnChecked;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.IsAccordion, true);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.ClickToggleCheck, true);
            pb.Add(a => a.OnTreeItemChecked, items =>
            {
                itemChecked = items.FirstOrDefault()?.CheckedState ?? CheckboxState.UnChecked;
                tcs.SetResult(true);
                return Task.CompletedTask;
            });
            pb.Add(a => a.Items, TreeFoo.GetTreeItems());
        });

        // 测试点击选中
        await cut.InvokeAsync(() => cut.Find(".tree-node").Click());
        await tcs.Task;
        Assert.Equal(CheckboxState.Checked, itemChecked);

        // 测试取消选中
        tcs = new TaskCompletionSource<bool>();
        await cut.InvokeAsync(() => cut.Find(".tree-node").Click());
        await tcs.Task;
        Assert.Equal(CheckboxState.UnChecked, itemChecked);
    }

    [Fact]
    public async Task CheckCascadeState_Ok()
    {
        // 级联选中
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },
            new() { Text = "Node2", Id = "1020" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1011", ParentId = "1010" },

            new() { Text = "Node21", Id = "1021", ParentId = "1020" },
            new() { Text = "Node22", Id = "1021", ParentId = "1020" }
        };

        // 根节点
        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;
        Assert.Equal("Node1", nodes[0].Text);
        nodes[1].IsExpand = true;
        Assert.Equal("Node2", nodes[1].Text);

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckChildren, true);
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });
        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.Checked));
        await cut.InvokeAsync(() => checkboxes[2].Instance.SetState(CheckboxState.Checked));

        // Indeterminate
        await cut.InvokeAsync(() => checkboxes[4].Instance.SetState(CheckboxState.Checked));

        checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(CheckboxState.Checked, checkboxes[0].Instance.Value.CheckedState);
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[3].Instance.Value.CheckedState);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[5].Instance.Value.CheckedState);
    }

    [Fact]
    public async Task AutoCheckParent_TriState_Ok()
    {
        // 仅设置 AutoCheckParent 时 父节点状态由子节点状态派生
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();

        // 部分选中 父节点半选
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.Checked));
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.Value.CheckedState);

        // 全部选中 父节点选中
        await cut.InvokeAsync(() => checkboxes[2].Instance.SetState(CheckboxState.Checked));
        Assert.Equal(CheckboxState.Checked, checkboxes[0].Instance.Value.CheckedState);

        // 取消一个子节点 父节点半选
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.UnChecked));
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.Value.CheckedState);

        // 全部取消 父节点未选中
        await cut.InvokeAsync(() => checkboxes[2].Instance.SetState(CheckboxState.UnChecked));
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.Value.CheckedState);
    }

    [Fact]
    public void GetCheckedItems_IncludeIndeterminate_Ok()
    {
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },
            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].Items[0].CheckedState = CheckboxState.Checked;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        Assert.Equal(CheckboxState.Indeterminate, nodes[0].CheckedState);
        Assert.False(cut.Instance.IsIncludeIndeterminateWhenGetCheckedItems);
        Assert.Equal([nodes[0].Items[0]], cut.Instance.GetCheckedItems());

        cut.Render(pb => pb.Add(a => a.IsIncludeIndeterminateWhenGetCheckedItems, true));

        Assert.Equal([nodes[0], nodes[0].Items[0]], cut.Instance.GetCheckedItems());
    }

    [Fact]
    public async Task AutoCheckParent_ToggleNode_Ok()
    {
        // 仅设置 AutoCheckParent 时 展开/折叠已加载子节点的节点不重算勾选状态
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        // 折叠状态下显式勾选父节点
        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(() => checkboxes[0].Instance.SetState(CheckboxState.Checked));
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);

        // 展开节点 子节点已加载 不触发懒加载 父节点勾选状态保持不变
        await cut.InvokeAsync(() => cut.Find(".node-icon.visible").Click());
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);

        // 折叠节点 勾选状态依然保持
        await cut.InvokeAsync(() => cut.Find(".node-icon.visible").Click());
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);
    }

    [Fact]
    public async Task AutoCheckChildren_ToggleNode_Ok()
    {
        // 仅设置 AutoCheckChildren 时 展开/折叠不向子节点强推状态 保持用户显式设置的状态
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckChildren, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();

        // 勾选父节点 子节点级联选中
        await cut.InvokeAsync(() => checkboxes[0].Instance.SetState(CheckboxState.Checked));
        Assert.Equal(CheckboxState.Checked, nodes[0].Items[0].CheckedState);
        Assert.Equal(CheckboxState.Checked, nodes[0].Items[1].CheckedState);

        // 取消第一个子节点 未设置 AutoCheckParent 父节点保持选中
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.UnChecked));
        Assert.Equal(CheckboxState.UnChecked, nodes[0].Items[0].CheckedState);
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);

        // 折叠再展开 子节点状态保持 不被父节点状态覆盖
        await cut.InvokeAsync(() => cut.Find(".node-icon.visible").Click());
        await cut.InvokeAsync(() => cut.Find(".node-icon.visible").Click());
        Assert.Equal(CheckboxState.UnChecked, nodes[0].Items[0].CheckedState);
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);
    }

    [Fact]
    public async Task AutoCheckChildren_Rerender_Ok()
    {
        // 仅设置 AutoCheckChildren 时 组件重新收参不派生父节点状态
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckChildren, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(() => checkboxes[0].Instance.SetState(CheckboxState.Checked));
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.UnChecked));

        // 重新设置参数触发 OnParametersSetAsync 父节点状态不被子节点状态派生覆盖
        cut.Render(pb => pb.Add(a => a.Items, nodes));
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);
        Assert.Equal(CheckboxState.UnChecked, nodes[0].Items[0].CheckedState);
        Assert.Equal(CheckboxState.Checked, nodes[0].Items[1].CheckedState);
    }

    [Fact]
    public async Task AutoCheckParent_Rerender_Ok()
    {
        // 仅设置 AutoCheckParent 时 参数与数据源均未变化的重新收参不重算 保持用户显式设置的父节点状态
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();

        // 显式勾选父节点 未设置 AutoCheckChildren 子节点不跟随
        await cut.InvokeAsync(() => checkboxes[0].Instance.SetState(CheckboxState.Checked));
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);
        Assert.Equal(CheckboxState.UnChecked, nodes[0].Items[0].CheckedState);

        // 重新收参触发 OnParametersSetAsync 父节点状态不被子节点状态派生覆盖
        cut.Render(pb => pb.Add(a => a.Items, nodes));
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);
    }

    [Fact]
    public void AutoCheckParent_ParameterChanged_Ok()
    {
        // 外部更改 AutoCheckParent 参数后重算勾选状态并刷新 UI
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;
        nodes[0].Items[0].CheckedState = CheckboxState.Checked;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        // 未开启 AutoCheckParent 父节点保持未选中
        Assert.Equal(CheckboxState.UnChecked, nodes[0].CheckedState);

        // 开启 AutoCheckParent 参数变化触发重算 父节点由子节点状态派生为半选
        cut.Render(pb => pb.Add(a => a.AutoCheckParent, true));
        Assert.Equal(CheckboxState.Indeterminate, nodes[0].CheckedState);

        // UI 同步刷新 父节点复选框为半选状态
        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.State);
    }

    [Fact]
    public void AutoCheckParent_ItemsChanged_Ok()
    {
        // 外部替换 Items 数据源后重算勾选状态
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });
        Assert.Equal(CheckboxState.UnChecked, nodes[0].CheckedState);

        // 替换数据源 其中一个子节点选中 父节点派生为半选
        var newNodes = TreeFoo.CascadingTree(items);
        newNodes[0].IsExpand = true;
        newNodes[0].Items[0].CheckedState = CheckboxState.Checked;

        cut.Render(pb => pb.Add(a => a.Items, newNodes));
        Assert.Equal(CheckboxState.Indeterminate, newNodes[0].CheckedState);
    }

    [Fact]
    public async Task AutoCheckParent_Disabled_Ok()
    {
        // 关闭 AutoCheckParent 后 半选状态失去派生来源 半选节点重置为未选中
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();

        // 勾选一个子节点 父节点派生为半选
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.Checked));
        Assert.Equal(CheckboxState.Indeterminate, nodes[0].CheckedState);

        // 关闭 AutoCheckParent 半选父节点重置为未选中 子节点状态保持
        cut.Render(pb => pb.Add(a => a.AutoCheckParent, false));
        Assert.Equal(CheckboxState.UnChecked, nodes[0].CheckedState);
        Assert.Equal(CheckboxState.Checked, nodes[0].Items[0].CheckedState);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.State);

        // 重新开启 AutoCheckParent 父节点重新派生为半选
        cut.Render(pb => pb.Add(a => a.AutoCheckParent, true));
        Assert.Equal(CheckboxState.Indeterminate, nodes[0].CheckedState);
    }

    [Fact]
    public async Task OnStateChanged_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].CssClass = "Test-Class";

        List<TreeViewItem<TreeFoo>>? checkedLists = null;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.OnTreeItemChecked, items =>
            {
                checkedLists = items;
                return Task.CompletedTask;
            });
            pb.Add(a => a.Items, items);
        });

        var checkbox = cut.FindComponent<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(checkbox.Instance.OnToggleClick);
        cut.DoesNotContain("fa-solid fa-font-awesome");
        cut.Contains("Test-Class");

        cut.Render(pb =>
        {
            pb.Add(a => a.ShowIcon, true);
        });
        cut.Contains("fa-solid fa-font-awesome");
    }

    [Fact]
    public async Task OnMaxSelectedCountExceed_Ok()
    {
        bool max = false;
        var items = TreeFoo.CascadingTree(
        [
            new() { Text = "navigation one", Id = "1010", Icon = "fa-solid fa-font-awesome" },
            new() { Text = "Navigation two", Id = "1020", Icon = "fa-solid fa-font-awesome" },
            new() { Text = "Navigation three", Id = "1030", Icon = "fa-solid fa-font-awesome" }
        ]);

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.MaxSelectedCount, 2);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.OnMaxSelectedCountExceed, () =>
            {
                max = true;
                return Task.CompletedTask;
            });
        });
        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(3, checkboxes.Count);

        await cut.InvokeAsync(async () =>
        {
            await checkboxes[0].Instance.OnToggleClick();
        });
        Assert.Equal(CheckboxState.Checked, checkboxes[0].Instance.State);

        await cut.InvokeAsync(async () =>
        {
            await checkboxes[1].Instance.OnToggleClick();
        });
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);

        // 选中第三个由于限制无法选中
        await cut.InvokeAsync(async () =>
        {
            await checkboxes[2].Instance.OnToggleClick();
        });
        Assert.Equal(CheckboxState.Checked, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[2].Instance.State);
        Assert.True(max);

        // 取消选择第一个
        max = false;
        await cut.InvokeAsync(async () =>
        {
            await checkboxes[0].Instance.OnToggleClick();
        });
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[2].Instance.State);
        Assert.False(max);
    }

    [Fact]
    public void Template_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].Template = foo => builder => builder.AddContent(0, "Test-Template");
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });
        cut.Contains("Test-Template");
    }

    [Fact]
    public async Task OnExpandRowAsync_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].HasChildren = true;

        var expanded = false;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.OnExpandNodeAsync, item =>
            {
                expanded = true;
                return OnExpandNodeAsync(item.Value);
            });
            pb.Add(a => a.Items, items);
        });

        await cut.InvokeAsync(() => cut.Find(".fa-caret-right.visible").Click());
        Assert.True(expanded);
    }

    [Fact]
    public async Task KeepExpandState_Ok()
    {
        // UI 重新刷新后保持状态节点状态
        var items = TreeFoo.GetTreeItems();
        items.RemoveAt(1);
        items.RemoveAt(1);
        items[0].HasChildren = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
            pb.Add(a => a.OnExpandNodeAsync, item =>
            {
                return OnExpandNodeAsync(item.Value);
            });
        });
        var nodes = cut.FindAll(".tree-node");
        Assert.Single(nodes);

        // 展开节点
        var bar = cut.Find(".fa-caret-right.visible");
        await cut.InvokeAsync(() => bar.Click());

        cut.WaitForAssertion(() =>
        {
            nodes = cut.FindAll(".tree-node");
            Assert.Equal(3, nodes.Count);
        });

        // 重新渲染
        items = TreeFoo.GetTreeItems();
        items.RemoveAt(1);
        items.RemoveAt(1);
        items[0].HasChildren = true;
        cut.Render(pb =>
        {
            pb.Add(a => a.Items, items);
        });

        cut.WaitForAssertion(() =>
        {
            nodes = cut.FindAll(".tree-node");
            Assert.Equal(3, nodes.Count);
        });

        // 重新渲染
        items = TreeFoo.GetTreeItems();
        items.RemoveAt(1);
        items.RemoveAt(1);
        items[0].HasChildren = false;
        items[0].Items =
        [
            new(new TreeFoo() { Id = "101", ParentId = "1010" })
            {
                Text = "懒加载子节点11",
                HasChildren = true
            },
            new(new TreeFoo(){ Id = "102", ParentId = "1010" })
            {
                Text = "懒加载子节点22"
            }
        ];
        cut.Render(pb =>
        {
            pb.Add(a => a.Items, items);
        });
        cut.WaitForAssertion(() =>
        {
            nodes = cut.FindAll(".tree-node");
            Assert.Equal(3, nodes.Count);
        });
    }

    [Fact]
    public async Task OnExpandRowAsync_CheckCascadeState_Ok()
    {
        var items = TreeFoo.GetCheckedTreeItems();
        items[0].HasChildren = true;

        var expanded = false;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckChildren, true);
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.OnExpandNodeAsync, async (item) =>
            {
                expanded = true;

                await Task.Yield();
                return TreeFoo.GetCheckedTreeItems(item.Value.Id);
            });
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();

        // 初始状态 第一节点未选中 第二节点选中
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);

        // 展开第一个节点
        await cut.InvokeAsync(() => cut.Find(".fa-caret-right.visible").Click());
        Assert.True(expanded);

        cut.WaitForState(() => cut.Instance.Items[0].Items.Count > 0);
        // 101 unchecked
        //  -> 101-101 unchecked
        //  -> 101-102 unchecked
        // 102 checked

        // 展开状态-级联选中-子级
        checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.Value.CheckedState);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[1].Instance.Value.CheckedState);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[2].Instance.Value.CheckedState);

        // 级联选中-父级
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.Checked));

        // 由于缺少 JS 回调单元测试中 Instance.State 无法获取到最新状态
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.Value.CheckedState);
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.Value.CheckedState);

        await cut.InvokeAsync(() => checkboxes[2].Instance.SetState(CheckboxState.Checked));
        Assert.Equal(CheckboxState.Checked, checkboxes[0].Instance.Value.CheckedState);
    }

    [Fact]
    public async Task OnExpandRowAsync_CheckCascadeStateWithoutChild_Ok()
    {
        var items = TreeFoo.GetCheckedTreeItems();
        items[0].HasChildren = true;

        var expanded = false;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.OnExpandNodeAsync, async (item) =>
            {
                expanded = true;

                await Task.Yield();
                return TreeFoo.GetCheckedTreeItems(item.Value.Id);
            });
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();

        // 初始状态 第一节点未选中 第二节点选中
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);

        // 展开第一个节点
        // 未设置 AutoCheckChildren 属性，子节点不会级联更新状态
        await cut.InvokeAsync(() => cut.Find(".fa-caret-right.visible").Click());
        Assert.True(expanded);

        cut.WaitForState(() => cut.Instance.Items[0].Items.Count > 0);
        // 101 unchecked
        //  -> 101-101 unchecked
        //  -> 101-102 checked
        // 102 checked

        // 展开状态
        checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[1].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[2].Instance.State);

        // 级联选中-父级
        await cut.InvokeAsync(() => checkboxes[1].Instance.SetState(CheckboxState.Checked));

        // 由于缺少 JS 回调单元测试中 Instance.State 无法获取到最新状态
        Assert.Equal(CheckboxState.Checked, checkboxes[0].Instance.Value.CheckedState);
    }

    [Fact]
    public async Task OnExpandRowAsync_ManualCheckState_Ok()
    {
        var items = TreeFoo.GetCheckedTreeItems();
        items[0].HasChildren = true;

        var expanded = false;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.OnExpandNodeAsync, async (item) =>
            {
                expanded = true;

                await Task.Yield();
                return TreeFoo.GetCheckedTreeItems(item.Value.Id);
            });
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();

        // 初始状态
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);

        await cut.InvokeAsync(() => cut.Find(".node-icon.visible").Click());
        Assert.True(expanded);

        cut.WaitForState(() => cut.Instance.Items[0].Items.Count > 0);

        // 展开状态
        checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[1].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[2].Instance.State);
    }

    [Fact]
    public async Task IsVirtualize_Ok()
    {
        var items = TreeFoo.GetVirtualizeTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.IsVirtualize, false);
            pb.Add(a => a.Items, items);
        });
        cut.Contains("tree-root scroll");

        cut.Render(pb =>
        {
            pb.Add(a => a.IsVirtualize, true);
            pb.Add(a => a.RowHeight, 30f);
            pb.Add(a => a.OverscanCount, 4);
            pb.Add(a => a.OnExpandNodeAsync, async item =>
            {
                await Task.Delay(10);
                var node1 = new TreeViewItem<TreeFoo>(new TreeFoo() { Id = "1011", ParentId = item.Value.Id })
                {
                    Text = "Sub menu 1",
                    HasChildren = true
                };
                var node2 = new TreeViewItem<TreeFoo>(new TreeFoo() { Id = "1021", ParentId = item.Value.Id })
                {
                    Text = "Sub menu 2",
                };
                return [node1, node2];
            });
        });
        cut.Contains("tree-root scroll is-virtual");

        // 触发第一个节点展开
        await cut.InvokeAsync(() => cut.Find(".node-icon.visible").Click());
        cut.WaitForState(() => cut.Instance.Items[0].Items.Count == 2);
        await Task.Delay(50, CancellationToken.None);

        cut.Contains("--bb-tree-view-level: 0;");
        cut.Contains("--bb-tree-view-level: 1;");
    }

    [Fact]
    public async Task GetParentsState_Ok()
    {
        var items = TreeFoo.GetCheckedTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.OnExpandNodeAsync, async (item) =>
            {
                await Task.Yield();
                return TreeFoo.GetCheckedTreeItems(item.Value.Id);
            });
        });

        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        // 初始状态
        Assert.Equal(CheckboxState.UnChecked, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);

        await cut.InvokeAsync(() => cut.Find(".fa-caret-right.visible").Click());
        cut.WaitForState(() => cut.Instance.Items[0].Items.Count > 0);
        // 101 unchecked
        //  -> 101-101 unchecked
        //  -> 101-102 checked
        // 102 checked

        checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        var parents = new List<int>() { 0 };
        List<CheckboxState> results = await cut.Instance.GetParentsState(parents);
        Assert.NotNull(results);
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.Value.CheckedState);
        Assert.Equal(CheckboxState.UnChecked, checkboxes[1].Instance.Value.CheckedState);
        Assert.Equal(CheckboxState.Checked, checkboxes[2].Instance.Value.CheckedState);

        Assert.Single(results);
        Assert.Equal(CheckboxState.Indeterminate, results[0]);
    }

    [Fact]
    public async Task GetParentsState_InvalidIndex_Ok()
    {
        var items = new List<TreeFoo>
        {
            new() { Text = "Node1", Id = "1010" },

            new() { Text = "Node11", Id = "1011", ParentId = "1010" },
            new() { Text = "Node12", Id = "1012", ParentId = "1010" }
        };

        var nodes = TreeFoo.CascadingTree(items);
        nodes[0].IsExpand = true;
        nodes[0].Items[0].CheckedState = CheckboxState.Checked;
        nodes[0].Items[1].CheckedState = CheckboxState.Checked;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        // Rows 顺序 [0] 父节点 [1] [2] 子节点
        var results = await cut.Instance.GetParentsState(new List<int> { -1, 3, 1, 0 });
        Assert.Equal(4, results.Count);

        // 索引越界返回未选中
        Assert.Equal(CheckboxState.UnChecked, results[0]);
        Assert.Equal(CheckboxState.UnChecked, results[1]);

        // 无子节点的叶子节点返回自身状态 不重算
        Assert.Equal(CheckboxState.Checked, results[2]);

        // 子节点状态一致时父节点取相同状态
        Assert.Equal(CheckboxState.Checked, results[3]);
        Assert.Equal(CheckboxState.Checked, nodes[0].CheckedState);
    }

    [Fact]
    public async Task OnExpandRowAsync_Exception()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].HasChildren = true;

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Find(".fa-caret-right.visible").Click()));
    }

    [Fact]
    public void GetAllSubItems_Ok()
    {
        var items = new List<TreeFoo>()
        {
            new() { Text = "Test1", Id = "01" },
            new() { Text = "Test2", Id = "02", ParentId = "01" },
            new() { Text = "Test3", Id = "03", ParentId = "02" }
        };

        var data = TreeFoo.CascadingTree(items);
        Assert.Single(data);

        var subs = data.First().GetAllTreeSubItems();
        Assert.Equal(2, subs.Count());
    }

    [Fact]
    public void Tree_CssClass()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].CssClass = "test-tree-css-class";
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });
        Assert.Contains("test-tree-css-class", cut.Markup);
    }

    [Fact]
    public void Items_OfType()
    {
        IExpandableNode<TreeFoo> item = new TreeViewItem<TreeFoo>(new TreeFoo());
        item.Items = new MockTreeItem[]
        {
            new(new TreeFoo())
        };

        // MockTreeItem 无法转化成 TreeItem
        // 显式转换无对象，集合数量为 0
        Assert.Empty(item.Items);

        item.Items = new TreeViewItem<TreeFoo>[]
        {
            new(new MockTreeFoo())
        };
        // MockTreeFoo 转化成 TreeFoo
        // 显式转换，集合数量为 1
        Assert.Single(item.Items);
    }

    class MockTreeFoo : TreeFoo { }

    [Fact]
    public void CascadeSetCheck_Ok()
    {
        var cut = Context.Render<TreeView<TreeFoo>>();
        var comparer = cut.Instance;

        var items = new List<TreeFoo>()
        {
            new() { Text = "Test1", Id = "01" },
            new() { Text = "Test2", Id = "02", ParentId = "01" },
            new() { Text = "Test3", Id = "03", ParentId = "02" }
        };

        var node = TreeFoo.CascadingTree(items, i => i.IsExpand = true).First();

        // 设置当前几点所有子项选中状态
        var cache = new TreeNodeCache<TreeViewItem<TreeFoo>, TreeFoo>(comparer);
        node.CheckedState = CheckboxState.Checked;
        node.SetChildrenCheck(cache);
        Assert.True(node.GetAllTreeSubItems().All(i => i.CheckedState == CheckboxState.Checked));
    }

    [Fact]
    public void SetParentCheck_Ok()
    {
        var cut = Context.Render<TreeView<TreeFoo>>();
        var comparer = cut.Instance;

        var items = new List<TreeFoo>()
        {
            new() { Text = "Test1", Id = "01" },
            new() { Text = "Test2", Id = "02", ParentId = "01" },
            new() { Text = "Test3", Id = "03", ParentId = "02" }
        };
        var node = TreeFoo.CascadingTree(items).First().Items.First().Items.First();
        Assert.Equal("Test3", node.Value.Text);

        // 设置当前节点所有父项选中状态
        var cache = new TreeNodeCache<TreeViewItem<TreeFoo>, TreeFoo>(comparer);
        node.CheckedState = CheckboxState.Checked;
        node.SetParentCheck(cache);

        Assert.Equal(CheckboxState.Checked, node.Parent!.CheckedState);
        Assert.Equal(CheckboxState.Checked, node.Parent!.Parent!.CheckedState);

        // 设置当前节点所有父项为选中状态
        node.CheckedState = CheckboxState.UnChecked;
        node.SetParentCheck(cache);

        Assert.Equal(CheckboxState.UnChecked, node.Parent!.CheckedState);
        Assert.Equal(CheckboxState.UnChecked, node.Parent!.Parent!.CheckedState);
    }

    [Fact]
    public void SetParentExpand_Ok()
    {
        var items = new List<TreeFoo>()
        {
            new() { Text = "Test1", Id = "01" },
            new() { Text = "Test2", Id = "02", ParentId = "01" },
            new() { Text = "Test3", Id = "03", ParentId = "02" }
        };
        var node = TreeFoo.CascadingTree(items).First().Items.First().Items.First();

        // 设置当前几点所有父项选中状态
        node.SetParentExpand<TreeViewItem<TreeFoo>, TreeFoo>(true);
        Assert.True(node.GetAllTreeSubItems().All(i => i.IsExpand));

        node.SetParentExpand<TreeViewItem<TreeFoo>, TreeFoo>(false);
        Assert.True(node.GetAllTreeSubItems().All(i => !i.IsExpand));
    }

    [Fact]
    public async Task ClickToggleNode_Ok()
    {
        var clicked = false;
        // 点击节点 Text 展开/收缩
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ClickToggleNode, true);
            pb.Add(a => a.Items, TreeFoo.GetTreeItems());
            pb.Add(a => a.OnTreeItemClick, node =>
            {
                clicked = true;
                return Task.CompletedTask;
            });
        });
        var node = cut.FindAll(".tree-node").Skip(1).First();
        await cut.InvokeAsync(() => node.Click());
        Assert.True(clicked);
    }

    [Fact]
    public async Task OnBeforeTreeItemClick_Ok()
    {
        var clicked = false;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ClickToggleNode, true);
            pb.Add(a => a.Items, TreeFoo.GetTreeItems());
            pb.Add(a => a.OnTreeItemClick, node =>
            {
                clicked = true;
                return Task.CompletedTask;
            });
            pb.Add(a => a.OnBeforeTreeItemClick, node =>
            {
                return Task.FromResult(false);
            });
        });
        var node = cut.FindAll(".tree-node").Skip(1).First();
        await cut.InvokeAsync(() => node.Click());
        Assert.False(clicked);
    }

    [Fact]
    public void KeyAttribute_Ok()
    {
        var cut = Context.Render<MockTree<Cat>>(pb =>
        {
            pb.Add(a => a.CustomKeyAttribute, typeof(CatKeyAttribute));
        });

        var ret = cut.Instance.TestComparerItem(new Cat() { Id = 1 }, new Cat() { Id = 1 });
        Assert.True(ret);
    }

    [Fact]
    public void CanExpandWhenDisabled_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
        });

        // 未设置禁用
        var node = cut.Find(".node-icon");
        Assert.DoesNotContain("disabled", node.ClassList);

        // 设置 节点禁用
        items[0].IsDisabled = true;
        cut.Render();
        node = cut.Find(".node-icon");
        Assert.Contains("disabled", node.ClassList);

        // 设置 CanExpandWhenDisabled 参数
        cut.Render(pb =>
        {
            pb.Add(a => a.CanExpandWhenDisabled, true);
        });
        node = cut.Find(".node-icon");
        Assert.DoesNotContain("disabled", node.ClassList);

        // 设置 Disabled 参数
        cut.Render(pb =>
        {
            pb.Add(a => a.IsDisabled, true);
        });
        node = cut.Find(".node-icon");
        Assert.DoesNotContain("disabled", node.ClassList);
    }

    [Fact]
    public void ExpandIcon_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        items[1].ExpandIcon = "test-expand-icon";
        items[1].IsExpand = true;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowIcon, true);
            pb.Add(a => a.Items, items);
        });
        cut.Contains("test-expand-icon");
    }

    [Fact]
    public void IconTemplate_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].IconTemplate = builder =>
        {
            builder.OpenElement(0, "span");
            builder.AddAttribute(1, "class", "test-icon-template");
            builder.CloseElement();
        };
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowIcon, true);
            pb.Add(a => a.Items, items);
        });

        // 自定义图标模板渲染成功
        cut.Contains("test-icon-template");

        // 自定义图标模板优先级最高，未渲染 SvgIcon 与默认 i 标签
        var node = cut.FindAll(".tree-content .tree-node")[0];
        Assert.Contains("test-icon-template", node.InnerHtml);
        Assert.DoesNotContain("bb-svg-icon", node.InnerHtml);
    }

    [Fact]
    public void UseSvg_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        items[0].UseSvg = true;
        items[0].SvgHref = "./test-tree.svg";
        items[0].Icon = "test-svg-icon";
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowIcon, true);
            pb.Add(a => a.Items, items);
        });

        // 使用 SvgIcon 渲染节点图标
        var icon = cut.FindComponent<SvgIcon>();
        Assert.Equal("test-svg-icon", icon.Instance.Name);
        Assert.Equal("./test-tree.svg", icon.Instance.Href);

        cut.Contains("bb-svg-icon-test-svg-icon");
        cut.Contains("./test-tree.svg#test-svg-icon");
        cut.Contains("tree-icon");
    }

    [Fact]
    public void ModelEqualityComparer_Ok()
    {
        var cut = Context.Render<MockTree<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ModelEqualityComparer, (x, y) => x.Id == y.Id);
        });

        var ret = cut.Instance.TestComparerItem(new TreeFoo() { Id = "1" }, new TreeFoo() { Id = "1" });
        Assert.True(ret);
    }

    [Fact]
    public void EqualityComparer_Ok()
    {
        var cut = Context.Render<MockTree<Dummy>>();

        var ret = cut.Instance.TestComparerItem(new Dummy() { Id = 1 }, new Dummy() { Id = 1 });
        Assert.True(ret);
    }

    [Fact]
    public void Equality_Ok()
    {
        var cut = Context.Render<MockTree<CatKeyAttribute>>();

        var ret = cut.Instance.TestComparerItem(new CatKeyAttribute(), new CatKeyAttribute());
        Assert.True(ret);
    }

    [Fact]
    public void Equality_False()
    {
        var cut = Context.Render<MockTree<Dog>>();
        var ret = cut.Instance.TestComparerItem(new Dog(), new Dog());
        Assert.False(ret);
    }

    [Fact]
    public async Task IsAccordion_Ok()
    {
        var items = new List<TreeFoo>
        {
            new() { Text = "导航一", Id = "1010" },
            new() { Text = "导航二", Id = "1020" },

            new() { Text = "子菜单一", Id = "1011", ParentId = "1010" },
            new() { Text = "子菜单二", Id = "1021", ParentId = "1020" }
        };

        // 根节点
        var nodes = TreeFoo.CascadingTree(items).ToList();

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.IsAccordion, true);
        });

        var bars = cut.FindAll(".fa-caret-right.visible");
        await cut.InvokeAsync(() => bars[0].Click());
        cut.WaitForAssertion(() => Assert.Contains("fa-rotate-90", cut.Markup));

        // 点击第二个节点箭头开展
        bars = cut.FindAll(".fa-caret-right.visible");
        await cut.InvokeAsync(() => bars[1].Click());

        bars = cut.FindAll(".fa-caret-right.visible");
        Assert.DoesNotContain("fa-rotate-90", bars[0].ClassName);
        Assert.Contains("fa-rotate-90", bars[1].ClassName);

        items =
        [
            new() { Text = "Root", Id = "1010" },

            new() { Text = "SubItem1", Id = "1011", ParentId = "1010" },
            new() { Text = "SubItem2", Id = "1012", ParentId = "1010" },

            new() { Text = "SubItem11", Id = "10111", ParentId = "1011" },
            new() { Text = "SubItem21", Id = "10121", ParentId = "1012" }
        ];
        nodes = TreeFoo.CascadingTree(items);

        await cut.InvokeAsync(() => cut.Instance.SetItems(nodes));
        // 子节点
        bars = cut.FindAll(".fa-caret-right.visible");
        await cut.InvokeAsync(() => bars[0].Click());

        bars = cut.FindAll(".fa-caret-right.visible");
        Assert.Contains("fa-rotate-90", bars[0].ClassName);

        // 点击第三个节点箭头开展
        bars = cut.FindAll(".fa-caret-right.visible");
        await cut.InvokeAsync(() => bars[2].Click());

        bars = cut.FindAll(".fa-caret-right.visible");
        Assert.Contains("fa-rotate-90", bars[0].ClassName);
        Assert.DoesNotContain("fa-rotate-90", bars[1].ClassName);
        Assert.Contains("fa-rotate-90", bars[2].ClassName);
    }

    [Fact]
    public void TreeItem_Parent()
    {
        IExpandableNode<TreeFoo> item = new TreeViewItem<TreeFoo>(new TreeFoo());
        item.Parent = new TreeViewItem<TreeFoo>(new TreeFoo());
        Assert.NotNull(item.Parent);
    }

    [Fact]
    public async Task ClearCheckedItems_Ok()
    {
        var items = new List<TreeFoo>
        {
            new() { Text = "导航一", Id = "1010" },

            new() { Text = "子菜单一", Id = "1011", ParentId = "1010" },
        };

        // 根节点
        var nodes = TreeFoo.CascadingTree(items).ToList();

        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, nodes);
            pb.Add(a => a.ShowCheckbox, true);
        });

        var checkbox = cut.FindComponent<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(checkbox.Instance.OnToggleClick);

        Assert.Contains("checked=\"checked\"", cut.Markup);
        var checkedItems = cut.Instance.GetCheckedItems().Count();
        Assert.Equal(1, checkedItems);

        await cut.InvokeAsync(() => cut.Instance.ClearCheckedItems());
        Assert.DoesNotContain("checked=\"checked\"", cut.Markup);
        checkedItems = cut.Instance.GetCheckedItems().Count();
        Assert.Equal(0, checkedItems);
    }

    [Fact]
    public void ShowSearch_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowSearch, true);
            pb.Add(a => a.Items, items);
        });
        cut.Contains("tree-search");
        cut.Contains("tree-search-reset");

        cut.Render(pb =>
        {
            pb.Add(a => a.ShowResetSearchButton, false);
        });
        cut.DoesNotContain("tree-search-reset");

        cut.Render(pb =>
        {
            pb.Add(a => a.SearchTemplate, builder =>
            {
                builder.AddContent(0, "search-template");
            });
        });
        cut.Contains("search-template");
    }

    [Fact]
    public async Task Enter_Ok()
    {
        var key = "";
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowSearch, true);
            pb.Add(a => a.OnSearchAsync, new Func<string?, Task<List<TreeViewItem<TreeFoo>>?>>(v =>
            {
                key = v;
                return Task.FromResult<List<TreeViewItem<TreeFoo>>?>(string.IsNullOrEmpty(v)
                    ? null
                    : [new TreeViewItem<TreeFoo>(new TreeFoo()) { Text = v }]);
            }));
            pb.Add(a => a.Items, items);
        });

        var input = cut.FindComponent<BootstrapInput<string?>>();
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!("enter"));
        Assert.Equal("enter", key);

        var nodes = cut.FindAll(".tree-content");
        Assert.Single(nodes);

        // trigger esc key
        await cut.InvokeAsync(() => input.Instance.OnEscAsync!(""));
        nodes = cut.FindAll(".tree-content");
        Assert.Equal(9, nodes.Count);
    }

    [Fact]
    public async Task Search_SelectedItem_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowSearch, true);
            pb.Add(a => a.OnSearchAsync, new Func<string?, Task<List<TreeViewItem<TreeFoo>>?>>(_ =>
            {
                return Task.FromResult<List<TreeViewItem<TreeFoo>>?>(
                [
                    new TreeViewItem<TreeFoo>(items[1].Value) { Text = items[1].Text }
                ]);
            }));
            pb.Add(a => a.Items, items);
        });

        var input = cut.FindComponent<BootstrapInput<string?>>();
        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(items[1]));
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(items[1].Text));
        Assert.Equal(items[1].Text, cut.Find(".active .tree-node-text").TextContent);

        await cut.InvokeAsync(() => input.Instance.OnEscAsync!(string.Empty));
        Assert.Equal(items[1].Text, cut.Find(".active .tree-node-text").TextContent);
    }

    [Fact]
    public async Task Search_CheckedItem_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        List<TreeViewItem<TreeFoo>>? checkedItems = null;
        List<TreeViewItem<TreeFoo>> searchItems =
        [
            new(new TreeFoo { Id = items[0].Value.Id, Text = items[0].Value.Text }) { Text = items[0].Text }
        ];
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowSearch, true);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.OnSearchAsync, _ => Task.FromResult<List<TreeViewItem<TreeFoo>>?>(searchItems));
            pb.Add(a => a.OnTreeItemChecked, result =>
            {
                checkedItems = result;
                return Task.CompletedTask;
            });
        });

        var input = cut.FindComponent<BootstrapInput<string?>>();
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(items[0].Text));

        var checkbox = cut.FindComponent<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(checkbox.Instance.OnToggleClick);
        Assert.NotNull(checkedItems);
        Assert.Single(checkedItems);
        Assert.Equal(items[0].Value.Id, checkedItems[0].Value.Id);
        Assert.Equal(CheckboxState.Checked, items[0].CheckedState);

        await cut.InvokeAsync(checkbox.Instance.OnToggleClick);
        Assert.Empty(checkedItems);
        Assert.Equal(CheckboxState.UnChecked, items[0].CheckedState);

        searchItems = [new(new TreeFoo { Id = "NotFound", Text = "NotFound" }) { Text = "NotFound" }];
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(string.Empty));
        checkbox = cut.FindComponent<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(checkbox.Instance.OnToggleClick);
        Assert.Empty(checkedItems);

        searchItems = [items[0]];
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(string.Empty));
        checkbox = cut.FindComponent<Checkbox<TreeViewItem<TreeFoo>>>();
        await cut.InvokeAsync(checkbox.Instance.OnToggleClick);
        Assert.Single(checkedItems);
        Assert.Same(items[0], checkedItems[0]);
    }

    [Fact]
    public async Task Search_CheckedItem_Cascade_Ok()
    {
        var root = new TreeViewItem<TreeFoo>(new TreeFoo { Id = "Root", Text = "Root" }) { Text = "Root" };
        var child = new TreeViewItem<TreeFoo>(new TreeFoo { Id = "Child", Text = "Child" }) { Text = "Child", Parent = root };
        root.Items.Add(child);
        List<TreeViewItem<TreeFoo>>? checkedItems = null;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowSearch, true);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.AutoCheckChildren, true);
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.Items, new List<TreeViewItem<TreeFoo>> { root });
            pb.Add(a => a.OnSearchAsync, _ => Task.FromResult<List<TreeViewItem<TreeFoo>>?>(
            [
                new(new TreeFoo { Id = root.Value.Id, Text = root.Value.Text }) { Text = root.Text }
            ]));
            pb.Add(a => a.OnTreeItemChecked, result =>
            {
                checkedItems = result;
                return Task.CompletedTask;
            });
        });

        var input = cut.FindComponent<BootstrapInput<string?>>();
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(root.Text));
        var checkbox = cut.FindComponent<Checkbox<TreeViewItem<TreeFoo>>>();

        await cut.InvokeAsync(() => checkbox.Instance.SetState(CheckboxState.Indeterminate));
        Assert.Empty(checkedItems!);
        Assert.Equal(CheckboxState.Indeterminate, root.CheckedState);
        Assert.Equal(CheckboxState.UnChecked, child.CheckedState);

        await cut.InvokeAsync(() => checkbox.Instance.SetState(CheckboxState.Checked));
        Assert.Equal(2, checkedItems!.Count);
        Assert.Equal(CheckboxState.Checked, root.CheckedState);
        Assert.Equal(CheckboxState.Checked, child.CheckedState);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Search_CheckedStateUsesOriginalTree_Ok(bool useCustomComparer)
    {
        var parent = CreateTreeItem("parent");
        var child = CreateTreeItem("child");
        child.Parent = parent;
        child.CheckedState = CheckboxState.Checked;
        parent.Items = [child, CreateTreeItem("hidden")];

        var result = CreateTreeItem(useCustomComparer ? "result-parent" : "parent", parent.Value.Text);
        result.IsExpand = true;
        result.Items = [CreateTreeItem(useCustomComparer ? "result-child" : "child", child.Value.Text)];
        var remote = CreateTreeItem("remote");
        remote.CheckedState = CheckboxState.Checked;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, [parent]);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.OnSearchAsync, _ => Task.FromResult<List<TreeViewItem<TreeFoo>>?>([result, remote]));
            if (useCustomComparer)
            {
                pb.Add(a => a.ModelEqualityComparer, static (x, y) => x.Text == y.Text);
            }
        });

        await cut.InvokeAsync(() => cut.Instance.SearchAsync("child"));
        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[2].Instance.State);
        Assert.Same(child, Assert.Single(cut.Instance.GetCheckedItems()));

        await cut.InvokeAsync(cut.Instance.ClearCheckedItems);
        Assert.All(checkboxes, checkbox => Assert.Equal(CheckboxState.UnChecked, checkbox.Instance.State));
        Assert.Empty(cut.Instance.GetCheckedItems());

        await cut.InvokeAsync(checkboxes[1].Instance.OnToggleClick);
        Assert.Same(child, Assert.Single(cut.Instance.GetCheckedItems()));
        Assert.Equal(CheckboxState.Indeterminate, parent.CheckedState);
        Assert.Equal(CheckboxState.Indeterminate, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Indeterminate, Assert.Single(await cut.Instance.GetParentsState([0])));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Search_LazyLoadOnlyDerivesCheckedStateForOriginalNode_Ok(bool useOriginalNode)
    {
        var source = CreateTreeItem("parent");
        var result = useOriginalNode ? source : CreateTreeItem("parent");
        result.HasChildren = true;
        var child = CreateTreeItem("loaded-child");
        child.CheckedState = CheckboxState.Checked;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, [source]);
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.AutoCheckParent, true);
            pb.Add(a => a.OnSearchAsync, _ => Task.FromResult<List<TreeViewItem<TreeFoo>>?>([result]));
            pb.Add(a => a.OnExpandNodeAsync, _ => Task.FromResult<IEnumerable<TreeViewItem<TreeFoo>>>([child]));
        });

        await cut.InvokeAsync(() => cut.Instance.SearchAsync("parent"));
        var row = cut.FindComponent<TreeViewRow<TreeFoo>>().Instance;
        await cut.InvokeAsync(() => row.OnToggleNodeAsync!(row.Item));

        var expected = useOriginalNode ? CheckboxState.Checked : CheckboxState.UnChecked;
        var checkboxes = cut.FindComponents<Checkbox<TreeViewItem<TreeFoo>>>();
        Assert.Equal(expected, checkboxes[0].Instance.State);
        Assert.Equal(CheckboxState.Checked, checkboxes[1].Instance.State);

        cut.Render(pb => pb.Add(a => a.Items, [source]));
        Assert.Equal(expected, source.CheckedState);
    }

    [Fact]
    public async Task Search_AccordionAndKeyboardUseSearchRoots_Ok()
    {
        var first = CreateBranch("first", true);
        var second = CreateBranch("second", false);
        var hidden = CreateBranch("hidden", true);
        var firstResult = CreateBranch("first", true);
        var secondResult = CreateBranch("second", false);
        TreeViewItem<TreeFoo>? clicked = null;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, [first, second, hidden]);
            pb.Add(a => a.IsAccordion, true);
            pb.Add(a => a.EnableKeyboard, true);
            pb.Add(a => a.OnSearchAsync, text => Task.FromResult<List<TreeViewItem<TreeFoo>>?>(text == null ? null : [firstResult, secondResult]));
            pb.Add(a => a.OnTreeItemClick, item =>
            {
                clicked = item;
                return Task.CompletedTask;
            });
        });

        await cut.InvokeAsync(() => cut.Instance.SearchAsync("filter"));
        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(secondResult));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowRight"));
        Assert.False(firstResult.IsExpand);
        Assert.True(secondResult.IsExpand);

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        Assert.Same(firstResult, clicked);

        await cut.InvokeAsync(() => cut.Instance.SearchAsync(null));
        Assert.False(first.IsExpand);
        Assert.True(second.IsExpand);
        Assert.True(hidden.IsExpand);
        Assert.Equal(first.Text, cut.Find(".active .tree-node-text").TextContent);

        static TreeViewItem<TreeFoo> CreateBranch(string id, bool isExpand)
        {
            var item = CreateTreeItem(id);
            item.IsExpand = isExpand;
            item.Items.Add(CreateTreeItem($"{id}-child"));
            return item;
        }
    }

    [Fact]
    public async Task Search_WithoutOriginalItems_PreservesResultState_Ok()
    {
        var remote = CreateTreeItem("remote");
        remote.CheckedState = CheckboxState.Checked;
        var allowClick = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowCheckbox, true);
            pb.Add(a => a.ClickToggleCheck, true);
            pb.Add(a => a.OnBeforeTreeItemClick, _ => allowClick.Task);
            pb.Add(a => a.OnSearchAsync, _ => Task.FromResult<List<TreeViewItem<TreeFoo>>?>([remote]));
        });

        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(remote));
        await cut.InvokeAsync(() => cut.Instance.SearchAsync("remote"));
        cut.Contains("table-loading");

        cut.Render(pb => pb.Add(a => a.Items, []));
        Assert.Equal(remote.Text, cut.Find(".active .tree-node-text").TextContent);
        Assert.Equal(CheckboxState.Checked, cut.FindComponent<Checkbox<TreeViewItem<TreeFoo>>>().Instance.State);
        Assert.Empty(cut.Instance.GetCheckedItems());

        var row = cut.FindComponent<TreeViewRow<TreeFoo>>().Instance;
        var click = cut.InvokeAsync(() => row.OnClick!(remote));
        cut.Render(pb => pb.Add(a => a.Items, null));
        await cut.InvokeAsync(cut.Instance.ClearCheckedItems);
        Assert.Equal(CheckboxState.Checked, remote.CheckedState);

        allowClick.SetResult(true);
        await click;
        Assert.Equal(CheckboxState.UnChecked, remote.CheckedState);
    }

    [Fact]
    public async Task Search_NullBranches_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        List<TreeViewItem<TreeFoo>>? searchResult = [items[0]];
        var searchCount = 0;
        string? searchText = string.Empty;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowSearch, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.OnSearchAsync, text =>
            {
                searchCount++;
                searchText = text;
                return Task.FromResult<List<TreeViewItem<TreeFoo>>?>(searchResult);
            });
        });
        var input = cut.FindComponent<BootstrapInput<string?>>();

        await cut.InvokeAsync(() => cut.Instance.SetActiveItem((TreeViewItem<TreeFoo>?)null));
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(string.Empty));
        Assert.Empty(cut.FindAll(".tree-content.active"));

        searchResult = [];
        await cut.InvokeAsync(() => cut.Instance.SearchAsync("no match"));
        Assert.Empty(cut.FindAll(".tree-content"));

        searchResult = null;
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(string.Empty));
        Assert.Equal(9, cut.FindAll(".tree-content").Count);

        await cut.InvokeAsync(() => input.Instance.OnEscAsync!(string.Empty));
        Assert.Equal(9, cut.FindAll(".tree-content").Count);
        Assert.Equal(4, searchCount);
        Assert.Null(searchText);

        cut.Render(pb =>
        {
            pb.Add(a => a.Items, items);
            pb.Add(a => a.OnSearchAsync, null);
        });
        input = cut.FindComponent<BootstrapInput<string?>>();
        await cut.InvokeAsync(() => input.Instance.OnEnterAsync!(string.Empty));
        Assert.Equal(9, cut.FindAll(".tree-content").Count);
    }

    [Fact]
    public async Task KeyBoard_Ok()
    {
        List<TreeFoo> data =
        [
            new() { Text = "1010", Id = "1010" },
            new() { Text = "1020", Id = "1020" },
            new() { Text = "1030", Id = "1030" },

            new() { Text = "1020-01", Id = "1020-01", ParentId = "1020" },
            new() { Text = "1020-02", Id = "1020-02", ParentId = "1020" },

            new() { Text = "1020-02-01", Id = "1020-02-01", ParentId = "1020-02" },
            new() { Text = "1020-02-02", Id = "1020-02-02", ParentId = "1020-02" },

            new() { Text = "1020-02-02-01", Id = "1020-02-02-01", ParentId = "1020-02-02" },
            new() { Text = "1020-02-02-02", Id = "1020-02-02-02", ParentId = "1020-02-02" }
        ];

        var items = TreeFoo.CascadingTree(data);
        items[0].IsActive = true;
        items[1].IsExpand = true;
        items[1].Items[1].IsExpand = true;
        items[1].Items[1].Items[1].IsExpand = true;

        var activeItemText = "1010";
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.EnableKeyboard, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.OnTreeItemClick, new Func<TreeViewItem<TreeFoo>, Task>(treeViewItem =>
            {
                activeItemText = treeViewItem.Text;
                return Task.CompletedTask;
            }));
        });
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowDown"));
        Assert.Equal("1030", activeItemText);

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowUp"));
        Assert.Equal("1010", activeItemText);
    }

    [Fact]
    public async Task ToggleExpand_Ok()
    {
        List<TreeFoo> data =
        [
            new() { Text = "1010", Id = "1010" },
            new() { Text = "1010-01", Id = "1010-01", ParentId = "1010" },
        ];

        var items = TreeFoo.CascadingTree(data);
        items[0].IsActive = true;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.EnableKeyboard, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.ScrollIntoViewOptions, new ScrollIntoViewOptions() { Behavior = ScrollIntoViewBehavior.Auto });
        });
        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowRight"));
        cut.Contains("node-icon visible fa-solid fa-caret-right fa-rotate-90");

        await cut.InvokeAsync(() => cut.Instance.TriggerKeyDown("ArrowLeft"));
        cut.Contains("node-icon visible fa-solid fa-caret-right");
    }

    [Fact]
    public async Task ShowToolbar_Ok()
    {
        List<TreeFoo> data =
        [
            new() { Text = "1010", Id = "1010" },
            new() { Text = "1010-01", Id = "1010-01", ParentId = "1010" },
        ];

        var items = TreeFoo.CascadingTree(data);
        items[0].IsActive = true;
        var count = 0;
        var edit = false;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.ShowToolbar, true);
            pb.Add(a => a.ShowToolbarCallback, foo =>
            {
                count++;
                return Task.FromResult(true);
            });
            pb.Add(a => a.Items, items);
            pb.Add(a => a.OnUpdateCallbackAsync, (foo, text) =>
            {
                edit = true;
                return Task.FromResult(true);
            });
        });

        // 节点未展开只回调一次
        Assert.Equal(1, count);

        // 点击确定按钮
        var button = cut.Find(".popover-body .btn-primary");
        await cut.InvokeAsync(() => button.Click());
        Assert.True(edit);

        cut.Render(pb =>
        {
            pb.Add(a => a.ToolbarTemplate, foo => builder =>
            {
                builder.AddContent(0, new MarkupString("<div class=\"test-toolbar-template\">foo.Text</div>"));
            });
        });
        Assert.Contains("test-toolbar-template", cut.Markup);
    }

    [Fact]
    public async Task AllowDrag_Ok()
    {
        TreeViewDragContext<TreeFoo>? treeDragContext = null;
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.AllowDrag, true);
            pb.Add(a => a.Items, TreeFoo.GetTreeItems());
            pb.Add(a => a.OnDragItemEndAsync, context =>
            {
                treeDragContext = context;
                return Task.CompletedTask;
            });
        });

        await cut.Instance.TriggerDragEnd(1, 2, false);
        cut.Render();

        Assert.NotNull(treeDragContext);
        Assert.NotNull(treeDragContext.Target);
        Assert.NotNull(treeDragContext.Source);
        Assert.False(treeDragContext.IsChildren);
    }

    [Fact]
    public async Task IsAutoScrollIntoView_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        ScrollIntoViewOptions? options = null;
        Context.JSInterop.SetupVoid("scroll", invocationMatcher =>
        {
            options = invocationMatcher.Arguments[1] as ScrollIntoViewOptions;
            return true;
        }).SetVoidResult();
        var cut = Context.Render<TreeView<TreeFoo>>(pb =>
        {
            pb.Add(a => a.Items, items);
            pb.Add(a => a.IsAutoScrollIntoView, true);
        });
        Assert.Null(options);

        cut.Render(pb =>
        {
            pb.Add(a => a.ScrollIntoViewOptions, new ScrollIntoViewOptions()
            {
                Behavior = ScrollIntoViewBehavior.Smooth,
                Inline = ScrollIntoViewInline.Center,
                Block = ScrollIntoViewBlock.Center
            });
        });
        await cut.InvokeAsync(() => cut.Instance.SetActiveItem(items.First()));
        Assert.NotNull(options);
    }

    private static TreeViewItem<TreeFoo> CreateTreeItem(string id, string? text = null) =>
        new(new TreeFoo { Id = id, Text = text ?? id }) { Text = text ?? id };

    class MockTree<TItem> : TreeView<TItem> where TItem : class
    {
        public bool TestComparerItem(TItem? a, TItem? b) => base.Equals(a, b);
    }

    private class Cat
    {
        [CatKey]
        public int Id { get; set; }
    }

    [AttributeUsage(AttributeTargets.Property)]
    private class CatKeyAttribute : Attribute
    {

    }

    class MockTreeItem(TreeFoo foo) : IExpandableNode<TreeFoo>
    {
        public bool IsExpand { get; set; }

        /// <summary>
        /// 获得/设置 父级节点
        /// </summary>
        public IExpandableNode<TreeFoo>? Parent { get; set; }

        [NotNull]
        public IEnumerable<IExpandableNode<TreeFoo>>? Items { get; set; } = [];

        [NotNull]
        public TreeFoo? Value { get; set; } = foo;

        public bool HasChildren { get; set; }
    }

    private static async Task<IEnumerable<TreeViewItem<TreeFoo>>> OnExpandNodeAsync(TreeFoo item)
    {
        await Task.Yield();
        return new TreeViewItem<TreeFoo>[]
        {
            new(new TreeFoo() { Id = $"{item.Id}-101", ParentId = item.Id })
            {
                Text = "懒加载子节点1",
                HasChildren = true
            },
            new(new TreeFoo(){ Id = $"{item.Id}-102", ParentId = item.Id })
            {
                Text = "懒加载子节点2"
            }
        };
    }

    private class Dummy : IEqualityComparer<Dummy>
    {
        public int Id { get; set; }

        public bool Equals(Dummy? x, Dummy? y)
        {
            var ret = false;
            if (x != null && y != null)
            {
                ret = x.Id == y.Id;
            }
            return ret;
        }

        public int GetHashCode([DisallowNull] Dummy obj) => obj.GetHashCode();
    }

    private class Dog { }
}
