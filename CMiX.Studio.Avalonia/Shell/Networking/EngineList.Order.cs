// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CMiX.UI.Controls.Buttons;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// The engines without the primary, in the order that the user chose.
public sealed partial class EngineList
{
    private static readonly TimeSpan OrderInterval = TimeSpan.FromSeconds(10);

    private EngineColumn sortColumn = EngineColumn.Name;
    private SortDirection sortDirection = SortDirection.Down;

    // True while the pointer is over the list. Then only a press on a column moves the lines.
    private bool isOrderHeld;

    // True when a line is not at its place, so the order does not wait for its interval.
    private bool isOrderNeeded;

    private TimeSpan lastOrder;

    // A line that changes its place is moved, so the view keeps its control.
    public ObservableCollection<EngineRow> Others { get; } = [];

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

    // The first press on a column sorts Down. The next press on the same column turns the order.
    public void SortBy(EngineColumn column)
    {
        if (SortColumn == column && SortDirection == SortDirection.Down)
            SortDirection = SortDirection.Up;
        else
            SortDirection = SortDirection.Down;

        SortColumn = column;
        Order(time.GetElapsedTime(start));
    }

    // The pointer is over the list.
    public void HoldOrder() => isOrderHeld = true;

    // The pointer left the list. An order that waited comes with the next tick.
    public void ReleaseOrder() => isOrderHeld = false;

    private EngineOrder CurrentOrder() => new(SortColumn, SortDirection);

    private void OrderWhenDue(TimeSpan now)
    {
        if (isOrderHeld)
            return;

        if (isOrderNeeded || now - lastOrder >= OrderInterval)
            Order(now);
    }

    private void Order(TimeSpan now)
    {
        lastOrder = now;
        isOrderNeeded = false;
        MoveOthersTo(Others.Order(CurrentOrder()).ToList());
    }

    // Takes in and takes out lines after the primary or the rows changed. The other lines stay where they are.
    private void ShowOthers(IReadOnlyList<EngineRow> returned)
    {
        foreach (var row in Others.Where(row => row == Primary || !Rows.Contains(row)).ToList())
            Others.Remove(row);

        foreach (var row in returned.Where(Others.Contains))
            PlaceReturned(row);

        foreach (var row in Rows.Where(row => row != Primary && !Others.Contains(row)).ToList())
            PlaceNew(row);
    }

    private void PlaceReturned(EngineRow row)
    {
        if (isOrderHeld)
        {
            isOrderNeeded = true;
            return;
        }

        var oldIndex = Others.IndexOf(row);
        var newIndex = PlaceOf(row);
        if (newIndex != oldIndex)
            Others.Move(oldIndex, newIndex);
    }

    // Under the pointer, a new line goes to the end, so no line moves.
    private void PlaceNew(EngineRow row)
    {
        if (isOrderHeld)
        {
            isOrderNeeded = true;
            Others.Add(row);
            return;
        }

        Others.Insert(PlaceOf(row), row);
    }

    // The index before the first line that comes after the row. The row itself does not count.
    private int PlaceOf(EngineRow row)
    {
        var order = CurrentOrder();
        var others = Others.Where(other => other != row).ToList();
        var index = others.FindIndex(other => order.Compare(row, other) < 0);
        if (index < 0)
            return others.Count;

        return index;
    }

    // Moves only the lines that must move: each one goes behind the line that comes before it in the new order.
    private void MoveOthersTo(List<EngineRow> ordered)
    {
        var staying = LinesThatStay(ordered);
        for (var place = 0; place < ordered.Count; place++)
        {
            if (staying.Contains(ordered[place]))
                continue;

            var oldIndex = Others.IndexOf(ordered[place]);
            var newIndex = 0;
            if (place > 0)
                newIndex = Others.IndexOf(ordered[place - 1]) + 1;
            // The line leaves its old place first.
            if (oldIndex < newIndex)
                newIndex--;
            if (newIndex != oldIndex)
                Others.Move(oldIndex, newIndex);
        }
    }

    // The longest row of lines that are in the new order already.
    private HashSet<EngineRow> LinesThatStay(List<EngineRow> ordered)
    {
        var places = Others.Select(row => ordered.IndexOf(row)).ToArray();
        var lengths = new int[places.Length];
        var previous = new int[places.Length];
        var last = -1;
        for (var index = 0; index < places.Length; index++)
        {
            lengths[index] = 1;
            previous[index] = -1;
            for (var before = 0; before < index; before++)
            {
                if (places[before] > places[index] || lengths[before] < lengths[index])
                    continue;

                lengths[index] = lengths[before] + 1;
                previous[index] = before;
            }

            if (last < 0 || lengths[index] > lengths[last])
                last = index;
        }

        var staying = new HashSet<EngineRow>();
        for (var index = last; index >= 0; index = previous[index])
            staying.Add(Others[index]);

        return staying;
    }
}
