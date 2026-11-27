// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.UI.Controls;
using CMiX.UI.Controls.Enum;
using CMiX.UI.Tests.Support;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.UI.Tests
{
    // Icons maps a value to the key of its icon. The map is static, so each test uses its own values of Align.
    // Every test is an AvaloniaFact, because Icons parses its geometries when it loads.
    public class IconsTests
    {
        private enum Align { Left, Center, Right, Justify, Twice, Other, UnknownKey, NotRegistered }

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
        public void DataTemplateValueIconName_InAListBoxCaptioned_ShowsTheIconAndTheNameOfEachItem()
        {
            var keys = new Dictionary<Align, string>
            {
                { Align.Left, "AlignLeft" },
                { Align.Center, "AlignCenter" },
                { Align.Right, "AlignRight" },
            };
            foreach (var pair in keys)
                Icons.RegisterValue(pair.Key, pair.Value);

            var editor = new ListBoxCaptioned
            {
                Caption = "Align",
                ItemsSource = keys.Keys.ToArray(),
                ItemTemplate = Tokens.Get<IDataTemplate>("DataTemplateValueIconName"),
                Width = 300,
            };
            TestWindow.Show(editor, 400, 100);

            var items = editor.GetVisualDescendants().OfType<ListBoxItem>().ToList();

            Assert.Equal(keys.Count, items.Count);
            Assert.Equal(keys.Values, items.Select(item => item.GetVisualDescendants().OfType<AppIcon>().Single().IconKey));
            Assert.Equal(keys.Keys.Select(value => value.ToString()), items.Select(item => item.GetVisualDescendants().OfType<TextBlock>().Single().Text));
        }
    }
}
