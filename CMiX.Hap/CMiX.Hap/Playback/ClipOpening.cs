// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using CMiX.Hap.Audio;
using CMiX.Hap.Codec;
using CMiX.Hap.Mov;

namespace CMiX.Hap.Playback;

// Opens a clip on a pool task: the file, the index, the HAP type and the frame layout, the audio format and the
// facts of the clip. A file that does not open gives the status Error and a message, never an exception.
// This is the one place that catches the MovFormatException of a file. MovReader keeps the error of an audio track
// that cannot be read, and the clip plays its video.
internal static class ClipOpening
{
    public static Task<ClipOpeningResult> Start(string path, FrameBufferStore frameBuffers, TimeProvider time) =>
        Task.Run(() => Open(path, frameBuffers, time));

    public static ClipOpeningResult Open(string path, FrameBufferStore frameBuffers, TimeProvider time)
    {
        if (string.IsNullOrWhiteSpace(path))
            return ClipOpeningResult.Failed("The path of the clip is empty.");
        if (Directory.Exists(path))
            return ClipOpeningResult.Failed($"The path is a folder, not a file: {path}.");
        ClipFile? file = null;
        ClipSession? session = null;
        try
        {
            file = ClipFile.OpenRead(path);
            var result = Read(file, Path.GetFileName(path), frameBuffers, time);
            session = result.Session;
            return result;
        }
        catch (FileNotFoundException)
        {
            return ClipOpeningResult.Failed($"The file does not exist: {path}");
        }
        catch (DirectoryNotFoundException)
        {
            return ClipOpeningResult.Failed($"The file does not exist: {path}");
        }
        catch (IOException exception)
        {
            return ClipOpeningResult.Failed($"The file cannot be read: {exception.Message}");
        }
        catch (UnauthorizedAccessException)
        {
            return ClipOpeningResult.Failed($"The player has no access to the file: {path}");
        }
        catch (MovFormatException exception)
        {
            return ClipOpeningResult.Failed($"The file is not a clip that the player can read: {exception.Message}");
        }
        finally
        {
            if (session == null)
                file?.Dispose();
        }
    }

    public static string ClipKeyOf(string fileName, long totalTicks) => $"{fileName}:{totalTicks}";

    private static ClipOpeningResult Read(ClipFile file, string fileName, FrameBufferStore frameBuffers, TimeProvider time)
    {
        var index = file.ReadIndex();
        var video = index.Video;
        var description = video.Description;
        if (!HapCodecTag.TryParse(description.CodecTag, out var type))
            return ClipOpeningResult.Failed($"The video codec {description.CodecTag} is not HAP.");
        if (description.Width <= 0 || description.Height <= 0)
            return ClipOpeningResult.Failed("The video track has no picture size.");
        if (description.Width > HapFrameLayout.MaxSize || description.Height > HapFrameLayout.MaxSize)
        {
            return ClipOpeningResult.Failed(
                $"The picture of {description.Width} x {description.Height} is larger than {HapFrameLayout.MaxSize} x {HapFrameLayout.MaxSize}.");
        }
        if (video.TimeTable.TotalTicks <= 0)
            return ClipOpeningResult.Failed("The video track has no duration.");
        var layout = LayoutOf(file, video, type);
        var audioMessage = AudioMessage(index, out var audio);
        var info = InfoOf(video, type, audio);
        var reader = ClipReader.Create(file, video.SampleTable, layout, ReadAheadRules.WindowSize, frameBuffers);
        var playhead = new Playhead(video.TimeTable, video.Timescale);
        var shownPlayhead = new Playhead(video.TimeTable, video.Timescale);
        var clipKey = ClipKeyOf(fileName, video.TimeTable.TotalTicks);
        var audioParts = AudioOf(file, index, audio, time);
        var loop = new ReaderLoop(reader, audioParts?.Reader);
        var session = new ClipSession(file, reader, loop, playhead, shownPlayhead, clipKey, info, audioParts);
        return new ClipOpeningResult(new ClipState(ClipStatus.Ready, audioMessage, info), session);
    }

    // The codec tag of Hap HDR does not tell signed from unsigned BC6H. The first frame tells it.
    private static HapFrameLayout LayoutOf(ClipFile file, MovTrack<VideoDescription> video, HapType type)
    {
        var width = video.Description.Width;
        var height = video.Description.Height;
        if (type == HapType.HapHdr && HasSignedHdrFrames(file, video.SampleTable))
            return HapFrameLayout.ForSignedHdr(width, height);
        return HapFrameLayout.For(type, width, height);
    }

    private static bool HasSignedHdrFrames(ClipFile file, SampleTable samples)
    {
        var range = samples.RangeOf(0);
        var sample = new byte[range.Length];
        if (!file.TryRead(range, sample))
            return false;
        if (!HapDecoder.TryReadTextureCode(sample, out var textureCode))
            return false;
        return textureCode == HapSectionType.TextureBC6HSigned;
    }

    // Gives the message for an audio track that does not play, and the PCM format of a track that plays.
    // A track with no sample does not play and gives no message.
    // The clip plays its video when the audio does not play.
    private static string AudioMessage(MovIndex index, out PcmFormat? format)
    {
        format = null;
        if (index.AudioError.Length > 0)
            return $"The audio track cannot be read: {index.AudioError} The clip plays without sound.";
        var track = index.Audio;
        if (track == null || track.SampleTable.SampleCount == 0)
            return string.Empty;
        if (!PcmFormat.TryFrom(track.Description, out format))
            return NoFormatMessage(track.Description.CodecTag);
        if (!format.HasPlayableSampleRate)
        {
            var rate = format.SampleRate;
            format = null;
            return $"The audio sample rate {rate} Hz is not from {PcmFormat.MinSampleRate} Hz to {PcmFormat.MaxSampleRate} Hz. The clip plays without sound.";
        }
        if (!track.EditList.PlaysMediaFromStart)
        {
            format = null;
            return "The audio track does not play from the start of its media. The clip plays without sound.";
        }
        return string.Empty;
    }

    private static string NoFormatMessage(string codecTag)
    {
        if (PcmFormat.IsPcmTag(codecTag))
        {
            return $"The audio codec {codecTag} is PCM in a format that the player does not play: it plays 1 to {PcmFormat.MaxChannelCount} channels of packed samples. The clip plays without sound.";
        }
        return $"The audio codec {codecTag} is not PCM. The clip plays without sound.";
    }

    private static ClipAudio? AudioOf(ClipFile file, MovIndex index, PcmFormat? format, TimeProvider time)
    {
        var track = index.Audio;
        if (track == null || format == null)
            return null;
        return ClipAudio.Create(
            file, track, format, ShiftPcmFramesOf(index, track, format), PcmFramesPerVideoFrameOf(index.Video, format), time);
    }

    // The audio frames of one video frame of the mean length, rounded up.
    private static long PcmFramesPerVideoFrameOf(MovTrack<VideoDescription> video, PcmFormat format)
    {
        var seconds = (double)video.TimeTable.TotalTicks / video.Timescale / video.TimeTable.SampleCount;
        return (long)Math.Ceiling(seconds * format.SampleRate);
    }

    // The empty first edits delay the tracks. The picture starts at frame 0, so the sound moves by the video delay
    // minus the audio delay. A file with no movie timescale gives no shift.
    private static double ShiftPcmFramesOf(MovIndex index, MovTrack<AudioDescription> track, PcmFormat format)
    {
        if (index.MovieTimescale <= 0)
            return 0;
        var delayTicks = index.Video.EditList.StartDelay - track.EditList.StartDelay;
        return (double)delayTicks * format.SampleRate / index.MovieTimescale;
    }

    private static ClipInfo InfoOf(MovTrack<VideoDescription> video, HapType type, PcmFormat? audio)
    {
        var frameCount = video.TimeTable.SampleCount;
        var seconds = (double)video.TimeTable.TotalTicks / video.Timescale;
        var width = video.Description.Width;
        var height = video.Description.Height;
        if (audio == null)
            return new ClipInfo(frameCount, frameCount / seconds, seconds, width, height, type, false, 0, 0);
        return new ClipInfo(
            frameCount, frameCount / seconds, seconds, width, height, type, true, audio.SampleRate, audio.ChannelCount);
    }
}
