// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Language;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Networking;

// Writes a line in the Log when an engine is frozen, is lost or is back.
internal sealed class EngineLog
{
    private readonly Log log;

    public EngineLog(Log log)
    {
        this.log = log;
    }

    // Unknown says nothing: an engine that is lost before and after it is one loss.
    public void WriteChange(EngineRow row)
    {
        var state = row.State switch
        {
            EngineState.Unknown => row.LoggedState,
            EngineState.Frozen or EngineState.Lost => row.State,
            _ => EngineState.Running
        };
        if (state == row.LoggedState)
            return;

        row.LoggedState = state;
        switch (state)
        {
            case EngineState.Frozen:
                log.Warning(UiText.Format("{0} is frozen.", row.ShownName));
                break;
            case EngineState.Lost:
                log.Warning(UiText.Format("{0} is lost.", row.ShownName));
                break;
            default:
                log.Info(UiText.Format("{0} is back.", row.ShownName));
                break;
        }
    }
}
