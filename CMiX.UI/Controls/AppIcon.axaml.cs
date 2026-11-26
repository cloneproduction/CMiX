// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Material.Icons.Avalonia;
using CMiX.UI.Themes;

namespace CMiX.UI.Controls
{
    public partial class AppIcon : UserControl
    {
        private readonly MaterialIcon _materialIcon;
        private Avalonia.Controls.Shapes.Path? _geometryPath;
        private Viewbox? _geometryBox;

        public AppIcon()
        {
            InitializeComponent();
            _materialIcon = this.FindControl<MaterialIcon>("materialIcon")!;
        }

        public static readonly StyledProperty<string> IconKeyProperty =
            AvaloniaProperty.Register<AppIcon, string>(nameof(IconKey));
        public string IconKey
        {
            get => GetValue(IconKeyProperty);
            set => SetValue(IconKeyProperty, value);
        }

        public static readonly StyledProperty<double> SizeProperty =
            AvaloniaProperty.Register<AppIcon, double>(nameof(Size));
        public double Size
        {
            get => GetValue(SizeProperty);
            set => SetValue(SizeProperty, value);
        }

        static AppIcon()
        {
            IconKeyProperty.Changed.AddClassHandler<AppIcon>((appIcon, e) => appIcon.OnIconKeyChanged(e));
        }

        // An unknown key throws, so that a typo fails a test and does not show an empty icon.
        private void OnIconKeyChanged(AvaloniaPropertyChangedEventArgs e)
        {
            var key = e.NewValue as string;
            if (string.IsNullOrEmpty(key))
                return;

            if (Icons.Geometries.ContainsKey(key))
            {
                ShowGeometry(key);
                return;
            }

            _materialIcon.Kind = Icons.Kinds[key];
            Content = _materialIcon;
        }

        private void ShowGeometry(string key)
        {
            if (_geometryBox == null)
                MakeGeometryBox();

            _geometryPath!.Data = Icons.GeometryOf(key);
            Content = _geometryBox;
        }

        private void MakeGeometryBox()
        {
            _geometryPath = new Avalonia.Controls.Shapes.Path { Width = Icons.GeometryBox, Height = Icons.GeometryBox };
            _geometryPath[!Avalonia.Controls.Shapes.Shape.FillProperty] = this[!ForegroundProperty];
            _geometryBox = new Viewbox { Child = _geometryPath };
            _geometryBox[!WidthProperty] = this[!SizeProperty];
            _geometryBox[!HeightProperty] = this[!SizeProperty];
        }
    }
}
