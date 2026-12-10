// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using CMiX.Core.Compositing;
using CMiX.Core.Factories;
using CMiX.Core.Modifiers;
using CMiX.Core.Modulation.Modifiers;
using CMiX.Core.Modulation.Modulators;
using CMiX.Core.Texturing.Filters;
using CMiX.Core.Transformation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Panels
{
    // The add panel shows the types in a grouped search list. The add menus do not offer a type with HiddenInMenu,
    // nor the types that do not work yet. A project can still hold them.
    public class PanelAddTypesTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        public class HiddenMenuOwner
        {
        }

        [ModifierPanel(typeof(HiddenMenuOwner))]
        public class VisibleMenuModifier
        {
        }

        [HiddenInMenu]
        [ModifierPanel(typeof(HiddenMenuOwner))]
        public class HiddenMenuModifier
        {
        }

        public interface IMenuItem
        {
        }

        public class VisibleMenuItem : IMenuItem
        {
        }

        [HiddenInMenu]
        public class HiddenMenuItem : IMenuItem
        {
        }

        public interface IThreeAddables
        {
        }

        public class ThreeAddableA : IThreeAddables
        {
        }

        public class ThreeAddableB : IThreeAddables
        {
        }

        public class ThreeAddableC : IThreeAddables
        {
        }

        private PanelAddTypes ShowInWindow(Type interfaceType)
        {
            var panel = new PanelAddTypes { Interface = interfaceType };
            windows.Add(new Window { Content = panel, Width = 400, Height = 400 }).Show();
            Dispatcher.UIThread.RunJobs();
            return panel;
        }

        [AvaloniaFact]
        public void Show_AnyTypes_HasNoPaddingOfItsOwn()
        {
            var panel = ShowInWindow(typeof(IThreeAddables));

            Assert.Equal(new Thickness(0), panel.Padding);
        }

        [AvaloniaFact]
        public void Show_ThreeTypes_ShowsTheSearchAndOneEntryPerTypeWithNoHeader()
        {
            var panel = ShowInWindow(typeof(IThreeAddables));

            Assert.True(panel.List.ShowsSearch);
            Assert.False(panel.List.Collapsible);
            Assert.Equal(new[] { "Three Addable A", "Three Addable B", "Three Addable C" }, panel.List.VisibleTexts);
            Assert.DoesNotContain(panel.List.EntryVisuals, entry => entry.Classes.Contains("header"));
        }

        [AvaloniaFact]
        public void Show_AnEntry_EndsAtTheRightEdgeOfTheSearchField()
        {
            var panel = ShowInWindow(typeof(IThreeAddables));
            var search = panel.List.SearchField;
            var searchRight = search.TranslatePoint(new Point(search.Bounds.Width, 0), panel)!.Value.X;

            Assert.All(panel.List.EntryVisuals, entry => Assert.Equal(searchRight, entry.TranslatePoint(new Point(entry.Bounds.Width, 0), panel)!.Value.X, 0.5));
        }

        [AvaloniaFact]
        public void Show_AnyTypes_HasTheWidthOfTheAddPanel()
        {
            var panel = ShowInWindow(typeof(IThreeAddables));

            Assert.Equal((double)Application.Current!.FindResource("AddPanelWidth")!, panel.List.Bounds.Width);
        }

        // As the Add Modifier menu of Blender: each group is one entry that opens its types in a card beside it.
        [AvaloniaFact]
        public void Show_TheModulators_ShowsTheInternalThenTheExternalEntryThatOpenBeside()
        {
            var panel = ShowInWindow(typeof(IModulator));

            Assert.True(panel.List.GroupsOpenBeside);
            Assert.Equal(new[] { "Internal", "External" }, panel.List.VisibleTexts);
            Assert.All(panel.List.EntryVisuals, entry => Assert.Contains("opens", entry.Classes));
        }

        [AvaloniaFact]
        public void Press_TheExternalEntry_OpensTheRedisModulatorsBeside()
        {
            var panel = ShowInWindow(typeof(IModulator));
            var window = (Window)TopLevel.GetTopLevel(panel)!;

            PointerInput.Press(window, panel.List.EntryVisuals[1], MouseButton.Left);

            Assert.True(panel.List.Card.IsOpen);
            Assert.Equal("External", panel.List.Card.Group!.Header);
            Assert.Contains(panel.List.Card.Group.Items, item => item.Text == "Redis Float");
            panel.List.Card.Close();
        }

        // A pick runs the AddItemCommand of the PrefabManager, and the dropdown closes, as a click on a ButtonItem did.
        [AvaloniaFact]
        public void Click_AnEntryInTheCardOfTheDropdown_AddsTheTypeAndClosesTheDropdown()
        {
            var blur = (Blur)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Blur));
            var panel = new PanelAddTypes { Interface = typeof(IModulator) };
            // The window has room for the card beside the dropdown: the headless popups stay inside the window.
            var toggle = new ToggleButtonPopup
            {
                Content = "Add", PopupContent = panel, DataContext = blur.ModulatorManager,
                HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top,
            };
            var window = windows.Add(new Window { Content = toggle, Width = 900, Height = 600 });
            window.Show();
            Dispatcher.UIThread.RunJobs();
            var popup = toggle.GetLogicalChildren().OfType<Popup>().Single();
            toggle.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.True(popup.IsOpen);

            PointerInput.Press(window, panel.List.EntryVisuals[panel.List.VisibleTexts.ToList().IndexOf("Internal")], MouseButton.Left);
            Assert.True(panel.List.Card.IsOpen);
            window.UpdateLayout();
            var items = panel.List.Card.Group!.Items.ToList();
            var entry = panel.List.Card.EntryVisuals[items.FindIndex(item => item.Text == "LFO")];
            PointerInput.Click(window, entry, MouseButton.Left);
            TestServiceProviderFactory.Pump();

            Assert.Contains(blur.ModulatorManager.ManagerData.Items, item => item is LFOModulator);
            Assert.False(popup.IsOpen);
            Assert.False(panel.List.Card.IsOpen);
        }

        private static List<object?> Offered(PanelAddTypes panel) =>
            panel.List.Groups!.SelectMany(group => group.Items).Select(item => item.Value).ToList();

        [AvaloniaFact]
        public void Offer_ATypeOfThePanelOwner_OffersIt()
        {
            var panel = new PanelAddTypes { PanelOwner = typeof(HiddenMenuOwner) };

            Assert.Contains(typeof(VisibleMenuModifier), Offered(panel));
        }

        [AvaloniaFact]
        public void Offer_AHiddenTypeOfThePanelOwner_LeavesItOut()
        {
            var panel = new PanelAddTypes { PanelOwner = typeof(HiddenMenuOwner) };

            Assert.DoesNotContain(typeof(HiddenMenuModifier), Offered(panel));
        }

        [AvaloniaFact]
        public void Offer_AHiddenTypeOfTheInterface_LeavesItOut()
        {
            var panel = new PanelAddTypes { Interface = typeof(IMenuItem) };

            Assert.Contains(typeof(VisibleMenuItem), Offered(panel));
            Assert.DoesNotContain(typeof(HiddenMenuItem), Offered(panel));
        }

        [AvaloniaFact]
        public void Offer_TheLayerMenu_LeavesOutTheRenderModifiers()
        {
            var offered = Offered(new PanelAddTypes { PanelOwner = typeof(Layer) });

            Assert.DoesNotContain(typeof(RenderRandomEntityModifier), offered);
            Assert.DoesNotContain(typeof(RenderSequenceEntityModifier), offered);
            Assert.Contains(typeof(AlphaModifier), offered);
        }

        [AvaloniaFact]
        public void Offer_TheEntityMenu_LeavesOutBillboard()
        {
            var offered = Offered(new PanelAddTypes { PanelOwner = typeof(Entity) });

            Assert.DoesNotContain(typeof(BillboardModifier), offered);
            Assert.Contains(typeof(TranslateModifier), offered);
        }

        [AvaloniaFact]
        public void Offer_TheModulatorMenu_HoldsTheRedisModulators()
        {
            var offered = Offered(new PanelAddTypes { Interface = typeof(IModulator) });

            Assert.Contains(typeof(RedisFloatModulator), offered);
            Assert.Contains(typeof(RedisBoolModulator), offered);
            Assert.Contains(typeof(RedisIntModulator), offered);
            Assert.Contains(typeof(RandomModulator), offered);
        }

        [Theory]
        [InlineData(typeof(RenderRandomEntityModifier))]
        [InlineData(typeof(RenderSequenceEntityModifier))]
        [InlineData(typeof(BillboardModifier))]
        public void Create_AHiddenType_GivesAnItemOfThatType(Type type)
        {
            var provider = TestServiceProviderFactory.Create();

            var control = provider.GetRequiredService<ControlFactory>().Create(type);

            Assert.IsType(type, control);
        }
    }
}
