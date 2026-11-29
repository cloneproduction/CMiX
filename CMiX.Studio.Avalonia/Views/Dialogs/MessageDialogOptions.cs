// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Collections.Generic;

namespace CMiX.Studio.Avalonia.Views.Dialogs
{
    // What a message dialog shows. The title is a caption above the text. An empty title shows no caption.
    public sealed record MessageDialogOptions(string Text, string IconKey, IReadOnlyList<MessageDialogButton> Buttons, string Title = "")
    {
        public static readonly MessageDialogButton OkButton = new("OK", MessageDialogResult.Ok, IsDefault: true, IsCancel: true);

        // A message with one OK button. Enter and Escape both close it.
        public static MessageDialogOptions Notice(string text, string iconKey, string title = "") =>
            new(text, iconKey, new[] { OkButton }, title);
    }
}
