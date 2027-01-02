// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using Avalonia.Threading;

namespace CMiX.UI.Controls.Collection;

// A job for the cards that runs on the UI thread after the frame. Only one waits at a time.
internal sealed class CardJob(Action run)
{
    private bool isPosted;

    public void Post()
    {
        if (isPosted)
            return;

        isPosted = true;
        Dispatcher.UIThread.Post(Run, DispatcherPriority.Background);
    }

    private void Run()
    {
        isPosted = false;
        run();
    }
}
