// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking.LiveValues;

// The newest message of one channel. ReceivedAt is a timestamp of the TimeProvider on this machine.
public sealed record LatestMessage(byte[] Payload, long ReceivedAt);
