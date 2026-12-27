// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Routing;

namespace BootstrapBlazor.Server.Extensions;

internal static class MenusLocalizerExtensions
{
    public static List<MenuItem> GenerateMenus(this IStringLocalizer<NavMenu> localizer, IConfigurationSection configuration)
    {
        var groups = configuration.GetChildren()
            .Select(section => (
                Item: CreateItem(section),
                Count: section.GetValue<int?>("count"),
                Summary: section.GetValue<bool>("summary")))
            .ToList();
        if (groups.Count == 0)
        {
            throw new InvalidOperationException("The menu configuration in docs.json is empty.");
        }

        var total = groups.Where(group => !group.Summary)
            .Sum(group => group.Count ?? group.Item.Items.Count());
        foreach (var group in groups)
        {
            AddBadge(group.Item, group.Summary ? total : group.Count);
        }
        return groups.Select(group => (MenuItem)group.Item).ToList();

        DemoMenuItem CreateItem(IConfigurationSection section)
        {
            var textKey = section["text"];
            if (string.IsNullOrWhiteSpace(textKey))
            {
                throw new InvalidOperationException($"Menu item '{section.Path}' is missing text.");
            }

            var items = section.GetSection("items").GetChildren().Select(CreateItem).ToList();
            var url = section["url"];
            if (items.Count == 0 && string.IsNullOrWhiteSpace(url))
            {
                throw new InvalidOperationException($"Menu item '{section.Path}' has neither a URL nor child items.");
            }

            return new DemoMenuItem
            {
                Text = localizer[textKey],
                Icon = section["icon"],
                Url = url,
                Match = section.GetValue<NavLinkMatch?>("match") ?? NavLinkMatch.Prefix,
                IsNew = section.GetValue<bool>("isNew"),
                IsUpdate = section.GetValue<bool>("isUpdate"),
                Items = items
            };
        }
    }

    private static void AddBadge(DemoMenuItem item, int? count)
    {
        var itemCount = count ?? item.Items.Count();
        item.Template = CreateBadge(itemCount,
            isNew: item.Items.OfType<DemoMenuItem>().Any(i => i.IsNew),
            isUpdate: item.Items.OfType<DemoMenuItem>().Any(i => i.IsUpdate));
        foreach (var menu in item.GetAllSubItems().OfType<DemoMenuItem>().Where(i => i.IsNew || i.IsUpdate))
        {
            menu.Template = CreateBadge(0, menu.IsNew, menu.IsUpdate);
        }
    }

    private static RenderFragment CreateBadge(int count, bool isNew = false, bool isUpdate = false) => BootstrapDynamicComponent.CreateComponent<State>(new Dictionary<string, object?>
    {
        [nameof(State.Count)] = count,
        [nameof(State.IsNew)] = isNew,
        [nameof(State.IsUpdate)] = isUpdate
    }).Render();

    private class DemoMenuItem : MenuItem
    {
        public bool IsNew { get; set; }

        public bool IsUpdate { get; set; }
    }
}
