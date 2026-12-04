// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Rows;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // The card of a layer has the mask and the eye in its header, an editable name and a body that folds.
    public class PanelItemComposableTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private PanelItem ShowCard()
        {
            var layer = (Layer)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Layer));
            var card = new PanelItem
            {
                Theme = (ControlTheme)Application.Current!.FindResource("PanelItemComposable")!,
                DataContext = layer,
                Content = new TextBlock { Text = "body" }
            };
            card.Bind(PanelItem.TitleProperty, new Binding("PrefabService.Name.Value") { Mode = BindingMode.TwoWay });
            windows.Add(new Window { Content = card, Width = 400, Height = 300 }).Show();
            Dispatcher.UIThread.RunJobs();
            return card;
        }

        private static RowContent HeaderOf(PanelItem card) =>
            card.GetVisualDescendants().OfType<RowContent>().Single(row => row.Name == "PART_Header");

        [AvaloniaFact]
        public void Show_ACard_HasTheMaskAndTheEyeAndNoCloseButton()
        {
            var card = ShowCard();
            var toggles = HeaderOf(card).GetVisualDescendants().OfType<ToggleButton>().Select(toggle => toggle.Name).ToList();

            Assert.Contains("maskToggle", toggles);
            Assert.Contains("visibilityToggle", toggles);
            Assert.DoesNotContain(card.GetVisualDescendants().OfType<AppIcon>(), icon => icon.IconKey == "Close");
        }

        [AvaloniaFact]
        public void Show_ACard_HasAnEditableName()
        {
            var card = ShowCard();
            var header = HeaderOf(card);

            Assert.False(header.IsReadOnly);

            header.StartRename();
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(header.GetVisualDescendants().OfType<TextBox>(), input => input.IsEffectivelyVisible);
        }

        [AvaloniaFact]
        public void Show_ACard_FoldsItsBody()
        {
            var card = ShowCard();
            bool BodyIsVisible() => card.GetVisualDescendants().OfType<TextBlock>().Any(text => text.Text == "body" && text.IsEffectivelyVisible);

            card.IsExpanded = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(BodyIsVisible());

            card.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(BodyIsVisible());
        }
    }
}
