// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using Avalonia.Threading;
using CMiX.Core.Prefabs;
using CMiX.Core.Rendering.RenderSteps;
using CMiX.Studio.Avalonia.Shell.Settings;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Shell.Logs;

// Writes the render list to the Log after each change, when InterfaceState.LogRenderList is on.
// A batch of changes gives one read at the next quiet moment of the UI thread, and one entry only when the list differs.
public sealed class RenderStepLog
{
    private readonly RenderStepProcessor processor;
    private readonly ControlRepository repository;
    private readonly InterfaceState settings;
    private readonly Log log;
    private string? written;
    private bool listening;
    private bool readPosted;

    public RenderStepLog(RenderStepProcessor processor, ControlRepository repository, InterfaceState settings, Log log)
    {
        this.processor = processor;
        this.repository = repository;
        this.settings = settings;
        this.log = log;
    }

    // The host calls this once, before the project loads.
    public void Attach()
    {
        settings.PropertyChanged += OnSettingsChanged;
        Update();
    }

    private void OnSettingsChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(InterfaceState.LogRenderList))
            Update();
    }

    private void Update()
    {
        if (settings.LogRenderList)
            Start();
        else
            Stop();
    }

    // Keeps the text of the list now: the next change that gives a different list writes an entry.
    private void Start()
    {
        if (listening)
            return;

        listening = true;
        processor.Stale += OnStale;
        written = RenderStepText.Of(processor, repository);
    }

    private void Stop()
    {
        if (!listening)
            return;

        listening = false;
        processor.Stale -= OnStale;
    }

    private void OnStale()
    {
        if (readPosted)
            return;

        readPosted = true;
        Dispatcher.UIThread.Post(WriteList, DispatcherPriority.Background);
    }

    private void WriteList()
    {
        readPosted = false;
        if (!listening)
            return;

        var text = RenderStepText.Of(processor, repository);
        if (text == written)
            return;

        written = text;
        if (text.Length == 0)
            log.Info(UiText.Of("The render list is empty."));
        else
            log.Info(text);
    }
}
