// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using CMiX.Studio.Avalonia.ViewModels;

namespace CMiX.Studio.Avalonia.Views.Windows
{
    // Decides when the main window closes. With unsaved changes the user answers first.
    // A close while the prompt is open does not ask again. After a discard the window closes without a new question.
    public sealed class WindowCloseRules
    {
        private readonly ProjectFileViewModel _projectFile;
        private bool _asking;
        private bool _discarded;

        public WindowCloseRules(ProjectFileViewModel projectFile)
        {
            _projectFile = projectFile;
        }

        // True when the window closes now, without a question.
        public bool ClosesNow()
        {
            if (_asking)
                return false;

            return _discarded || !_projectFile.HasUnsavedChanges;
        }

        // Asks the user about the unsaved changes. True when the user discards them, then the window closes.
        public async Task<bool> AskToCloseAsync()
        {
            if (_asking)
                return false;

            _asking = true;
            try
            {
                _discarded = await _projectFile.AskToDiscardAsync();
            }
            finally
            {
                _asking = false;
            }

            return _discarded;
        }
    }
}
