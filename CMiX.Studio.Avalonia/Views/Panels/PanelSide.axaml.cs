// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views
{
    // A panel of the window with a ComboBox at the top, in which the user picks what the panel shows.
    public partial class PanelSide : UserControl
    {
        public static readonly StyledProperty<PanelChoice?> ChoiceProperty =
            AvaloniaProperty.Register<PanelSide, PanelChoice?>(nameof(Choice), defaultBindingMode: BindingMode.TwoWay);

        public PanelChoice? Choice
        {
            get => GetValue(ChoiceProperty);
            set => SetValue(ChoiceProperty, value);
        }

        public static readonly StyledProperty<IEnumerable?> ChoicesProperty =
            AvaloniaProperty.Register<PanelSide, IEnumerable?>(nameof(Choices), PanelChoice.All);

        public IEnumerable? Choices
        {
            get => GetValue(ChoicesProperty);
            set => SetValue(ChoicesProperty, value);
        }

        public static readonly StyledProperty<MainViewModel?> ContextProperty =
            AvaloniaProperty.Register<PanelSide, MainViewModel?>(nameof(Context));

        // The view model that the views of the choices show.
        public MainViewModel? Context
        {
            get => GetValue(ContextProperty);
            set => SetValue(ContextProperty, value);
        }

        public PanelSide()
        {
            InitializeComponent();
        }
    }
}
