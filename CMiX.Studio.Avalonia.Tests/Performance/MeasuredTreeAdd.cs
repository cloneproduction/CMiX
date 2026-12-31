// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using CMiX.Core.Prefabs.Managers;
using CMiX.Foundation;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Tree.Add;
using CMiX.Studio.Avalonia.Views.Shell.Menus;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Frames;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Performance;

// One add of an item with the Add menu of the tree, or with the Add button of the modulators or the textures in the inspector. Enter and Click hold the
// pick, the close of the menu, the new item, its row and its inspector, and no drawing of a frame. The other parts are not for the measured time.
internal sealed class MeasuredTreeAdd
{
    private readonly MeasuredScreen screen;
    private Point picked;

    public MeasuredTreeAdd(MeasuredScreen screen)
    {
        this.screen = screen;
    }

    private PanelAdd Menu => screen.View.MenuAddPanel;

    public void Select(IControl target)
    {
        var node = screen.NodeOf(target);
        screen.Tree.Selection.SelectedNode = node;
        screen.ScrollToTop(node);
        screen.Settle();
        screen.View.Entries.EntryOf(node)!.Focus();
        TestServiceProviderFactory.Pump();
    }

    // The menu opens at the selected entry with the text in its search field, and the type is highlighted.
    public void OpenMenu(string search, Type type)
    {
        Assert.True(screen.Tree.ViewCommands.AddAtTargetCommand.CanExecute(null));
        screen.Tree.ViewCommands.AddAtTargetCommand.Execute(null);
        TestServiceProviderFactory.Pump();
        Assert.True(Menu.IsOpen);
        Menu.List.SearchText = search;
        screen.Settle();
        Assert.Equal(type, Menu.HighlightedAdd!.Type);
    }

    public void Enter()
    {
        screen.Input.PressKey(Key.Enter, PhysicalKey.Enter);
        TestServiceProviderFactory.Pump();
    }

    public void AssertMenuIsClosed() => Assert.False(Menu.IsOpen);

    // The Add button of the modulators of the inspected item opens its panel, with the text in its search field.
    public void OpenModulatorPanel(PrefabManager modulators, Type type) =>
        OpenPanel(modulators, type, toggle => Equals(ToolTip.GetTip(toggle), "Add Modulator"));

    // The same for the Add button of the textures of an entity.
    public void OpenTexturePanel(PrefabManager textures, Type type) =>
        OpenPanel(textures, type, toggle => PopupTitle.GetText(toggle) == "Add Texture");

    private void OpenPanel(PrefabManager list, Type type, Func<ToggleButtonPopup, bool> isAddButton)
    {
        var button = screen.Window.GetVisualDescendants().OfType<ToggleButtonPopup>()
            .Single(toggle => ReferenceEquals(toggle.DataContext, list) && isAddButton(toggle));
        button.BringIntoView();
        button.IsChecked = true;
        TestServiceProviderFactory.Pump();

        var panel = screen.Window.GetVisualDescendants().OfType<PanelAddTypes>().Single(shown => ReferenceEquals(shown.DataContext, list));
        var item = panel.List.Groups!.SelectMany(group => group.Items).Single(item => ((TreeAdd)item.Value!).Type == type);
        panel.List.SearchText = item.Text;
        screen.Settle();
        picked = screen.PointOn(panel.List.EntryOf(item)!);
        screen.Input.Move(picked);
        screen.Settle();
    }

    public void Click()
    {
        screen.Input.Click(picked);
        TestServiceProviderFactory.Pump();
    }
}
