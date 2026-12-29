// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Tests.Performance;

// The managed memory after a full collection, and the part of it that the store in memory holds. A real store is on another computer.
internal readonly record struct LoadMemory(double Megabytes, double InTheStore);
