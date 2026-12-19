// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Foundation.Persistence;

// A list of a control that loads its items from its saved model. The other properties of the control load first.
public interface ILoadableList
{
    void LoadFrom(IControlModel saved);
}
