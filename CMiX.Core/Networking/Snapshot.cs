// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Networking
{
    // The full project state, plus the stream position it was taken at.
    public record Snapshot(byte[] Model, StreamPosition StreamId, string WrittenBy, DateTime WrittenAt);
}
