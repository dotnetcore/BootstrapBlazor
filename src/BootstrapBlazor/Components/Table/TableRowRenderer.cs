// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Rendering;

namespace BootstrapBlazor.Components;

internal sealed class TableRowRenderer<TItem> : IComponent where TItem : class
{
    internal const string TableParameter = nameof(TableParameter);
    internal const string ItemParameter = nameof(ItemParameter);
    internal const string RowKeyParameter = nameof(RowKeyParameter);
    internal const string IsCardViewParameter = nameof(IsCardViewParameter);
    internal const string StartIndexParameter = nameof(StartIndexParameter);
    internal const string CountParameter = nameof(CountParameter);

    private RenderHandle _renderHandle;
    private readonly RenderFragment _renderFragment;
    private Table<TItem> _table = default!;
    private TItem? _item;
    private object? _rowKey;
    private bool _isCardView;
    private int _startIndex;
    private int _count;
    private bool _hasRendered;

    public TableRowRenderer() => _renderFragment = BuildRenderTree;

    public void Attach(RenderHandle renderHandle) => _renderHandle = renderHandle;

    public Task SetParametersAsync(ParameterView parameters)
    {
        _item = null;
        _rowKey = null;
        _isCardView = false;
        _count = 0;

        foreach (var parameter in parameters)
        {
            switch (parameter.Name)
            {
                case TableParameter: _table = (Table<TItem>)parameter.Value; break;
                case ItemParameter: _item = (TItem?)parameter.Value; break;
                case RowKeyParameter: _rowKey = parameter.Value; break;
                case IsCardViewParameter: _isCardView = (bool)parameter.Value; break;
                case StartIndexParameter: _startIndex = (int)parameter.Value; break;
                case CountParameter: _count = (int)parameter.Value; break;
            }
        }

        if (!_hasRendered || _count > 0 || _table.ShouldRenderTableRow(_item!))
        {
            _hasRendered = true;
            _renderHandle.Render(_renderFragment);
        }

        return Task.CompletedTask;
    }

    private void BuildRenderTree(RenderTreeBuilder builder)
    {
        if (_count > 0)
        {
            _table.RenderDefaultRowRangeCore(builder, _startIndex, _count);
        }
        else if (_isCardView)
        {
            _table.RenderCardViewRowCore(builder, _item!, _rowKey);
        }
        else
        {
            _table.RenderTableBodyRowCore(builder, _item!);
        }
    }
}
