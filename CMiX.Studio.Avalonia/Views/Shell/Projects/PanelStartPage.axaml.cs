// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.Studio.Avalonia.Shell.Projects;

namespace CMiX.Studio.Avalonia.Views.Shell.Projects;

// The page at the start of the Studio: one large picture, then the recent projects.
public partial class PanelStartPage : UserControl
{
    public PanelStartPage()
    {
        InitializeComponent();
    }

    // The card stays the pointed one when the pointer leaves it, so the user can go to the button Open.
    private void OnCardPointed(object? sender, RoutedEventArgs e)
    {
        if (DataContext is StartPage page && sender is CardProject { DataContext: ProjectCard card })
            page.PointedCard = card;
    }
}
