// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Preview;

namespace CMiX.Studio.Avalonia.Tests.Support;

// An IOutputPicture that reads no engine. The test sets the picture.
public sealed class FakeOutputPicture : IOutputPicture
{
    public byte[]? Picture { get; set; }

    public Task<byte[]?> TakeAsync() => Task.FromResult(Picture);
}
