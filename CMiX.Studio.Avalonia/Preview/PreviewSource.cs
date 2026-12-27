// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Studio.Avalonia.Preview;

// One entry of the source list of a preview panel. Output 0 is the Preview of the item. An other output is the whole picture
// of that output.
public sealed class PreviewSource
{
    public PreviewSource(int output)
    {
        Output = output;
    }

    public int Output { get; }

    // True for the Preview of the item: the panel shows the name of the item and the pin.
    public bool IsPreview => Output == 0;

    // The text of the entry. The layout saves it as the Source of the area.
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
