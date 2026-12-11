// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using CMiX.Studio.Avalonia.Areas;
using CMiX.Studio.Avalonia.Windows;
using CMiX.UI.Areas;

namespace CMiX.Studio.Avalonia.Views.Areas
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

        public static readonly StyledProperty<Main?> ContextProperty =
            AvaloniaProperty.Register<PanelSide, Main?>(nameof(Context));

        // The view model that the views of the choices show.
        public Main? Context
        {
            get => GetValue(ContextProperty);
            set => SetValue(ContextProperty, value);
        }

        public PanelSide()
        {
            InitializeComponent();
        }

        // The area of the panel is never lower than the bar and the outline around it. The bar is measured with no
        // limit on its height: a measure inside the room of the area would follow the area down at every layout pass.
        protected override Size MeasureOverride(Size availableSize)
        {
            bar.Measure(new Size(availableSize.Width, double.PositiveInfinity));
            var least = bar.DesiredSize.Height + surface.BorderThickness.Top + surface.BorderThickness.Bottom;
            var size = base.MeasureOverride(availableSize);
            AreaLeastHeight.SetValue(this, least);
            return size;
        }
    }
}
