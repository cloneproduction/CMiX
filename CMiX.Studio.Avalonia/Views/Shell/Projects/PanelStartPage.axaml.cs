// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Projects;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// The page at the start of the Studio: one large picture, then the recent projects or the ones of the projects folder.
public partial class PanelStartPage : UserControl
{
    public PanelStartPage()
    {
        InitializeComponent();
        cardList.ContainerPrepared += (_, e) => ContextMenuProject.AttachTo(e.Container, this);
        cardList.AddHandler(LostFocusEvent, OnCardLostFocus);
        cardList.AddHandler(Button.ClickEvent, OnPinClick);
        searchField.KeyDown += OnSearchKeyDown;
        AddHandler(KeyUpEvent, OnKeyUpTunnel, RoutingStrategies.Tunnel);
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        FocusFirst();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == IsVisibleProperty && IsVisible)
            PostFocusFirst();
    }

    // The read of a file can end after the page opened. A card of a file that is gone is disabled with its pin, and loses the focus.
    // A pin is also disabled while its card moves. Then FocusPin gives the focus back.
    private void OnCardLostFocus(object? sender, RoutedEventArgs e)
    {
        if (e.Source is CardProject { IsEffectivelyEnabled: false } or ToggleButton { IsEffectivelyEnabled: false, DataContext: ProjectCard { IsMissing: true } })
            PostFocusFirst();
    }

    // The command of the pin runs after this event. It moves the card, and the list makes a new view for it.
    private void OnPinClick(object? sender, RoutedEventArgs e)
    {
        if (e.Source is ToggleButton { DataContext: ProjectCard card })
            Dispatcher.UIThread.Post(() => FocusPin(card), DispatcherPriority.Loaded);
    }

    // The pin shows only after the card has the focus.
    private void FocusPin(ProjectCard card) => FocusCard(card)?.pinToggle.Focus();

    // A card that left the list or is disabled gives the focus to the page, so the next Enter opens no other project.
    internal CardProject? FocusCard(ProjectCard card)
    {
        UpdateLayout();
        var view = cardList.GetVisualDescendants().OfType<CardProject>().FirstOrDefault(view => view.DataContext == card);
        if (view?.Focus() != true)
            Focus();
        return view;
    }

    private void PostFocusFirst() => Dispatcher.UIThread.Post(FocusFirst, DispatcherPriority.Loaded);

    // The first card that is not missing, else the button New. The large picture starts again with the open project.
    private void FocusFirst()
    {
        UpdateLayout();
        var card = cardList.GetVisualDescendants().OfType<CardProject>().FirstOrDefault(card => card.DataContext is ProjectCard { IsMissing: false });
        (card ?? startPicture.newButton).Focus();
        if (DataContext is StartPage page)
            page.PointedCard = null;
    }

    private void OnSearchKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || searchField.Text.Length == 0)
            return;

        searchField.Text = "";
        e.Handled = true;
    }

    // A button clicks when Space goes up, also when a shortcut took the press, as Ctrl+Space. Then the button is not pressed.
    private static void OnKeyUpTunnel(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && e.Source is Button { IsPressed: false })
            e.Handled = true;
    }

    // The card stays the pointed one when the pointer leaves it, so the user can go to the button Open.
    private void OnCardPointed(object? sender, RoutedEventArgs e)
    {
        if (DataContext is StartPage page && sender is CardProject { DataContext: ProjectCard card })
            page.PointedCard = card;
    }
}
