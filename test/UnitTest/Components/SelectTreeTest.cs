// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace UnitTest.Components;

public class SelectTreeTest : BootstrapBlazorTestBase
{
    [Fact]
    public void Items_Ok()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(a => a.CanExpandWhenDisabled, false);
            builder.Add(p => p.ShowIcon, true);
            builder.Add(p => p.ModelEqualityComparer, (s1, s2) => { return true; });
            builder.Add(p => p.OnExpandNodeAsync, (s) => { return Task.FromResult(new List<TreeViewItem<string>>().AsEnumerable()); });
            builder.Add(p => p.CustomKeyAttribute, typeof(string));
        });
        cut.Contains("select dropdown select-tree");
    }

    [Fact]
    public void Color_Ok()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
            builder.Add(p => p.Color, Color.Primary);
        });

        Assert.Contains("border-primary", cut.Markup);
    }

    [Fact]
    public void Edit_Ok()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
            builder.Add(p => p.IsEditable, true);
        });
        var input = cut.Find(".dropdown-toggle input");
        cut.InvokeAsync(() => input.Change("123"));
        Assert.Equal("123", cut.Instance.Value);
    }

    [Fact]
    public void IsShowLabel_Ok()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
            builder.Add(p => p.ShowLabel, true);
            builder.Add(p => p.DisplayText, "test-showLabel");
        });

        Assert.Contains("test-showLabel", cut.Markup);
    }

    [Fact]
    public async Task Value_Null()
    {
        var model = new Foo();
        var cut = Context.Render<ValidateForm>(builder =>
        {
            builder.Add(c => c.Model, model);
            builder.AddChildContent<SelectTree<string>>(c =>
            {
                c.Add(p => p.Items, BindItems);
                c.Add(p => p.Value, model.Name);
                c.Add(p => p.ValueChanged, EventCallback.Factory.Create<string?>(this, s => model.Name = s));
                c.Add(p => p.ValueExpression, Utility.GenerateValueExpression(model, nameof(model.Name), typeof(string)));
            });
        });
        await cut.InvokeAsync(() => cut.Find("form").Submit());
        cut.Contains("class=\"form-select form-control border-success modified valid is-valid\"");
        cut.Contains("value=\"Test1\"");
    }

    [Fact]
    public async Task Valid_Ok()
    {
        var model = new Foo() { Name = "Test" };
        var cut = Context.Render<ValidateForm>(builder =>
        {
            builder.Add(c => c.Model, model);
            builder.AddChildContent<SelectTree<string>>(c =>
            {
                c.Add(p => p.Items, BindItems);
                c.Add(p => p.Value, model.Name);
                c.Add(p => p.ValueChanged, EventCallback.Factory.Create<string?>(this, s => model.Name = s));
                c.Add(p => p.ValueExpression, Utility.GenerateValueExpression(model, nameof(model.Name), typeof(string)));
            });
        });
        await cut.InvokeAsync(() => cut.Find("form").Submit());
        cut.Contains("border-success valid is-valid");
    }

    [Fact]
    public void PlaceHolder_Ok()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
            builder.Add(p => p.PlaceHolder, "Please input value");
        });
        cut.Contains("Please input value");
    }

    [Fact]
    public async Task ItemChanged_Ok()
    {
        var changed = 0;
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
            builder.Add(p => p.OnSelectedItemChanged, v =>
            {
                changed++;
                return Task.CompletedTask;
            });
        });
        Assert.Equal(1, changed);

        // 展开第一个候选项
        var icon = cut.Find(".node-icon");
        await cut.InvokeAsync(() => icon.Click());
        Assert.Equal(1, changed);

        // 点击第二个节点
        var nodes = cut.FindAll(".tree-node");
        await cut.InvokeAsync(() => nodes[1].Click());
        Assert.Equal(2, changed);
    }

    [Fact]
    public void StringComparison_Ok()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
            builder.Add(p => p.StringComparison, StringComparison.CurrentCultureIgnoreCase);
        });

        Assert.Equal(StringComparison.CurrentCultureIgnoreCase, cut.Instance.StringComparison);
    }

    [Fact]
    public async Task OnSelectedItemChanged_Ok()
    {
        var res = false;
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
            builder.Add(p => p.OnSelectedItemChanged, new Func<string, Task>(s =>
            {
                res = true;
                return Task.CompletedTask;
            }));
        });
        await cut.InvokeAsync(() => cut.Find(".tree-node").Click());

        Assert.True(res);
    }

    [Fact]
    public void RetrieveId_Ok()
    {
        var cut = Context.Render<MockSelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
        });
        Assert.True(cut.Instance.TestRetrieveId());
    }

    [Fact]
    public void IsPopover_Ok()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, BindItems);
        });
        cut.Contains("data-bs-toggle=\"dropdown\"");

        cut.Render(pb =>
        {
            pb.Add(a => a.IsPopover, true);
        });
        cut.DoesNotContain("data-bs-toggle=\"dropdown\"");
    }

    [Fact]
    public void IsActive_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<SelectTree<TreeFoo>>(builder =>
        {
            builder.Add(p => p.Items, items);
            builder.Add(p => p.Value, new TreeFoo() { Id = "1020", Text = "Navigation Two" });
        });
        var nodes = cut.FindAll(".tree-content");
        Assert.Equal(3, nodes.Count);
        Assert.Contains("active", nodes[1].ClassName);
    }

    [Fact]
    public void ShowSearch_Ok()
    {
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<SelectTree<TreeFoo>>(builder =>
        {
            builder.Add(p => p.Items, items);
            builder.Add(p => p.Value, new TreeFoo() { Id = "1020", Text = "Navigation Two" });
            builder.Add(p => p.ShowSearch, true);
        });
        cut.Contains("tree-search");

        cut.Render(pb =>
        {
            pb.Add(a => a.ShowResetSearchButton, true);
        });
        cut.Contains("tree-search-reset");
    }

    [Fact]
    public async Task OnSearchAsync_Ok()
    {
        var key = "";
        var items = TreeFoo.GetTreeItems();
        var cut = Context.Render<SelectTree<TreeFoo>>(builder =>
        {
            builder.Add(a => a.ShowSearch, true);
            builder.Add(a => a.OnSearchAsync, new Func<string?, Task<List<TreeViewItem<TreeFoo>>?>>(v =>
            {
                key = v;
                return Task.FromResult<List<TreeViewItem<TreeFoo>>?>(string.IsNullOrEmpty(v)
                    ? null
                    : [new TreeViewItem<TreeFoo>(new TreeFoo()) { Text = v }]);
            }));
            builder.Add(a => a.Items, items);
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
    public async Task LoadItemsAsync_SynchronizesSelectionAndReusesItems()
    {
        var calls = 0;
        var changed = new List<string>();
        var items = new List<TreeViewItem<string>>
        {
            new("parent")
            {
                Text = "Parent",
                Items = [new("child") { Text = "Child" }]
            }
        };
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Value, "child");
            builder.Add(p => p.OnLoadItemsAsync, () =>
            {
                calls++;
                return Task.FromResult(items);
            });
            builder.Add(p => p.OnSelectedItemChanged, value =>
            {
                changed.Add(value);
                return Task.CompletedTask;
            });
        });

        Assert.Equal(0, calls);
        Assert.Empty(changed);
        Assert.Equal("child", cut.Find(".dropdown-toggle input").GetAttribute("value"));
        Assert.Equal("true", cut.Find(".dropdown-menu").GetAttribute("aria-busy"));
        Assert.Empty(cut.FindComponents<TreeView<string>>());

        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());

        Assert.Equal(1, calls);
        Assert.Equal(["child"], changed);
        Assert.True(items[0].Items![0].IsActive);
        Assert.Equal("Child", cut.Find(".dropdown-toggle input").GetAttribute("value"));
        Assert.Null(cut.Find(".dropdown-menu").GetAttribute("aria-busy"));
        Assert.Single(cut.FindComponents<TreeView<string>>());

        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());
        Assert.Equal(1, calls);
        Assert.Single(changed);
    }

    [Fact]
    public async Task LoadItemsAsync_UsesActiveItemWhenValueIsNull()
    {
        var changed = new List<string>();
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.OnLoadItemsAsync, () => Task.FromResult(new List<TreeViewItem<string>>
            {
                new("selected") { Text = "Selected", IsActive = true }
            }));
            builder.Add(p => p.OnSelectedItemChanged, value =>
            {
                changed.Add(value);
                return Task.CompletedTask;
            });
        });

        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());

        Assert.Equal("selected", cut.Instance.Value);
        Assert.Equal("Selected", cut.Find(".dropdown-toggle input").GetAttribute("value"));
        Assert.Equal(["selected"], changed);
    }

    [Fact]
    public async Task LoadItemsAsync_ExplicitItemsTakePrecedence()
    {
        var calls = 0;
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, new List<TreeViewItem<string>>());
            builder.Add(p => p.OnLoadItemsAsync, () =>
            {
                calls++;
                return Task.FromResult(new List<TreeViewItem<string>>());
            });
        });

        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());

        Assert.Equal(0, calls);
        Assert.Null(cut.Find(".dropdown-menu").GetAttribute("aria-busy"));
        Assert.Single(cut.FindComponents<TreeView<string>>());
    }

    [Fact]
    public async Task LoadItemsAsync_DisabledUntilEnabled()
    {
        var calls = 0;
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.IsDisabled, true);
            builder.Add(p => p.OnLoadItemsAsync, () =>
            {
                calls++;
                return Task.FromResult(new List<TreeViewItem<string>>());
            });
        });

        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());
        Assert.Equal(0, calls);
        Assert.Equal("true", cut.Find(".dropdown-menu").GetAttribute("aria-busy"));

        cut.Render(builder => builder.Add(p => p.IsDisabled, false));
        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());
        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());
        Assert.Equal(1, calls);
        Assert.Null(cut.Find(".dropdown-menu").GetAttribute("aria-busy"));
    }

    [Fact]
    public async Task LoadItemsAsync_ConcurrentCallsLoadOnlyOnce()
    {
        var calls = 0;
        var pending = new TaskCompletionSource<List<TreeViewItem<string>>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cut = Context.Render<SelectTree<string>>(builder => builder.Add(p => p.OnLoadItemsAsync, () =>
        {
            calls++;
            return pending.Task;
        }));

        var firstLoad = cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());
        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());
        Assert.Equal(1, calls);
        Assert.Equal("true", cut.Find(".dropdown-menu").GetAttribute("aria-busy"));

        pending.SetResult([new("loaded") { Text = "Loaded" }]);
        await firstLoad;
        Assert.Equal(1, calls);
        Assert.Contains("Loaded", cut.Markup);
    }

    [Fact]
    public async Task LoadItemsAsync_RetriesAfterFailure()
    {
        var calls = 0;
        var cut = Context.Render<SelectTree<string>>(builder => builder.Add(p => p.OnLoadItemsAsync, () =>
        {
            calls++;
            return calls == 1
                ? Task.FromException<List<TreeViewItem<string>>>(new InvalidOperationException("Load failed"))
                : Task.FromResult(new List<TreeViewItem<string>> { new("loaded") { Text = "Loaded" } });
        }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => cut.InvokeAsync(() => cut.Instance.LoadItemsAsync()));
        Assert.Equal("true", cut.Find(".dropdown-menu").GetAttribute("aria-busy"));

        await cut.InvokeAsync(() => cut.Instance.LoadItemsAsync());
        Assert.Equal(2, calls);
        Assert.Contains("Loaded", cut.Markup);
    }

    [Fact]
    public async Task EditableValue_CanChangeBeforeItemsLoad()
    {
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.IsEditable, true);
            builder.Add(p => p.OnLoadItemsAsync, () => Task.FromResult(new List<TreeViewItem<string>>()));
        });

        await cut.InvokeAsync(() => cut.Find(".dropdown-toggle input").Change("typed"));
        Assert.Equal("typed", cut.Instance.Value);
    }

    [Fact]
    public void Selection_SynchronizesAfterItemsMutate()
    {
        var items = new List<TreeViewItem<string>> { new("first") { Text = "First" } };
        var cut = Context.Render<SelectTree<string>>(builder =>
        {
            builder.Add(p => p.Items, items);
            builder.Add(p => p.Value, "first");
        });
        var added = new TreeViewItem<string>("second") { Text = "Second" };
        items.Add(added);

        cut.Render(builder => builder.Add(p => p.Value, "second"));

        Assert.True(added.IsActive);
        Assert.Equal("Second", cut.Find(".dropdown-toggle input").GetAttribute("value"));
    }

    private List<TreeViewItem<string>> BindItems { get; } =
    [
        new TreeViewItem<string>("Test1")
        {
            Text ="Test1",
            Icon = "fa-solid fa-folder",
            ExpandIcon = "fa-solid fa-folder-open",
            CheckedState =CheckboxState.Checked,
            IsActive = true,
            Items =
            [
                new TreeViewItem<string>("Test1-1")
                {
                    Text ="Test1-1",
                    Icon = "fa-solid fa-folder",
                    ExpandIcon = "fa-solid fa-folder-open",
                    Items =
                    [
                        new TreeViewItem<string>("Test1-1-1") { Text = "Test1-1-1", Icon = "fa-solid fa-file" },
                        new TreeViewItem<string>("Test1-1-2") { Text = "Test1-1-2", Icon = "fa-solid fa-file" }
                    ]
                }
            ]
        }
    ];

    private class MockSelectTree<TValue> : SelectTree<TValue>
    {
        public bool TestRetrieveId()
        {
            return base.RetrieveId() == $"{Id}_input";
        }
    }
}
