// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// A folder under the test output for the files of one test. Dispose removes it, and waits for a file that a
// pool task still closes.
internal sealed class TempFolder : IDisposable
{
    private TempFolder(string path)
    {
        Path = path;
    }

    public string Path { get; }

    public static TempFolder Create()
    {
        var path = System.IO.Path.Combine(AppContext.BaseDirectory, "temp-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return new TempFolder(path);
    }

    public string PathOf(string fileName) => System.IO.Path.Combine(Path, fileName);

    public string CopyOf(string fixtureName)
    {
        var path = PathOf(fixtureName + ".mov");
        File.Copy(Fixtures.ClipPath(fixtureName), path);
        return path;
    }

    // A copy of the first length bytes of the fixture.
    public string CutCopyOf(string fixtureName, long length)
    {
        var bytes = File.ReadAllBytes(Fixtures.ClipPath(fixtureName));
        return Write(fixtureName + "-cut.mov", bytes[..(int)length]);
    }

    public string Write(string fileName, byte[] bytes)
    {
        var path = PathOf(fileName);
        File.WriteAllBytes(path, bytes);
        return path;
    }

    // Gives true when the file is gone after the call.
    public static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        Polling.Until(TryDeleteFolder, "the temp folder is removed");
    }

    private bool TryDeleteFolder()
    {
        try
        {
            Directory.Delete(Path, true);
            return true;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
