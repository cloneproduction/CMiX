// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.Studio.Avalonia.Shell.Projects;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// The page at the start of the Studio: one large picture, then the recent projects or the ones of the projects folder.
public partial class PanelStartPage : UserControl
{
    public PanelStartPage()
    {
        InitializeComponent();
        countText.Bind(TextBlock.TextProperty, CountBinding());
        cardList.AddHandler(LostFocusEvent, OnCardLostFocus);
        AddHandler(KeyUpEvent, OnKeyUpTunnel, RoutingStrategies.Tunnel);
    }

    // {ui:Text ...} takes one value, and this text has two. It follows the language too.
    private static MultiBinding CountBinding() => new()
    {
        Converter = new FuncMultiValueConverter<object?, string>(values => UiText.Format("{0} of {1}", ProjectChoice.Shown, values.First())),
        Bindings = { new Binding("Projects.Choice.Total"), UiText.TableBinding() }
    };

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

    // The read of a file can end after the page opened. A card of a file that is gone is disabled, and loses the focus.
    private void OnCardLostFocus(object? sender, RoutedEventArgs e)
    {
        if (e.Source is CardProject { IsEffectivelyEnabled: false })
            PostFocusFirst();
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
