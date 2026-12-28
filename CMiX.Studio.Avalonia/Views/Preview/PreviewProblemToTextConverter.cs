// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using CMiX.Studio.Avalonia.Preview;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The message of the preview panel from PreviewReceiver.Problem and PreviewReceiver.SenderName, in this order. None gives no text.
// The table of words, the last value, refreshes the message on a change of the language.
public sealed class PreviewProblemToTextConverter : IMultiValueConverter
{
    public object? Convert(IList<object?> values, Type targetType, object? parameter, CultureInfo culture)
    {
        switch (values[0])
        {
            case PreviewProblem.NoSender:
                return UiText.Format("No image from the engine (sender {0})", values[1]);
            case PreviewProblem.WrongFormat:
                return UiText.Of("The engine sends a format that the preview cannot show. Send R8G8B8A8.");
            case PreviewProblem.OtherGpu:
                return UiText.Of("Cannot open the engine image. Run the engine and the Studio on the same GPU.");
            case PreviewProblem.NoGpuPreview:
                return UiText.Of("No GPU preview in this rendering mode.");
            case PreviewProblem.Failed:
                return UiText.Of("The preview stopped on an error. See the Log.");
            case PreviewProblem.DeviceLost:
                return UiText.Of("GPU device reset. The preview restarts automatically.");
            default:
                return null;
        }
    }
}
