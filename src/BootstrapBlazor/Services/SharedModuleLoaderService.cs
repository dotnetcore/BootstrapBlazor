// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

sealed class SharedModuleLoaderService(IJSRuntime runtime) : IAsyncDisposable, IDisposable
{
#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif

    private Dictionary<string, Task<JSModule?>>? _modules;
    private bool _disposed;

    public Task<JSModule?> GetModuleAsync(string moduleUrl)
    {
        TaskCompletionSource<JSModule?> tcs;
        lock (_sync)
        {
            if (_disposed)
            {
                return Task.FromResult<JSModule?>(null);
            }

            _modules ??= [with(StringComparer.Ordinal)];
            if (_modules.TryGetValue(moduleUrl, out var loadTask) && CanReuse(loadTask))
            {
                return loadTask;
            }

            tcs = new(TaskCreationOptions.RunContinuationsAsynchronously);
            _modules[moduleUrl] = tcs.Task;
        }

        _ = LoadModuleAsync(moduleUrl, tcs);
        return tcs.Task;
    }

    private static bool CanReuse(Task<JSModule?> task) =>
        !task.IsCompleted || (task.IsCompletedSuccessfully && task.Result != null);

    private async Task LoadModuleAsync(string moduleUrl, TaskCompletionSource<JSModule?> tcs)
    {
        try
        {
            var reference = await runtime.ImportModuleAsync(moduleUrl);
            tcs.SetResult(reference is null ? null : new JSModule(reference) { IsShared = true });
        }
        catch (Exception ex)
        {
            tcs.SetException(ex);
        }
    }

    // A synchronous scope teardown must not block on browser interop.
    public void Dispose() => _ = DisposeAsync();

    public async ValueTask DisposeAsync()
    {
        Dictionary<string, Task<JSModule?>>? modules;
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            modules = _modules;
            _modules = null;
        }

        if (modules == null)
        {
            return;
        }

        foreach (var loadTask in modules.Values)
        {
            try
            {
                if (await loadTask is JSModule module)
                {
                    await module.DisposeAsync();
                }
            }
            catch when (!loadTask.IsCompletedSuccessfully)
            {
                // Import failures are reported to callers of GetModuleAsync.
            }
        }
    }
}
