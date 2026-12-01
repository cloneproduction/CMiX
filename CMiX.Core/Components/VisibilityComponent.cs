// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Components
{
    // Says if a control takes part in the update and the render. It holds data only.
    // The value of Visible is true when the control is hidden: the eye of the UI is crossed when it is checked.
    public class VisibilityComponent
    {
        public VisibilityComponent(Guid controlId, GenericValue<bool> visible, GenericValue<bool> solo)
        {
            ControlId = controlId;
            Visible = visible;
            Solo = solo;
        }

        public Guid ControlId { get; }
        public GenericValue<bool> Visible { get; }
        public GenericValue<bool> Solo { get; }
        public bool IsVisible => !Visible.Value;
        public bool IsSoloed => Solo.Value;
    }
}
