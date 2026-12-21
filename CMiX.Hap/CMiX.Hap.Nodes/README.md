# CMiX.Hap.Nodes

CMiX.Hap.Nodes holds the vvvv nodes of the HAP player. The nodes are in the category `CMiX.Engine.Texturing.Sources`.

## Use the nodes in vvvv

1. The project uses VL.Core and VL.Stride.Runtime 2026.8.0-0497-g7911ce04b2, the version of the vvvv that runs
   and exports CMiX. VL.Stride.Runtime must be that version: with another version, an export loads two copies of
   its assets and the asset compiler fails. Change it when CMiX moves to a newer vvvv.
2. Put the patch in a folder outside the project folders.
3. Add `CMiX.Hap.Nodes.csproj` to the dependencies of the patch as a file.
   vvvv builds the project and its reference `CMiX.Hap`.
4. Open the node browser and find `HapPlayer` in `CMiX.Engine.Texturing.Sources`.

## Pins

- `Audio` gives the PCM audio of the clip as an `IAudioSource` of VL.Core. The project does not reference VL.Audio.
  Connect the pin to an audio output of the patch.

## Choose the player

`IsHap` in `CMiX.Engine.Texturing.Sources.HapFile` gives true for a MOV file with a HAP video track. It reads only the
index of the file. Any other file gives false: play it with the VideoPlayer of VL.Video.

## Rules of the project

- `StrideAssemblyProcessor` stays false. Without it, vvvv stops with a `TypeInitializationException`.
- The node runs the shader `shaders/HapToRgba.sdsl`. `ShaderFolderRegistration` registers this folder at the start,
  so VL.Stride finds the shader from a patch in any folder.
- Do not write the `.vl` file by hand.
