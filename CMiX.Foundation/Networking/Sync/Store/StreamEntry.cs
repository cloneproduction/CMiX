// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.Sync.Store;

// One serialized message envelope, with the ID the store gave it.
public record StreamEntry(StreamPosition Id, byte[] Envelope);
