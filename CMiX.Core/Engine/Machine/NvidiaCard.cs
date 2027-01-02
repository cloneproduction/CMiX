// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Runtime.InteropServices;

namespace CMiX.Core.Engine.Machine;

// Reads the first NVIDIA card with nvml.dll, which comes with the driver.
internal sealed class NvidiaCard : IGraphicsCard
{
    private const string Library = "nvml.dll";

    private bool _isOpen;
    private IntPtr _device;

    public GraphicsCardNumbers Read()
    {
        Open();
        Check(nvmlDeviceGetUtilizationRates(_device, out var utilization), nameof(nvmlDeviceGetUtilizationRates));
        Check(nvmlDeviceGetMemoryInfo(_device, out var memory), nameof(nvmlDeviceGetMemoryInfo));
        return new GraphicsCardNumbers(utilization.Gpu, (long)memory.Used, (long)memory.Total);
    }

    private void Open()
    {
        if (_isOpen)
            return;

        Check(nvmlInit_v2(), nameof(nvmlInit_v2));
        // Set before the next call, so a failure of that call still closes the driver.
        _isOpen = true;
        Check(nvmlDeviceGetHandleByIndex_v2(0, out _device), nameof(nvmlDeviceGetHandleByIndex_v2));
    }

    public void Free()
    {
        if (!_isOpen)
            return;

        _isOpen = false;
        _device = IntPtr.Zero;
        Check(nvmlShutdown(), nameof(nvmlShutdown));
    }

    private static void Check(int error, string call)
    {
        if (error != 0)
            throw new InvalidOperationException($"{call} gave the error {error}.");
    }

    [DllImport(Library)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlInit_v2();

    [DllImport(Library)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);

    [DllImport(Library)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Utilization utilization);

    [DllImport(Library)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out MemoryInfo memory);

    [DllImport(Library)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int nvmlShutdown();

    // Mirrors the native nvmlUtilization_t. In percent.
    [StructLayout(LayoutKind.Sequential)]
    private struct Utilization
    {
        public uint Gpu;
        public uint Memory;
    }

    // Mirrors the native nvmlMemory_t. In bytes.
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryInfo
    {
        public ulong Total;
        public ulong Free;
        public ulong Used;
    }
}
