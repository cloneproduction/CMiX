// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tree.Layout;

// A place between two rows. Below is the top that a row at this place has.
public sealed record TreeLinePlace(double Below, double Indent);
