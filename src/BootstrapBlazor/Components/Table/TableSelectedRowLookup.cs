// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Reflection;
using System.Runtime.CompilerServices;

namespace BootstrapBlazor.Components;

internal sealed class TableSelectedRowLookup<TItem> where TItem : class
{
    private static readonly ConditionalWeakTable<Type, Func<TItem, object?>> KeyGetters = [];
    private static readonly ConditionalWeakTable<Type, ReferenceEqualityInfo> ReferenceEqualityCache = [];

    private readonly Table<TItem> _table;
    private readonly List<TItem> _items;
    private readonly Func<TItem, object?>? _getKey;
    private readonly HashSet<object>? _keys;
    private readonly HashSet<TItem?>? _references;

    public TableSelectedRowLookup(Table<TItem> table, List<TItem> items)
    {
        _table = table;
        _items = items;
        if (items.Count <= 4 || table.ModelEqualityComparer != null || table.DynamicContext?.EqualityComparer != null)
        {
            return;
        }

        var getKey = KeyGetters.GetValue(table.CustomKeyAttribute ?? typeof(KeyAttribute),
            static attr => LambdaExtensions.GetKeyValue<TItem, object>(attr).Compile());
        foreach (var row in items)
        {
            if (row != null && getKey(row) is { } key)
            {
                (_keys ??= [with(items.Count)]).Add(key);
            }
            else if (UsesReferenceEquality(row))
            {
                (_references ??= [with(ReferenceEqualityComparer.Instance)]).Add(row);
            }
            else
            {
                // A keyless row with custom equality can also match keyed rows.
                return;
            }
        }
        _getKey = getKey;
    }

    public bool Contains(TItem item, bool itemFirst = false)
    {
        if (_getKey != null)
        {
            if (item != null && _getKey(item) is { } key)
            {
                return _keys?.Contains(key) == true;
            }
            if (!itemFirst || UsesReferenceEquality(item))
            {
                return _references?.Contains(item) == true;
            }
        }

        return ContainsByModelEquality(_table, _items, item, itemFirst);
    }

    public static bool ContainsByModelEquality(Table<TItem> table, List<TItem> items, TItem? item, bool itemFirst)
    {
        foreach (var row in items)
        {
            if (itemFirst ? table.Equals(item, row) : table.Equals(row, item))
            {
                return true;
            }
        }
        return false;
    }

    private static bool UsesReferenceEquality(TItem? row) =>
        row == null || ReferenceEqualityCache.GetValue(row.GetType(), CreateReferenceEqualityInfo).IsSupported;

    private static ReferenceEqualityInfo CreateReferenceEqualityInfo(Type type)
    {
        if (typeof(IEqualityComparer<TItem>).IsAssignableFrom(type))
        {
            return new(false);
        }

        // Every runtime row type inherits or overrides object.Equals(object).
        var equals = type.GetMethod(nameof(object.Equals), 0, BindingFlags.Public | BindingFlags.Instance, null, [typeof(object)], null)!;
        return new(equals.DeclaringType == typeof(object));
    }

    private sealed record ReferenceEqualityInfo(bool IsSupported);
}
