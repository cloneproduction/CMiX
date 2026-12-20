// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Hap.Tests.Support;

// The bytes of a clip as a slow disk gives them: after Block, a read waits until Release.
internal sealed class BlockingStream : MemoryStream
{
    private readonly ManualResetEventSlim gate = new(true);
    private volatile bool reading;
    private volatile bool closed;
    private volatile bool closedDuringARead;

    public BlockingStream(byte[] bytes)
        : base(bytes, writable: false)
    {
    }

    // True while a read waits for Release.
    public bool IsReading => reading;

    public bool IsClosed => closed;

    public bool ClosedDuringARead => closedDuringARead;

    public void Block() => gate.Reset();

    public void Release() => gate.Set();

    public override int Read(Span<byte> buffer)
    {
        reading = true;
        gate.Wait();
        reading = false;
        return base.Read(buffer);
    }

    protected override void Dispose(bool disposing)
    {
        closedDuringARead = reading;
        closed = true;
        base.Dispose(disposing);
    }
}
