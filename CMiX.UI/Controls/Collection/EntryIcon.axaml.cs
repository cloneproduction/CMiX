// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Media;

namespace CMiX.UI.Controls.Collection;

// An entry of a list: an icon, a name that can be edited, and two toggles on the right (solo and an eye).
// The application sets the properties. The entry knows nothing about the model.
public partial class EntryIcon : UserControl
{
    static EntryIcon()
    {
        IsCheckedProperty.Changed.AddClassHandler<EntryIcon>((item, _) => item.UpdatePseudoClasses());
    }

    public EntryIcon()
    {
        InitializeComponent();
    }

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":hidden", IsChecked);
    }

    public static readonly StyledProperty<string> IconProperty =
        AvaloniaProperty.Register<EntryIcon, string>(nameof(Icon));

    // The key of the icon, see Icons.
    public string Icon
    {
        get => GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    public static readonly StyledProperty<string?> TitleProperty =
        AvaloniaProperty.Register<EntryIcon, string?>(nameof(Title), defaultBindingMode: BindingMode.TwoWay);

    public string? Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public static readonly StyledProperty<string?> ShownTitleProperty =
        AvaloniaProperty.Register<EntryIcon, string?>(nameof(ShownTitle));

    // What the name box shows when it differs from Title, as a translated name.
    public string? ShownTitle
    {
        get => GetValue(ShownTitleProperty);
        set => SetValue(ShownTitleProperty, value);
    }

    public static readonly StyledProperty<bool> IsCheckedProperty =
        AvaloniaProperty.Register<EntryIcon, bool>(nameof(IsChecked), false, defaultBindingMode: BindingMode.TwoWay);

    // The toggle on the right. The default theme shows an eye.
    public bool IsChecked
    {
        get => GetValue(IsCheckedProperty);
        set => SetValue(IsCheckedProperty, value);
    }

    public static readonly StyledProperty<bool> IsSoloProperty =
        AvaloniaProperty.Register<EntryIcon, bool>(nameof(IsSolo), false, defaultBindingMode: BindingMode.TwoWay);

    // The solo toggle, left of the eye.
    public bool IsSolo
    {
        get => GetValue(IsSoloProperty);
        set => SetValue(IsSoloProperty, value);
    }

    public static readonly StyledProperty<IBrush?> IconBrushProperty =
        AvaloniaProperty.Register<EntryIcon, IBrush?>(nameof(IconBrush));

    // The kind colour of the icon. By default the ItemIconBrush of the ListBoxCMiX. Null keeps the grey icon.
    public IBrush? IconBrush
    {
        get => GetValue(IconBrushProperty);
        set => SetValue(IconBrushProperty, value);
    }
}
