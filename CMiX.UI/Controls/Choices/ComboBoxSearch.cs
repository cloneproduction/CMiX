// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using CMiX.UI.Controls.Pickers;
using CMiX.UI.Search;

namespace CMiX.UI.Controls.Choices;

// Gives a ComboBox a search field at the top of its drop-down. The theme of the ComboBox holds the field (a TextBoxSearch named
// PART_ComboSearch) and shows it when IsSearchable is true. The field finds the words of the search in the text of the
// entries, in any order and in any case. Down and Up move a highlight over the entries that are left, and Enter picks the
// highlighted entry. The highlight starts on the selected entry, or on the first entry that is left.
// The field is empty each time the drop-down opens, and it has the focus.
// The entries are not virtualized, so every entry exists and the filter reaches all of them. Use it for a list of some tens of entries.
public static class ComboBoxSearch
{
    public const string PartName = "PART_ComboSearch";

    public static readonly AttachedProperty<bool> IsSearchableProperty =
        AvaloniaProperty.RegisterAttached<ComboBox, bool>("IsSearchable", typeof(ComboBoxSearch), false);

    public static bool GetIsSearchable(ComboBox comboBox) => comboBox.GetValue(IsSearchableProperty);
    public static void SetIsSearchable(ComboBox comboBox, bool value) => comboBox.SetValue(IsSearchableProperty, value);

    private static readonly ConditionalWeakTable<ComboBox, Search> searches = [];

    static ComboBoxSearch()
    {
        IsSearchableProperty.Changed.AddClassHandler<ComboBox>((comboBox, e) =>
        {
            if (e.NewValue is true)
            {
                if (!searches.TryGetValue(comboBox, out _))
                    searches.Add(comboBox, new Search(comboBox));
            }
            else if (searches.TryGetValue(comboBox, out var search))
            {
                search.Release();
                searches.Remove(comboBox);
            }
        });
    }

    // True when the ToString of the item holds every word of the text, in any order.
    public static bool Matches(object? item, string? text) =>
        SearchRules.MatchesEveryWord(text, item?.ToString());

    // True when the ToString of the item or the text that its entry shows holds every word of the text.
    // The shown text is read only when the ToString does not match, because the read applies the template of the entry.
    private static bool EntryMatches(Control entry, object? item, string? text)
    {
        if (Matches(item, text))
            return true;

        return SearchRules.MatchesEveryWord(text, ShownTextOf(entry));
    }

    // The first text in the entry. An entry that was never measured gets its style and its content here.
    private static string? ShownTextOf(Control part)
    {
        part.ApplyStyling();
        part.ApplyTemplate();

        if (part is TextBlock textBlock)
            return textBlock.Text;

        foreach (var child in part.GetVisualChildren().OfType<Control>())
        {
            if (ShownTextOf(child) is { } shown)
                return shown;
        }

        return null;
    }

    private sealed class Search : IPickerEntries
    {
        private readonly ComboBox comboBox;
        private readonly PickerKeys keys;
        private TextBoxSearch? box;
        private int highlighted = -1;

        public Search(ComboBox comboBox)
        {
            this.comboBox = comboBox;
            keys = new PickerKeys(this);
            comboBox.TemplateApplied += OnTemplateApplied;
            comboBox.DropDownOpened += OnOpened;
        }

        public void Release()
        {
            comboBox.TemplateApplied -= OnTemplateApplied;
            comboBox.DropDownOpened -= OnOpened;
            Detach();
        }

        private void OnTemplateApplied(object? sender, Avalonia.Controls.Primitives.TemplateAppliedEventArgs e)
        {
            Detach();
            box = e.NameScope.Find<TextBoxSearch>(PartName);
            if (box is null)
                return;

            box.PropertyChanged += OnBoxChanged;
            box.KeyDown += OnBoxKeyDown;
        }

        private void Detach()
        {
            if (box is null)
                return;

            box.PropertyChanged -= OnBoxChanged;
            box.KeyDown -= OnBoxKeyDown;
            box = null;
        }

        private void OnOpened(object? sender, EventArgs e)
        {
            if (box is null)
                return;

            box.Text = string.Empty;
            Filter();
            Dispatcher.UIThread.Post(() => box?.FocusInput(), DispatcherPriority.Input);
        }

        private void OnBoxChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (e.Property == TextBoxSearch.TextProperty)
                Filter();
        }

        // The entries that show, as indexes of the items.
        private List<int> Visible() =>
            Enumerable.Range(0, comboBox.ItemCount).Where(IsShown).ToList();

        // An entry that does not match is hidden. During a search no group shows its line. The entries are in the order of the items.
        // The highlight goes to the first entry that is left,
        // or to the selected entry when the field is empty and the entry shows.
        private void Filter()
        {
            var text = box?.Text;
            for (var index = 0; index < comboBox.ItemCount; index++)
            {
                if (comboBox.ContainerFromIndex(index) is not Control entry)
                    continue;

                entry.IsVisible = EntryMatches(entry, comboBox.Items[index], text);
                entry.Classes.Set("searching", !string.IsNullOrEmpty(text));
            }

            var visible = Visible();
            Highlight(string.IsNullOrEmpty(text) && visible.Contains(comboBox.SelectedIndex) ? comboBox.SelectedIndex : visible.FirstOrDefault(-1));
        }

        // Marks one entry as the highlighted entry. -1 marks none.
        private void Highlight(int index)
        {
            for (var i = 0; i < comboBox.ItemCount; i++)
                comboBox.ContainerFromIndex(i)?.Classes.Set("highlighted", i == index);

            highlighted = index;
            if (index >= 0)
                comboBox.ContainerFromIndex(index)?.BringIntoView();
        }

        private void OnBoxKeyDown(object? sender, KeyEventArgs e) => keys.OnKeyDown(sender, e);

        int IPickerEntries.Count => comboBox.ItemCount;

        int IPickerEntries.Highlighted => highlighted;

        bool IPickerEntries.Searching => !string.IsNullOrEmpty(box?.Text);

        bool IPickerEntries.IsUsable(int index) => IsShown(index);

        // A hidden entry is never highlighted.
        void IPickerEntries.Highlight(int index)
        {
            if (IsShown(index))
                Highlight(index);
        }

        void IPickerEntries.ClearSearch()
        {
            if (box is not null)
                box.Text = string.Empty;
        }

        // Enter picks the highlighted entry, or the first entry that shows. Enter is used even when no entry shows.
        bool IPickerEntries.TryActivate(int index, KeyModifiers keyModifiers)
        {
            var pick = IsShown(index) ? index : Visible().FirstOrDefault(-1);
            if (pick >= 0)
            {
                comboBox.SelectedIndex = pick;
                comboBox.IsDropDownOpen = false;
            }

            return true;
        }

        private bool IsShown(int index) =>
            index >= 0 && index < comboBox.ItemCount && comboBox.ContainerFromIndex(index)?.IsVisible == true;
    }
}
