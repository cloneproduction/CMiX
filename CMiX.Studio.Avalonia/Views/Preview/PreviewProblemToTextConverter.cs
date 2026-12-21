// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using CMiX.Studio.Avalonia.Preview;

namespace CMiX.Studio.Avalonia.Views.Preview;

// The message of the preview panel from PreviewReceiver.Problem. None gives no text.
public sealed class PreviewProblemToTextConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        switch (value)
        {
            case PreviewProblem.NoSender:
                return $"No image from the engine (sender {PreviewReceiver.DefaultSenderName})";
            case PreviewProblem.WrongFormat:
                return "The engine sends a format that the preview cannot show. Send R8G8B8A8.";
            case PreviewProblem.OtherGpu:
                return "Cannot open the engine image. Run the engine and the Studio on the same GPU.";
            case PreviewProblem.NoGpuPreview:
                return "No GPU preview in this rendering mode.";
            case PreviewProblem.Failed:
                return "The preview stopped on an error. See the Log.";
            case PreviewProblem.DeviceLost:
                return "GPU device reset. The preview restarts automatically.";
            default:
                return null;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return BindingOperations.DoNothing;
    }
}
