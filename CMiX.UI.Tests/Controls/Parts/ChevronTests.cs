using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Entries;
using CMiX.UI.Panels;
using CMiX.UI.Tests.Support;
using CMiX.UI.Themes;
using Xunit;

namespace CMiX.UI.Tests.Controls.Parts
{
    using Parts = CMiX.UI.Tests.Support.Parts;

    // There is one chevron in the application: the same icon, size and opacity, and it turns when it opens.
    public class ChevronTests
    {
        private static T Show<T>(T control) where T : Control
        {
            TestWindow.Show(control, 400, 300);
            return control;
        }

        [AvaloniaFact]
        public void AChevron_PointsRightWhenClosed_AndDownWhenOpen()
        {
            var chevron = Show(new Chevron { Duration = TimeSpan.Zero });
            Assert.Equal(-90, chevron.Angle);

            chevron.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, chevron.Angle);
        }

        [AvaloniaFact]
        public void OpenAngle_OtherAngles_AreUsed()
        {
            var chevron = Show(new Chevron { ClosedAngle = 0, OpenAngle = 180, Duration = TimeSpan.Zero });
            Assert.Equal(0, chevron.Angle);

            chevron.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(180, chevron.Angle);
        }

        [AvaloniaFact]
        public void IsOpen_AChange_TurnsTheIcon()
        {
            var chevron = Show(new Chevron { Duration = TimeSpan.Zero });
            var icon = chevron.GetVisualDescendants().OfType<AppIcon>().Single();
            Assert.Equal(-90, ((Avalonia.Media.RotateTransform)icon.RenderTransform!).Angle);

            chevron.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(0, ((Avalonia.Media.RotateTransform)icon.RenderTransform!).Angle);
        }

        [AvaloniaFact]
        public void TheTurn_IsAnAnimation_NotAJump()
        {
            var chevron = Show(new Chevron());

            chevron.IsOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.NotEqual(0, chevron.Angle);
        }

        [AvaloniaFact]
        public void Show_TheFirstState_AppearsAtOnce()
        {
            var chevron = Show(new Chevron { IsOpen = true });

            Assert.Equal(0, chevron.Angle);
        }

        [AvaloniaFact]
        public void Show_AnyChevron_HasTheSameIconAndSizeAndFullOpacity()
        {
            var chevron = Show(new Chevron());
            var icon = chevron.GetVisualDescendants().OfType<AppIcon>().Single();

            Assert.Equal("Disclosure", icon.IconKey);
            Assert.Equal(Tokens.Get<double>("IconSize"), icon.Size);
            Assert.Equal(1, chevron.Opacity);
        }

        // The drawn box of an icon of IconSize, in pixels of its square.
        private static Rect DrawnBoundsOf(string key)
        {
            var icon = new AppIcon { IconKey = key, Size = Tokens.Get<double>("IconSize") };
            Show(new StackPanel { Children = { icon } });
            var square = icon.GetVisualDescendants().OfType<Viewbox>().Single();
            var shape = square.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Shape>().Single();
            Assert.Equal(Tokens.Get<double>("IconSize"), square.Bounds.Width);
            var scale = square.Bounds.Width / shape.Bounds.Width;
            var bounds = shape.RenderedGeometry!.Bounds;
            return new Rect(bounds.X * scale, bounds.Y * scale, bounds.Width * scale, bounds.Height * scale);
        }

        [AvaloniaFact]
        public void Show_TheDisclosureIcon_IsHalfAsBigAsTheOtherIconsAndCentred()
        {
            var size = Tokens.Get<double>("IconSize");
            var disclosure = DrawnBoundsOf("Disclosure");
            var visible = DrawnBoundsOf("Visible");

            Assert.InRange(disclosure.Width, visible.Width / 2 - 0.2, visible.Width / 2 + 0.2);
            Assert.InRange(disclosure.Height, 6.05, 6.65);
            Assert.InRange(disclosure.Center.X, size / 2 - 0.5, size / 2 + 0.5);
            Assert.InRange(disclosure.Center.Y, size / 2 - 0.5, size / 2 + 0.5);
        }

        public static TheoryData<string> Expanders => new() { "default", "ExpanderItem", "indented" };

        // The header of an ExpanderItem is an EntryContent: it draws the chevron cell, as an entry of the tree.
        private static Expander ExpanderItem()
        {
            var card = new Expander { Theme = Tokens.Theme("ExpanderItem"), Content = new TextBlock { Text = "Content" } };
            card.Header = new EntryContent { Text = "Header", IsReadOnly = true, HasDisclosureCell = true, CanOpen = true, [!EntryContent.IsOpenProperty] = card[!Avalonia.Controls.Expander.IsExpandedProperty] };
            return card;
        }

        private static Control Expander(string kind) => kind switch
        {
            "indented" => new ExpanderIndented { Header = "Header", Content = new TextBlock { Text = "Content" } },
            "ExpanderItem" => ExpanderItem(),
            _ => new Expander { Header = "Header", Content = new TextBlock { Text = "Content" } }
        };

        [AvaloniaTheory]
        [MemberData(nameof(Expanders))]
        public void EveryExpander_HasOneChevron_AndNoOtherArrow(string kind)
        {
            var view = Show(Expander(kind));

            var chevron = Assert.Single(view.GetVisualDescendants().OfType<Chevron>());
            Assert.Equal(-90, chevron.ClosedAngle);
            Assert.Equal(0, chevron.OpenAngle);
            Assert.DoesNotContain(view.GetVisualDescendants().OfType<Avalonia.Controls.Shapes.Path>(), path => path.Name == "arrow");
            Assert.All(
                view.GetVisualDescendants().OfType<AppIcon>().Where(icon => icon.GetVisualAncestors().OfType<Chevron>().Any() == false),
                icon => Assert.DoesNotContain("Chevron", icon.IconKey ?? string.Empty));
        }

        [AvaloniaTheory]
        [MemberData(nameof(Expanders))]
        public void IsExpanded_OfAnExpander_TurnsItsChevron(string kind)
        {
            var view = Show(Expander(kind));
            var chevron = view.GetVisualDescendants().OfType<Chevron>().Single();

            // An expander is open by default, so the test closes it first.
            Assert.True(chevron.IsOpen);
            ((Expander)view).IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(chevron.IsOpen);

            ((Expander)view).IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(chevron.IsOpen);
        }

        [AvaloniaFact]
        public void ADropDown_HasTheSameChevron_ThatPointsLeftAtItsTextWhenClosed()
        {
            var combo = Show(new ComboBox { ItemsSource = new[] { "A", "B" }, SelectedIndex = 0, Width = 150 });

            var chevron = Assert.Single(combo.GetVisualDescendants().OfType<Chevron>());
            Assert.Equal(90, chevron.ClosedAngle);
            Assert.Equal(0, chevron.OpenAngle);
            Assert.False(chevron.IsOpen);

            combo.IsDropDownOpen = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(chevron.IsOpen);
        }

        [AvaloniaFact]
        public void ADropDownWithButton_TheChevronBeforeTheText_PointsRightWhenClosed()
        {
            var combo = new ComboBox { ItemsSource = new[] { "A", "B" }, SelectedIndex = 0 };
            combo.Theme = (ControlTheme)Application.Current!.FindResource("ComboBoxWithButton")!;
            Show(combo);

            var chevron = Assert.Single(combo.GetVisualDescendants().OfType<Chevron>());
            Assert.Equal(-90, chevron.ClosedAngle);
            Assert.Equal(-90, chevron.Angle);
        }

        [AvaloniaFact]
        public void ADropDown_ALongItemInANarrowBox_EndsTheTextBeforeTheChevron()
        {
            var combo = Show(new ComboBox { ItemsSource = new[] { "A very long item text that does not fit" }, SelectedIndex = 0, Width = 80 });
            Dispatcher.UIThread.RunJobs();

            var chevron = combo.GetVisualDescendants().OfType<Chevron>().Single();
            var presenter = Parts.Find<ToggleButton>(combo, "toggle").Presenter!;
            var text = presenter.GetVisualDescendants().OfType<TextBlock>().Single();
            var textRight = text.TranslatePoint(new Point(text.Bounds.Width, 0), combo)!.Value.X;
            var chevronLeft = chevron.TranslatePoint(default, combo)!.Value.X;
            var chevronRight = chevronLeft + chevron.Bounds.Width;

            Assert.Equal(chevronLeft - Tokens.Get<double>("SpacingContent"), textRight, 3);
            Assert.Equal(combo.Bounds.Width - Tokens.Get<Thickness>("PaddingContent").Right, chevronRight, 3);
        }

        [AvaloniaFact]
        public void GeometryOf_TheSameKeyTwice_IsTheSameInstance()
        {
            Assert.Same(Icons.GeometryOf("Disclosure"), Icons.GeometryOf("Disclosure"));
        }
    }
}
