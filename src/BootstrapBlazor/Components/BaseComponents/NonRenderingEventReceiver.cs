// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

namespace BootstrapBlazor.Components;

internal sealed class NonRenderingEventReceiver(Func<IErrorLogger?> errorLoggerFactory) : IHandleEvent
{
    // Use an explicit receiver even when the delegate targets a component.
    internal EventCallback<TEventArgs> CreateCallback<TEventArgs>(Func<TEventArgs, Task> callback) => new(this, callback);

    async Task IHandleEvent.HandleEventAsync(EventCallbackWorkItem callback, object? arg)
    {
        try
        {
            await callback.InvokeAsync(arg);
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            if (errorLoggerFactory() is not { EnableErrorLogger: true } logger)
            {
                throw;
            }

            await logger.HandlerExceptionAsync(ex);
        }
    }
}
