// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.BaseControls;

namespace CMiX.Core.Prefabs
{
    // A control that a list holds. It has a name, and it can be hidden or soloed.
    public abstract class Item : ControlBase, IPrefab
    {
        public GenericValue<string> Name { get; private set; }
        public GenericValue<bool> Hidden { get; private set; }
        public GenericValue<bool> Solo { get; private set; }

        // The factory gives the three values to each new item, so a constructor does not take them.
        // A solo goes to the other peer and makes no undo step.
        internal void TakeValues(GenericValue<string> name, GenericValue<bool> hidden, GenericValue<bool> solo)
        {
            Name = name;
            Hidden = hidden;
            Solo = solo;
            Solo.IsMomentary = true;
        }

        private IDisposable _scope;

        internal void TakeScope(IDisposable scope) => _scope = scope;

        // The number of undo steps that can put the item back into a list.
        private int _holdCount;

        internal bool IsHeld => _holdCount > 0;

        internal void Hold() => _holdCount++;

        internal void EndHold() => _holdCount--;

        // Ends the item and its parts.
        internal void Release() => _scope?.Dispose();
    }
}
