// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Styling;
using CMiX.UI.Controls.Parts;

namespace CMiX.UI.Controls.Choices;

public partial class ComboBoxCaptioned : SelectorCaptioned
{
    private ComboBox? _innerComboBox;

    public ComboBoxCaptioned()
    {
        InitializeComponent();
        _innerComboBox = this.FindControl<ComboBox>("innerComboBox");

        _innerComboBox?.AddHandler(PointerPressedEvent, FocusInnerComboBox, RoutingStrategies.Tunnel);
        Follow(_innerComboBox);

        if (_innerComboBox is not null)
        {
            _innerComboBox.PropertyChanged += OnInnerComboBoxPropertyChanged;
            _innerComboBox.ContainerPrepared += (s, e) => PrepareContainer(e.Container);
            _innerComboBox.ContainerIndexChanged += (s, e) => PrepareContainer(e.Container);
        }
    }

    // The entries that the list shows greyed out. The user cannot pick them. Null greys out nothing.
    public static readonly StyledProperty<IEnumerable?> DisabledItemsProperty =
        AvaloniaProperty.Register<ComboBoxCaptioned, IEnumerable?>(nameof(DisabledItems));
    public IEnumerable? DisabledItems
    {
        get => GetValue(DisabledItemsProperty);
        set => SetValue(DisabledItemsProperty, value);
    }

    // The entries that start a group. The list shows a line above each of them, but not above its first entry. Null shows no line.
    public static readonly StyledProperty<IEnumerable?> GroupStartsProperty =
        AvaloniaProperty.Register<ComboBoxCaptioned, IEnumerable?>(nameof(GroupStarts));
    public IEnumerable? GroupStarts
    {
        get => GetValue(GroupStartsProperty);
        set => SetValue(GroupStartsProperty, value);
    }

    // True when the drop-down has a search field (see ComboBoxSearch).
    public static readonly StyledProperty<bool> IsSearchableProperty =
        AvaloniaProperty.Register<ComboBoxCaptioned, bool>(nameof(IsSearchable));
    public bool IsSearchable
    {
        get => GetValue(IsSearchableProperty);
        set => SetValue(IsSearchableProperty, value);
    }

    // The theme of the inner box. Null keeps the theme of a ComboBox. ComboBoxIconName shows the icon of each value before its name.
    public static readonly StyledProperty<ControlTheme?> ComboBoxThemeProperty =
        AvaloniaProperty.Register<ComboBoxCaptioned, ControlTheme?>(nameof(ComboBoxTheme));
    public ControlTheme? ComboBoxTheme
    {
        get => GetValue(ComboBoxThemeProperty);
        set => SetValue(ComboBoxThemeProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ItemTemplateProperty)
            SendItemTemplate();
        if (change.Property == DisabledItemsProperty || change.Property == GroupStartsProperty)
            PrepareRealizedContainers();
    }

    private void PrepareRealizedContainers()
    {
        if (_innerComboBox is null)
            return;

        foreach (var container in _innerComboBox.GetRealizedContainers())
            PrepareContainer(container);
    }

    private void PrepareContainer(Control container)
    {
        if (_innerComboBox is null)
            return;

        var item = _innerComboBox.ItemFromContainer(container);
        container.IsEnabled = !Holds(DisabledItems, item);
        container.Classes.Set("group-start", _innerComboBox.IndexFromContainer(container) > 0 && Holds(GroupStarts, item));
    }

    protected override bool Takes(object? item) => !Holds(DisabledItems, item);

    private static bool Holds(IEnumerable? items, object? item)
    {
        if (items is null)
            return false;

        foreach (var held in items)
        {
            if (Equals(held, item))
                return true;
        }
        return false;
    }

    // A null template sets nothing on the inner box, so the item template of its theme stays.
    private void SendItemTemplate()
    {
        if (_innerComboBox is null)
            return;

        if (ItemTemplate is null)
        {
            _innerComboBox.ClearValue(ItemsControl.ItemTemplateProperty);
            return;
        }

        _innerComboBox.ItemTemplate = ItemTemplate;
    }

    private void FocusInnerComboBox(object? sender, PointerPressedEventArgs e) => _innerComboBox?.Focus();

    private void OnInnerComboBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == ComboBox.IsDropDownOpenProperty && e.NewValue is false)
            _innerComboBox?.Focus();
    }
}
