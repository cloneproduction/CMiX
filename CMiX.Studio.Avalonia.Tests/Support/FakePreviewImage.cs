// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Rendering.Composition;
using CMiX.Studio.Avalonia.Preview;

namespace CMiX.Studio.Avalonia.Tests.Support;

// An IPreviewImage with no Avalonia GPU objects. The test sets the interop and counts the calls.
public sealed class FakePreviewImage : IPreviewImage
{
    public CompositionDrawingSurface? Surface => null;

    public nint Handle { get; private set; }

    public int Width { get; private set; }

    public int Height { get; private set; }

    public byte[]? DeviceLuid { get; set; }

    public bool IsLost { get; set; }

    public bool HasCompositor { get; set; } = true;

    public bool ReadInteropResult { get; set; } = true;

    public bool ImportThrows { get; set; }

    // Runs in Update. A test holds the update on a task, or throws.
    public Func<Task>? OnUpdate { get; set; }

    public int ImportCount { get; private set; }

    public int UpdateCount { get; private set; }

    public int FreeCount { get; private set; }

    public void Attach(Compositor compositor)
    {
        HasCompositor = true;
    }

    public Task<bool> ReadInterop()
    {
        return Task.FromResult(ReadInteropResult);
    }

    // Keeps the handle before the import completes, as PreviewImage does.
    public Task Import(nint handle, uint width, uint height)
    {
        ImportCount++;
        FreeImage();
        Handle = handle;
        if (ImportThrows)
            return Task.FromException(new InvalidOperationException("test"));

        Width = (int)width;
        Height = (int)height;
        return Task.CompletedTask;
    }

    public async Task Update()
    {
        UpdateCount++;
        if (OnUpdate != null)
            await OnUpdate();
    }

    public void FreeImage()
    {
        Handle = 0;
        Width = 0;
        Height = 0;
    }

    public void Free()
    {
        FreeCount++;
        FreeImage();
        HasCompositor = false;
    }
}
