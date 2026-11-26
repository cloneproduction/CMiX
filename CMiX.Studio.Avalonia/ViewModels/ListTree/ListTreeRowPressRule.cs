// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.UI.Rows;

namespace CMiX.Studio.Avalonia.ViewModels.ListTree
{
    public static class ListTreeRowPressRule
    {
        // The keys that are down when a row is pressed.
        public sealed record Keys(bool IsControlDown, bool IsShiftDown);

        // What a left press on a row does. AddOrRemove adds the row to the selection or takes it out. Stop ends the press with no action, PassOn lets the row control have it.
        public enum Action
        {
            Select,
            AddOrRemove,
            SelectRange,
            PassOn,
            Stop
        }

        // A part that does not select, such as the icon or the chevron of a card, opens or closes the card on its tap and never changes the selection. Ctrl wins over Shift.
        public static Action ActionOf(Keys keys, RowHeaderPart part)
        {
            if (!RowPressRules.ClickSelects(part))
            {
                if (keys.IsControlDown)
                    return Action.Stop;

                return Action.PassOn;
            }

            if (keys.IsControlDown)
                return Action.AddOrRemove;

            if (keys.IsShiftDown)
                return Action.SelectRange;

            return Action.Select;
        }
    }
}
