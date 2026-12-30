// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using CMiX.UI.Controls.Buttons;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// Says which of two engines comes first. Down shows the worst number first, and the names from A to Z. Up is the reverse.
// Two equal engines go by name, then by machine, in both directions.
internal sealed class EngineOrder : IComparer<EngineRow>
{
    private readonly EngineColumn column;
    private readonly SortDirection direction;

    public EngineOrder(EngineColumn column, SortDirection direction)
    {
        this.column = column;
        this.direction = direction;
    }

    public int Compare(EngineRow? first, EngineRow? second)
    {
        if (first is null || second is null)
            return Comparer<object>.Default.Compare(first, second);

        var result = CompareColumn(first, second);
        if (result != 0)
            return result;

        result = StringComparer.OrdinalIgnoreCase.Compare(first.Name, second.Name);
        if (result != 0)
            return result;

        return StringComparer.OrdinalIgnoreCase.Compare(first.Host, second.Host);
    }

    private int CompareColumn(EngineRow first, EngineRow second)
    {
        if (column == EngineColumn.Name)
            return Turn(StringComparer.OrdinalIgnoreCase.Compare(first.Name, second.Name));

        var firstNumber = NumberOf(first);
        var secondNumber = NumberOf(second);
        if (firstNumber.HasValue != secondNumber.HasValue)
            return CompareMissing(firstNumber, secondNumber);

        // The lowest frame rate is the worst. In each other column the highest number is.
        var result = Nullable.Compare(firstNumber, secondNumber);
        if (column != EngineColumn.FramesPerSecond)
            result = -result;

        return Turn(result);
    }

    // An engine with no number is last in both directions. For the frame rate it is the worst one, so it turns with the others.
    private int CompareMissing(double? firstNumber, double? secondNumber)
    {
        var result = secondNumber.HasValue.CompareTo(firstNumber.HasValue);
        if (column != EngineColumn.FramesPerSecond)
            return result;

        return Turn(-result);
    }

    private int Turn(int result)
    {
        if (direction == SortDirection.Up)
            return -result;

        return result;
    }

    // An engine that says Unknown or Other version shows no number.
    private double? NumberOf(EngineRow row)
    {
        if (row.State is EngineState.Unknown or EngineState.OtherVersion)
            return null;

        return column switch
        {
            EngineColumn.GpuPercent => row.Report?.GpuPercent,
            EngineColumn.VramUsed => row.Report?.VramUsed,
            EngineColumn.CpuPercent => row.Report?.CpuPercent,
            EngineColumn.SlowestFrame => row.Report?.SlowestFrame,
            EngineColumn.FramesPerSecond => row.Report?.FramesPerSecond,
            _ => throw new InvalidOperationException($"The column {column} has no number."),
        };
    }
}
