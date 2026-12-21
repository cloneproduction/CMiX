// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Platform;
using Avalonia.Rendering.Composition;
using CMiX.Studio.Avalonia.Shell.Logs;
using CommunityToolkit.Mvvm.ComponentModel;

namespace CMiX.Studio.Avalonia.Preview;

// Shows the texture of a Spout sender of the engine on one composition surface. The preview panels attach to it and tick it.
public sealed class PreviewReceiver : ObservableObject, IDisposable
{
    public const string DefaultSenderName = "CMiX Preview";

    private const uint FormatUnorm = 28;
    private const uint FormatUnormSrgb = 29;
    private static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(1);

    private readonly Log log;
    private readonly TimeProvider time;
    private readonly string senderName;

    private PreviewProblem problem;
    private int imageWidth;
    private int imageHeight;
    private CompositionDrawingSurface? surface;

    private int attachedCount;
    private int generation;
    private bool ticking;
    private bool failing;
    private long? lastRun;
    private Compositor? compositor;
    private ICompositionGpuInterop? interop;
    private bool interopRead;
    private SpoutTextureCopy? copy;
    private bool copyFailed;
    private ICompositionImportedGpuImage? image;
    private nint imageHandle;

    public PreviewReceiver(Log log, TimeProvider time, string senderName)
    {
        this.log = log;
        this.time = time;
        this.senderName = senderName;
    }

    public PreviewProblem Problem
    {
        get => problem;
        private set
        {
            if (SetProperty(ref problem, value))
                WriteProblem(value);
        }
    }

    public int ImageWidth
    {
        get => imageWidth;
        private set => SetProperty(ref imageWidth, value);
    }

    public int ImageHeight
    {
        get => imageHeight;
        private set => SetProperty(ref imageHeight, value);
    }

    // The one surface that every preview panel shows with its own surface visual.
    public CompositionDrawingSurface? Surface
    {
        get => surface;
        private set => SetProperty(ref surface, value);
    }

    internal int AttachedCount => attachedCount;

    public void Attach(Compositor compositorOfPanel)
    {
        attachedCount++;
        compositor ??= compositorOfPanel;
    }

    public void Detach()
    {
        if (attachedCount == 0)
            return;

        attachedCount--;
        if (attachedCount == 0)
            Reset();
    }

    // The panels call this on each animation frame. A failure writes one Log line until a tick succeeds again.
    public async Task Tick()
    {
        if (ticking)
            return;

        ticking = true;
        try
        {
            await TickOnce();
            failing = false;
        }
        catch (Exception e)
        {
            if (!failing)
                log.Warning($"Preview: the copy fails: {e.Message}");
            failing = true;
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
            FreeImage();
            Problem = PreviewProblem.NoSender;
            return;
        }

        if (info.Format != FormatUnorm && info.Format != FormatUnormSrgb)
        {
            FreeImage();
            Problem = PreviewProblem.WrongFormat;
            return;
        }

        if (compositor == null)
            return;

        var started = generation;
        if (!interopRead)
        {
            var found = await compositor.TryGetCompositionGpuInterop();
            if (started != generation)
                return;

            interop = found;
            interopRead = true;
        }

        if (interop == null || !interop.SupportedImageHandleTypes.Contains(KnownPlatformGraphicsExternalImageHandleTypes.D3D11TextureGlobalSharedHandle))
        {
            Problem = PreviewProblem.NoGpuPreview;
            return;
        }

        if (copy == null && !copyFailed)
        {
            copy = SpoutTextureCopy.Create();
            copyFailed = copy == null;
        }

        if (copy == null)
        {
            Problem = PreviewProblem.NoGpuPreview;
            return;
        }

        if (interop.DeviceLuid == null || !interop.DeviceLuid.SequenceEqual(copy.AdapterLuid()))
        {
            Problem = PreviewProblem.OtherGpu;
            return;
        }

        var result = copy.Copy(info);
        if (result == SpoutCopyResult.DeviceLost || interop.IsLost)
        {
            FreeGpu();
            log.Warning("Preview: the GPU device is lost. The preview starts again.");
            return;
        }

        if (result == SpoutCopyResult.Busy)
            return;

        if (result == SpoutCopyResult.OpenFailed)
        {
            FreeImage();
            Problem = PreviewProblem.NoSender;
            return;
        }

        if (image == null || imageHandle != copy.PreviewHandle || ImageWidth != (int)copy.PreviewWidth || ImageHeight != (int)copy.PreviewHeight)
        {
            if (!await Import(copy, started))
                return;
        }

        Surface ??= compositor.CreateDrawingSurface();
        await Surface.UpdateWithKeyedMutexAsync(image!, 0, 0);
        if (started != generation)
            return;

        Problem = PreviewProblem.None;
    }

    // With an image, the receiver copies at each frame of the Studio. Without one, it reads the sender once per ReadInterval.
    private bool IsDue(long now)
    {
        if (lastRun == null || image != null)
            return true;

        return time.GetElapsedTime(lastRun.Value, now) >= ReadInterval;
    }

    // Gives false when the import fails or when the last panel detaches during the import.
    private async Task<bool> Import(SpoutTextureCopy source, int started)
    {
        FreeImage();
        var properties = new PlatformGraphicsExternalImageProperties
        {
            Width = (int)source.PreviewWidth,
            Height = (int)source.PreviewHeight,
            Format = PlatformGraphicsExternalImageFormat.R8G8B8A8UNorm,
            TopLeftOrigin = true,
        };
        var handle = new PlatformHandle(source.PreviewHandle, KnownPlatformGraphicsExternalImageHandleTypes.D3D11TextureGlobalSharedHandle);
        var imported = interop!.ImportImage(handle, properties);
        image = imported;
        imageHandle = source.PreviewHandle;
        try
        {
            await imported.ImportCompleted;
        }
        catch (Exception e)
        {
            if (started != generation)
                return false;

            FreeImage();
            log.Warning($"Preview: the import of the image failed: {e.Message}");
            Problem = PreviewProblem.NoGpuPreview;
            return false;
        }

        if (started != generation)
            return false;

        ImageWidth = (int)source.PreviewWidth;
        ImageHeight = (int)source.PreviewHeight;
        return true;
    }

    private void WriteProblem(PreviewProblem value)
    {
        switch (value)
        {
            case PreviewProblem.None:
                log.Info($"Preview: the image of {senderName} shows.");
                break;
            case PreviewProblem.NoSender:
                log.Info($"Preview: no sender {senderName}.");
                break;
            case PreviewProblem.WrongFormat:
                log.Warning($"Preview: {senderName} has a wrong format. Send R8G8B8A8_UNorm or R8G8B8A8_UNorm_SRgb.");
                break;
            case PreviewProblem.OtherGpu:
                log.Warning("Preview: the engine and the Studio use different GPUs.");
                break;
            case PreviewProblem.NoGpuPreview:
                log.Warning("Preview: this GPU cannot show the preview.");
                break;
        }
    }

    private void FreeImage()
    {
        if (image != null)
            _ = image.DisposeAsync();

        image = null;
        imageHandle = 0;
        ImageWidth = 0;
        ImageHeight = 0;
    }

    // Frees the copy, the image and the cached interop. The next tick gets them again.
    private void FreeGpu()
    {
        FreeImage();
        copy?.Dispose();
        copy = null;
        copyFailed = false;
        interop = null;
        interopRead = false;
    }

    // Frees all and sets the state back, with no Log line. The next attach starts again.
    private void Reset()
    {
        generation++;
        FreeGpu();
        Surface?.Dispose();
        Surface = null;
        compositor = null;
        lastRun = null;
        SetProperty(ref problem, PreviewProblem.None, nameof(Problem));
    }
}
