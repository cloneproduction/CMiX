// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Interactivity;
using CMiX.UI.Controls.Number;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Logs;

// Sends the error of a committed text that is not a number and not an expression to the footer. The event of an edit box in a
// popup also reaches the main window (ExpressionErrorWatcherTests).
public sealed class ExpressionErrorWatcher
{
    private readonly Log log;

    public ExpressionErrorWatcher(Log log)
    {
        this.log = log;
    }

    // The host calls this once, with the main window.
    public void Attach(TopLevel mainWindow) =>
        mainWindow.AddHandler(NumericInput.EvaluationFailedEvent, OnEvaluationFailed, RoutingStrategies.Bubble);

    private void OnEvaluationFailed(object? sender, EvaluationFailedEventArgs e) =>
        log.Error(UiText.Format("Error evaluating the value: {0}", e.Error));
}
