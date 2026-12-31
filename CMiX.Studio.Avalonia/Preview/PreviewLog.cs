// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.UI.Language;

namespace CMiX.Studio.Avalonia.Preview;

// Writes the state of the preview of one sender to the Log.
internal sealed class PreviewLog
{
    private readonly Log log;
    private readonly string senderName;

    public PreviewLog(Log log, string senderName)
    {
        this.log = log;
        this.senderName = senderName;
    }

    // Writes no line for Failed: WriteFailure gives its text.
    public void WriteProblem(PreviewProblem problem)
    {
        switch (problem)
        {
            case PreviewProblem.None:
                log.Info(UiText.Format("Preview: the image of {0} shows.", senderName));
                break;
            case PreviewProblem.NoSender:
                log.Info(UiText.Format("Preview: no sender {0}.", senderName));
                break;
            case PreviewProblem.WrongFormat:
                log.Warning(UiText.Format("Preview: {0} has a wrong format. Send R8G8B8A8_UNorm or R8G8B8A8_UNorm_SRgb.", senderName));
                break;
            case PreviewProblem.OtherGpu:
                log.Warning(UiText.Of("Preview: cannot open the engine image. Run the engine and the Studio on the same GPU."));
                break;
            case PreviewProblem.NoGpuPreview:
                log.Warning(UiText.Of("Preview: this GPU cannot show the preview."));
                break;
            case PreviewProblem.DeviceLost:
                log.Warning(UiText.Of("Preview: the GPU device is lost. The preview starts again."));
                break;
        }
    }

    public void WriteFailure(string message)
    {
        log.Warning(message);
    }
}
