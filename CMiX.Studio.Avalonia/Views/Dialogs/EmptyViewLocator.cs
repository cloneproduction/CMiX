// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using HanumanInstitute.MvvmDialogs.Avalonia;

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // StrongViewLocator is abstract, so MainWindowDialogManager needs an instance. No dialog finds its view here.
    public class EmptyViewLocator : StrongViewLocator
    {
    }
}
