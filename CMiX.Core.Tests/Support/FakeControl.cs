// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Foundation.BaseControls;

namespace CMiX.Core.Tests.Support;

// A control of the test assembly. Its model is FakeControlModel, in the same assembly.
internal sealed class FakeControl : ControlBase
{
    public int Count { get; set; }
}
