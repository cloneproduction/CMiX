// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Rendering.Composition;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// Shows the texture of a Spout sender of the engine on one composition surface. The preview panels attach to it and tick it.
public sealed class PreviewReceiver : ObservableObject, IDisposable
{
    public const string DefaultSenderName = "CMiX Preview";

    private static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(1);

    private readonly Log log;
    private readonly TimeProvider time;
    private readonly IPreviewImage image;
    private readonly string senderName;
    private readonly Func<SpoutTextureCopy?> createCopy;

    private PreviewProblem problem;

    private int attachedCount;
    private int generation;
    private bool ticking;
    private long? lastRun;
    // Null until the receiver reads the interop.
    private bool? interopSupported;
    private SpoutTextureCopy? copy;

    public PreviewReceiver(Log log, TimeProvider time, IPreviewImage image, string senderName)
        : this(log, time, image, senderName, SpoutTextureCopy.Create)
    {
    }

    internal PreviewReceiver(Log log, TimeProvider time, IPreviewImage image, string senderName, Func<SpoutTextureCopy?> createCopy)
    {
        this.log = log;
        this.time = time;
        this.image = image;
        this.senderName = senderName;
        this.createCopy = createCopy;
    }

    // The Spout sender that the receiver reads.
    public string SenderName => senderName;

    public PreviewProblem Problem
    {
        get => problem;
        private set
        {
            if (SetProperty(ref problem, value))
                WriteProblem(value);
        }
    }

    public int ImageWidth => image.Width;

    public int ImageHeight => image.Height;

    // The one surface that every preview panel shows with its own surface visual.
    public CompositionDrawingSurface? Surface => image.Surface;

    internal int AttachedCount => attachedCount;

    public void Attach(Compositor compositorOfPanel)
    {
        attachedCount++;
        image.Attach(compositorOfPanel);
    }

    public void Detach()
    {
        if (attachedCount == 0)
            return;

        attachedCount--;
        if (attachedCount == 0)
            Reset();
    }

    // The panels call this on each animation frame. A failure frees the GPU objects and gives Failed, with one Log line.
    public async Task Tick()
    {
        if (ticking)
            return;

        ticking = true;
        var started = generation;
        try
        {
            await TickOnce();
        }
        catch (Exception e)
        {
            if (started != generation)
                return;

            FreeGpu();
            if (Problem != PreviewProblem.Failed)
                log.Warning(UiText.Format("Preview: the preview fails: {0}", e.Message));
            Problem = PreviewProblem.Failed;
        }
        finally
        {
            ticking = false;
        }
    }

    public void Dispose()
    {
        attachedCount = 0;
        Reset();
    }

    private async Task TickOnce()
    {
        var now = time.GetTimestamp();
        if (!IsDue(now))
            return;

        lastRun = now;

        var info = SpoutSenderInfo.Read(senderName);
        if (info == null)
        {
            image.FreeImage();
            copy?.Close();
            Problem = PreviewProblem.NoSender;
            return;
        }

        if (!info.IsR8G8B8A8)
        {
            image.FreeImage();
            copy?.Close();
            Problem = PreviewProblem.WrongFormat;
            return;
        }

        if (!image.HasCompositor)
            return;

        var started = generation;
        if (interopSupported == null)
        {
            var supported = await image.ReadInterop();
            if (started != generation)
                return;

            interopSupported = supported;
        }

        if (interopSupported == false)
        {
            Problem = PreviewProblem.NoGpuPreview;
            return;
        }

        copy ??= createCopy();

        if (copy == null)
        {
            Problem = PreviewProblem.NoGpuPreview;
            return;
        }

        if (image.DeviceLuid == null || !image.DeviceLuid.SequenceEqual(copy.AdapterLuid))
        {
            Problem = PreviewProblem.OtherGpu;
            return;
        }

        if (image.IsLost)
        {
            FreeGpu();
            Problem = PreviewProblem.DeviceLost;
            return;
        }

        var result = copy.Copy(info);
        if (result == SpoutCopyResult.DeviceLost)
        {
            FreeGpu();
            Problem = PreviewProblem.DeviceLost;
            return;
        }

        if (result == SpoutCopyResult.Busy)
            return;

        if (result == SpoutCopyResult.WrongFormat)
        {
            image.FreeImage();
            copy?.Close();
            Problem = PreviewProblem.WrongFormat;
            return;
        }

        if (result == SpoutCopyResult.OpenFailed)
        {
            image.FreeImage();
            Problem = PreviewProblem.OtherGpu;
            return;
        }

        if (result == SpoutCopyResult.CopyFailed)
        {
            image.FreeImage();
            if (Problem != PreviewProblem.Failed)
                log.Warning(UiText.Format("Preview: the Studio cannot copy the engine image ({0} x {1}).", info.Width, info.Height));
            Problem = PreviewProblem.Failed;
            return;
        }

        if (image.Handle == 0 || image.Handle != copy.PreviewHandle || image.Width != (int)copy.PreviewWidth || image.Height != (int)copy.PreviewHeight)
        {
            if (!await Import(copy, started))
                return;
        }

        await image.Update();
        if (started != generation)
            return;

        Problem = PreviewProblem.None;
    }

    // With an image, the receiver copies at each frame of the Studio. Without one, it reads the sender once per ReadInterval.
    private bool IsDue(long now)
    {
        if (lastRun == null || image.Handle != 0)
            return true;

        return time.GetElapsedTime(lastRun.Value, now) >= ReadInterval;
    }

    // Gives false when the import fails or when the last panel detaches during the import.
    private async Task<bool> Import(SpoutTextureCopy source, int started)
    {
        try
        {
            await image.Import(source.PreviewHandle, source.PreviewWidth, source.PreviewHeight);
        }
        catch (Exception e)
        {
            if (started != generation)
                return false;

            image.FreeImage();
            if (Problem != PreviewProblem.Failed)
                log.Warning(UiText.Format("Preview: the import of the image failed: {0}", e.Message));
            Problem = PreviewProblem.Failed;
            return false;
        }

        return started == generation;
    }

    private void WriteProblem(PreviewProblem value)
    {
        switch (value)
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

    // Frees the copy, the image and the result of the interop read. The next tick gets them again.
    private void FreeGpu()
    {
        image.FreeImage();
        copy?.Dispose();
        copy = null;
        interopSupported = null;
    }

    // Frees all and sets the state back, with no Log line. The next attach starts again.
    private void Reset()
    {
        generation++;
        FreeGpu();
        image.Free();
        lastRun = null;
        SetProperty(ref problem, PreviewProblem.None, nameof(Problem));
    }
}
