// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using CMiX.Foundation.BaseControls;
using CMiX.UI.Controls.ColorRamp;
using CoreRamp = CMiX.Core.Colors.Ramp;
using CoreRampStop = CMiX.Core.Colors.RampStop;

namespace CMiX.Studio.Avalonia.Shell.Editing;

// Keeps the ramp of the editor and the Core ramp value the same, in both directions.
public sealed class RampEditSync : EditSync<CoreRamp, RampEdit>
{
    public RampEditSync(GenericValue<CoreRamp> value)
        : base(value, RampEdit.Default())
    {
        Start();
    }

    protected override CoreRamp ValueOf(RampEdit editor) =>
        new CoreRamp(editor.Stops.Select(stop => new CoreRampStop(stop.Position, stop.Color)).ToList());

    protected override void Load(RampEdit editor, CoreRamp value) =>
        editor.Load(value.Stops.Select(stop => new RampStop(stop.Position, stop.Color)).ToList());

    internal override IReadOnlyList<int> Selection => [Editor.ActiveIndex];

    internal override int PointCount => Editor.Stops.Count;

    protected override void Select(RampEdit editor, IReadOnlyList<int> selection) => editor.Select(selection[0]);
}
