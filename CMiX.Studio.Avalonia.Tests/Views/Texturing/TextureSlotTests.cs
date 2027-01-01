// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Core.Factories;
using CMiX.Core.Prefabs;
using CMiX.Core.Prefabs.Managers;
using CMiX.Core.Texturing;
using CMiX.Core.Texturing.Sources;
using CMiX.Foundation.Undo;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Texturing;
using CMiX.UI.Controls.Collection;
using CMiX.UI.Controls.Parts;
using CMiX.UI.Controls.Texts;
using CMiX.UI.Controls.Toggles;
using CMiX.UI.Popups.Frames;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Texturing;

// The Add Texture toggle has the look of the other add buttons with no plus. It shows the texture icon in the texture color, then its caption,
// as one group in the middle of the toggle. A narrow toggle trims the caption.
// An entry of the list has the menu of a slot, in the texture of an entity and in its mask.
public class TextureSlotTests : IDisposable
{
    private readonly TestWindows windows = new();

    public void Dispose() => windows.Dispose();

    private ToggleButtonPopup ShowAddToggle()
    {
        var factory = TestServiceProviderFactory.Create().GetRequiredService<ControlFactory>();
        var slot = new TextureSlot { DataContext = factory.Create(typeof(MaskTexture)) };
        windows.Add(new Window { Content = slot, Width = 600, Height = 800 }).Show();
        Dispatcher.UIThread.RunJobs();
        return slot.GetVisualDescendants().OfType<ToggleButtonPopup>().Single(toggle => toggle.Content is ContentIconName);
    }

    private static AppIcon IconOf(ContentIconName content) =>
        content.GetVisualDescendants().OfType<AppIcon>().Single(icon => icon.Name == "PART_Icon");

    private static TextBlock NameOf(ContentIconName content) =>
        content.GetVisualDescendants().OfType<TextBlock>().Single(block => block.Name == "PART_Name");

    public static IEnumerable<object[]> Owners() =>
        new[] { typeof(DiffuseTexture), typeof(MaskTexture) }.Select(owner => new object[] { owner });

    private sealed class Scene
    {
        public IServiceProvider Provider { get; init; } = null!;
        public PrefabManager Manager { get; init; } = null!;
        public Control View { get; init; } = null!;

        public List<EntryIcon> Entries => View.GetSelfAndVisualDescendants().OfType<TextureSlot>().Single().GetVisualDescendants().OfType<EntryIcon>().ToList();
    }

    // The real view of the owner: the mask panel for a mask, else the slot alone, as the texture of an entity shows it.
    private Scene ShowList(Type owner, int count)
    {
        var provider = TestServiceProviderFactory.Create();
        var texture = (ITexture)provider.GetRequiredService<ControlFactory>().Create(owner);
        for (var i = 0; i < count; i++)
            texture.TextureManager.Edits.AddItem(typeof(Gradient));

        Control view = new TextureSlot { DataContext = texture };
        if (owner == typeof(MaskTexture))
            view = new CMiX.Studio.Avalonia.Views.MaskTexture { DataContext = texture };
        windows.Add(new Window { Content = view, Width = 600, Height = 900 }).Show();
        Dispatcher.UIThread.RunJobs();
        provider.GetRequiredService<UndoManager>().Clear();
        return new Scene { Provider = provider, Manager = texture.TextureManager, View = view };
    }

    private static ContextMenu? MenuOf(Control entry) =>
        entry.GetSelfAndVisualAncestors().OfType<Control>().Select(control => control.ContextMenu).FirstOrDefault(menu => menu is not null);

    private static MenuItem Entry(Control entry, string header) =>
        MenuOf(entry)!.Items.OfType<MenuItem>().Single(item => Equals(item.Header, header));

    // The right click of a user raises ContextRequested on the entry.
    private static void OpenMenu(Control entry)
    {
        entry.RaiseEvent(new ContextRequestedEventArgs { Source = entry });
        Dispatcher.UIThread.RunJobs();
    }

    private static void Click(Control entry, string header)
    {
        OpenMenu(entry);
        Entry(entry, header).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaTheory]
    [MemberData(nameof(Owners))]
    public void Menu_OfATextureOfTheList_HasItsNameAsTitleAndListsTheSlotEntries(Type owner)
    {
        var screen = ShowList(owner, 1);
        var name = ((IPrefab)screen.Manager.ManagerData.Items[0]).Name.Value;
        var entry = screen.Entries.Single();

        OpenMenu(entry);
        var headers = MenuOf(entry)!.Items.OfType<MenuItem>().Select(item => item.Header).ToList();

        Assert.Equal(name, PopupTitle.GetText(MenuOf(entry)!));
        Assert.Equal(
            new object[] { "Duplicate", "Rename", "-", "Move Up", "Move Down", "Move to Top", "Move to Bottom", "-", "Remove" },
            headers);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Owners))]
    public void Move_EntriesOfATextureOfTheList_MoveTheTextureAndStopAtTheEdges(Type owner)
    {
        var screen = ShowList(owner, 3);
        var items = screen.Manager.ManagerData.Items.ToList();
        var entries = screen.Entries;

        OpenMenu(entries[0]);
        Assert.False(Entry(entries[0], "Move Up").IsEffectivelyEnabled);
        Assert.False(Entry(entries[0], "Move to Top").IsEffectivelyEnabled);
        Assert.True(Entry(entries[0], "Move Down").IsEffectivelyEnabled);
        MenuOf(entries[0])!.Close();

        OpenMenu(entries[2]);
        Assert.False(Entry(entries[2], "Move Down").IsEffectivelyEnabled);
        Assert.False(Entry(entries[2], "Move to Bottom").IsEffectivelyEnabled);
        MenuOf(entries[2])!.Close();

        Click(entries[0], "Move to Bottom");

        Assert.Equal(new[] { items[1], items[2], items[0] }, screen.Manager.ManagerData.Items);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Owners))]
    public void Duplicate_OnATextureOfTheList_PutsTheCopyRightAfterItAsOneUndoStep(Type owner)
    {
        var screen = ShowList(owner, 3);
        var items = screen.Manager.ManagerData.Items.ToList();

        Click(screen.Entries[0], "Duplicate");

        Assert.Equal(4, screen.Manager.ManagerData.Items.Count);
        Assert.Same(items[0], screen.Manager.ManagerData.Items[0]);
        Assert.IsType<Gradient>(screen.Manager.ManagerData.Items[1]);
        Assert.NotEqual(items[0].ID, screen.Manager.ManagerData.Items[1].ID);

        screen.Provider.GetRequiredService<UndoManager>().Undo();

        Assert.Equal(items, screen.Manager.ManagerData.Items);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Owners))]
    public void Rename_OnATextureOfTheList_StartsTheEditModeOfTheNameBox(Type owner)
    {
        var screen = ShowList(owner, 1);
        var entry = screen.Entries.Single();
        var nameBox = entry.GetVisualDescendants().OfType<TextBoxEditable>().Single();

        OpenMenu(entry);
        Assert.False(nameBox.IsReadOnly);
        Assert.True(Entry(entry, "Rename").IsEffectivelyEnabled);
        Click(entry, "Rename");

        Assert.True(nameBox.IsEditing);
    }

    [AvaloniaTheory]
    [MemberData(nameof(Owners))]
    public void Remove_OnATextureThatAnotherSlotHolds_TakesItOutOfThisSlotOnly(Type owner)
    {
        var screen = ShowList(owner, 3);
        var items = screen.Manager.ManagerData.Items.ToList();
        var otherSlot = (ITexture)screen.Provider.GetRequiredService<ControlFactory>().Create(typeof(DiffuseTexture));
        otherSlot.TextureManager.Edits.AddExistingItem(items[1]);

        Click(screen.Entries[1], "Remove");

        Assert.Equal(new[] { items[0], items[2] }, screen.Manager.ManagerData.Items);
        Assert.Same(items[1], Assert.Single(otherSlot.TextureManager.ManagerData.Items));
        Assert.Contains(items[1], screen.Manager.ControlRepository.Textures);
    }

    [AvaloniaFact]
    public void Show_TheAddToggle_ShowsTheTextureIconInTheTextureColor()
    {
        var content = (ContentIconName)ShowAddToggle().Content!;
        var icon = IconOf(content);

        Assert.Equal("Texture", icon.IconKey);
        Assert.Same(Application.Current!.FindResource("CategoryTextureBrush"), icon.CategoryBrush);
        Assert.Equal("Add Texture", content.Text);
    }

    [AvaloniaFact]
    public void Show_TheAddToggle_CentersTheIconAndTheName()
    {
        var toggle = ShowAddToggle();
        var content = (ContentIconName)toggle.Content!;
        var icon = IconOf(content);
        var name = NameOf(content);
        var left = icon.TranslatePoint(new Point(0, 0), toggle)!.Value.X;
        var right = name.TranslatePoint(new Point(name.Bounds.Width, 0), toggle)!.Value.X;

        Assert.Equal(toggle.Bounds.Width / 2, (left + right) / 2, 0.5);
    }

    [AvaloniaFact]
    public void Show_TheAddToggle_HasTheLookOfTheOtherAddButtonsWithNoPlus()
    {
        var toggle = ShowAddToggle();
        var content = (ContentIconName)toggle.Content!;
        var lead = toggle.GetVisualDescendants().OfType<ContentIconLead>().Single();
        var leadIcons = lead.GetVisualDescendants().OfType<AppIcon>().Where(icon => !content.IsVisualAncestorOf(icon));

        Assert.Same(Application.Current!.FindResource("ToggleButtonPopupSurface"), toggle.Theme);
        Assert.Null(lead.IconKey);
        Assert.All(leadIcons, icon => Assert.False(icon.IsVisible));
    }

    [AvaloniaFact]
    public void Show_TheAddToggleAtANarrowWidth_TrimsTheNameAndKeepsTheIconSize()
    {
        var toggle = ShowAddToggle();
        toggle.Width = 64;
        Dispatcher.UIThread.RunJobs();
        var content = (ContentIconName)toggle.Content!;
        var name = NameOf(content);
        var full = new TextBlock { Text = name.Text, FontSize = name.FontSize, FontFamily = name.FontFamily, FontWeight = name.FontWeight };
        full.Measure(Size.Infinity);

        Assert.True(name.Bounds.Width > 0);
        Assert.True(name.Bounds.Width < full.DesiredSize.Width, $"name {name.Bounds.Width}, text {full.DesiredSize.Width}");
        Assert.Equal(16, IconOf(content).Bounds.Width, 0.5);
    }
}
