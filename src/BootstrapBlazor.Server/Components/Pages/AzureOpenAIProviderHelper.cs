// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Server.Components.Pages;

static class AzureOpenAIProviderHelper
{
    public static List<SelectedItem> GetProviders(IConfigurationSection[] sections) =>
        [.. sections.Select(section => section["Name"])
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => new SelectedItem(name!, name!))];

    public static List<SelectedItem> GetDeployments(IConfigurationSection[] sections, string? providerName)
    {
        var section = sections.FirstOrDefault(item =>
            string.Equals(item["Name"], providerName, StringComparison.Ordinal));
        var names = section?.GetSection("AzureOpenAIOption:DeploymentNames").Get<string[]>()
            ?? section?.GetSection("DeploymentNames").Get<string[]>()
            ?? [];

        return [.. names
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .Select(name => new SelectedItem(name, name))];
    }
}
