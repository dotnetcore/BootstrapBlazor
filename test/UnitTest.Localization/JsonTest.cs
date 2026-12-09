// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Text.Json;

namespace UnitTest.Localization;

public class JsonTest
{
    [Theory]
    [InlineData("zh-CN.json")]
    [InlineData("en-US.json")]
    public void LocalizationFiles_AreValid(string localeFileName)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "../../../../../", "src", "BootstrapBlazor.Server", "Locales", localeFileName);
        Assert.True(File.Exists(path), $"Localization file not found: {path}");
        using var stream = File.OpenRead(path);
        using var document = JsonDocument.Parse(stream);
        Assert.Equal(JsonValueKind.Object, document.RootElement.ValueKind);
        var sections = document.RootElement.EnumerateObject().ToArray();
        Assert.NotEmpty(sections);
        Assert.Equal(sections.Length, sections.Select(section => section.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        foreach (var section in sections)
        {
            Assert.Equal(JsonValueKind.Object, section.Value.ValueKind);
            var entries = section.Value.EnumerateObject().ToArray();
            Assert.NotEmpty(entries);
            Assert.Equal(entries.Length, entries.Select(entry => entry.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count());
            Assert.All(entries, entry => Assert.Equal(JsonValueKind.String, entry.Value.ValueKind));
        }
    }
}
