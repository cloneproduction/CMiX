// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests
{
    // HeaderedContentControlCard is the look of a card: a header row and a body on one surface.
    public class HeaderedContentControlCardTests
    {
        private static HeaderedContentControl Show(object? content)
        {
            var card = new HeaderedContentControl
            {
                Theme = Tokens.Theme("HeaderedContentControlCard"),
                Header = new TextBlock { Text = "Layer" },
                Content = content
            };
            TestWindow.Show(new StackPanel { Children = { card } }, 400, 300);
            return card;
        }

        private static Border SurfaceOf(HeaderedContentControl card) => Parts.Find<Border>(card, "PART_Border");

        private static ContentPresenter HeaderOf(HeaderedContentControl card) => Parts.Find<ContentPresenter>(card, "PART_HeaderPresenter");

        private static ContentPresenter BodyOf(HeaderedContentControl card) => Parts.Find<ContentPresenter>(card, "PART_ContentPresenter");

        [AvaloniaFact]
        public void Show_ACard_HasTheGrey300Surface()
        {
            var card = Show(new TextBlock { Text = "body" });

            Assert.Equal(Tokens.Color("Grey300Brush"), ((ISolidColorBrush)SurfaceOf(card).Background!).Color);
        }

        [AvaloniaFact]
        public void Show_ACard_HasTheCornerRadiusAll()
        {
            var card = Show(new TextBlock { Text = "body" });

            Assert.Equal(Tokens.Get<CornerRadius>("CornerRadiusAll"), SurfaceOf(card).CornerRadius);
        }

        [AvaloniaFact]
        public void Show_ACard_TheHeaderIsAtLeastControlHeightMD()
        {
            var card = Show(new TextBlock { Text = "body" });

            Assert.True(HeaderOf(card).Bounds.Height >= Tokens.RowHeight, $"header {HeaderOf(card).Bounds.Height}");
        }

        [AvaloniaFact]
        public void Show_ACard_TheBodyHasThePaddingSection()
        {
            var card = Show(new TextBlock { Text = "body" });

            Assert.Equal(Tokens.Get<Thickness>("PaddingSection"), BodyOf(card).Padding);
        }

        [AvaloniaFact]
        public void Show_NoContent_HidesTheBody()
        {
            var card = Show(null);

            Assert.False(BodyOf(card).IsVisible);
            Assert.Equal(HeaderOf(card).Bounds.Height, card.Bounds.Height);
        }

        [AvaloniaFact]
        public void Show_AContent_ShowsTheBody()
        {
            var card = Show(new TextBlock { Text = "body" });

            Assert.True(BodyOf(card).IsVisible);
        }
    }
}
