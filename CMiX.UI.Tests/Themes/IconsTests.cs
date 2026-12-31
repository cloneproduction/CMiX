// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Choices;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Tests.Support;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.UI.Tests.Themes;

// Icons maps a value to the key of its icon. The map is static, so each test uses its own values of Align.
// The tests that build controls are AvaloniaFact. Icons parses its geometries on first use.
public class IconsTests
{
    [Fact]
    public void ContainsAndRegister_OnAnotherThread_DoNotThrow()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                Icons.Register("ThreadCheckKey", Material.Icons.MaterialIconKind.Check);
                Assert.True(Icons.Contains("ThreadCheckKey"));
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.Start();
        thread.Join();

        Assert.Null(failure);
    }

    private const string BoxPath = "M4,4H20V20H4Z";

    [AvaloniaFact]
    public void Register_APathAfterTheFirstUseOfAnother_GivesItsGeometry()
    {
        Assert.NotNull(Icons.GeometryOf("Disclosure"));

        Icons.Register("PathAfterUse", BoxPath);
        Icons.Register("PathAfterUse", BoxPath);

        Assert.True(Icons.Contains("PathAfterUse"));
        Assert.Equal(new Avalonia.Rect(4, 4, 16, 16), Icons.GeometryOf("PathAfterUse").Bounds);
        Assert.Same(Icons.GeometryOf("PathAfterUse"), Icons.GeometryOf("PathAfterUse"));
    }

    [AvaloniaFact]
    public void Register_AnotherPathOrAKind_Throws()
    {
        Icons.Register("PathTaken", BoxPath);

        Assert.Throws<InvalidOperationException>(() => Icons.Register("PathTaken", "M4,4H8V8H4Z"));
        Assert.Throws<InvalidOperationException>(() => Icons.Register("PathTaken", Material.Icons.MaterialIconKind.Check));
        Assert.Throws<InvalidOperationException>(() => Icons.Register("Add", BoxPath));
        Assert.Equal(BoxPath, Icons.Geometries["PathTaken"]);
    }

    private enum Align { Left, Center, Right, Justify, Twice, Other, UnknownKey, NotRegistered }
    private enum Corner { First, Second, Third }

    [AvaloniaFact]
    public void RegisterValue_TheSameKeyAgain_DoesNothing()
    {
        Icons.RegisterValue(Align.Twice, "AlignLeft");
        Icons.RegisterValue(Align.Twice, "AlignLeft");

        Assert.Equal("AlignLeft", Icons.KeyOfValue(Align.Twice));
    }

    [AvaloniaFact]
    public void RegisterValue_AnotherKey_Throws()
    {
        Icons.RegisterValue(Align.Other, "AlignLeft");

        Assert.Throws<InvalidOperationException>(() => Icons.RegisterValue(Align.Other, "AlignRight"));
        Assert.Equal("AlignLeft", Icons.KeyOfValue(Align.Other));
    }

    [AvaloniaFact]
    public void RegisterValue_AnUnknownKey_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => Icons.RegisterValue(Align.UnknownKey, "NoSuchIconKey"));
        Assert.False(Icons.HasValueIcon(Align.UnknownKey));
    }

    private enum Shape { Square, Round }

    [AvaloniaFact]
    public void RegisterValues_AnEnum_GivesEachValueItsOwnKeyAndIcon()
    {
        Icons.RegisterValues(new Dictionary<Shape, Material.Icons.MaterialIconKind>
        {
            [Shape.Square] = Material.Icons.MaterialIconKind.Square,
            [Shape.Round] = Material.Icons.MaterialIconKind.Circle,
        });

        Assert.Equal("Shape.Square", Icons.KeyOfValue(Shape.Square));
        Assert.Equal(Material.Icons.MaterialIconKind.Circle, Icons.Kinds[Icons.KeyOfValue(Shape.Round)]);
    }

    [AvaloniaFact]
    public void KeyOfValue_AnUnknownValue_Throws()
    {
        Assert.False(Icons.HasValueIcon(Align.NotRegistered));
        Assert.Throws<KeyNotFoundException>(() => Icons.KeyOfValue(Align.NotRegistered));
    }

    [AvaloniaFact]
    public void DataTemplateValueIcon_InAListBoxCaptioned_ShowsTheRegisteredIconOfEachItem()
    {
        var keys = new Dictionary<Align, string>
        {
            { Align.Left, "AlignLeft" },
            { Align.Center, "AlignCenter" },
            { Align.Right, "AlignRight" },
            { Align.Justify, "AlignJustify" },
        };
        foreach (var pair in keys)
            Icons.RegisterValue(pair.Key, pair.Value);

        var editor = new ListBoxCaptioned
        {
            Caption = "Align",
            ItemsSource = keys.Keys.ToArray(),
            ItemTemplate = Tokens.Get<IDataTemplate>("DataTemplateValueIcon"),
            Width = 300,
        };
        TestWindow.Show(editor, 400, 100);

        var icons = editor.GetVisualDescendants().OfType<AppIcon>().ToList();

        Assert.Equal(keys.Values, icons.Select(icon => icon.IconKey));
        Assert.All(icons, icon => Assert.Equal(Tokens.Get<double>("IconSize"), icon.Size));
        Assert.Equal(keys.Keys.Cast<object>(), icons.Select(icon => ToolTip.GetTip(icon)));
    }

    [AvaloniaFact]
    public void DataTemplateValueIcon_InAComboBoxCaptioned_ShowsTheIconInTheBoxAndInTheDropDown()
    {
        var keys = new Dictionary<Corner, string>
        {
            { Corner.First, "AnchorTopLeft" },
            { Corner.Second, "AnchorCenter" },
            { Corner.Third, "AnchorBottomRight" },
        };
        foreach (var pair in keys)
            Icons.RegisterValue(pair.Key, pair.Value);

        var editor = new ComboBoxCaptioned
        {
            Caption = "Anchor",
            ItemsSource = keys.Keys.ToArray(),
            ItemTemplate = Tokens.Get<IDataTemplate>("DataTemplateValueIcon"),
            SelectedItem = Corner.Second,
            Width = 300,
        };
        TestWindow.Show(editor, 400, 100);

        var combo = editor.GetVisualDescendants().OfType<ComboBox>().Single();
        var box = Parts.Find<ToggleButton>(combo, "toggle").Presenter!;
        Assert.Equal("AnchorCenter", box.GetVisualDescendants().OfType<AppIcon>().Single().IconKey);

        combo.IsDropDownOpen = true;
        Dispatcher.UIThread.RunJobs();

        var popup = combo.GetVisualDescendants().OfType<Popup>().Single();
        var items = popup.Child!.GetVisualDescendants().OfType<ComboBoxItem>().ToList();
        Assert.Equal(keys.Values, items.Select(item => item.GetVisualDescendants().OfType<AppIcon>().Single().IconKey));
        combo.IsDropDownOpen = false;
    }
}
