// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Areas.Tree;
using CMiX.UI.Modes;

namespace CMiX.UI.Areas
{
    // The drag of one edge. A release commits it. Escape or a right press gives back the ratio of the press.
    internal sealed class AreaEdgeDrag : IModeTemporary
    {
        private readonly GridSplitterEdge edge;
        private readonly AreaSplit split;
        private double startRatio;
        private PressEndsMode? press;

        public AreaEdgeDrag(GridSplitterEdge edge, AreaSplit split)
        {
            this.edge = edge;
            this.split = split;
        }

        public bool IsInMode => press != null;

        public void Start()
        {
            startRatio = split.Ratio;
            press = PressEndsMode.StartTakingClick(edge, this);
        }

        public void CommitMode()
        {
            press?.Dispose();
            press = null;
        }

        public void CancelMode()
        {
            if (IsInMode)
            {
                CommitMode();
                split.Ratio = startRatio;
            }
        }
    }
}
