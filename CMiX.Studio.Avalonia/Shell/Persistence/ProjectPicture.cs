// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Threading.Tasks;
using CMiX.Core.Persistence;
using CMiX.Studio.Avalonia.Preview;

namespace CMiX.Studio.Avalonia.Shell.Persistence;

// The last picture of the open project. It is not in the project: no message and no unsaved change. Use it on the UI thread.
public sealed class ProjectPicture
{
    private readonly IOutputPicture _output;

    // A new task here makes the older takes and reads void.
    private Task<byte[]?> _last = CreateEmpty();

    public ProjectPicture(IOutputPicture output)
    {
        _output = output;
    }

    // A new picture, else the last one. Null when the project has none.
    public async Task<byte[]?> TakeAsync()
    {
        var last = _last;
        var picture = await _output.TakeAsync();
        if (picture is null)
            return await last;

        if (_last == last)
            _last = Task.FromResult<byte[]?>(picture);
        return picture;
    }

    // Keeps the picture of the file. A save that starts during the read waits for it.
    public async Task ReadFromAsync(string path)
    {
        _last = Task.Run(() => ReadOrNull(path));
        await _last;
    }

    public void Clear() => _last = CreateEmpty();

    private static byte[]? ReadOrNull(string path)
    {
        try
        {
            return ProjectArchive.ReadPicture(path);
        }
        catch
        {
            // A picture that cannot be read must never stop the open of the project.
            return null;
        }
    }

    // Task.FromResult gives the same task for each null, and a Clear needs a new one.
    private static Task<byte[]?> CreateEmpty()
    {
        var source = new TaskCompletionSource<byte[]?>();
        source.SetResult(null);
        return source.Task;
    }
}
