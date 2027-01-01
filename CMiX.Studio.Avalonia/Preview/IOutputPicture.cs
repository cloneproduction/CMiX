// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;

namespace CMiX.Studio.Avalonia.Preview;

public interface IOutputPicture
{
    // A PNG of the first used output that is not black. Null when there is none within a second. It never throws.
    Task<byte[]?> TakeAsync();
}
