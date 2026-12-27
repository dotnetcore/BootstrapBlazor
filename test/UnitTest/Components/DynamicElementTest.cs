// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the Apache 2.0 License
// See the LICENSE file in the project root for more information.
// Maintainer: Argo Zhang(argo@live.ca) Website: https://www.blazor.zone

using Microsoft.AspNetCore.Components.Web;

namespace UnitTest.Components;

public class DynamicElementTest
{
    [Fact]
    public void Key_OK()
    {
        var context = new BunitContext();
        var cut = context.Render<DynamicElement>(pb =>
        {
            pb.Add(s => s.Key, Guid.NewGuid());
        });

        Assert.Equal("<div></div>", cut.Markup);
    }

    [Fact]
    public void TouchEvents_Ok()
    {
        var context = new BunitContext();
        TouchEventArgs? touchStartArgs = null;
        TouchEventArgs? touchEndArgs = null;
        var touchStartEventArgs = new TouchEventArgs
        {
            Touches = [new TouchPoint { ClientX = 10, ClientY = 20, ScreenX = 30, ScreenY = 40 }]
        };
        var touchEndEventArgs = new TouchEventArgs
        {
            ChangedTouches = [new TouchPoint { ClientX = 11, ClientY = 21, ScreenX = 31, ScreenY = 41 }]
        };

        var cut = context.Render<DynamicElement>(pb =>
        {
            pb.Add(a => a.TagName, "span");
            pb.Add(a => a.TriggerTouchStart, true);
            pb.Add(a => a.OnTouchStart, e =>
            {
                touchStartArgs = e;
                return Task.CompletedTask;
            });
            pb.Add(a => a.TriggerTouchEnd, true);
            pb.Add(a => a.OnTouchEnd, e =>
            {
                touchEndArgs = e;
                return Task.CompletedTask;
            });
            pb.AddChildContent("Touch");
        });

        var element = cut.Find("span");
        element.TriggerEvent("ontouchstart", touchStartEventArgs);
        element.TriggerEvent("ontouchend", touchEndEventArgs);

        Assert.Same(touchStartEventArgs, touchStartArgs);
        Assert.Same(touchEndEventArgs, touchEndArgs);

        // Re-render to cover cached touch callbacks
        cut.Render(pb => pb.Add(a => a.TagName, "span"));
        Assert.NotNull(cut.Find("span"));
    }

    [Fact]
    public void DoubleClick_Ok()
    {
        var context = new BunitContext();
        var clicked = 0;
        var cut = context.Render<DynamicElement>(pb =>
        {
            pb.Add(a => a.TagName, "div");
            pb.Add(a => a.TriggerDoubleClick, false);
            pb.Add(a => a.OnDoubleClick, () =>
            {
                clicked++;
                return Task.CompletedTask;
            });
            pb.AddChildContent("DoubleClick");
        });

        Assert.Equal("<div>DoubleClick</div>", cut.Markup);

        cut.Render(pb =>
        {
            pb.Add(a => a.TriggerDoubleClick, true);
            pb.Add(a => a.PreventDefault, true);
            pb.Add(a => a.StopPropagation, true);
        });
        cut.Find("div").DoubleClick();
        Assert.Equal(1, clicked);

        // Re-render to cover cached callback and false PreventDefault/StopPropagation
        cut.Render(pb =>
        {
            pb.Add(a => a.PreventDefault, false);
            pb.Add(a => a.StopPropagation, false);
        });
        cut.Find("div").DoubleClick();
        Assert.Equal(2, clicked);
    }

    [Fact]
    public void ClickAndContextMenu_Ok()
    {
        var context = new BunitContext();
        var clicked = 0;
        MouseEventArgs? contextArgs = null;
        var expectedArgs = new MouseEventArgs { ClientX = 12, ClientY = 34 };
        var cut = context.Render<DynamicElement>(pb =>
        {
            pb.Add(a => a.TagName, "div");
            pb.Add(a => a.TriggerClick, true);
            pb.Add(a => a.PreventDefault, true);
            pb.Add(a => a.StopPropagation, true);
            pb.Add(a => a.OnClick, () =>
            {
                clicked++;
                return Task.CompletedTask;
            });
            pb.Add(a => a.TriggerContextMenu, true);
            pb.Add(a => a.OnContextMenu, e =>
            {
                contextArgs = e;
                return Task.CompletedTask;
            });
            pb.AddChildContent("Click");
        });

        var div = cut.Find("div");
        div.Click();
        div.ContextMenu(expectedArgs);
        Assert.Equal(1, clicked);
        Assert.Same(expectedArgs, contextArgs);

        // Re-render to cover cached callbacks and false PreventDefault/StopPropagation
        cut.Render(pb =>
        {
            pb.Add(a => a.PreventDefault, false);
            pb.Add(a => a.StopPropagation, false);
        });
        cut.Find("div").Click();
        Assert.Equal(2, clicked);
    }

    [Fact]
    public void GenerateElement_Ok()
    {
        var context = new BunitContext();
        var cut = context.Render<DynamicElement>(pb =>
        {
            pb.Add(a => a.GenerateElement, false);
            pb.Add(a => a.TriggerClick, false);
            pb.Add(a => a.TriggerDoubleClick, false);
            pb.AddChildContent("Text");
        });
        Assert.Equal("Text", cut.Markup);

        cut.Render(pb =>
        {
            pb.Add(a => a.TriggerClick, true);
            pb.Add(a => a.OnClick, () => Task.CompletedTask);
        });
        Assert.NotNull(cut.Find("div"));

        cut.Render(pb =>
        {
            pb.Add(a => a.TriggerClick, false);
            pb.Add(a => a.TriggerDoubleClick, true);
            pb.Add(a => a.OnDoubleClick, () => Task.CompletedTask);
        });
        Assert.NotNull(cut.Find("div"));

        cut.Render(pb =>
        {
            pb.Add(a => a.TriggerDoubleClick, false);
            pb.Add(a => a.TriggerContextMenu, true);
            pb.Add(a => a.OnContextMenu, _ => Task.CompletedTask);
        });
        Assert.NotNull(cut.Find("div"));

        cut.Render(pb =>
        {
            pb.Add(a => a.TriggerContextMenu, false);
            pb.Add(a => a.TriggerTouchStart, true);
            pb.Add(a => a.OnTouchStart, _ => Task.CompletedTask);
        });
        Assert.NotNull(cut.Find("div"));

        cut.Render(pb =>
        {
            pb.Add(a => a.TriggerTouchStart, false);
            pb.Add(a => a.TriggerTouchEnd, true);
            pb.Add(a => a.OnTouchEnd, _ => Task.CompletedTask);
        });
        Assert.NotNull(cut.Find("div"));
    }
}
