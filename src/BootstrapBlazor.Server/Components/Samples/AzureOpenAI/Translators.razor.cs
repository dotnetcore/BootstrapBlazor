// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.Globalization;

namespace BootstrapBlazor.Server.Components.Samples;

/// <summary>
/// 翻译示例
/// </summary>
public partial class Translators
{
    private readonly List<SelectedItem> _languages = [];

    private readonly List<SelectedItem> _sourceLanguages = [];

    private static readonly string[] sourceArray = ["zh-CN", "en-US", "ru-RU", "es-ES"];

    private string _sourceLanguage = "auto";

    private string _targetLanguage = "en-US";

    private string _input = "";

    private string _output = "";

    private string? _error;

    [Inject]
    [NotNull]
    private IAzureTranslatorService? TranslatorService { get; set; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override void OnInitialized()
    {
        base.OnInitialized();

        _languages.AddRange(sourceArray.Select(static i => new SelectedItem(i, new CultureInfo(i).NativeName)));
        _sourceLanguages.Add(new SelectedItem("auto", Localizer["TranslatorsAutoDetect"]));
        _sourceLanguages.AddRange(_languages);
        _input = Localizer["TranslatorsInputSample"];

        // 如果是英文环境，则默认目标语言为中文
        if (CultureInfo.CurrentUICulture.Name == "en-US")
        {
            _targetLanguage = "zh-CN";
        }
        else
        {
            _targetLanguage = "en-US";
        }
    }

    private async Task OnClickTranslate()
    {
        _output = "";
        _error = null;
        if (string.IsNullOrWhiteSpace(_input))
        {
            _error = Localizer["TranslatorsInputRequired"];
            return;
        }

        var sourceLanguage = _sourceLanguage == "auto" ? null : _sourceLanguage;
        var results = await TranslatorService.TranslateAsync(_targetLanguage, _input, sourceLanguage);
        if (results.Count == 0)
        {
            _error = Localizer["TranslatorsFailed"];
            return;
        }

        var translations = results[0].Translations;
        if (translations.Count == 0)
        {
            _error = Localizer["TranslatorsFailed"];
            return;
        }

        _output = translations[0].Text;
    }
}
