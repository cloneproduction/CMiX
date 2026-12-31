// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// What a preview shows of the image: all the channels, or one channel as gray. A list shows the Description.
public enum PreviewChannel
{
    All,
    [Description("R")]
    Red,
    [Description("G")]
    Green,
    [Description("B")]
    Blue,
    [Description("A")]
    Alpha,
}
