// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Threading.Tasks;
using Avalonia.Rendering.Composition;
using CMiX.Studio.Avalonia.Preview.Spout;
using CMiX.Studio.Avalonia.Shell.Logs;
using CMiX.UI.Language;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// Shows the texture of a Spout sender of the engine on one composition surface. The preview panels attach to it and tick it.
public sealed class PreviewReceiver : ObservableObject, IDisposable
{
    public const string DefaultSenderName = "CMiX Preview";

    private static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(1);

    private readonly PreviewLog log;
    private readonly TimeProvider time;
    private readonly IPreviewImage image;
    private readonly string senderName;
    private readonly PreviewCopy copy;

    private PreviewProblem problem;

    private int attachedCount;
    private int generation;
    private bool ticking;
    private long? lastRun;
    // Null until the receiver reads the interop.
    private bool? interopSupported;

    public PreviewReceiver(Log log, TimeProvider time, IPreviewImage image, string senderName)
        : this(log, time, image, senderName, SpoutTextureCopy.Create)
    {
    }

    internal PreviewReceiver(Log log, TimeProvider time, IPreviewImage image, string senderName, Func<SpoutTextureCopy?> createCopy)
    {
        this.log = new PreviewLog(log, senderName);
        this.time = time;
        this.image = image;
        this.senderName = senderName;
        copy = new PreviewCopy(image, createCopy);
    }

    // The Spout sender that the receiver reads.
    public string SenderName => senderName;

    public PreviewProblem Problem
    {
        get => problem;
        private set
        {
            if (SetProperty(ref problem, value))
                log.WriteProblem(value);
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
            Fail(UiText.Format("Preview: the preview fails: {0}", e.Message));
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

        var info = ReadSender();
        if (info == null || !image.HasCompositor)
            return;

        var started = generation;
        await ReadInterop(started);
        if (interopSupported != true)
            return;

        var source = CopyOnTheSameGpu();
        if (source == null || !CopySender(source, info))
            return;

        if (!copy.IsImported && !await Import(source, started))
            return;

        await image.Update();
        if (started != generation)
            return;

        Problem = PreviewProblem.None;
    }

    // Gives null when there is no sender or when its format is wrong.
    private SpoutSenderInfo? ReadSender()
    {
        var info = SpoutSenderInfo.Read(senderName);
        if (info == null)
        {
            CloseSender(PreviewProblem.NoSender);
            return null;
        }

        if (!info.IsR8G8B8A8)
        {
            CloseSender(PreviewProblem.WrongFormat);
            return null;
        }

        return info;
    }

    // Keeps null when the last panel detaches during the read.
    private async Task ReadInterop(int started)
    {
        if (interopSupported == null)
        {
            var supported = await image.ReadInterop();
            if (started != generation)
                return;

            interopSupported = supported;
        }

        if (interopSupported == false)
            Problem = PreviewProblem.NoGpuPreview;
    }

    // Gives null when the GPU cannot copy, is not the GPU of the image, or is lost.
    private SpoutTextureCopy? CopyOnTheSameGpu()
    {
        var found = copy.CheckGpu();
        if (found == PreviewProblem.None)
            return copy.Texture;

        if (found == PreviewProblem.DeviceLost)
            FreeGpu();
        Problem = found;
        return null;
    }

    // Gives false when there is no new copy to show.
    private bool CopySender(SpoutTextureCopy source, SpoutSenderInfo info)
    {
        switch (source.Copy(info))
        {
            case SpoutCopyResult.DeviceLost:
                FreeGpu();
                Problem = PreviewProblem.DeviceLost;
                return false;
            case SpoutCopyResult.Busy:
                return false;
            case SpoutCopyResult.WrongFormat:
                CloseSender(PreviewProblem.WrongFormat);
                return false;
            case SpoutCopyResult.OpenFailed:
                image.FreeImage();
                Problem = PreviewProblem.OtherGpu;
                return false;
            case SpoutCopyResult.CopyFailed:
                image.FreeImage();
                Fail(UiText.Format("Preview: the Studio cannot copy the engine image ({0} x {1}).", info.Width, info.Height));
                return false;
            default:
                return true;
        }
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
            Fail(UiText.Format("Preview: the import of the image failed: {0}", e.Message));
            return false;
        }

        return started == generation;
    }

    // Writes one Log line until the problem changes.
    private void Fail(string message)
    {
        if (Problem != PreviewProblem.Failed)
            log.WriteFailure(message);
        Problem = PreviewProblem.Failed;
    }

    private void CloseSender(PreviewProblem reason)
    {
        copy.Close();
        Problem = reason;
    }

    // Frees the copy, the image and the result of the interop read. The next tick gets them again.
    private void FreeGpu()
    {
        copy.Free();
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
