// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;

namespace CMiX.Hap.Playback;

// The reader thread of one clip. It steps the clip reader and the audio reader with the last request of the main
// thread, and waits for the signal of a new request when the window and the ring hold every wanted frame.
// The main thread and the reader thread share only immutable records, each published with one volatile write.
internal sealed class ReaderLoop : IDisposable
{
    private readonly ClipReader reader;
    private readonly ClipAudioReader? audio;
    private readonly AutoResetEvent signal;
    private Thread? thread;
    private ReaderRequest? request;
    private ReaderReport report;
    private volatile bool stopping;

    public ReaderLoop(ClipReader reader)
        : this(reader, null)
    {
    }

    public ReaderLoop(ClipReader reader, ClipAudioReader? audio)
    {
        this.reader = reader;
        this.audio = audio;
        signal = new AutoResetEvent(false);
        report = ReaderReport.Empty();
    }

    public ReaderReport Report => Volatile.Read(ref report);

    public bool IsRunning => thread?.IsAlive == true;

    public void Start()
    {
        if (thread != null)
            throw new InvalidOperationException("The reader loop runs already.");
        thread = new Thread(Run) { IsBackground = true, Name = "CMiX.Hap reader" };
        thread.Start();
    }

    // Publishes the request and wakes the reader thread.
    public void Request(ReaderRequest wanted)
    {
        Volatile.Write(ref request, wanted);
        signal.Set();
    }

    // Stops the reader thread and waits until it ends. A loop that did not start stops at once.
    public void Stop()
    {
        stopping = true;
        if (thread == null)
            return;
        signal.Set();
        thread.Join();
    }

    public void Dispose()
    {
        Stop();
        signal.Dispose();
    }

    private void Run()
    {
        try
        {
            while (!stopping)
            {
                var wanted = Volatile.Read(ref request);
                if (wanted == null || !Step(wanted))
                    signal.WaitOne();
            }
        }
        catch (Exception exception)
        {
            var message = $"The reader of the clip stopped: {exception.Message}";
            Volatile.Write(ref report, report with { ErrorMessage = message });
        }
    }

    private bool Step(ReaderRequest wanted)
    {
        var video = StepVideo(wanted);
        var sound = audio != null && audio.Step(wanted.AudioFrame, wanted.Direction, wanted.Mode, wanted.Generation);
        return video || sound;
    }

    private bool StepVideo(ReaderRequest wanted)
    {
        var start = Stopwatch.GetTimestamp();
        if (!reader.Step(wanted.Frame, wanted.Direction, wanted.Step, wanted.Mode, wanted.Generation))
            return false;
        var milliseconds = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        var next = new ReaderReport(reader.DecodedCount, reader.FailureCount, milliseconds, reader.LastFailure, string.Empty);
        Volatile.Write(ref report, next);
        return true;
    }
}
