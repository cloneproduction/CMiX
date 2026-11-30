// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.ViewModels.Tree.Move
{
    public sealed record TreeDragNumbers(double PixelsPerLevel, double HorizontalWeight, double Hysteresis, double Threshold)
    {
        public static TreeDragNumbers Default { get; } = new(24, 1.5, 6, 4);
    }
}
