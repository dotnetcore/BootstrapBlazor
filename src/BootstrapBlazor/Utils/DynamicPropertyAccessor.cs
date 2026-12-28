// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Linq.Expressions;
using System.Reflection;

namespace BootstrapBlazor.Components;

internal sealed class DynamicPropertyAccessor
{
    private readonly Dictionary<string, Lazy<Func<object, object?>>> _getters = new(StringComparer.Ordinal);

    internal DynamicPropertyAccessor(Type type)
    {
        foreach (var property in type.GetRuntimeProperties())
        {
            _getters.TryAdd(property.Name, new(() => CreateGetter(type, property)));
        }
    }

    public object? GetValue(object model, string fieldName) => _getters.TryGetValue(fieldName, out var getter) ? getter.Value(model) : null;

    private static Func<object, object?> CreateGetter(Type type, PropertyInfo property)
    {
        if (type.IsValueType || property.GetMethod is not { IsStatic: false } || property.GetIndexParameters().Length != 0 ||
            property.PropertyType.IsByRef || property.PropertyType.IsByRefLike || property.PropertyType.IsPointer)
        {
            return property.GetValue;
        }

        var parameter = Expression.Parameter(typeof(object));
        var body = Expression.Convert(Expression.Property(Expression.Convert(parameter, type), property), typeof(object));
        var getter = Expression.Lambda<Func<object, object?>>(body, parameter).Compile();
        return model =>
        {
            try
            {
                return getter(model);
            }
            catch (Exception ex)
            {
                // Preserve PropertyInfo.GetValue's exception contract.
                throw new TargetInvocationException(ex);
            }
        };
    }
}
