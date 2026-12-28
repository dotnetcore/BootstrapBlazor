// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace BootstrapBlazor.Components;

internal static class PropertyValueInvokerCache<TModel, TResult>
{
    private static readonly bool HasCollectibleTypeArgument = typeof(TModel).IsCollectible || typeof(TResult).IsCollectible;
    private static readonly ConditionalWeakTable<Type, ConcurrentDictionary<string, Func<TModel, TResult>>> Getters = new();
    private static readonly ConditionalWeakTable<Type, ConcurrentDictionary<string, Action<TModel, TResult>>> Setters = new();
    private static ConcurrentDictionary<Type, ConcurrentDictionary<string, Func<TModel, TResult>>>? _collectibleGetters;
    private static ConcurrentDictionary<Type, ConcurrentDictionary<string, Action<TModel, TResult>>>? _collectibleSetters;

    public static Func<TModel, TResult> GetGetter(TModel model, string fieldName)
    {
        var cache = GetCache(Getters, ref _collectibleGetters, model!.GetType());
        return cache == null ? Compile(fieldName, model) : cache.GetOrAdd(fieldName, Compile, model);

        static Func<TModel, TResult> Compile(string name, TModel state) => LambdaExtensions.GetPropertyValueLambda<TModel, TResult>(state, name).Compile();
    }

    public static Action<TModel, TResult> GetSetter(TModel model, string fieldName)
    {
        var cache = GetCache(Setters, ref _collectibleSetters, model!.GetType());
        return cache == null ? Compile(fieldName, model) : cache.GetOrAdd(fieldName, Compile, model);

        static Action<TModel, TResult> Compile(string name, TModel state) => LambdaExtensions.SetPropertyValueLambda<TModel, TResult>(state, name).Compile();
    }

    private static ConcurrentDictionary<string, TDelegate>? GetCache<TDelegate>(
        ConditionalWeakTable<Type, ConcurrentDictionary<string, TDelegate>> weakTable,
        ref ConcurrentDictionary<Type, ConcurrentDictionary<string, TDelegate>>? strongTable,
        Type type)
    {
        if (HasCollectibleTypeArgument)
        {
            // Neither the runtime type nor an independent generic argument may pin the other.
            if (type.IsCollectible && type != typeof(TModel) && type != typeof(TResult))
            {
                return null;
            }

            var table = strongTable ?? LazyInitializer.EnsureInitialized(ref strongTable, static () => new());
            return table.TryGetValue(type, out var cached)
                ? cached
                : table.GetOrAdd(type, static _ => new(StringComparer.Ordinal));
        }

        return weakTable.GetValue(type, static _ => new(StringComparer.Ordinal));
    }
}
