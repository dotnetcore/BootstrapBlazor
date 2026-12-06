// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using System.ClientModel;
using System.Collections.Concurrent;

namespace BootstrapBlazor.Server.Components.Pages;

/// <summary>
/// <para lang="zh">文字生成图片示例。</para>
/// <para lang="en">Text-to-image generation example.</para>
/// <para><version>11.2.1</version></para>
/// </summary>
public partial class AiImages
{
    [Inject, NotNull]
    private IAzureOpenAIClientFactory? OpenAIClientFactory { get; set; }

    [Inject, NotNull]
    private IConfiguration? Configuration { get; set; }

    [Inject, NotNull]
    private ILogger<AiImages>? Logger { get; set; }

    [Inject, NotNull]
    private IStringLocalizer<AiImages>? Localizer { get; set; }

    [Inject, NotNull]
    private IBrowserFingerService? BrowserFingerService { get; set; }

    [Inject, NotNull]
    private DownloadService? DownloadService { get; set; }

    [Inject, NotNull]
    private ToastService? ToastService { get; set; }

    private IConfigurationSection[] ProviderSections { get; set; } = [];

    private List<SelectedItem> Providers { get; set; } = [];

    private List<SelectedItem> Deployments { get; set; } = [];

    private string? ProviderName { get; set; }

    private string? DeploymentName { get; set; }

    private string? Prompt { get; set; } = "生成一只小花狗";

    private List<string> ImageSources { get; } = [];

    private string? ErrorMessage { get; set; }

    private const int TotalCount = 20;
    private static readonly ConcurrentDictionary<string, int> Cache = new();
    private string? _code;
    private int _currentCount;
    private bool _isDisabled;
    private bool _isGenerating;
    private bool _noDeployments = true;
    private bool _hasFetchedModels;
    private int _modelsRequestId;

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        ProviderSections = Configuration.GetSection("AzureOpenAIProviders").GetChildren().ToArray();
        Providers = AzureOpenAIProviderHelper.GetProviders(ProviderSections);
        ProviderName = Providers.FirstOrDefault()?.Value;
        LoadDeployments();
        _code = await BrowserFingerService.GetFingerCodeAsync() ?? "BootstrapBlazor";
        _currentCount = Cache.GetOrAdd(_code, _ => TotalCount);
        _isDisabled = _currentCount < 1;
    }

    private void LoadDeployments()
    {
        var requestId = ++_modelsRequestId;
        _noDeployments = true;
        _hasFetchedModels = false;
        Deployments = [];
        DeploymentName = null;
        ErrorMessage = null;
        var deployments = AzureOpenAIProviderHelper.GetDeployments(ProviderSections, ProviderName);
        if (requestId != _modelsRequestId)
        {
            return;
        }
        Deployments = deployments;
        DeploymentName = Deployments.FirstOrDefault()?.Value;
        _noDeployments = Deployments.Count == 0;
        _hasFetchedModels = true;
    }

    private void ClearPrompt()
    {
        Prompt = null;
        ErrorMessage = null;
    }

    private async Task GenerateAsync()
    {
        if (_isDisabled || _isGenerating || _noDeployments)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(Prompt))
        {
            ErrorMessage = Localizer["PromptRequired"];
            return;
        }

        if (_code is null)
        {
            ErrorMessage = Localizer["Error"];
            return;
        }

        while (true)
        {
            var remaining = Cache.GetOrAdd(_code, _ => TotalCount);
            if (remaining < 1)
            {
                _currentCount = 0;
                _isDisabled = true;
                return;
            }
            if (Cache.TryUpdate(_code, remaining - 1, remaining))
            {
                _currentCount = remaining - 1;
                _isDisabled = _currentCount < 1;
                break;
            }
        }

        var prompt = Prompt.Trim();
        var providerName = ProviderName;
        var deploymentName = DeploymentName;
        _isGenerating = true;
        ErrorMessage = null;
        try
        {
            var client = OpenAIClientFactory.GetImageClient(providerName, deploymentName);
            Logger.LogInformation("Starting Azure OpenAI image generation for provider {ProviderName} and deployment {DeploymentName}", providerName, deploymentName);
            var response = await client.GenerateImageAsync(prompt);
            var image = response.Value;
            string imageSource;
            if (image.ImageBytes is not null)
            {
                imageSource = $"data:image/png;base64,{Convert.ToBase64String(image.ImageBytes.ToArray())}";
            }
            else if (image.ImageUri is { Scheme: "https" or "http" } uri)
            {
                imageSource = uri.ToString();
            }
            else
            {
                throw new InvalidOperationException("Azure OpenAI returned no usable image.");
            }
            ImageSources.Add(imageSource);
        }
        catch (Exception ex)
        {
            _currentCount = Cache.AddOrUpdate(_code, _ => 1, (_, count) => Math.Min(TotalCount, count + 1));
            _isDisabled = _currentCount < 1;
            Logger.LogError(ex, "Azure OpenAI image generation failed");
            var errorKey = ex switch
            {
                ClientResultException { Status: 400 } when ex.Message.Contains("moderation_blocked", StringComparison.OrdinalIgnoreCase) => "ModerationBlocked",
                ClientResultException { Status: 400 } when ex.Message.Contains("OperationNotSupported", StringComparison.OrdinalIgnoreCase) => "OperationNotSupported",
                _ => "Error"
            };
            await ToastService.Error(Localizer["Title"], Localizer[errorKey]);
        }
        finally
        {
            _isGenerating = false;
        }
    }

    private async Task DownloadAsync(string imageSource)
    {
        if (_isGenerating)
        {
            return;
        }

        ErrorMessage = null;
        try
        {
            await DownloadService.DownloadFromUrlAsync("ai-image.png", imageSource);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Azure OpenAI image download failed");
            ErrorMessage = Localizer["DownloadError"];
        }
    }
}
