// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

sealed class InternalTableSelectionTracker<TItem>(Func<TItem?, TItem?, bool> comparer) where TItem : class
{
    private const int MaxPartialRenderRows = 16;

    private readonly record struct TrackingState(
        bool IsInternal,
        List<TItem> PreviousSelectedRows,
        List<TItem> SelectedRowsRef,
        IEnumerable<TItem>? ItemsRef,
        IDynamicObjectContext? DynamicContextRef,
        TItem? ClickedRow = null);

    private bool _renderSelectionRowsOnly;
    private List<TItem> _changedRows = [];
    private TrackingState? _state;

    public bool ShouldRender(TItem item)
    {
        if (!_renderSelectionRowsOnly)
        {
            return true;
        }

        return Contains(_changedRows, item);
    }

    public void MarkSelectionChanged(IEnumerable<TItem> items, List<TItem> selectedRows, IEnumerable<TItem>? dataItems, IDynamicObjectContext? dynamicContext)
    {
        _state = new(true, [.. selectedRows], selectedRows, dataItems, dynamicContext);
        _changedRows = [.. items];
        _renderSelectionRowsOnly = true;
    }

    public void BeginClickRowTracking(TItem clickedRow, List<TItem> selectedRows, IEnumerable<TItem>? dataItems, IDynamicObjectContext? dynamicContext)
    {
        _state ??= new(false, [.. selectedRows], selectedRows, dataItems, dynamicContext, clickedRow);
    }

    public bool TryPreserve(bool canPreserve, List<TItem> selectedRows, IEnumerable<TItem>? dataItems, IDynamicObjectContext? dynamicContext)
    {
        if (_state is not { } state)
        {
            return false;
        }

        _state = null;
        if (!canPreserve
            || !ReferenceEquals(state.ItemsRef, dataItems)
            || !ReferenceEquals(state.DynamicContextRef, dynamicContext))
        {
            return false;
        }

        var diff = ComputeDiff(state.PreviousSelectedRows, selectedRows);
        if (state.IsInternal)
        {
            foreach (var item in _changedRows)
            {
                if (!Contains(diff, item))
                {
                    diff.Add(item);
                }
            }
        }
        else if (diff.Count == 0)
        {
            if (ReferenceEquals(state.SelectedRowsRef, selectedRows))
            {
                return false;
            }

            if (state.ClickedRow != null)
            {
                diff.Add(state.ClickedRow);
            }
        }

        if (diff.Count > MaxPartialRenderRows)
        {
            return false;
        }

        _changedRows = diff;
        _renderSelectionRowsOnly = true;
        return true;
    }

    public void Reset()
    {
        _renderSelectionRowsOnly = false;
        _state = null;
        _changedRows.Clear();
    }

    private bool Contains(List<TItem> list, TItem target)
    {
        foreach (var item in list)
        {
            if (ReferenceEquals(item, target) || comparer(item, target))
            {
                return true;
            }
        }
        return false;
    }

    private List<TItem> ComputeDiff(List<TItem> previous, List<TItem> current)
    {
        var diff = new List<TItem>(4);
        foreach (var item in previous)
        {
            if (!Contains(current, item) && !Contains(diff, item))
            {
                diff.Add(item);
            }
        }
        foreach (var item in current)
        {
            if (!Contains(previous, item) && !Contains(diff, item))
            {
                diff.Add(item);
            }
        }
        return diff;
    }
}
