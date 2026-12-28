// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

namespace BootstrapBlazor.Components;

internal static class KeyValueInvokerCache<TModel, TValue>
{
    private static readonly bool HasCollectibleTypeArgument = typeof(TModel).IsCollectible || typeof(TValue).IsCollectible;
    private static readonly Lazy<Func<TModel, TValue>> DefaultInvoker = new(static () => LambdaExtensions.GetKeyValue<TModel, TValue>().Compile());
    private static ConditionalWeakTable<Type, Func<TModel, TValue>>? _customInvokers;
    private static ConcurrentDictionary<Type, Func<TModel, TValue>>? _collectibleCustomInvokers;

    public static Func<TModel, TValue> GetInvoker(Type? customAttribute)
    {
        if (customAttribute == null || customAttribute == typeof(KeyAttribute))
        {
            return DefaultInvoker.Value;
        }

        if (HasCollectibleTypeArgument)
        {
            // A live attribute key must not keep an independently collectible generic argument alive.
            if (customAttribute.IsCollectible)
            {
                return LambdaExtensions.GetKeyValue<TModel, TValue>(customAttribute).Compile();
            }

            var cache = _collectibleCustomInvokers ?? LazyInitializer.EnsureInitialized(ref _collectibleCustomInvokers, static () => new());
            return cache.GetOrAdd(customAttribute, static attr => LambdaExtensions.GetKeyValue<TModel, TValue>(attr).Compile());
        }

        var invokers = _customInvokers ?? LazyInitializer.EnsureInitialized(ref _customInvokers, static () => new());
        return invokers.GetValue(customAttribute, static attr => LambdaExtensions.GetKeyValue<TModel, TValue>(attr).Compile());
    }
}
