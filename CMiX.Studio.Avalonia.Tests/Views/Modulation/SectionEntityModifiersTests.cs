using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Entities;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Menus;
using CMiX.Studio.Avalonia.Views.Modulation;
using CMiX.Studio.Avalonia.Views;
using CMiX.Studio.Avalonia.Views.Prefabs;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Entries;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Modulation
{
    // The Modifiers section of an entity: its add button opens a popup with one entry for each modifier
    // that fits the entity, and a click on one adds that modifier to the entity.
    public class SectionEntityModifiersTests : IDisposable
    {
        private readonly TestWindows windows = new();

        public void Dispose() => windows.Dispose();

        private (Entity entity, SectionEntityModifiers section, ToggleButton add, Popup popup) Show()
        {
            var entity = (Entity)TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>().Create(typeof(Entity));
            var section = new SectionEntityModifiers { PanelOwner = typeof(Entity), DataContext = entity };
            var window = windows.Add(new Window { Content = section, Width = 400, Height = 800 });
            window.Show();
            Dispatcher.UIThread.RunJobs();

            // The section starts folded: open it, as a click on its header does.
            var expander = section.GetVisualDescendants().OfType<CMiX.UI.Panels.ExpanderIndented>().First();
            expander.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();

            var add = section.GetVisualDescendants().OfType<ToggleButtonPopup>().Single(p => Equals(ToolTip.GetTip(p), "Add Modifier"));
            var popup = add.GetLogicalChildren().OfType<Popup>().Single();
            return (entity, section, add, popup);
        }

        private static IReadOnlyList<ContentControl> EntriesOf(Popup popup) =>
            popup.Child!.GetVisualDescendants().OfType<PanelAddTypes>().Single().List.EntryVisuals;

        private static void Click(SectionEntityModifiers section, Control entry)
        {
            PointerInput.Click((Window)TopLevel.GetTopLevel(section)!, entry, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        // The headless mouse of the window presses the middle of the add toggle and releases it there.
        private static Point PressTheAddToggle(SectionEntityModifiers section, ToggleButton add)
        {
            var window = (Window)TopLevel.GetTopLevel(section)!;
            var press = PointerInput.CenterOf(window, add);
            window.MouseMove(press);
            window.MouseDown(press, MouseButton.Left);
            window.Settle();
            window.MouseUp(press, MouseButton.Left);
            window.Settle();
            return press;
        }

        private static Border CardOf(Popup popup) =>
            popup.Child!.GetVisualDescendants().OfType<Border>().First(part => part.Name == "PART_Surface");

        private static Rect RectIn(Window window, Control control) =>
            new(window.PointToClient(control.PointToScreen(default)), control.Bounds.Size);

        private static Thickness Token(string key) => (Thickness)Application.Current!.FindResource(key)!;

        [AvaloniaFact]
        public void Press_TheAddToggle_OpensTheAddMenuAtThePress()
        {
            var (_, section, add, popup) = Show();

            var press = PressTheAddToggle(section, add);

            Assert.True(popup.IsOpen);
            Assert.True(RectIn((Window)TopLevel.GetTopLevel(section)!, CardOf(popup)).Contains(press));
        }

        [AvaloniaFact]
        public void Press_TheAddToggle_PutsTheSearchFieldUnderThePress()
        {
            var (_, section, add, popup) = Show();
            var window = (Window)TopLevel.GetTopLevel(section)!;
            // The toggle moves down, so the top of the window does not push the menu down.
            window.Padding = new Thickness(0, window.Bounds.Height / 2, 0, 0);
            Dispatcher.UIThread.RunJobs();

            var press = PressTheAddToggle(section, add);

            var menu = popup.Child!.GetVisualDescendants().OfType<PanelAddTypes>().Single().List;
            var search = RectIn(window, menu.SearchField);
            Assert.InRange(search.Center.Y, press.Y - search.Height / 2, press.Y + search.Height / 2);
            Assert.InRange(press.X, search.Left, search.Right);
        }

        [AvaloniaFact]
        public void Press_TheAddToggle_ShowsNoFrameWiderThanTheAddMenu()
        {
            var (_, section, add, popup) = Show();

            PressTheAddToggle(section, add);

            var menu = popup.Child!.GetVisualDescendants().OfType<PanelAddTypes>().Single().List;
            var padding = Token("PaddingPopup");
            var outline = Token("OutlineThickness");
            Assert.Equal((double)Application.Current!.FindResource("AddPanelWidth")!, menu.Bounds.Width);
            Assert.Equal(menu.Bounds.Width + padding.Left + padding.Right + outline.Left + outline.Right, CardOf(popup).Bounds.Width);
        }

        [AvaloniaFact]
        public void Press_TheAddToggle_ShowsTheCaptionAsTheTitle()
        {
            var (_, section, add, popup) = Show();

            PressTheAddToggle(section, add);

            var title = popup.Child!.GetVisualDescendants().OfType<TextBlock>().Single(part => part.Name == "PART_TitleText");
            Assert.True(title.IsEffectivelyVisible);
            Assert.Equal("Add Modifier", title.Text);
        }

        [AvaloniaFact]
        public void Click_AnEntryOfTheAddMenuOpenedByAPress_AddsItAndClosesTheMenu()
        {
            var (entity, section, add, popup) = Show();
            PressTheAddToggle(section, add);

            PopupMouse.ClickEntry(EntriesOf(popup).First());

            Assert.Single(entity.ModifierManager.ManagerData.Items);
            Assert.False(popup.IsOpen);
        }

        [AvaloniaFact]
        public void Press_OutsideTheAddMenuOpenedByAPress_ClosesIt()
        {
            var (_, section, add, popup) = Show();
            PressTheAddToggle(section, add);
            var window = (Window)TopLevel.GetTopLevel(section)!;
            var outside = new Point(5, window.Bounds.Height - 5);

            window.Click(outside);

            Assert.False(popup.IsOpen);
        }

        [AvaloniaFact]
        public void Press_TheAddToggleBesideTheOpenMenu_ClosesIt()
        {
            var (_, section, add, popup) = Show();
            PressTheAddToggle(section, add);
            var window = (Window)TopLevel.GetTopLevel(section)!;
            var beside = window.PointToClient(add.PointToScreen(new Point(add.Bounds.Height / 2, add.Bounds.Height / 2)));
            Assert.False(RectIn(window, CardOf(popup)).Contains(beside));

            window.Click(beside);

            Assert.False(popup.IsOpen);
            Assert.False(add.IsChecked);
        }

        [AvaloniaFact]
        public void TheAddButton_OpensThePopup_WithAnEntryForEachModifierThatFitsTheEntity()
        {
            var (_, _, add, popup) = Show();

            add.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.NotEmpty(EntriesOf(popup));
        }

        [AvaloniaFact]
        public void Click_AModifierEntry_AddsItToTheEntity()
        {
            var (entity, section, add, popup) = Show();
            add.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(entity.ModifierManager.ManagerData.Items);

            Click(section, EntriesOf(popup).First());

            Assert.Single(entity.ModifierManager.ManagerData.Items);
        }

        [AvaloniaFact]
        public void Show_TheSection_HasTheHideToggleOfItsListInTheHeader()
        {
            var (entity, section, _, _) = Show();
            var expander = section.GetVisualDescendants().OfType<ExpanderIndented>().First();

            var toggle = Assert.IsType<ToggleButtonListHide>(expander.Toggles);

            Assert.True(toggle.IsEffectivelyVisible);
            Assert.Same(entity.ModifierManager, toggle.Manager);
        }

        [AvaloniaFact]
        public void Hidden_SetOnTheList_DimsTheCardsAndKeepsTheirOwnVisibility()
        {
            var (entity, section, add, popup) = Show();
            add.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Click(section, EntriesOf(popup).First());
            add.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            var card = section.GetVisualDescendants().OfType<Card>().Single();
            var header = card.GetVisualDescendants().OfType<EntryContent>().First(entry => entry.Name == "PART_Header");
            Assert.False(EntryState.GetIsHidden(header));

            entity.ModifierManager.Hidden.Value = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(EntryState.GetIsHidden(header));
            Assert.True(header.Classes.Contains(EntryState.HiddenClass));
            Assert.False(card.IsChecked);
            Assert.False(((IPrefab)entity.ModifierManager.ManagerData.Items.Single()).Hidden.Value);
        }
    }
}
