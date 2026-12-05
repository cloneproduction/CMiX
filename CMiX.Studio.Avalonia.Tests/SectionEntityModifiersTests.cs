using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Compositing;
using CMiX.Core.Prefabs;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Controls;
using CMiX.Studio.Avalonia.Views.Controls.Layer;
using CMiX.Studio.Avalonia.Views.Lists;
using CMiX.Studio.Avalonia.Views.Panels;
using CMiX.Studio.Avalonia.Views;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Panels;
using CMiX.UI.Rows;
using CMiX.UI.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests
{
    // The Modifiers section of an entity: its add button opens a popup with one row for each modifier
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

        private static IReadOnlyList<ContentControl> RowsOf(Popup popup) =>
            popup.Child!.GetVisualDescendants().OfType<PanelAddTypes>().Single().List.RowVisuals;

        private static void Click(SectionEntityModifiers section, Control row)
        {
            PointerInput.Click((Window)TopLevel.GetTopLevel(section)!, row, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        [AvaloniaFact]
        public void TheAddButton_OpensThePopup_WithARowForEachModifierThatFitsTheEntity()
        {
            var (_, _, add, popup) = Show();

            add.IsChecked = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(popup.IsOpen);
            Assert.NotEmpty(RowsOf(popup));
        }

        [AvaloniaFact]
        public void Click_AModifierRow_AddsItToTheEntity()
        {
            var (entity, section, add, popup) = Show();
            add.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(entity.ModifierManager.ManagerData.Items);

            Click(section, RowsOf(popup).First());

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
            Click(section, RowsOf(popup).First());
            add.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            var card = section.GetVisualDescendants().OfType<Card>().Single();
            var header = card.GetVisualDescendants().OfType<RowContent>().First(row => row.Name == "PART_Header");
            Assert.False(RowState.GetIsHidden(header));

            entity.ModifierManager.Hidden.Value = true;
            Dispatcher.UIThread.RunJobs();

            Assert.True(RowState.GetIsHidden(header));
            Assert.True(header.Classes.Contains(RowState.HiddenClass));
            Assert.False(card.IsChecked);
            Assert.False(((IPrefab)entity.ModifierManager.ManagerData.Items.Single()).PrefabService.Visibility.Value);
        }
    }
}
