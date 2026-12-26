// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia;
using Avalonia.Controls;

namespace CMiX.Studio.Avalonia.Views.Texturing;

// The texture input of a filter: a selector of the textures of the repository and a popup that adds a texture.
public partial class SelectorTexture : UserControl
{
    public SelectorTexture()
    {
        InitializeComponent();
    }

    // What the texture is for, in the words of the user, for example "Height Map".
    public static readonly StyledProperty<string?> RoleProperty =
        AvaloniaProperty.Register<SelectorTexture, string?>(nameof(Role));
    public string? Role
    {
        get => GetValue(RoleProperty);
        set => SetValue(RoleProperty, value);
    }

    // The text of the Add button and the title of its popup.
    public static readonly DirectProperty<SelectorTexture, string> AddCaptionProperty =
        AvaloniaProperty.RegisterDirect<SelectorTexture, string>(nameof(AddCaption), selector => selector.AddCaption);
    public string AddCaption => CaptionOf(Role);

    private static string CaptionOf(string? role)
    {
        if (string.IsNullOrEmpty(role))
            return "Add Texture";

        return $"Add {role}";
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == RoleProperty)
            RaisePropertyChanged(AddCaptionProperty, CaptionOf(change.GetOldValue<string?>()), AddCaption);
    }
}
