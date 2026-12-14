// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.Panels
{
    // The parts of a box of ControlHeightMD: the box pads them with PaddingContent, the panel puts SpacingContent between them,
    // and a text part has PaddingText, also the text that a presenter makes.
    public class DockPanelContentTests
    {
        private sealed class BoxOfThreeParts
        {
            public AppIcon Icon { get; } = new() { IconKey = "Add" };
            public TextBlock Text { get; } = new() { Text = "Name" };
            public ContentPresenter Presenter { get; } = new() { Content = "Value" };

            public Border Box()
            {
                var panel = new DockPanelContent { Children = { Icon, Text, Presenter } };
                return new Border { Width = 200, Height = Tokens.Get<double>("ControlHeightMD"), Padding = Tokens.Get<Thickness>("PaddingContent"), Child = panel };
            }
        }

        private static double LeftIn(Visual part, Visual box) => part.TranslatePoint(new Point(0, 0), box)!.Value.X;

        private static double RightIn(Control part, Visual box) => LeftIn(part, box) + part.Bounds.Width;

        [AvaloniaFact]
        public void Show_ThreeParts_StartAtThePaddingAndAreSpacingContentApart()
        {
            var parts = new BoxOfThreeParts();
            var box = parts.Box();
            TestWindow.Show(box, 300, 100);

            var gap = Tokens.Get<double>("SpacingContent");
            Assert.Equal(Tokens.Get<Thickness>("PaddingContent").Left, LeftIn(parts.Icon, box));
            Assert.Equal(Tokens.Get<double>("IconSize"), parts.Icon.Bounds.Width);
            Assert.Equal(RightIn(parts.Icon, box) + gap, LeftIn(parts.Text, box));
            Assert.Equal(RightIn(parts.Text, box) + gap, LeftIn(parts.Presenter, box));
        }

        [AvaloniaFact]
        public void Show_ATextAndThePresentedText_HavePaddingText()
        {
            var parts = new BoxOfThreeParts();
            TestWindow.Show(parts.Box(), 300, 100);

            var padding = Tokens.Get<Thickness>("PaddingText");
            Assert.Equal(padding, parts.Text.Padding);
            Assert.Equal(padding, parts.Presenter.GetVisualDescendants().OfType<TextBlock>().Single().Padding);
        }

        private static Border BoxOf(params Control[] parts)
        {
            var panel = new DockPanelContent();
            panel.Children.AddRange(parts);
            return new Border { Width = 200, Height = Tokens.Get<double>("ControlHeightMD"), Padding = Tokens.Get<Thickness>("PaddingContent"), Child = panel };
        }

        private static double TextEdge => Tokens.Get<Thickness>("PaddingContent").Left + Tokens.Get<double>("SpacingContent");

        private static double TextStartIn(TextBlock text, Visual box) => LeftIn(text, box) + text.Padding.Left;

        private static double TextEndIn(TextBlock text, Visual box) => RightIn(text, box) - text.Padding.Right;

        [AvaloniaFact]
        public void Show_ATextFirst_StartsItsTextPaddingContentAndSpacingContentFromTheEdge()
        {
            var text = new TextBlock { Text = "Name" };
            DockPanel.SetDock(text, Dock.Left);
            var box = BoxOf(text, new AppIcon { IconKey = "Add" });
            TestWindow.Show(box, 300, 100);

            Assert.Equal(TextEdge, TextStartIn(text, box), 3);
        }

        [AvaloniaFact]
        public void Show_ATextLast_EndsItsTextPaddingContentAndSpacingContentFromTheEdge()
        {
            var text = new TextBlock { Text = "Name" };
            var box = BoxOf(new AppIcon { IconKey = "Add" }, text);
            TestWindow.Show(box, 300, 100);

            Assert.Equal(box.Bounds.Width - TextEdge, TextEndIn(text, box), 3);
        }

        [AvaloniaFact]
        public void Show_ATextAlone_IsPaddingContentAndSpacingContentFromBothEdges()
        {
            var presenter = new ContentPresenter { Content = "Value" };
            var box = BoxOf(presenter);
            TestWindow.Show(box, 300, 100);

            var text = presenter.GetVisualDescendants().OfType<TextBlock>().Single();
            Assert.Equal(TextEdge, TextStartIn(text, box), 3);
            Assert.Equal(box.Bounds.Width - TextEdge, TextEndIn(text, box), 3);
        }

        [AvaloniaFact]
        public void Show_ATextAfterAnIcon_StartsSpacingContentAfterTheIcon()
        {
            var icon = new AppIcon { IconKey = "Add" };
            var text = new TextBlock { Text = "Name" };
            var box = BoxOf(icon, text);
            TestWindow.Show(box, 300, 100);

            Assert.Equal(RightIn(icon, box) + Tokens.Get<double>("SpacingContent"), LeftIn(text, box), 3);
        }

        [AvaloniaFact]
        public void Show_AnIconFirst_StaysAtThePadding()
        {
            var icon = new AppIcon { IconKey = "Add" };
            var box = BoxOf(icon, new TextBlock { Text = "Name" });
            TestWindow.Show(box, 300, 100);

            Assert.Equal(Tokens.Get<Thickness>("PaddingContent").Left, LeftIn(icon, box), 3);
        }

        [AvaloniaFact]
        public void Show_ACentredText_TouchesNoEdge()
        {
            var icon = new AppIcon { IconKey = "Add" };
            var presenter = new ContentPresenter { Content = "Value", HorizontalContentAlignment = HorizontalAlignment.Center };
            var box = BoxOf(icon, presenter);
            TestWindow.Show(box, 300, 100);

            Assert.Equal(box.Bounds.Width - Tokens.Get<Thickness>("PaddingContent").Right, RightIn(presenter, box), 3);
        }

        // A text box whose text sits at its own padding, the shape that the text fields get in phase 2 of the content panel.
        private static TextBox TextBoxAtItsPadding()
        {
            var template = new FuncControlTemplate<TextBox>((owner, scope) => new TextPresenter
            {
                Name = "PART_TextPresenter",
                [!TextPresenter.TextProperty] = owner[!TextBox.TextProperty],
                [!Layoutable.MarginProperty] = owner[!TemplatedControl.PaddingProperty],
            }.RegisterInNameScope(scope));
            return new TextBox { Text = "Name", Template = template, Padding = Tokens.Get<Thickness>("PaddingText") };
        }

        private static TextPresenter TextOf(Control part) => part.GetVisualDescendants().OfType<TextPresenter>().Single();

        [AvaloniaFact]
        public void Show_ATextBoxFirst_StartsItsTextPaddingContentAndSpacingContentFromTheEdge()
        {
            var textBox = TextBoxAtItsPadding();
            DockPanel.SetDock(textBox, Dock.Left);
            var box = BoxOf(textBox, new AppIcon { IconKey = "Add" });
            TestWindow.Show(box, 300, 100);

            Assert.Equal(TextEdge, LeftIn(TextOf(textBox), box), 3);
        }

        [AvaloniaFact]
        public void Show_ATextBoxLast_EndsItsTextPaddingContentAndSpacingContentFromTheEdge()
        {
            var textBox = TextBoxAtItsPadding();
            var box = BoxOf(new AppIcon { IconKey = "Add" }, textBox);
            TestWindow.Show(box, 300, 100);

            Assert.Equal(box.Bounds.Width - TextEdge, RightIn(TextOf(textBox), box), 3);
        }

        [AvaloniaFact]
        public void Show_ATextBoxAfterAnIcon_StartsSpacingContentAfterTheIcon()
        {
            var icon = new AppIcon { IconKey = "Add" };
            var textBox = TextBoxAtItsPadding();
            var box = BoxOf(icon, textBox);
            TestWindow.Show(box, 300, 100);

            Assert.Equal(RightIn(icon, box) + Tokens.Get<double>("SpacingContent"), LeftIn(textBox, box), 3);
        }

        [AvaloniaFact]
        public void Show_AScrollViewerOfATextPresenterFirst_StartsItsTextPaddingContentAndSpacingContentFromTheEdge()
        {
            var viewer = new ScrollViewer { Content = new TextPresenter { Text = "Name" } };
            DockPanel.SetDock(viewer, Dock.Left);
            var box = BoxOf(viewer, new AppIcon { IconKey = "Add" });
            TestWindow.Show(box, 300, 100);

            Assert.Equal(TextEdge, LeftIn(TextOf(viewer), box), 3);
        }

        // The text box template puts the padding of its text on the margin of its ScrollViewer.
        [AvaloniaFact]
        public void Show_AScrollViewerWithTheTextPaddingAsMarginFirst_StartsItsTextPaddingContentAndSpacingContentFromTheEdge()
        {
            var viewer = new ScrollViewer { Content = new TextPresenter { Text = "Name" }, Margin = Tokens.Get<Thickness>("PaddingText") };
            DockPanel.SetDock(viewer, Dock.Left);
            var box = BoxOf(viewer, new AppIcon { IconKey = "Add" });
            TestWindow.Show(box, 300, 100);

            Assert.Equal(TextEdge, LeftIn(TextOf(viewer), box), 3);
        }

        // A Border pads the text of a value as its edit box pads the typed text, so both round to the same pixels.
        [AvaloniaFact]
        public void Show_ABorderThatPadsATextFirstAndLast_PutsItsTextPaddingContentAndSpacingContentFromTheEdges()
        {
            var caption = new TextBlock { Text = "Name" };
            var first = new Border { Padding = Tokens.Get<Thickness>("PaddingText"), Child = caption };
            DockPanel.SetDock(first, Dock.Left);
            var value = new ContentPresenter { Content = "Value" };
            var last = new Border { Padding = Tokens.Get<Thickness>("PaddingText"), Child = value, HorizontalAlignment = HorizontalAlignment.Right };
            var box = BoxOf(first, last);
            TestWindow.Show(box, 300, 100);

            Assert.Equal(TextEdge, LeftIn(caption, box), 3);
            Assert.Equal(box.Bounds.Width - TextEdge, RightIn(value, box), 3);
        }

        [AvaloniaFact]
        public void Show_AHiddenPart_TakesItsGapWithIt()
        {
            var parts = new BoxOfThreeParts();
            parts.Text.IsVisible = false;
            var box = parts.Box();
            TestWindow.Show(box, 300, 100);

            Assert.Equal(RightIn(parts.Icon, box) + Tokens.Get<double>("SpacingContent"), LeftIn(parts.Presenter, box));
        }
    }
}
