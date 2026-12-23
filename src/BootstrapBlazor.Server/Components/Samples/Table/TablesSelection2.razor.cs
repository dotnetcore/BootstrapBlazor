// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.JSInterop;
using System.Data;
using System.Diagnostics;

namespace BootstrapBlazor.Server.Components.Samples.Table;

/// <summary>
/// 选择行示例代码
/// </summary>
public partial class TablesSelection2
{
    private const int RowCount = 1000;

    private const int ColumnCount = 20;

    private const string ValueColumnPrefix = "Value";

    private DataTableDynamicContext? _dynamicContext;

    private List<DynamicObject> SelectedRows { get; set; } = [];

    private int _renderedRowCount;
    private long _actionStartTs;
    private string? _lastAction;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();
        _dynamicContext = CreateDynamicContext();
    }

    private DataTableDynamicContext CreateDynamicContext()
    {
        var table = new DataTable();
        table.Columns.Add(nameof(Foo.Id), typeof(int));
        table.Columns.Add(nameof(Foo.DateTime), typeof(DateTime));
        table.Columns.Add(nameof(Foo.Name), typeof(string));
        table.Columns.Add(nameof(Foo.Address), typeof(string));
        table.Columns.Add(nameof(Foo.Count), typeof(int));
        table.Columns.Add(nameof(Foo.Complete), typeof(bool));

        var valueColumnCount = ColumnCount - table.Columns.Count;
        for (var i = 1; i <= valueColumnCount; i++)
        {
            table.Columns.Add($"{ValueColumnPrefix}{i:d2}", typeof(double));
        }

        var random = new Random();
        for (var i = 1; i <= RowCount; i++)
        {
            var row = table.NewRow();
            row[nameof(Foo.Id)] = i;
            row[nameof(Foo.DateTime)] = DateTime.Now.AddDays(i - 1);
            row[nameof(Foo.Name)] = FooLocalizer["Foo.Name", $"{i:d4}"];
            row[nameof(Foo.Address)] = FooLocalizer["Foo.Address", $"{random.Next(1000, 2000)}"];
            row[nameof(Foo.Count)] = random.Next(1, 100);
            row[nameof(Foo.Complete)] = random.Next(1, 100) > 50;
            for (var j = 1; j <= valueColumnCount; j++)
            {
                row[$"{ValueColumnPrefix}{j:d2}"] = Math.Round(random.NextDouble() * 100, 2);
            }
            table.Rows.Add(row);
        }
        table.AcceptChanges();

        return new DataTableDynamicContext(table, (context, col) =>
        {
            var fieldName = col.GetFieldName();
            col.Text = fieldName switch
            {
                nameof(Foo.DateTime) => FooLocalizer[nameof(Foo.DateTime)].Value,
                nameof(Foo.Name) => FooLocalizer[nameof(Foo.Name)].Value,
                nameof(Foo.Address) => FooLocalizer[nameof(Foo.Address)].Value,
                nameof(Foo.Count) => FooLocalizer[nameof(Foo.Count)].Value,
                nameof(Foo.Complete) => FooLocalizer[nameof(Foo.Complete)].Value,
                _ => fieldName
            };
            col.Width = fieldName switch
            {
                nameof(Foo.DateTime) => 180,
                nameof(Foo.Address) => 220,
                nameof(Foo.Name) => 120,
                _ => 120
            };
            col.Sortable = true;
        });
    }

    private string? OnSetRowClassFormatter(DynamicObject item)
    {
        Interlocked.Increment(ref _renderedRowCount);
        return null;
    }

    private Task OnSelectedRowsChanged(List<DynamicObject> items)
    {
        _lastAction = "OnSelectedRowsChanged";
        _actionStartTs = Stopwatch.GetTimestamp();
        Interlocked.Exchange(ref _renderedRowCount, 0);
        SelectedRows = items;
        return Task.CompletedTask;
    }

    private Task OnClickRowCallback(DynamicObject item)
    {
        _lastAction = "OnClickRowCallback";
        _actionStartTs = Stopwatch.GetTimestamp();
        Interlocked.Exchange(ref _renderedRowCount, 0);
        SelectedRows = [item];
        StateHasChanged();
        return Task.CompletedTask;
    }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await base.OnAfterRenderAsync(firstRender);

        if (_actionStartTs > 0)
        {
            var elapsedMs = (Stopwatch.GetTimestamp() - _actionStartTs) * 1000.0 / Stopwatch.Frequency;
            var rows = Interlocked.Exchange(ref _renderedRowCount, 0);
            var action = _lastAction;
            _actionStartTs = 0;
            _lastAction = null;

            var msg = $"[TABLE_PERF] action={action} | renderedRows={rows} | serverToAckMs={elapsedMs:F2} | selected={SelectedRows.Count}";
            System.Console.WriteLine(msg);
            try
            {
                await JSRuntime.InvokeVoidAsync("console.info", msg);
            }
            catch
            {
            }
        }
    }
}
