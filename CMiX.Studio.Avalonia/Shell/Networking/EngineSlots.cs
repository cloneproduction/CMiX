// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CMiX.UI.Controls.Buttons;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The lines of the list on the screen: the engines without the primary in the order that the user chose, and the engine that the user selected.
public sealed partial class EngineSlots : ObservableObject
{
    private static readonly TimeSpan OrderInterval = TimeSpan.FromSeconds(10);

    private readonly EngineList engines;

    private EngineColumn sortColumn = EngineColumn.Name;
    private SortDirection sortDirection = SortDirection.Down;

    // How many lists on the screen have the pointer over them. Then only a press on a column moves the lines.
    private int orderHolds;

    // True when a line is not at its place, so the order does not wait for its interval.
    private bool isOrderNeeded;

    private TimeSpan lastOrder;

    private readonly List<EngineRow> others = [];

    internal EngineSlots(EngineList engines)
    {
        this.engines = engines;
    }

    // The engines without the primary.
    public IReadOnlyList<EngineRow> Others => others;

    // One line for each engine of Others. A new line is slow to make, so a new order changes only the engines.
    public ObservableCollection<EngineSlot> Items { get; } = [];

    public EngineColumn SortColumn
    {
        get => sortColumn;
        private set => SetProperty(ref sortColumn, value);
    }

    // Down: the worst number first, or the names from A to Z.
    public SortDirection SortDirection
    {
        get => sortDirection;
        private set => SetProperty(ref sortDirection, value);
    }

    // The engine that the user selected, or null. It can be the primary.
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SelectedSlot), nameof(IsPrimarySelected))]
    private EngineRow? selected;

    // The line of the selected engine, for the list on the screen. The list writes null when the primary is selected.
    public EngineSlot? SelectedSlot
    {
        get => Items.FirstOrDefault(slot => slot.Engine == Selected);
        set
        {
            if (value is not null || !IsPrimarySelected)
                Selected = value?.Engine;
        }
    }

    public bool IsPrimarySelected => Selected is not null && Selected == engines.Primary;

    internal void OnPrimaryChanged() => OnPropertyChanged(nameof(IsPrimarySelected));

    // Raised when the line of the selected engine must come into view.
    public event EventHandler? SeekRequested;

    // Selects the engine and brings its line into view, also when it is selected already.
    public void Seek(EngineRow row)
    {
        Selected = row;
        SeekRequested?.Invoke(this, EventArgs.Empty);
    }

    // The first press on a column sorts Down. The next press on the same column turns the order.
    [RelayCommand]
    public void SortBy(EngineColumn column)
    {
        if (SortColumn == column && SortDirection == SortDirection.Down)
            SortDirection = SortDirection.Up;
        else
            SortDirection = SortDirection.Down;

        SortColumn = column;
        Order(engines.Now);
    }

    private bool IsOrderHeld => orderHolds > 0;

    // The pointer is over a list. Each list calls ReleaseOrder one time for it.
    public void HoldOrder() => orderHolds++;

    // The pointer left the list. After the last list, an order that waited comes with the next tick.
    public void ReleaseOrder() => orderHolds--;

    private EngineOrder CurrentOrder() => new(SortColumn, SortDirection);

    internal void OrderWhenDue(TimeSpan now)
    {
        if (IsOrderHeld)
            return;

        if (isOrderNeeded || now - lastOrder >= OrderInterval)
            Order(now);
    }

    private void Order(TimeSpan now)
    {
        lastOrder = now;
        isOrderNeeded = false;
        var ordered = others.Order(CurrentOrder()).ToList();
        others.Clear();
        others.AddRange(ordered);
        ShowItems();
    }

    internal void Clear()
    {
        others.Clear();
        ShowItems();
    }

    // The selection goes with its engine before a line goes away.
    private void ShowItems()
    {
        for (var index = 0; index < others.Count; index++)
        {
            if (index < Items.Count)
                Items[index].Engine = others[index];
            else
                Items.Add(new EngineSlot(others[index]));
        }

        if (!IsPrimarySelected && Selected is not null && !others.Contains(Selected))
            Selected = null;

        OnPropertyChanged(nameof(SelectedSlot));
        while (Items.Count > others.Count)
            Items.RemoveAt(Items.Count - 1);
    }

    // Takes in and takes out lines after the primary or the rows changed. The other lines stay where they are.
    internal void Show(IReadOnlyList<EngineRow> returned)
    {
        others.RemoveAll(row => row == engines.Primary || !engines.Rows.Contains(row));
        foreach (var row in returned.Where(others.Contains))
            PlaceReturned(row);

        foreach (var row in engines.Rows.Where(row => row != engines.Primary && !others.Contains(row)).ToList())
            PlaceNew(row);

        ShowItems();
    }

    private void PlaceReturned(EngineRow row)
    {
        if (IsOrderHeld)
        {
            isOrderNeeded = true;
            return;
        }

        others.Remove(row);
        others.Insert(PlaceOf(row), row);
    }

    // Under the pointer, a new line goes to the end, so no line moves.
    private void PlaceNew(EngineRow row)
    {
        if (IsOrderHeld)
        {
            isOrderNeeded = true;
            others.Add(row);
            return;
        }

        others.Insert(PlaceOf(row), row);
    }

    // The index before the first line that comes after the row.
    private int PlaceOf(EngineRow row)
    {
        var order = CurrentOrder();
        var index = others.FindIndex(other => order.Compare(row, other) < 0);
        if (index < 0)
            return others.Count;

        return index;
    }
}
