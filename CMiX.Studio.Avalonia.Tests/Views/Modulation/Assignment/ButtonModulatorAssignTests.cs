// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Modulation;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.UI.KeyHints;
using CMiX.UI.Panels;
using CMiX.UI.Popups.Frames;
using CMiX.UI.Popups.Input;
using CMiX.UI.Popups.Placement;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation.Assignment
{
    // The dot of the assign button has one color for each state and each modulator category. The tooltip names what is assigned:
    // the modulator and the output, as the menu names them. The menu closes when the pointer goes far away.
    public class ButtonModulatorAssignTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private static Color Token(string key) => ((ISolidColorBrush)Application.Current!.FindResource(key)!).Color;

        private (Blur Blur, ButtonModulatorAssign Button) Show(params Type[] modulatorTypes)
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            foreach (var type in modulatorTypes)
                blur.ModulatorManager.AddItem(type);

            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
            windows.Add(new Window { Content = view, Width = 500, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();

            var button = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(b => b.DataContext == blur.Amount);
            return (blur, button);
        }

        private static IModulator Bind(Blur blur, Type modulatorType)
        {
            var modulator = blur.ModulatorManager.ManagerData.Items.OfType<IModulator>().Single(m => m.GetType() == modulatorType);
            var output = modulator.Outputs.First(((IModulatorBindable)blur.Amount).CanBind);
            blur.Amount.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, output));
            TestServiceProviderFactory.Pump();
            return modulator;
        }

        private static Color? DotColor(ButtonModulatorAssign button) =>
            (button.GetVisualDescendants().OfType<global::Avalonia.Controls.Shapes.Ellipse>().Single().Fill as ISolidColorBrush)?.Color;

        [AvaloniaFact]
        public void Dot_WithNothingAssigned_IsUnassigned()
        {
            var (_, button) = Show(typeof(RandomModulator));

            Assert.Equal(Token("IconMutedBrush"), DotColor(button));
        }

        [AvaloniaTheory]
        [InlineData(typeof(RandomModulator))]
        [InlineData(typeof(RedisFloatModulator))]
        public void Dot_WithAnInternalOrExternalModulator_IsTheModulatorColorAndLightsOnHover(Type modulatorType)
        {
            var (blur, button) = Show(modulatorType);
            var modulator = Bind(blur, modulatorType);

            Assert.Equal(Token("ModulatorBrush"), DotColor(button));

            modulator.IsHovered = true;
            Dispatcher.UIThread.RunJobs();

            Assert.Equal(Token("ModulatorHighlightBrush"), DotColor(button));
        }

        [AvaloniaFact]
        public void Dot_HoveredModulator_DiffersFromTheRest()
        {
            Assert.NotEqual(Token("ModulatorBrush"), Token("ModulatorHighlightBrush"));
        }

        [AvaloniaFact]
        public void Dot_AfterUnassign_GoesBackToUnassigned()
        {
            var (blur, button) = Show(typeof(RedisFloatModulator));
            Bind(blur, typeof(RedisFloatModulator));

            blur.Amount.SetModulatorCommand.Execute(null);
            TestServiceProviderFactory.Pump();

            Assert.Equal(Token("IconMutedBrush"), DotColor(button));
        }

        private (Blur Blur, ButtonModulatorAssign Button, Button Inner) ShowForTooltip()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(RandomModulator));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));

            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
            windows.Add(new Window { Content = view, Width = 500, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();

            var button = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(b => b.DataContext == blur.Amount);
            return (blur, button, button.GetVisualDescendants().OfType<Button>().First());
        }

        private static void Bind(Blur blur, IModulator modulator, string outputName)
        {
            blur.Amount.SetModulatorCommand.Execute(new ModulatorOutputSelection(modulator, modulator.Outputs.Single(o => o.Name == outputName)));
            TestServiceProviderFactory.Pump();
        }

        [AvaloniaFact]
        public void Move_OverTheDot_ShowsTheHintsOfTheButtonAndNotOfItsValue()
        {
            var (_, button, inner) = ShowForTooltip();
            var window = (Window)TopLevel.GetTopLevel(button)!;

            window.Hover(inner);

            Assert.Same(button, KeyHintSource.Nearest(inner));
            Assert.Same(ButtonModulatorAssign.Hints, KeyHintPointer.GetContent(window)?.Hints);
            Assert.Equal(new[] { "assign" }, ButtonModulatorAssign.Hints.Select(hint => hint.Words));
        }

        [AvaloniaFact]
        public void Tooltip_WithNothingAssigned_AsksToAssign()
        {
            var (_, _, inner) = ShowForTooltip();

            Assert.Equal("Assign Modulator", ToolTip.GetTip(inner));
        }

        [AvaloniaFact]
        public void Tooltip_WithAnAssignedOutput_NamesTheModulatorAndTheOutput()
        {
            var (blur, _, inner) = ShowForTooltip();

            Bind(blur, blur.ModulatorManager.ManagerData.Items.OfType<RandomModulator>().Single(), "Value");
            Assert.Equal("Random Value", ToolTip.GetTip(inner));

            var fft = blur.ModulatorManager.ManagerData.Items.OfType<FFTModulator>().Single();
            Bind(blur, fft, "Bass");
            Assert.Equal("FFT Bass", ToolTip.GetTip(inner));
        }

        [AvaloniaFact]
        public void Tooltip_AfterUnassignOrRename_ShowsTheNewText()
        {
            var (blur, _, inner) = ShowForTooltip();
            var random = blur.ModulatorManager.ManagerData.Items.OfType<RandomModulator>().Single();
            Bind(blur, random, "Value");

            random.Name.Value = "Wobble Modulator";
            TestServiceProviderFactory.Pump();
            Assert.Equal("Wobble Value", ToolTip.GetTip(inner));

            blur.Amount.SetModulatorCommand.Execute(null);
            TestServiceProviderFactory.Pump();
            Assert.Equal("Assign Modulator", ToolTip.GetTip(inner));
        }

        [AvaloniaFact]
        public void Tooltip_Open_IsBelowTheButton()
        {
            var (_, _, inner) = ShowForTooltip();

            Assert.Equal(PlacementMode.Custom, ToolTip.GetPlacement(inner));
            Assert.Equal(CMiX.UI.Popups.Placement.PopupSide.Bottom, CMiX.UI.Popups.Placement.ToolTipDefaults.GetSide(inner));
        }

        [Fact]
        public void Convert_NoModulatorOrNoOutput_GivesTheTitle()
        {
            var converter = new ModulatorToToolTipConverter();
            var culture = System.Globalization.CultureInfo.InvariantCulture;

            Assert.Equal("Assign Modulator", converter.Convert(new object?[] { null, null, null }, typeof(string), null, culture));
            Assert.Equal("Assign Modulator", converter.Convert(new object?[] { null, "Value", null }, typeof(string), null, culture));
            Assert.Equal("Assign Modulator", converter.Convert(new object?[0], typeof(string), null, culture));
        }

        [AvaloniaFact]
        public void MouseMove_FarFromTheOpenMenu_ClosesTheMenu()
        {
            var provider = TestServiceProviderFactory.Create();
            var model = (CMiX.Core.Texturing.Filters.Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(CMiX.Core.Texturing.Filters.Blur));
            model.ModulatorManager.AddItem(typeof(CMiX.Core.Modulation.Modulators.RandomModulator));
            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = model };
            var window = windows.Add(new Window { Content = view, Width = 900, Height = 900 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            var assign = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(b => b.DataContext == model.Amount);
            var button = assign.FindControl<Button>("assignButton")!;
            button.Flyout!.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
            Assert.True(button.Flyout.IsOpen);

            window.MouseMove(new Point(window.Width - 10, window.Height - 10));
            Dispatcher.UIThread.RunJobs();

            Assert.False(button.Flyout.IsOpen);
        }

        // The headless screen is 1920 wide. A window of the full width puts the assign button near the right edge of the screen.
        private const double ScreenWidth = 1920;

        // The headless screen is 1280 high.
        private const double ScreenHeight = 1280;

        private static PixelRect ScreenRectOf(Visual visual, Thickness inset)
        {
            var topLeft = visual.PointToScreen(new Point(inset.Left, inset.Top));
            var size = visual.Bounds.Size.Deflate(inset);
            return new PixelRect(topLeft, new PixelSize((int)size.Width, (int)size.Height));
        }

        // The dot of the Amount is at the top of the view. The view starts at the given height in a window of the size of the screen.
        // A press on the dot opens the menu.
        private (Window Window, Button Button, PopupFrame Frame) PressTheDot(double viewTop)
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(RandomModulator));
            blur.ModulatorManager.AddItem(typeof(FFTModulator));
            // The view is narrower than the window, so the card has room on the right of the dot.
            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur, Width = 900, HorizontalAlignment = HorizontalAlignment.Left };
            var content = new Border { Padding = new Thickness(0, viewTop, 0, 0), Child = view };
            var window = windows.Add(new Window { Content = content, Width = ScreenWidth, Height = ScreenHeight });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var assign = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(b => b.DataContext == blur.Amount);
            var button = assign.FindControl<Button>("assignButton")!;

            PointerInput.Press(window, button, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.Flyout!.IsOpen);
            var presenter = window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single();
            return (window, button, presenter.GetVisualDescendants().OfType<PopupFrame>().First());
        }

        private static PopupTip TipOf(PopupFrame frame) => frame.GetVisualDescendants().OfType<PopupTip>().Single();

        private static double MiddleXOnScreen(Visual visual) => visual.PointToScreen(new Point(visual.Bounds.Width / 2, 0)).X;

        [AvaloniaFact]
        public void Press_TheDotWithRoomBelow_OpensTheMenuUnderTheDotWithATipUpOnTheMiddleOfTheDot()
        {
            var (_, button, frame) = PressTheDot(0);

            var card = ScreenRectOf(frame, PopupFrame.ShadowMargin);
            var dot = ScreenRectOf(button, default);
            var tip = TipOf(frame);
            Assert.True(card.Y >= dot.Bottom, $"The card {card} covers the dot {dot}.");
            Assert.True(tip.IsVisible);
            Assert.Equal(PopupSide.Top, tip.Edge);
            Assert.Equal(MiddleXOnScreen(button), MiddleXOnScreen(tip), 1.0);
            Assert.Null(PopupAnchoring.GetJoinedSide(frame));
        }

        [AvaloniaFact]
        public void Press_TheDotNearTheBottomOfTheScreen_OpensTheMenuAboveTheDotWithATipDown()
        {
            var (_, button, frame) = PressTheDot(ScreenHeight - 100);

            var card = ScreenRectOf(frame, PopupFrame.ShadowMargin);
            var dot = ScreenRectOf(button, default);
            var tip = TipOf(frame);
            Assert.True(card.Bottom <= dot.Y, $"The card {card} is not above the dot {dot}.");
            Assert.Equal(PopupSide.Bottom, tip.Edge);
            Assert.Equal(MiddleXOnScreen(button), MiddleXOnScreen(tip), 1.0);
            Assert.False(button.Classes.Contains(TogglePopup.DropdownUpClass));
        }

        // A Redis modulator with a long address gives a long entry. The card stops at the margin of the screen, and the tip still points at the dot.
        [AvaloniaFact]
        public void Press_TheDotNearTheRightEdgeWithALongEntry_KeepsTheTipOnTheDotAndStaysOpenOnASmallMove()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.ModulatorManager.AddItem(typeof(RedisFloatModulator));
            var modulator = blur.ModulatorManager.ManagerData.Items.OfType<RedisFloatModulator>().Single();
            modulator.Registry.AddressManager.AddItem(typeof(RedisAddress));
            var address = (RedisAddress)modulator.Registry.AddressManager.SelectedItem;
            address.Value = "cmix:" + string.Concat(Enumerable.Repeat("a.very.long.redis.address.", 10));
            modulator.SelectedAddress = address;
            Bind(blur, typeof(RedisFloatModulator));

            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
            var window = windows.Add(new Window { Content = view, Width = ScreenWidth, Height = 1000 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var assign = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(b => b.DataContext == blur.Amount);
            var button = assign.FindControl<Button>("assignButton")!;
            var press = PointerInput.CenterOf(window, button);
            Assert.True(press.X > ScreenWidth - 100, $"The dot is at {press.X}, not near the right edge.");

            PointerInput.Press(window, button, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();

            Assert.True(button.Flyout!.IsOpen);
            var presenter = window.GetVisualDescendants().OfType<MenuFlyoutPresenter>().Single();
            var frame = presenter.GetVisualDescendants().OfType<PopupFrame>().First();
            // The card stops at the margin of the screen and the tip stops at the inset of the corner, so the tip is on the dot, not on its middle.
            var card = ScreenRectOf(frame, PopupFrame.ShadowMargin);
            var dot = ScreenRectOf(button, default);
            var tip = MiddleXOnScreen(TipOf(frame));
            Assert.True(card.Right <= ScreenWidth, $"The card {card} goes over the right edge of the screen.");
            Assert.True(tip > dot.X && tip < dot.Right, $"The tip at {tip} is not on the dot {dot}.");

            PointerInput.Move(window, press + new Point(-6, 4));

            Assert.True(button.Flyout.IsOpen);
        }

        // A view sets the modulator manager once on its root. Every modulatable control inside it and its assign button inherit it.
        [AvaloniaFact]
        public void ModulatorManager_SetOnTheRootOfAView_ReachesTheDragValueAndItsAssignButton()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            var dragValue = new DragValueModulatable { DataContext = blur.Amount };
            var view = new UserControl { Content = new StackPanel { Children = { dragValue } } };
            UserControlModulatable.SetModulatorManager(view, blur.ModulatorManager);
            windows.Add(new Window { Content = view, Width = 500, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();

            var assign = dragValue.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single();

            Assert.Same(blur.ModulatorManager, UserControlModulatable.GetModulatorManager(view));
            Assert.Same(blur.ModulatorManager, dragValue.ModulatorManager);
            Assert.Same(blur.ModulatorManager, assign.ModulatorManager);
        }

        // A filter has a modulator list: the assign button shows on its Transform and on its Blend Opacity.
        [AvaloniaFact]
        public void IsVisible_InTheTransformAndTheBlendOfAFilter_IsTrue()
        {
            var provider = TestServiceProviderFactory.Create();
            var blur = (Blur)provider.GetRequiredService<ControlFactory>().Create(typeof(Blur));
            blur.TransformIsExpanded = true;
            blur.BlendIsExpanded = true;
            var view = new CMiX.Studio.Avalonia.Views.Blur { DataContext = blur };
            windows.Add(new Window { Content = new ScrollViewer { Content = view }, Width = 500, Height = 1600 }).Show();
            Dispatcher.UIThread.RunJobs();

            var transform = view.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Transform2D>().Single();
            var transformButtons = transform.GetVisualDescendants().OfType<ButtonModulatorAssign>().ToList();
            var opacity = view.GetVisualDescendants().OfType<ButtonModulatorAssign>().Single(b => b.DataContext == blur.Blend.Opacity);

            Assert.Equal(6, transformButtons.Count);
            Assert.All(transformButtons, button => Assert.True(button.IsVisible));
            Assert.True(opacity.IsVisible);
        }

        // The texture of an entity has no modulator list: the Transform shows no assign button.
        [AvaloniaFact]
        public void IsVisible_InTheTransformOfADiffuseTexture_IsFalse()
        {
            var provider = TestServiceProviderFactory.Create();
            var quad = (FullscreenQuad)provider.GetRequiredService<ControlFactory>().Create(typeof(FullscreenQuad));
            var view = new CMiX.Studio.Avalonia.Views.FullscreenQuad { DataContext = quad };
            windows.Add(new Window { Content = new ScrollViewer { Content = view }, Width = 500, Height = 1600 }).Show();
            Dispatcher.UIThread.RunJobs();
            var expander = view.GetVisualDescendants().OfType<ExpanderIndented>()
                .First(expander => Equals(expander.Header, "Transform Texture"));
            expander.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            var transform = expander.GetVisualDescendants().OfType<CMiX.Studio.Avalonia.Views.Transform2D>().Single();
            var buttons = transform.GetVisualDescendants().OfType<ButtonModulatorAssign>().ToList();

            Assert.Same(quad.Texture.DiffuseTexture.Transform2D, transform.DataContext);
            Assert.Equal(6, buttons.Count);
            Assert.All(buttons, button => Assert.False(button.IsVisible));
        }

        // The assign button is flat, as the decorator of Blender: no fill and no outline, also under the pointer.
        [AvaloniaTheory]
        [InlineData(false)]
        [InlineData(true)]
        public void Show_TheAssignButton_HasNoFillAndNoOutline(bool pointerOver)
        {
            var (_, assign) = Show(typeof(RandomModulator));
            var button = assign.FindControl<Button>("assignButton")!;
            foreach (var part in button.GetSelfAndVisualDescendants().OfType<Control>())
                ((global::Avalonia.Controls.IPseudoClasses)part.Classes).Set(":pointerover", pointerOver);
            Dispatcher.UIThread.RunJobs();

            var border = button.GetVisualDescendants().OfType<Border>().Single(part => part.Name == "border");

            Assert.True(button.IsEnabled);
            Assert.Equal(0, (border.Background as ISolidColorBrush)?.Color.A ?? 0);
            Assert.Equal(0, (border.BorderBrush as ISolidColorBrush)?.Color.A ?? 0);
        }
    }
}
