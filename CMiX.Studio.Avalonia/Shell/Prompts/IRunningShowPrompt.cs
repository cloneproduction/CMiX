// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;

namespace CMiX.Studio.Avalonia.Shell.Prompts;

// Asks the user before an action changes the project that the engines show.
public interface IRunningShowPrompt
{
    // True: the user chose the action. The action is the text of its button.
    Task<bool> AskAsync(string question, string action);
}
