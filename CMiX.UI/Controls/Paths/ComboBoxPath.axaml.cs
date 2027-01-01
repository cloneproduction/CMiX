// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using CMiX.UI.Controls.Parts;
using CMiX.UI.FileDrop;
using CMiX.UI.Language;
using CMiX.UI.Menus;
using CMiX.UI.Values;

namespace CMiX.UI.Controls.Paths;

// Chooses a file or a folder: a list of known items, a Browse button, and a drop of files from
// the file explorer. The control only finds the path. What the path becomes is up to the one
// who handles PathChosen and PathsDropped, or who overrides OnPathChosen and OnPathsDropped.
// The items of the list need a Name. The menu copies SelectedPath, and a pasted path is a chosen path.
public partial class ComboBoxPath : UserControlCaptioned, IValueText
{
    private readonly FileDropBehavior _drop;

    static ComboBoxPath()
    {
        CaptionProperty.OverrideDefaultValue<ComboBoxPath>("Filename");
        AcceptsProperty.Changed.AddClassHandler<ComboBoxPath>((selector, e) => selector.UpdateDropMode());
    }

    public ComboBoxPath()
    {
        InitializeComponent();

        _drop = new FileDropBehavior { DragEffects = DragDropEffects.Copy | DragDropEffects.Move };
        _drop.PathsDropped += (s, e) => OnPathsDropped(e.Paths);
        Avalonia.Xaml.Interactivity.Interaction.GetBehaviors(pathComboBox).Add(_drop);
        UpdateDropMode();

        ContextMenuGuard.Install(this);
        ContextMenuGuard.BlockOtherThanLeftPress(pathComboBox);
        ValueMenu.FollowWithOptionalReset(this, ResetCommandProperty);
    }

    public event EventHandler<PathEventArgs>? PathChosen;

    public event EventHandler<PathsDroppedEventArgs>? PathsDropped;

    // Same as the user choosing this path with Browse.
    public void ChoosePath(string path) => OnPathChosen(path);

    protected virtual void OnPathChosen(string path)
    {
        PathChosen?.Invoke(this, new PathEventArgs(path));
    }

    protected virtual void OnPathsDropped(IReadOnlyList<string> paths)
    {
        PathsDropped?.Invoke(this, new PathsDroppedEventArgs(paths));
    }

    bool IValueText.CanCopyValueText() => !string.IsNullOrWhiteSpace(SelectedPath);

    string IValueText.CopyValueText() => SelectedPath ?? string.Empty;

    bool IValueText.CanPasteValueText(string? text) => Takes(PathIn(text));

    void IValueText.PasteValueText(string? text)
    {
        var path = PathIn(text);
        if (Takes(path))
            OnPathChosen(path);
    }

    // The file explorer copies a path between quotes.
    private static string PathIn(string? text) => text?.Trim().Trim('"') ?? string.Empty;

    // True for a full path on the disk that Accepts takes. A file also needs one of the Extensions.
    private bool Takes(string path)
    {
        if (!Path.IsPathFullyQualified(path) || !DropFiles.FitsMode(Accepts, path))
            return false;
        if (Extensions is not { Count: > 0 } extensions || Directory.Exists(path))
            return true;

        var extension = Path.GetExtension(path).TrimStart('.');
        return extensions.Any(taken => string.Equals(taken.TrimStart('.'), extension, StringComparison.OrdinalIgnoreCase));
    }

    // The path the user picks in the dialog of the window, or null. Folders opens the folder dialog, else the file dialog.
    protected virtual Task<string?> BrowseAsync()
    {
        if (Accepts == FileDropMode.Folders)
            return BrowseFolderAsync();
        return BrowseFileAsync();
    }

    // The folder the user picks in the folder dialog, or null.
    protected virtual async Task<string?> BrowseFolderAsync()
    {
        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
            return null;

        var folders = await storage.OpenFolderPickerAsync(new FolderPickerOpenOptions { AllowMultiple = false, Title = UiText.Of("Select a folder") });
        return folders.FirstOrDefault()?.TryGetLocalPath();
    }

    // The file the user picks in the file dialog, or null.
    protected virtual async Task<string?> BrowseFileAsync()
    {
        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
            return null;

        var options = new FilePickerOpenOptions { AllowMultiple = false, Title = UiText.Of("Select a file") };
        var patterns = Extensions?.Select(extension => "*." + extension.TrimStart('.')).ToList();
        if (patterns is { Count: > 0 })
            options.FileTypeFilter = [new FilePickerFileType(UiText.Of(FileTypeName)) { Patterns = patterns }];

        var files = await storage.OpenFilePickerAsync(options);
        return files.FirstOrDefault()?.TryGetLocalPath();
    }

    private async void BrowseButton_Click(object? sender, RoutedEventArgs e)
    {
        var path = await BrowseAsync();
        if (!string.IsNullOrWhiteSpace(path))
            OnPathChosen(path);
    }

    private void UpdateDropMode()
    {
        if (_drop is not null)
            _drop.Mode = Accepts;
    }

    public static readonly StyledProperty<FileDropMode> AcceptsProperty =
        AvaloniaProperty.Register<ComboBoxPath, FileDropMode>(nameof(Accepts), FileDropMode.Files);

    // The paths that the control takes from a drop. Folders also makes Browse open the folder dialog.
    public FileDropMode Accepts
    {
        get => GetValue(AcceptsProperty);
        set => SetValue(AcceptsProperty, value);
    }

    public static readonly StyledProperty<IEnumerable> ItemsSourceProperty =
        AvaloniaProperty.Register<ComboBoxPath, IEnumerable>(nameof(ItemsSource));

    public IEnumerable ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public static readonly StyledProperty<IDataTemplate?> ItemTemplateProperty =
        AvaloniaProperty.Register<ComboBoxPath, IDataTemplate?>(nameof(ItemTemplate));

    // The look of an item of the list. Null shows its Name.
    public IDataTemplate? ItemTemplate
    {
        get => GetValue(ItemTemplateProperty);
        set => SetValue(ItemTemplateProperty, value);
    }

    public static readonly StyledProperty<object> SelectedItemProperty =
        AvaloniaProperty.Register<ComboBoxPath, object>(nameof(SelectedItem), defaultBindingMode: BindingMode.TwoWay);

    public object SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public static readonly StyledProperty<string?> SelectedPathProperty =
        AvaloniaProperty.Register<ComboBoxPath, string?>(nameof(SelectedPath));

    // The path of the selected item, for Copy. Empty when the item has no path to copy.
    public string? SelectedPath
    {
        get => GetValue(SelectedPathProperty);
        set => SetValue(SelectedPathProperty, value);
    }

    public static readonly StyledProperty<ICommand?> ResetCommandProperty =
        AvaloniaProperty.Register<ComboBoxPath, ICommand?>(nameof(ResetCommand));

    // With no command, the menu has only Copy and Paste.
    public ICommand? ResetCommand
    {
        get => GetValue(ResetCommandProperty);
        set => SetValue(ResetCommandProperty, value);
    }

    public static readonly StyledProperty<IReadOnlyList<string>?> ExtensionsProperty =
        AvaloniaProperty.Register<ComboBoxPath, IReadOnlyList<string>?>(nameof(Extensions));

    // The file types of the Browse dialog, for example "png" or ".png". Empty means all files.
    public IReadOnlyList<string>? Extensions
    {
        get => GetValue(ExtensionsProperty);
        set => SetValue(ExtensionsProperty, value);
    }

    public static readonly StyledProperty<string> FileTypeNameProperty =
        AvaloniaProperty.Register<ComboBoxPath, string>(nameof(FileTypeName), "Files");

    // The name of the file type filter, in English. The Browse dialog shows it in the language of the application.
    public string FileTypeName
    {
        get => GetValue(FileTypeNameProperty);
        set => SetValue(FileTypeNameProperty, value);
    }
}
