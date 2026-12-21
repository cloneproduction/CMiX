# CMiX.Hap

CMiX.Hap is a library that plays HAP video clips with their audio. It reads MOV files, decodes HAP frames and PCM audio, and keeps the playhead in step with a shared clock. It has no vvvv type and no Stride reference.

## Build and test

Run `dotnet test CMiX.Hap/CMiX.Hap.slnx` from the root of CMiX. `CMiX.Hap.slnx` builds the player alone.

## Use in a patch

- Add `CMiX.Hap/CMiX.Hap.Nodes/CMiX.Hap.Nodes.csproj` to the dependencies of the patch as a project.
- The node is `HapPlayer` in the category `CMiX.Engine.Texturing.Sources`.
- The namespace of the node is the vvvv category. It differs from the folder on purpose.
- The shader is in `CMiX.Hap.Nodes/shaders`. `ShaderFolderRegistration` registers this folder.

## Play from an anchor

- The output `anchor` tells where the player plays: a frame at a time, the direction, the speed and the play mode.
  The transport pins always set it.
- Connect an anchor to the input `playFrom`, and the player shows the frames and plays the sound from that anchor.
  The player computes each frame from the anchor and the `time` pin, so two players that get one anchor and one time
  show one frame.
- The player ignores an anchor of another clip. The clip key is the file name and the length of the clip.

## Threads

| Thread | Types that run on it | What it does |
|---|---|---|
| Main thread (the update of the node) | `ClipPlayer`, `Playhead`, `ShownFrame`, `HapPlayerNode`, `HapTexture`, `HapToRgba` | Takes the opened clip, moves the playhead, chooses the shown frame, asks the reader for frames, publishes the clock position for the audio, uploads the frame. |
| Reader thread, one for each open clip | `ReaderLoop`, `ClipReader`, `ClipAudioReader`, `HapDecoder`, `PcmDecoder` | Reads and decodes the wanted video frames into the `FrameWindow` and the wanted PCM blocks into the `PcmRing`. |
| Audio thread of the audio engine | `ClipAudioSource`, `RendererSwitch`, `AudioRenderer`, `RingBlockCache`, `GainRamp` | Fills each audio buffer from the `PcmRing` at the clock position. |
| Pool tasks | `ClipOpening`, `ClipSession.Dispose`, the chunks of `HapDecoder.TryDecodeParallel` | Open a clip, close a clip, decode the chunks of one frame. |

The rules:

- The main thread does not wait for another thread. `ClipPlayer.Dispose` is the exception: it waits until the reader thread ends and the file is closed.
- A thread gives a value to another thread as one immutable record with one volatile write: `ClipState`, `ReaderRequest`, `ReaderReport`, `AudioTarget`.
- `FramePool` and `FrameWindow` share one lock. The reader thread and the main thread hold it for a short time only.
- `PcmRing` has one writer (the reader thread) and one reader (the audio thread), and no lock. A slot has a version, and the audio thread drops a copy when the version moved.
- `AudioRenderer.Read` takes no lock, allocates nothing and reads no file.
- A closed clip ends on a pool task in this order: the reader thread ends, the frame buffers go to the `FrameBufferStore` of the player, the file closes.

## Words

- A frame is a video frame. A PCM frame is one audio sample for each channel. In the folder `Audio`, the short word frame is a PCM frame.
- A sample is a sample of the MOV file in the folder `Mov`: one video frame or one PCM frame. In the folder `Audio`, a sample is one PCM value of one channel.
- A block is a block of the `PcmRing`: 1024 PCM frames. A texture block is the 4 x 4 pixels of a BC texture.
- A chunk is a chunk of the MOV file in the folder `Mov`. A `HapChunk` is one part of a chunked HAP frame.

License: see [LICENSE](../LICENSE), [COPYING](../COPYING) and [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
