// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.CompilerServices;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Tests.Support;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Prefabs;

public sealed class ItemNameExtensionTests : IDisposable
{
    private readonly TestWindows windows = new();
    private readonly ControlFactory factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();

    public void Dispose() => windows.Dispose();

    private ItemNameView Show(ItemNameModel model)
    {
        var view = new ItemNameView { DataContext = model };
        windows.Add(new Window { Content = view }).Show();
        TestServiceProviderFactory.Pump();
        return view;
    }

    private static void AssertShown(string? expected, ItemNameView view)
    {
        TestServiceProviderFactory.Pump();
        var own = view.FindControl<TextBlock>("own")!;
        Assert.Equal(expected, own.Text);
        Assert.Equal(expected, ToolTip.GetTip(own));
        Assert.Equal(expected, view.FindControl<TextBlock>("selected")!.Text);
        Assert.Equal(expected, view.FindControl<TextBox>("box")!.Text);
    }

    [AvaloniaFact]
    public void ItemName_ChangeOfTheLanguage_ChangesAtOnce()
    {
        var view = Show(new ItemNameModel { SelectedItem = factory.Create(typeof(Blur)) });

        AssertShown("Blur", view);
        for (var i = 0; i < 2; i++)
            LanguageScope.ChangeTwoTimes(() => AssertShown("模糊", view), () => AssertShown("Blur", view));
    }

    [AvaloniaFact]
    public void ItemName_ChangeOfTheName_ShowsTheNewName()
    {
        var blur = (Blur)factory.Create(typeof(Blur));
        var view = Show(new ItemNameModel { SelectedItem = blur });

        LanguageScope.RunInChinese(() =>
        {
            blur.Name.Value = "Sky";
            AssertShown("Sky", view);

            blur.Name.Value = "Blur.002";
            AssertShown("模糊.002", view);
        });
    }

    // The two items have the same name, so only the item changes.
    [AvaloniaFact]
    public void ItemName_ChangeOfTheItem_FollowsTheTypeOfTheNewItem()
    {
        var blur = (Blur)factory.Create(typeof(Blur));
        var scene = (Layer)factory.Create(typeof(Layer));
        scene.Name.Value = "Blur";
        var model = new ItemNameModel { SelectedItem = blur };
        var view = Show(model);

        LanguageScope.RunInChinese(() =>
        {
            AssertShown("模糊", view);

            model.SelectedItem = scene;
            AssertShown("Blur", view);

            model.SelectedItem = blur;
            AssertShown("模糊", view);

            model.SelectedItem = null;
            AssertShown(null, view);
        });
    }

    [AvaloniaFact]
    public void ItemName_InATextBox_WritesNothingBack()
    {
        var blur = (Blur)factory.Create(typeof(Blur));
        var view = Show(new ItemNameModel { SelectedItem = blur });

        LanguageScope.RunInChinese(() =>
        {
            view.FindControl<TextBox>("box")!.Text = "typed";
            TestServiceProviderFactory.Pump();
        });

        Assert.Equal("Blur", blur.Name.Value);
    }

    // The item and the application live on. They do not hold the view.
    [AvaloniaFact]
    public void ItemName_AClosedView_LeavesTheMemory()
    {
        var blur = (Blur)factory.Create(typeof(Blur));
        var window = windows.Add(new Window());
        window.Show();

        var view = ShowAndRemove(window, blur);

        for (var i = 0; i < 5 && view.IsAlive; i++)
        {
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
            TestServiceProviderFactory.Pump();
            GarbageCollection.Collect();
        }

        Assert.False(view.IsAlive, "The item or the table of the application still holds the view.");
        LanguageScope.RunInChinese(() => blur.Name.Value = "Sky");
    }

    // The view lives only in this frame, so nothing on the stack of the test keeps it.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowAndRemove(Window window, Blur blur)
    {
        var view = new ItemNameView { DataContext = new ItemNameModel { SelectedItem = blur } };
        window.Content = view;
        LanguageScope.RunInChinese(() => AssertShown("模糊", view));
        window.Content = null;
        TestServiceProviderFactory.Pump();
        return new WeakReference(view);
    }
}
