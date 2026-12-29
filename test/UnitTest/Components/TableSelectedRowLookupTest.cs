// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.ComponentModel.DataAnnotations;
using System.Data;

namespace UnitTest.Components;

public class TableSelectedRowLookupTest : BootstrapBlazorTestBase
{
    private const string RowCheckbox = ".table-cell > .form-check > input[type=checkbox]";

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void MatchingKeys_CheckRowsButNotHeaderAcrossInstances(int count)
    {
        var table = RenderTable(Rows(count), Rows(count));

        Assert.Equal(CheckboxState.Indeterminate, table.FindComponent<Checkbox<Row>>().Instance.State);
        Assert.Equal(count, table.FindAll("tbody tr.active").Count);
        Assert.Equal(count, table.FindAll("tbody " + RowCheckbox + "[checked]").Count);
    }

    [Fact]
    public void LargeSelection_DoesNotRescanSelectedKeysForEveryRow()
    {
        var items = Enumerable.Range(1, 32).Select(i => new CountingRow { Id = i }).ToList();
        var table = Context.Render<Table<CountingRow>>(pb =>
        {
            pb.Add(a => a.RenderMode, TableRenderMode.Table);
            pb.Add(a => a.IsMultipleSelect, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.SelectedRows, [.. items]);
        });

        Assert.Equal(items.Count, table.FindAll("tbody tr.active").Count);
        Assert.All(items, row => Assert.InRange(row.KeyReads, 1, items.Count - 1));
    }

    [Fact]
    public void CustomKeyAttribute_SwitchesBetweenCompositeAndDefaultKey()
    {
        var items = new List<Row>
        {
            new() { Id = 9, Code = 1 },
            new() { Id = 1, Code = 1, Group = 2 },
            new() { Id = 9, Code = 9 }
        };
        var table = RenderTable(items, Rows(5), pb => pb.Add(a => a.CustomKeyAttribute, typeof(NaturalKeyAttribute)));
        AssertRows(table, true, false, false);

        table.Render(pb => pb.Add(a => a.CustomKeyAttribute, (Type?)null));
        AssertRows(table, false, true, false);
    }

    [Fact]
    public void NullableKeys_MatchByKeyOrByReference()
    {
        var keyless = new Row();
        var items = new List<Row> { keyless, new(), new() { Id = 1 }, new() { Id = 2 } };
        var table = RenderTable(items, [keyless, null!, new() { Id = 1 }, new() { Id = 1 }, new()]);
        AssertRows(table, true, false, true, false);

        table.Render(pb => pb.Add(a => a.SelectedRows, [new(), keyless, new(), new(), new()]));
        AssertRows(table, true, false, false, false);

        table.Render(pb => pb.Add(a => a.SelectedRows, Rows(5)));
        AssertRows(table, false, false, true, true);
    }

    [Fact]
    public void KeylessTypedEquals_OnlySelectsTheSameInstance()
    {
        var selected = Enumerable.Range(1, 5).Select(i => new EquatableRow { Code = i }).ToList();
        var duplicate = new EquatableRow { Code = selected[0].Code };
        var table = Context.Render<Table<EquatableRow>>(pb =>
        {
            pb.Add(a => a.RenderMode, TableRenderMode.Table);
            pb.Add(a => a.IsMultipleSelect, true);
            pb.Add(a => a.Items, [.. selected, duplicate]);
            pb.Add(a => a.SelectedRows, selected);
        });

        // The header uses EqualityComparer<T>.Default, but row selection calls object.Equals.
        Assert.Equal(CheckboxState.Checked, table.FindComponent<Checkbox<EquatableRow>>().Instance.State);
        Assert.DoesNotContain(table.Instance.SelectedRows, row => ReferenceEquals(row, duplicate));
        AssertRows(table, true, true, true, true, true, false);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void KeylessCustomEquality_PreservesComparisonDirection(bool useComparer)
    {
        Row keyless = useComparer ? new ComparerRow { Code = 5 } : new ValueRow { Code = 5 };
        var keyed = new Row { Id = 5, Code = 5 };
        var selected = Rows(5);
        var table = RenderTable([keyless, keyed], selected);

        // Active compares the displayed row first; the checkbox compares the selected row first.
        Assert.Equal(2, table.FindAll("tbody tr.active").Count);
        Assert.Equal([false, true], table.FindAll("tbody " + RowCheckbox).Select(input => input.HasAttribute("checked")));

        selected[^1] = keyless;
        table.Render(pb => pb.Add(a => a.SelectedRows, selected));
        Assert.Equal([true, false], table.FindAll("tbody tr").Select(row => row.ClassList.Contains("active")));
        Assert.Equal(2, table.FindAll("tbody " + RowCheckbox + "[checked]").Count);
    }

    [Fact]
    public void ModelEqualityComparer_TakesPrecedenceOverKey()
    {
        var items = new List<Row> { new() { Id = 1, Code = 9 }, new() { Id = 9, Code = 1 } };
        var table = RenderTable(items, Rows(5), pb => pb.Add(a => a.ModelEqualityComparer, (x, y) => x.Code == y.Code));
        AssertRows(table, false, true);
    }

    [Fact]
    public void DynamicEqualityComparer_MatchesRecreatedRows()
    {
        using var data = new DataTable();
        data.Columns.Add("Id", typeof(int));
        for (var i = 1; i <= 6; i++)
        {
            data.Rows.Add(i);
        }
        var context = new DataTableDynamicContext(data)
        {
            UseCache = false,
            EqualityComparer = (x, y) => Equals(x?.GetValue("Id"), y?.GetValue("Id"))
        };
        var selected = context.GetItems().Cast<DynamicObject>().Take(5).ToList();
        var table = Context.Render<Table<DynamicObject>>(pb =>
        {
            pb.Add(a => a.RenderMode, TableRenderMode.Table);
            pb.Add(a => a.IsMultipleSelect, true);
            pb.Add(a => a.DynamicContext, context);
            pb.Add(a => a.SelectedRows, selected);
        });

        Assert.NotSame(selected[0], table.Instance.Rows[0]);
        Assert.Equal(table.Instance.Rows.Take(5), table.Instance.SelectedRows);
        Assert.Equal(5, table.FindAll("tbody " + RowCheckbox + "[checked]").Count);
    }

    [Theory]
    [InlineData(TableRenderMode.Table)]
    [InlineData(TableRenderMode.CardView)]
    public void OnBeforeRenderRow_UpdatesEarlierRowsBeforeTemplatesRender(TableRenderMode mode)
    {
        var items = Rows(6);
        var selected = items.Take(5).ToList();
        var table = RenderTable(items, selected, pb => pb.Add(a => a.OnBeforeRenderRow, row =>
        {
            if (row == items[^1])
            {
                selected[0] = row;
            }
        }), mode);

        AssertRows(table, false, true, true, true, true, true);
    }

    [Fact]
    public async Task DeselectAfterSelectAll_RefreshesRowsAndHeaderAsync()
    {
        var items = Rows(5);
        var table = Context.Render<Table<Row>>(pb =>
        {
            pb.Add(a => a.RenderMode, TableRenderMode.Table);
            pb.Add(a => a.IsMultipleSelect, true);
            pb.Add(a => a.Items, items);
        });
        var header = table.FindComponent<Checkbox<Row>>();
        Assert.Equal(CheckboxState.UnChecked, header.Instance.State);

        await table.InvokeAsync(header.Instance.OnToggleClick);
        Assert.Equal(CheckboxState.Checked, header.Instance.State);
        AssertRows(table, true, true, true, true, true);

        await table.InvokeAsync(() => table.Find("tbody " + RowCheckbox).Change(false));
        Assert.Equal(items.Skip(1), table.Instance.SelectedRows);
        Assert.Equal(CheckboxState.Indeterminate, header.Instance.State);
        AssertRows(table, false, true, true, true, true);
    }

    [Fact]
    public async Task HeaderToggle_OnlyReplacesSelectablePageRowsAsync()
    {
        var items = Rows(7);
        var otherPage = new Row { Id = 8 };
        var table = RenderTable(items, [.. items.Take(5), new() { Id = 1 }, otherPage, null!],
            pb => pb.Add(a => a.ShowRowCheckboxCallback, row => row.Id != 7));
        var header = table.FindComponent<Checkbox<Row>>();
        Assert.Equal(CheckboxState.Indeterminate, header.Instance.State);

        await table.InvokeAsync(header.Instance.OnToggleClick);
        Assert.Equal(CheckboxState.Checked, header.Instance.State);
        Assert.Equal([otherPage, null!, .. items.Take(6)], table.Instance.SelectedRows);

        await table.InvokeAsync(header.Instance.OnToggleClick);
        Assert.Equal(CheckboxState.UnChecked, header.Instance.State);
        Assert.Equal([otherPage, null!], table.Instance.SelectedRows);
        Assert.Empty(table.FindAll("tbody tr.active"));
    }

    [Fact]
    public async Task HeaderToggle_EmptyPagePreservesSelectionAsync()
    {
        var selected = Rows(5);
        List<Row>? notified = null;
        var table = RenderTable([], [.. selected], pb => pb.Add(a => a.SelectedRowsChanged, rows => notified = rows));
        var header = table.FindComponent<Checkbox<Row>>();
        Assert.Equal(CheckboxState.UnChecked, header.Instance.State);

        await table.InvokeAsync(header.Instance.OnToggleClick);
        Assert.Equal(selected, notified);
    }

    [Fact]
    public async Task BoundSelection_ReorderedAndShortenedRowsUseCurrentCheckboxHandlersAsync()
    {
        var items = Rows(53);
        var selected = items[^1];
        List<Row>? notified = null;
        var table = RenderTable(items, [selected], pb => pb.Add(a => a.SelectedRowsChanged, rows => notified = rows));
        AssertRows(table, items.Select(row => row == selected).ToArray());

        items.Reverse();
        items.RemoveRange(29, items.Count - 29);
        await table.InvokeAsync(() => table.Instance.QueryAsync());
        AssertRows(table, items.Select(row => row == selected).ToArray());

        await table.InvokeAsync(() => table.FindAll("tbody " + RowCheckbox)[^1].Change(true));
        Assert.Equal([selected, items[^1]], notified);
    }

    [Fact]
    public async Task Query_RebindsInstancesAndNotifiesOnlyForChangedSelectionAsync()
    {
        var items = Rows(6);
        var changes = new List<List<Row>>();
        var table = Context.Render<Table<Row>>(pb =>
        {
            pb.Add(a => a.RenderMode, TableRenderMode.Table);
            pb.Add(a => a.IsMultipleSelect, true);
            pb.Add(a => a.Items, items);
            pb.Add(a => a.SelectedRows, Rows(5));
            pb.Add(a => a.SelectedRowsChanged, rows => changes.Add(rows));
        });
        Assert.Empty(changes);
        Assert.Equal(items.Take(5), table.Instance.SelectedRows);

        items.Reverse();
        await table.InvokeAsync(() => table.Instance.QueryAsync());
        Assert.Equal(items.Skip(1), Assert.Single(changes));
        AssertRows(table, false, true, true, true, true, true);

        items.RemoveAt(1);
        await table.InvokeAsync(() => table.Instance.QueryAsync());
        Assert.Equal(2, changes.Count);
        Assert.Equal(items.Skip(1), changes[1]);
        AssertRows(table, false, true, true, true, true);
    }

    private IRenderedComponent<Table<Row>> RenderTable(List<Row> items, List<Row> selected,
        Action<ComponentParameterCollectionBuilder<Table<Row>>>? configure = null, TableRenderMode mode = TableRenderMode.Table) => Context.Render<Table<Row>>(pb =>
    {
        pb.Add(a => a.RenderMode, mode);
        pb.Add(a => a.IsMultipleSelect, true);
        pb.Add(a => a.IsKeepSelectedRows, true);
        pb.Add(a => a.SelectedRows, selected);
        pb.Add(a => a.OnQueryAsync, _ => Task.FromResult(new QueryData<Row> { Items = items, TotalCount = items.Count }));
        configure?.Invoke(pb);
    });

    private static void AssertRows<TItem>(IRenderedComponent<Table<TItem>> table, params bool[] expected) where TItem : class
    {
        var rows = table.FindAll("tbody tr, .table-row");
        Assert.Equal(expected, rows.Select(row => row.ClassList.Contains("active")));
        Assert.Equal(expected, rows.Select(row => row.QuerySelector(RowCheckbox)!.HasAttribute("checked")));
    }

    private static List<Row> Rows(int count) => Enumerable.Range(1, count).Select(i => new Row { Id = i, Code = i }).ToList();

    private sealed class CountingRow
    {
        public int KeyReads { get; private set; }

        [Key]
        public int Id
        {
            get
            {
                KeyReads++;
                return field;
            }
            init;
        }
    }

    private sealed class NaturalKeyAttribute : Attribute;

    private class Row
    {
        [Key]
        public int? Id { get; init; }

        [NaturalKey]
        public int Code { get; init; }

        [NaturalKey]
        public int Group { get; init; }
    }

    private sealed class EquatableRow : IEquatable<EquatableRow>
    {
        public int Code { get; init; }

        public bool Equals(EquatableRow? other) => Code == other?.Code;

        public override int GetHashCode() => Code;
    }

    private sealed class ValueRow : Row
    {
        public override bool Equals(object? obj) => obj is Row row && Code == row.Code;

        public override int GetHashCode() => Code;
    }

    private sealed class ComparerRow : Row, IEqualityComparer<Row>
    {
        public bool Equals(Row? x, Row? y) => x?.Code == y?.Code;

        public int GetHashCode(Row obj) => obj.Code;
    }
}
