// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls.Tree;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Entries;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static CMiX.Studio.Avalonia.Tests.Support.TreeLook;
using static CMiX.Studio.Avalonia.Tests.Support.TreeFixtures;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // The header of a card puts the chevron, the icon and the name at the X of an entry of the tree at depth 0.
    public class CardHeaderPlaceTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (Window Window, Card Card) ShowCard()
        {
            var layer = (Layer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));
            var card = new Card
            {
                Theme = (ControlTheme)Application.Current!.FindResource("CardComposable")!,
                DataContext = layer,
                IconKey = "LayerScene",
                Content = new TextBlock { Text = "body" }
            };
            card.Bind(Card.TitleProperty, new Binding("PrefabService.Name.Value") { Mode = BindingMode.TwoWay });
            var window = windows.Add(new Window { Content = new StackPanel { Children = { card } }, Width = 400, Height = 300 });
            window.Show();
            window.Settle();
            return (window, card);
        }

        private static EntryContent HeaderOf(Card card) =>
            card.GetVisualDescendants().OfType<EntryContent>().Single(entry => entry.Name == "PART_Header");

        private static double LeftOf(Control part, Visual edge) => part.TranslatePoint(new Point(0, 0), edge)!.Value.X;

        private static double[] LeftsInCard(Card card)
        {
            var header = HeaderOf(card);
            return [LeftOf(header.DisclosureCell!, card), LeftOf(header.KindIcon!, card), LeftOf(header.NameBox!, card)];
        }

        private static double[] LeftsInTreeEntry()
        {
            var scene = CreateScene([1]);
            var screen = TreeTestScreen.Show(scene.Tree, 400, 600);
            try
            {
                var node = scene.Tree.Roots[0];
                node.IsExpanded = false;
                screen.Window.Settle();
                var entry = Assert.IsType<EntryTree>(screen.View.Entries.EntryOf(node));
                Assert.Equal(0, entry.Place!.Depth);
                Assert.True(entry.Place.CanToggle);
                return [LeftOf(entry.ChevronHit, entry), LeftOf(entry.IconHit, entry), LeftOf(entry.NameText, entry)];
            }
            finally
            {
                screen.Window.Close();
            }
        }

        [AvaloniaFact]
        public void Show_AClosedCard_PlacesTheChevronTheIconAndTheNameAsATreeEntryOfDepthZero()
        {
            var (_, card) = ShowCard();
            Assert.False(card.IsExpanded);

            Assert.Equal(LeftsInTreeEntry(), LeftsInCard(card));
        }

        private static List<bool> RecordExpanded(Card card)
        {
            var values = new List<bool>();
            card.PropertyChanged += (_, e) =>
            {
                if (e.Property == Card.IsExpandedProperty)
                    values.Add(card.IsExpanded);
            };
            return values;
        }

        // A point of the header between the end of the name and the toggles.
        private static Point OnTheEmptyArea(Window window, Card card)
        {
            var header = HeaderOf(card);
            var toggles = LeftOf((Control)header.Toggles!, header);
            return header.TranslatePoint(new Point(toggles - 10, header.Bounds.Height / 2), window)!.Value;
        }

        [AvaloniaFact]
        public void Click_TheHeader_TogglesIsExpandedOnce()
        {
            var (window, card) = ShowCard();
            var changes = RecordExpanded(card);

            window.Click(OnTheEmptyArea(window, card));

            Assert.Equal(new[] { true }, changes);
        }

        [AvaloniaFact]
        public void Click_TheChevron_TogglesIsExpandedOnce()
        {
            var (window, card) = ShowCard();
            var changes = RecordExpanded(card);

            window.Click(HeaderOf(card).DisclosureCell!);

            Assert.Equal(new[] { true }, changes);
        }

        [AvaloniaFact]
        public void Show_ACardAtRestAndOnHover_GivesTheNameTheTextOfATreeEntry()
        {
            var (window, card) = ShowCard();
            var name = HeaderOf(card).NameBox!;
            Assert.Equal(Token("TextQuietBrush"), ColorOf(name.Foreground));

            window.Hover(OnTheEmptyArea(window, card));

            Assert.Equal(Token("ForegroundBrush"), ColorOf(name.Foreground));
        }
    }
}
