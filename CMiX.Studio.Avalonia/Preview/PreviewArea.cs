// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Linq;
using CMiX.Studio.Avalonia.Preview.Guides;
using CMiX.Studio.Avalonia.Shell.Settings.Shortcuts;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Preview;

// The state of one Preview panel: the source, the channel, the zoom, the guides and the receiver that its views show.
public sealed partial class PreviewArea : ObservableObject
{
    private readonly PreviewReceivers receivers;
    private PreviewSource shownSource;

    public PreviewArea(PreviewSources sources, PreviewReceivers receivers, PreviewSelection selection, ShortcutMap shortcuts)
    {
        this.receivers = receivers;
        Sources = sources;
        Selection = selection;
        Shortcuts = shortcuts;
        shownSource = sources.SourceOf(Source);
        Receiver = receivers.ChannelReceiverOf(shownSource.SenderName, Channel);
    }

    public PreviewSources Sources { get; }

    public PreviewSelection Selection { get; }

    public ShortcutMap Shortcuts { get; }

    public PreviewZoom Zoom { get; } = new();

    public PreviewGuides Guides { get; } = new();

    // The Text of the picked source, as the Source of the area. Null gives Preview.
    [ObservableProperty]
    private string? source;

    [ObservableProperty]
    private PreviewChannel channel;

    // The View popup of the bar is open. It is not saved.
    [ObservableProperty]
    private bool isViewOpen;

    // An output of the Source that no visible root item uses gives Preview and keeps the Source, so the output shows again when it comes back.
    public bool ShowsPreview => shownSource.IsPreview;

    // The output that the panel shows, or null while it shows Preview. A null and an unused output write nothing: the list of the
    // outputs gives null when it loses the selected output.
    public PreviewSource? ShownOutput
    {
        get
        {
            if (shownSource.IsPreview)
                return null;

            return shownSource;
        }
        set
        {
            if (value is { IsUsed: true })
                Source = value.Text;
        }
    }

    // The receiver of the shown source and channel. The panels on one source and one channel share it.
    public PreviewReceiver Receiver
    {
        get;
        private set => SetProperty(ref field, value);
    }

    // Also removes an unused output that the Source keeps.
    [RelayCommand]
    public void ShowPreview() => Source = null;

    public void ShowOutput(int output) => ShownOutput = Sources.Outputs.FirstOrDefault(source => source.Output == output);

    // The channel that shows gives all the channels.
    public void ShowOrHideChannel(PreviewChannel channel)
    {
        if (Channel == channel)
            Channel = PreviewChannel.All;
        else
            Channel = channel;
    }

    // The panel calls these when it enters and leaves the window. PreviewSources lives longer than the area.
    public void Attach()
    {
        Detach();
        Sources.Changed += ShowSource;
        ShowSource();
    }

    public void Detach() => Sources.Changed -= ShowSource;

    partial void OnSourceChanged(string? value) => ShowSource();

    partial void OnChannelChanged(PreviewChannel value) => ShowSource();

    private void ShowSource()
    {
        var showedPreview = ShowsPreview;
        var oldOutput = ShownOutput;
        shownSource = Sources.SourceOf(Source);

        if (ShowsPreview != showedPreview)
            OnPropertyChanged(nameof(ShowsPreview));

        if (ShownOutput != oldOutput)
            OnPropertyChanged(nameof(ShownOutput));

        Receiver = receivers.ChannelReceiverOf(shownSource.SenderName, Channel);
    }
}
