using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.KeyHints;
using CMiX.UI.Tests.Support;
using Xunit;

namespace CMiX.UI.Tests.KeyHints
{
    // The hint strip: one quiet line of a caption, keys and words. The caption and the keys are in capitals, the words are muted.
    // No click and no focus.
    public class KeyHintStripTests
    {
        private static (KeyHintStrip Strip, Border Behind, Window Window) Show(params KeyHint[] hints) => Show(string.Empty, hints);

        private static (KeyHintStrip Strip, Border Behind, Window Window) Show(string caption, params KeyHint[] hints)
        {
            var strip = new KeyHintStrip { Content = new KeyHintContent(caption, hints), VerticalAlignment = Avalonia.Layout.VerticalAlignment.Bottom };
            // A focusable area with a fill under the strip. A fill makes it hit by the pointer.
            var behind = new Border { Background = Brushes.Gray, Focusable = true };
            var area = new Grid();
            area.Children.Add(behind);
            area.Children.Add(strip);
            return (strip, behind, TestWindow.Show(area, 600, 200));
        }

        private static string?[] Texts(KeyHintStrip strip) =>
            strip.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text).ToArray();

        private static TextBlock TextOf(KeyHintStrip strip, string text) =>
            strip.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Text == text);

        [AvaloniaFact]
        public void Content_TwoHints_ShowTheKeysAndTheWordsInOrder()
        {
            var (strip, _, _) = Show(new KeyHint("E", "open"), new KeyHint(new[] { "Click", "Enter" }, "place"));

            Assert.Equal(new[] { "E", "open", "CLICK", KeyHintStrip.KeySeparator, "ENTER", "place" }, Texts(strip));
            Assert.Empty(strip.GetVisualDescendants().OfType<ContentControl>());
        }

        [AvaloniaFact]
        public void Content_NewContent_ReplacesTheOldHints()
        {
            var (strip, _, _) = Show(new KeyHint("E", "open"));

            strip.Content = new KeyHintContent(string.Empty, new[] { new KeyHint("Esc", "close") });
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(new[] { "ESC", "close" }, Texts(strip));
        }

        [AvaloniaFact]
        public void Show_AHint_ShowsTheKeyInCapitals()
        {
            var hint = new KeyHint("Shift+Drag", "fine");
            var (strip, _, _) = Show(hint);

            Assert.Equal(new[] { "SHIFT+DRAG", "fine" }, Texts(strip));
            Assert.Equal("Shift+Drag", hint.Keys.Single());
        }

        [AvaloniaFact]
        public void Show_ACaption_ShowsItInCapitalsBeforeTheHints()
        {
            var (strip, _, _) = Show("Position Y", new KeyHint("Drag", "adjust"));

            Assert.Equal(new[] { "POSITION Y", "DRAG", "adjust" }, Texts(strip));
            Assert.Same(strip.Line.Children[0], TextOf(strip, "POSITION Y"));
        }

        [AvaloniaFact]
        public void Of_GesturesWithANull_GivesTheTextOfTheOtherGestures()
        {
            var hint = KeyHint.Of("undo", null, new KeyGesture(Key.Z, KeyModifiers.Control), new KeyGesture(Key.D1, KeyModifiers.Control));

            Assert.Equal(new[] { "Ctrl+Z", "Ctrl+1" }, hint!.Keys);
            Assert.Equal("undo", hint.Words);
            Assert.Null(KeyHint.Of("undo", null));
        }

        [AvaloniaFact]
        public void Show_AStrip_HasTheSpacingAndTheBrushesOfItsTokens()
        {
            var (strip, _, _) = Show("Scale", new KeyHint("E", "open"), new KeyHint("W", "menu"));

            Assert.Equal(Tokens.Get<double>("SpacingLG"), strip.Line.Spacing);
            Assert.All(strip.Line.Children.OfType<StackPanel>(), item => Assert.Equal(Tokens.Get<double>("SpacingSM"), item.Spacing));
            Assert.All(new[] { "open", "menu" }, word => Assert.Equal(Tokens.Get<Color>("TextMuted"), ((ISolidColorBrush)TextOf(strip, word).Foreground!).Color));
            Assert.All(new[] { "SCALE", "E", "W" }, key => Assert.Equal(Tokens.Get<Color>("Text"), ((ISolidColorBrush)TextOf(strip, key).Foreground!).Color));
            Assert.Null(strip.Background);
        }

        [AvaloniaFact]
        public void HeldModifiers_Shift_DrawsTheHintsOfShiftInTheActiveBrush()
        {
            var (strip, _, _) = Show(
                new KeyHint("Drag", "change"),
                new KeyHint("Shift+Drag", "fine") { Modifiers = KeyModifiers.Shift },
                new KeyHint("Ctrl+Shift+Wheel", "fine step") { Modifiers = KeyModifiers.Control | KeyModifiers.Shift });

            strip.HeldModifiers = KeyModifiers.Shift;
            Dispatcher.UIThread.RunJobs();

            var active = Tokens.Color("ActiveForegroundBrush");
            Assert.All(new[] { "SHIFT+DRAG", "fine" }, text => Assert.Equal(active, ((ISolidColorBrush)TextOf(strip, text).Foreground!).Color));
            Assert.All(new[] { "change", "fine step" }, word => Assert.Equal(Tokens.Get<Color>("TextMuted"), ((ISolidColorBrush)TextOf(strip, word).Foreground!).Color));
            Assert.All(new[] { "DRAG", "CTRL+SHIFT+WHEEL" }, key => Assert.Equal(Tokens.Get<Color>("Text"), ((ISolidColorBrush)TextOf(strip, key).Foreground!).Color));

            strip.HeldModifiers = KeyModifiers.None;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Tokens.Get<Color>("TextMuted"), ((ISolidColorBrush)TextOf(strip, "fine").Foreground!).Color);
        }

        [AvaloniaFact]
        public void Of_GesturesWithCtrl_GivesTheSharedModifiers()
        {
            var hint = KeyHint.Of("undo", new KeyGesture(Key.Z, KeyModifiers.Control), new KeyGesture(Key.Y, KeyModifiers.Control | KeyModifiers.Shift));

            Assert.Equal(KeyModifiers.Control, hint!.Modifiers);
            Assert.Equal(KeyModifiers.None, KeyHint.Of("open", new KeyGesture(Key.E))!.Modifiers);
        }

        [AvaloniaFact]
        public void Show_WithTheFocusBehind_KeepsTheFocusAndLetsTheClickThrough()
        {
            var (strip, behind, window) = Show(new KeyHint("E", "open"));
            behind.Focus();
            Dispatcher.UIThread.RunJobs();

            Assert.False(strip.IsHitTestVisible);
            Assert.All(strip.GetSelfAndVisualDescendants().OfType<InputElement>(), element => Assert.False(element.Focusable));

            var pressed = false;
            behind.PointerPressed += (_, _) => pressed = true;
            TestWindow.Render();
            var center = strip.TranslatePoint(new Point(strip.Bounds.Width / 2, strip.Bounds.Height / 2), window)!.Value;
            window.MouseDown(center, MouseButton.Left);
            window.MouseUp(center, MouseButton.Left);

            Assert.True(pressed);
            Assert.Same(behind, window.FocusManager!.GetFocusedElement());
        }
    }
}
