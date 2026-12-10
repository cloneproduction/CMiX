// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Prefabs.Managers
{
    // Disposes a removed control only when the repository no longer holds it.
    internal static class OwnedControl
    {
        public static void DisposeIfOrphaned(ControlRepository repository, IControl control)
        {
            if (control is not IDisposable disposable) return;
            if (repository == null) return;
            if (repository.GetControl(control.ID) != null) return;
            disposable.Dispose();
        }
    }
}
