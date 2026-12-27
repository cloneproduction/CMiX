// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Core.Rendering;
using CMiX.Foundation.BaseControls;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// One source of a preview panel. Output 0 is the Preview of the item. An other output is the whole picture of that output.
public sealed partial class PreviewSource : ObservableObject
{
    private readonly OutputMapping? slot;

    public PreviewSource(int output, OutputMapping? slot)
    {
        Output = output;
        this.slot = slot;
    }

    public int Output { get; }

    // True for the Preview of the item: the panel shows the name of the item and the pin.
    public bool IsPreview => Output == 0;

    // The name of the slot of the output in the output mapping. The Preview has none.
    public GenericValue<string>? Name => slot?.Name;

    // True while a visible root item uses the output. The Preview is never used.
    [ObservableProperty]
    private bool isUsed;

    // The text of the source. The layout saves it as the Source of the area.
    public string Text
    {
        get
        {
            if (IsPreview)
                return "Preview";

            return $"Output {Output}";
        }
    }

    // The Spout sender of the engine that the source reads.
    public string SenderName
    {
        get
        {
            if (IsPreview)
                return PreviewReceiver.DefaultSenderName;

            return $"CMiX Output {Output}";
        }
    }
}
