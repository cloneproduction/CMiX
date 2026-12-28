// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Networking;

// The numbers of one message of the engine, and the age of the message.
public sealed record EngineNumbers(double[] Values, double AgeMilliseconds);
