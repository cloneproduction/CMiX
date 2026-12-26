// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

namespace CMiX.Core.Tests.Support;

// The expected render list of each file of StackCasesProject, in the text of RenderStepText.
internal static class StackCasesSteps
{
    public static IReadOnlyDictionary<string, string> Files { get; } = new Dictionary<string, string>
    {
        [StackCasesProject.StackCasesFile] =
            """
            Output 1
            Texture Gradient          -> 0
            Blend   C9 B              -> 1    Source -1, ItemIds [Gradient], Targets [0]
            Picture C9 B, target 1, output 1

            Texture Gradient          -> 2
            Blend   C9 A              -> 3    Source -1, ItemIds [Gradient], Targets [2]
            Picture C9 A, target 3, output 1

            Scene   T9 Gradient       -> 4
            Scene   T9 Add            -> 5
            Blend   T9                -> 6    Source -1, ItemIds [T9 Gradient, T9 Add], Targets [4, 5]
            Picture T9, target 6, output 1

            Scene   C8 X              -> 7
            Blend   C8 B              -> 8    Source -1, ItemIds [C8 X], Targets [7]
            Blend   C8 A              -> 9    Source -1, ItemIds [C8 B], Targets [8]
            Picture C8 A, target 9, output 1

            Scene   T8 Rectangle      -> 10
            Blend   T8                -> 11    Source -1, ItemIds [T8 Rectangle], Targets [10]
            Picture T8, target 11, output 1

            Texture Checker Board.015 -> 12
            Blend   (run)             -> 13    Source -1, ItemIds [Checker Board.015], Targets [12]
            Filter  [Mosaic.010]      -> 14    Source 13
            Texture Rectangle.016     -> 15
            Blend   C7b               -> 16    Source 14, ItemIds [Rectangle.016], Targets [15]
            Picture C7b, target 16, output 1

            Scene   T7b CheckerBoard  -> 17
            Scene   T7b Mask          -> 18
            Blend   T7b               -> 19    Source -1, ItemIds [T7b CheckerBoard, T7b Mask], Targets [17, 18]
            Picture T7b, target 19, output 1

            Texture Checker Board.013 -> 20
            Blend   (run)             -> 21    Source -1, ItemIds [Checker Board.013], Targets [20]
            Filter  [Mosaic.008]      -> 22    Source 21
            Texture Rectangle.014     -> 23
            Blend   C7                -> 24    Source 22, ItemIds [Rectangle.014], Targets [23]
            Picture C7, target 24, output 1

            Scene   T7 CheckerBoard   -> 25
            Scene   T7 Mask           -> 26
            Blend   T7                -> 27    Source -1, ItemIds [T7 CheckerBoard, T7 Mask], Targets [25, 26]
            Picture T7, target 27, output 1

            Scene   C6 Scene          -> 28
            Texture Checker Board.011 -> 29
            Blend   C6                -> 30    Source -1, ItemIds [C6 Scene, Checker Board.011], Targets [28, 29]
            Picture C6, target 30, output 1

            Scene   T6 Rectangle      -> 31
            Scene   T6 CheckerBoard   -> 32
            Blend   T6                -> 33    Source -1, ItemIds [T6 Rectangle, T6 CheckerBoard], Targets [31, 32]
            Picture T6, target 33, output 1

            Texture Checker Board.009 -> 34
            Blend   (run)             -> 35    Source -1, ItemIds [Checker Board.009], Targets [34]
            Filter  [Blur.003]        -> 36    Source 35
            Texture Rectangle.010     -> 37
            Blend   C3 A              -> 38    Source -1, ItemIds [C3 B, Rectangle.010], Targets [36, 37]
            Picture C3 A, target 38, output 1

            Scene   T3 CheckerBoard   -> 39
            Scene   T3 Rectangle      -> 40
            Blend   T3                -> 41    Source -1, ItemIds [T3 CheckerBoard, T3 Rectangle], Targets [39, 40]
            Picture T3, target 41, output 1

            Texture Solid Color.003   -> 42
            Texture Rectangle.008     -> 43
            Blend   C2                -> 44    Source -1, ItemIds [Solid Color.003, Rectangle.008], Targets [42, 43]
            Picture C2, target 44, output 1

            Scene   T2 SolidColor     -> 45
            Scene   T2 Rectangle      -> 46
            Blend   T2                -> 47    Source -1, ItemIds [T2 SolidColor, T2 Rectangle], Targets [45, 46]
            Picture T2, target 47, output 1

            Texture Checker Board.007 -> 48
            Texture Rectangle.006     -> 49
            Blend   (run)             -> 50    Source -1, ItemIds [Checker Board.007, Rectangle.006], Targets [48, 49]
            Filter  [Mosaic.004]      -> 51    Source 50
            Picture C1b, target 51, output 1

            Scene   T1b CheckerBoard  -> 52
            Scene   T1b Rectangle     -> 53
            Blend   T1b               -> 54    Source -1, ItemIds [T1b CheckerBoard, T1b Rectangle], Targets [52, 53]
            Filter  [Mosaic.003]      -> 55    Source 54
            Picture T1b, target 55, output 1

            Texture Checker Board.005 -> 56
            Blend   (run)             -> 57    Source -1, ItemIds [Checker Board.005], Targets [56]
            Filter  [Mosaic.002]      -> 58    Source 57
            Texture Rectangle.004     -> 59
            Blend   C1                -> 60    Source 58, ItemIds [Rectangle.004], Targets [59]
            Picture C1, target 60, output 1

            Scene   T1 CheckerBoard   -> 61
            Scene   T1 Rectangle      -> 62
            Blend   T1                -> 63    Source -1, ItemIds [T1 CheckerBoard, T1 Rectangle], Targets [61, 62]
            Picture T1, target 63, output 1

            Scene   C0c Entity        -> 64
            Scene   C0c Mosaic        -> 65
            Scene   C0c Mask          -> 66
            Blend   C0c               -> 67    Source -1, ItemIds [C0c Entity, C0c Mosaic, C0c Mask], Targets [64, 65, 66]
            Picture C0c, target 67, output 1

            Scene   C0b S Scene       -> 68
            Blend   C0b S             -> 69    Source -1, ItemIds [C0b S Scene], Targets [68]
            Picture C0b S, target 69, output 1

            Scene   C0b R Scene       -> 70
            Blend   C0b R             -> 71    Source -1, ItemIds [C0b R Scene], Targets [70]
            Picture C0b R, target 71, output 1

            Scene   C0b P Scene       -> 74
            Blend   C0b P             -> 75    Source -1, ItemIds [C0b P Scene], Targets [74]
            Picture C0b P, target 75, output 1

            Scene   C0a Scene B       -> 76
            Scene   C0a Scene A       -> 77
            Blend   C0a               -> 78    Source -1, ItemIds [C0a Scene B, C0a Scene A], Targets [76, 77]
            Filter  [Blur]            -> 79    Source 78
            Picture C0a, target 79, output 1

            Output 2
            Scene   C0b Q Scene -> 72
            Blend   C0b Q       -> 73    Source -1, ItemIds [C0b Q Scene], Targets [72]
            Picture C0b Q, target 73, output 2
            """,
        [StackCasesProject.RootFilterFile] =
            """
            Output 1
            Texture C4 CheckerBoard  -> 1
            Blend   (hidden)         -> 4    Source -1, ItemIds [C4 CheckerBoard], Targets [1]
            Filter  [C4 Mosaic]      -> 5    Source 4
            Picture (hidden), target 5, output 1

            Scene   T4a CheckerBoard -> 9
            Blend   T4a              -> 10    Source -1, ItemIds [T4a CheckerBoard], Targets [9]
            Filter  [Mosaic]         -> 11    Source 10
            Picture T4a, target 11, output 1

            Output 2
            Texture C4 Rectangle  -> 0
            Blend   (hidden)      -> 2    Source -1, ItemIds [C4 Rectangle], Targets [0]
            Filter  [C4 Mosaic]   -> 3    Source 2
            Picture (hidden), target 3, output 2

            Scene   T4b Rectangle -> 6
            Blend   T4b           -> 7    Source -1, ItemIds [T4b Rectangle], Targets [6]
            Filter  [Mosaic.001]  -> 8    Source 7
            Picture T4b, target 8, output 2
            """,
        [StackCasesProject.RootFilterHiddenFile] =
            """
            Output 1
            Texture C4 CheckerBoard  -> 1
            Picture C4 CheckerBoard, target 1, output 1

            Scene   T4a CheckerBoard -> 4
            Blend   T4a              -> 5    Source -1, ItemIds [T4a CheckerBoard], Targets [4]
            Picture T4a, target 5, output 1

            Output 2
            Texture C4 Rectangle  -> 0
            Picture C4 Rectangle, target 0, output 2

            Scene   T4b Rectangle -> 2
            Blend   T4b           -> 3    Source -1, ItemIds [T4b Rectangle], Targets [2]
            Picture T4b, target 3, output 2
            """,
        [StackCasesProject.EchoFile] =
            """
            Output 1
            Texture Rectangle -> 3
            Blend   (run)     -> 4    Source -1, ItemIds [Rectangle], Targets [3]
            Filter  [Echo]    -> 5    Source 4
            Picture E1, target 5, output 1

            Output 2
            Texture Rectangle.001 -> 0
            Blend   (run)         -> 1    Source -1, ItemIds [Rectangle.001], Targets [0]
            Filter  [Echo.001]    -> 2    Source 1
            Picture E2, target 2, output 2
            """,
        [StackCasesProject.TwoRootFiltersFile] =
            """
            Output 1
            Texture C4c CheckerBoard -> 0
            Blend   (hidden)         -> 1    Source -1, ItemIds [C4c CheckerBoard], Targets [0]
            Filter  [C4c Mosaic]     -> 2    Source 1
            Texture C4c Rectangle    -> 3
            Blend   (hidden)         -> 4    Source -1, ItemIds [00000000-0000-0000-0000-000000000000, C4c Rectangle], Targets [2, 3]
            Filter  [C4c Blur]       -> 5    Source 4
            Picture (hidden), target 5, output 1

            Scene   T4c CheckerBoard -> 6
            Scene   T4c Rectangle    -> 7
            Blend   T4c              -> 8    Source -1, ItemIds [T4c CheckerBoard, T4c Rectangle], Targets [6, 7]
            Filter  [Blur]           -> 9    Source 8
            Picture T4c, target 9, output 1
            """,

        [StackCasesProject.OutputRampFile] =
            """
            Output 1
            Scene   C0d Scene -> 0
            Blend   C0d       -> 1    Source -1, ItemIds [C0d Scene], Targets [0]
            Picture C0d, target 1, output 1
            """,
    };
}
