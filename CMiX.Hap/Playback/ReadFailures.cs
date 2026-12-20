// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Playback;

// The frames or the blocks that a reader failed to read. The reader skips them until they leave the wanted ones
// or the generation changes.
internal sealed class ReadFailures
{
    private readonly List<long> failed;
    private long generation;

    public ReadFailures(int capacity)
    {
        failed = new List<long>(capacity);
    }

    public bool Contains(long index) => failed.Contains(index);

    public void Add(long index) => failed.Add(index);

    // Forgets the failures that are not wanted any more, and all of them at a new generation.
    public void Keep(ReadOnlySpan<long> wanted, long wantedGeneration)
    {
        if (wantedGeneration != generation)
        {
            failed.Clear();
            generation = wantedGeneration;
            return;
        }
        for (var index = failed.Count - 1; index >= 0; index--)
        {
            if (!wanted.Contains(failed[index]))
                failed.RemoveAt(index);
        }
    }
}
