// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Routing;
using Microsoft.Extensions.Configuration;
using System.Reflection;
using System.Text.RegularExpressions;

namespace UnitTestDocs;

public partial class MenuTest
{
    private static readonly Assembly Assembly = typeof(App).Assembly;
    private static readonly string SamplesPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../", "src", "BootstrapBlazor.Server", "Components", "Samples"));
    private static readonly Type[] RouterTable = Assembly.GetExportedTypes()
        .Where(t => t.IsDefined(typeof(RouteAttribute)) && t.IsComponentLayout() && (t.FullName?.StartsWith("BootstrapBlazor.Server.Components.Samples.") ?? false))
        .ToArray();

    [Fact]
    public void Route_Ok()
    {
        var sources = GetConfiguration("docs").GetRequiredSection("src").GetChildren().ToArray();
        var routes = RouterTable.SelectMany(t => t.GetCustomAttributes<RouteAttribute>().Select(a => a.Template.TrimStart('/'))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Assert.NotEmpty(routes);
        Assert.NotEmpty(sources);
        Assert.Empty(routes.Except(sources.Select(s => s.Key), StringComparer.OrdinalIgnoreCase));
        Assert.Empty(sources.Select(s => s.Key).Except(routes, StringComparer.OrdinalIgnoreCase));
        Assert.Empty(sources.Where(s => string.IsNullOrWhiteSpace(s.Value) ||
            !File.Exists(Path.Combine(SamplesPath, s.Value.Replace('\\', Path.DirectorySeparatorChar) + ".razor")))
            .Select(s => $"{s.Key}: {s.Value}"));
        Assert.Empty(sources.Where(s => RouterTable
            .Where(t => t.GetCustomAttributes<RouteAttribute>().Any(a => a.Template.TrimStart('/').Equals(s.Key, StringComparison.OrdinalIgnoreCase)))
            .All(t => !t.Name.Equals(Path.GetFileName(s.Value?.Replace('\\', '/')), StringComparison.Ordinal)))
            .Select(s => $"{s.Key}: {s.Value}"));
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("zh-CN")]
    public void Menu_Ok(string cultureName)
    {
        var config = GetConfiguration("docs");
        var resources = GetConfiguration($"Locales.{cultureName}").GetRequiredSection(typeof(NavMenu).FullName!);
        var routes = Assembly.GetExportedTypes()
            .SelectMany(t => t.GetCustomAttributes<RouteAttribute>().Select(a => a.Template.TrimStart('/')))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var errors = new List<string>();
        var groups = config.GetRequiredSection("menu").GetChildren().ToArray();
        Assert.NotEmpty(groups);
        foreach (var group in groups)
        {
            CheckMenu(group);
        }
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));

        void CheckMenu(IConfigurationSection item)
        {
            var text = item["text"];
            if (string.IsNullOrWhiteSpace(text) || resources[text] == null)
            {
                errors.Add($"{item.Path}: missing localization key '{text}'");
            }

            var children = item.GetSection("items").GetChildren().ToArray();
            var url = item["url"];
            if (children.Length == 0 && (string.IsNullOrWhiteSpace(url) || !routes.Contains(url.TrimStart('/'))))
            {
                errors.Add($"{item.Path}: invalid route '{url}'");
            }
            foreach (var child in children)
            {
                CheckMenu(child);
            }
        }
    }

    [Fact]
    public void Menu_GenerateFromConfiguration()
    {
        var config = GetConfiguration("docs").GetRequiredSection("menu");
        var groups = config.GetChildren().ToArray();
        var menus = GenerateMenus(config);
        Assert.Equal(groups.Length, menus.Count);
        for (var i = 0; i < groups.Length; i++)
        {
            CheckItem(groups[i], menus[i]);
            Assert.NotNull(menus[i].Template);
        }

        static void CheckItem(IConfigurationSection config, MenuItem item)
        {
            Assert.Equal(config["text"], item.Text);
            Assert.Equal(config["url"], item.Url);
            Assert.Equal(config["icon"], item.Icon);
            Assert.Equal(config.GetValue<NavLinkMatch?>("match") ?? NavLinkMatch.Prefix, item.Match);
            if (config.GetValue<bool>("isNew") || config.GetValue<bool>("isUpdate"))
            {
                Assert.NotNull(item.Template);
            }
            var children = config.GetSection("items").GetChildren().ToArray();
            var items = item.Items.ToArray();
            Assert.Equal(children.Length, items.Length);
            for (var i = 0; i < children.Length; i++)
            {
                CheckItem(children[i], items[i]);
            }
        }
    }

    [Theory]
    [InlineData(null, "sample", "missing text")]
    [InlineData("Sample", null, "neither a URL nor child items")]
    public void Menu_InvalidConfigurationFails(string? text, string? url, string expectedMessage)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["menu:0:text"] = text,
            ["menu:0:url"] = url
        }).Build().GetSection("menu");
        var exception = Assert.Throws<TargetInvocationException>(() => GenerateMenus(config));
        Assert.Contains(expectedMessage, Assert.IsType<InvalidOperationException>(exception.InnerException).Message);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("zh-CN")]
    public void Localizer_LiteralKeys(string cultureName)
    {
        var sources = GetConfiguration("docs").GetRequiredSection("src");
        var resources = GetConfiguration($"Locales.{cultureName}");
        var errors = new List<string>();
        var checkedFiles = 0;
        foreach (var router in RouterTable)
        {
            var route = router.GetCustomAttributes<RouteAttribute>().First().Template.TrimStart('/');
            var sourcePath = sources[route];
            Assert.False(string.IsNullOrWhiteSpace(sourcePath), $"Missing source mapping for '{route}'.");
            var file = Path.Combine(SamplesPath, sourcePath.Replace('\\', Path.DirectorySeparatorChar));
            var razorFile = $"{file}.razor";
            Assert.True(File.Exists(razorFile), $"Source file not found: {razorFile}");
            var codeFile = $"{file}.razor.cs";
            var localizer = router.GetProperty("Localizer", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (localizer?.PropertyType.IsGenericType != true || localizer.PropertyType.GetGenericTypeDefinition() != typeof(IStringLocalizer<>))
            {
                if (LocalizerRegex().IsMatch(File.ReadAllText(razorFile)) ||
                    (File.Exists(codeFile) && LocalizerRegex().IsMatch(File.ReadAllText(codeFile))))
                {
                    errors.Add($"{router.FullName}: unable to resolve Localizer type");
                }
                continue;
            }
            var resourceName = localizer.PropertyType.GenericTypeArguments[0].FullName!;
            var section = resources.GetSection(resourceName);
            CheckFile(razorFile, section);
            if (File.Exists(codeFile))
            {
                CheckFile(codeFile, section);
            }
        }
        Assert.True(checkedFiles > 0, "No localized source files were checked.");
        Assert.True(errors.Count == 0, string.Join(Environment.NewLine, errors));

        void CheckFile(string fileName, IConfigurationSection section)
        {
            checkedFiles++;
            foreach (var key in GetMissingKeys(File.ReadAllText(fileName), section))
            {
                errors.Add($"{Path.GetRelativePath(SamplesPath, fileName)}: {section.Key}.{key}");
            }
        }
    }

    [Fact]
    public void Localizer_LiteralKeys_DetectsMissingKeys()
    {
        var resources = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["example:Present"] = "value"
        }).Build().GetSection("example");
        var content = """Localizer["Present"] Localizer["Missing", 42] FooLocalizer["Other"]""";
        Assert.Equal(["Missing"], GetMissingKeys(content, resources));
    }

    [Theory]
    [InlineData("en-US", "zh-CN")]
    [InlineData("zh-CN", "en-US")]
    public void Localizer_Compare(string sourceLanguage, string targetLanguage)
    {
        var source = GetConfiguration($"Locales.{sourceLanguage}").GetChildren().SelectMany(section => section.GetChildren().Select(i => $"{section.Key} - {i.Key}")).ToList();
        var target = GetConfiguration($"Locales.{targetLanguage}").GetChildren().SelectMany(section => section.GetChildren().Select(i => $"{section.Key} - {i.Key}")).ToList();
        Assert.Empty(source.Except(target));
    }

    private static IConfiguration GetConfiguration(string name)
    {
        using var stream = Assembly.GetManifestResourceStream($"BootstrapBlazor.Server.{name}.json");
        Assert.NotNull(stream);
        return new ConfigurationBuilder().AddJsonStream(stream).Build();
    }

    private static List<MenuItem> GenerateMenus(IConfigurationSection config)
    {
        var type = Assembly.GetType("BootstrapBlazor.Server.Extensions.MenusLocalizerExtensions", throwOnError: true)!;
        var method = type.GetMethod("GenerateMenus", BindingFlags.Static | BindingFlags.Public)!;
        return Assert.IsType<List<MenuItem>>(method.Invoke(null, [new EchoLocalizer(), config]));
    }

    private static IEnumerable<string> GetMissingKeys(string content, IConfigurationSection resources) =>
        LocalizerRegex().Matches(content).Select(match => match.Groups["key"].Value).Where(key => resources[key] == null).Distinct();

    private sealed class EchoLocalizer : IStringLocalizer<NavMenu>
    {
        public LocalizedString this[string name] => new(name, name);

        public LocalizedString this[string name, params object[] arguments] => new(name, name);

        public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) => [];
    }

    [GeneratedRegex("(?<!\\w)Localizer\\s*\\[\\s*\"(?<key>[^\"]+)\"")]
    private static partial Regex LocalizerRegex();
}
