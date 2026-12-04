using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Colors.Modifiers;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Managers;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Positioning;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Layer = CMiX.Core.Compositing.Layer;

namespace CMiX.Studio.Avalonia.Tests
{
    // The button that adds an item is the right end of a stitched pair: the swap toggle is on its left. So it has the right
    // corners and the full outline, whatever the kind of control that the caller gives to the slot.
    public class SlotAddContentLookTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private void Show(Control view)
        {
            windows.Add(new Window { Content = view, Width = 600, Height = 800 }).Show();
            Dispatcher.UIThread.RunJobs();
        }

        // The control that has the corners: the toggle of a ToggleButtonPopup, or the button itself.
        private static Control Cornered(Control selectionPanel) =>
            selectionPanel is ToggleButtonPopup
                ? selectionPanel.GetVisualDescendants().OfType<ToggleButton>().Single(toggle => toggle.Name == "popupToggle")
                : selectionPanel;

        private static void AssertRightEnd(ListPrefabSlot slot)
        {
            var cornered = Cornered(slot.AddContent!);
            var line = (Thickness)Application.Current!.FindResource("OutlineThickness")!;
            var border = cornered.GetVisualDescendants().OfType<Border>().First();
            Assert.Equal(ControlPosition.Right, PositionedControl.GetPosition(cornered));
            var radius = (CornerRadius)Application.Current.FindResource("CornerRadiusAll")!;
            Assert.Equal(ControlPositionRules.CornersOf(ControlPosition.Right, false, ControlPosition.All, radius.TopLeft, CornerSide.All), border.CornerRadius);
            Assert.Equal(line, border.BorderThickness);
        }

        private static PrefabManager Manager() => TestServiceProviderFactory.Create().GetRequiredService<PrefabManager>();

        [AvaloniaFact]
        public void Show_APlainButtonAsTheAddContent_IsTheRightEnd()
        {
            var slot = new ListPrefabSlot { DataContext = Manager(), AddContent = new Button { Content = "New Camera" } };
            Show(slot);

            AssertRightEnd(slot);
        }

        [AvaloniaFact]
        public void Show_AToggleButtonPopupAsTheAddContent_IsTheRightEnd()
        {
            var slot = new ListPrefabSlot { DataContext = Manager(), AddContent = new ToggleButtonPopup { Caption = "Add Entity" } };
            Show(slot);

            AssertRightEnd(slot);
        }

        [AvaloniaFact]
        public void Show_AButtonWithItsOwnThemeAsTheAddContent_IsTheRightEnd()
        {
            var theme = (ControlTheme)Application.Current!.FindResource("ButtonRoundedRightNoHover")!;
            var slot = new ListPrefabSlot { DataContext = Manager(), AddContent = new Button { Content = "New Color", Theme = theme } };
            Show(slot);

            AssertRightEnd(slot);
        }

        [AvaloniaFact]
        public void Show_AnAddContentThatIsReplaced_IsTheRightEnd()
        {
            var slot = new ListPrefabSlot { DataContext = Manager(), AddContent = new Button { Content = "First" } };
            Show(slot);

            slot.AddContent = new Button { Content = "Second" };
            Dispatcher.UIThread.RunJobs();

            AssertRightEnd(slot);
        }

        [AvaloniaFact]
        public void Show_TheButtonsOfTheRow_TakeTheirCornersFromTheirPlace()
        {
            var slot = new ListPrefabSlot { DataContext = Manager(), AddContent = new Button { Content = "New Camera" } };
            Show(slot);

            ControlPosition PositionOf(string name) =>
                PositionedControl.GetPosition(slot.GetVisualDescendants().OfType<Control>().Single(control => control.Name == name));

            Assert.Equal(ControlPosition.Left, PositionOf("swapToggle"));
            Assert.Equal(ControlPosition.None, PositionOf("moveDownButton"));
            Assert.Equal(ControlPosition.None, PositionOf("moveUpButton"));
            Assert.Equal(ControlPosition.None, PositionOf("duplicateButton"));
            Assert.Equal(ControlPosition.Right, PositionOf("removeButton"));
        }

        public enum RealSlot { Cameras, Lights, Entities, Colors, Textures }

        public static TheoryData<RealSlot> RealSlots => new() { RealSlot.Cameras, RealSlot.Lights, RealSlot.Entities, RealSlot.Colors, RealSlot.Textures };

        private static Control RealView(RealSlot kind, ControlFactory factory) => kind switch
        {
            RealSlot.Cameras => new Views.Controls.TabLayerCamera { DataContext = factory.Create(typeof(Layer)) },
            RealSlot.Lights => new Views.Controls.TabLayerLight { DataContext = factory.Create(typeof(Layer)) },
            RealSlot.Entities => new Views.Controls.TabLayerEntity { DataContext = factory.Create(typeof(Layer)) },
            RealSlot.Colors => new Views.ColorPaletteModifier { DataContext = factory.Create(typeof(ColorPaletteModifier)) },
            _ => new Views.Controls.TextureSlot { DataContext = factory.Create(typeof(MaskTexture)) }
        };

        [AvaloniaTheory]
        [MemberData(nameof(RealSlots))]
        public void Show_TheAddButtonOfEveryRealSlot_IsTheRightEnd(RealSlot kind)
        {
            var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
            var view = RealView(kind, factory);
            Show(view);

            AssertRightEnd(view.GetVisualDescendants().OfType<ListPrefabSlot>().First());
        }
    }
}
