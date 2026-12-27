// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using BootstrapBlazor.Server.Components;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using System.Text;

// 增加中文编码支持用于定位服务
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddBootstrapBlazorServerService();

var app = builder.Build();

// 启用本地化
var option = app.Services.GetService<IOptions<RequestLocalizationOptions>>();
if (option != null)
{
    app.UseRequestLocalization(option.Value);
}

// 启用转发中间件
app.UseForwardedHeaders(new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.All });

if (!app.Environment.IsDevelopment())
{
    // MVC 异常处理页面
    app.UseExceptionHandler("/error", createScopeForErrors: true);
}

// 增加上传目录静态资源文件
app.UseUploaderStaticFiles();

// 增加 llms 静态资源文件
app.UseLLMsStaticFiles();

// 增加状态码页面重定向
app.UseStatusCodePagesWithReExecute("/error/{0}", createScopeForStatusCodePages: true);

// 增加静态资源文件端点映射
app.UseRouting();

app.UseAntiforgery();
app.UseBootstrapBlazor();

app.MapStaticAssets();

var cors = app.Configuration["AllowOrigins"]?.Split(',', StringSplitOptions.RemoveEmptyEntries);
if (cors?.Length > 0)
{
    app.UseCors(options => options.WithOrigins()
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials());
}

app.MapDefaultControllerRoute();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.MapFallback(context =>
{
    // MVC NOT FOUND 页面重定向到首页
    context.Response.Redirect("/");
    return Task.CompletedTask;
});

app.Run();
