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
            Output -1
            Texture Rectangle.019 -> 3
            Blend   (run)         -> 4    Source -1, ItemIds [Rectangle.019], Targets [3]
            Filter  [Echo]        -> 5    Source 4

            Output -2
            Texture Checker Board.009 -> 8
            Blend   (run)             -> 9    Source -1, ItemIds [Checker Board.009], Targets [8]
            Filter  [Blur.003]        -> 10    Source 9

            Output 1
            Texture Rectangle.019     -> 0
            Blend   (run)             -> 1    Source -1, ItemIds [Rectangle.019], Targets [0]
            Filter  [Echo]            -> 2    Source 1
            Scene   C10 S             -> 6
            Blend   C10               -> 7    Source -1, ItemIds [C10 W, C10 S], Targets [2, 6]
            Picture C10, target 7, output 1

            Scene   C5 Scene          -> 11
            Blend   C5                -> 12    Source -1, ItemIds [C5 Scene], Targets [11]
            Picture C5, target 12, output 1

            Texture Gradient          -> 13
            Blend   C9 B              -> 14    Source -1, ItemIds [Gradient], Targets [13]
            Picture C9 B, target 14, output 1

            Texture Gradient          -> 15
            Blend   C9 A              -> 16    Source -1, ItemIds [Gradient], Targets [15]
            Picture C9 A, target 16, output 1

            Scene   T9 Gradient       -> 17
            Scene   T9 Add            -> 18
            Blend   T9                -> 19    Source -1, ItemIds [T9 Gradient, T9 Add], Targets [17, 18]
            Picture T9, target 19, output 1

            Scene   C8 X              -> 20
            Blend   C8 B              -> 21    Source -1, ItemIds [C8 X], Targets [20]
            Blend   C8 A              -> 22    Source -1, ItemIds [C8 B], Targets [21]
            Picture C8 A, target 22, output 1

            Scene   T8 Rectangle      -> 23
            Blend   T8                -> 24    Source -1, ItemIds [T8 Rectangle], Targets [23]
            Picture T8, target 24, output 1

            Texture Checker Board.015 -> 25
            Blend   (run)             -> 26    Source -1, ItemIds [Checker Board.015], Targets [25]
            Filter  [Mosaic.010]      -> 27    Source 26
            Texture Rectangle.016     -> 28
            Blend   C7b               -> 29    Source 27, ItemIds [Rectangle.016], Targets [28]
            Picture C7b, target 29, output 1

            Scene   T7b CheckerBoard  -> 30
            Scene   T7b Mask          -> 31
            Blend   T7b               -> 32    Source -1, ItemIds [T7b CheckerBoard, T7b Mask], Targets [30, 31]
            Picture T7b, target 32, output 1

            Texture Checker Board.013 -> 33
            Blend   (run)             -> 34    Source -1, ItemIds [Checker Board.013], Targets [33]
            Filter  [Mosaic.008]      -> 35    Source 34
            Texture Rectangle.014     -> 36
            Blend   C7                -> 37    Source 35, ItemIds [Rectangle.014], Targets [36]
            Picture C7, target 37, output 1

            Scene   T7 CheckerBoard   -> 38
            Scene   T7 Mask           -> 39
            Blend   T7                -> 40    Source -1, ItemIds [T7 CheckerBoard, T7 Mask], Targets [38, 39]
            Picture T7, target 40, output 1

            Scene   C6 Scene          -> 41
            Texture Checker Board.011 -> 42
            Blend   C6                -> 43    Source -1, ItemIds [C6 Scene, Checker Board.011], Targets [41, 42]
            Picture C6, target 43, output 1

            Scene   T6 Rectangle      -> 44
            Scene   T6 CheckerBoard   -> 45
            Blend   T6                -> 46    Source -1, ItemIds [T6 Rectangle, T6 CheckerBoard], Targets [44, 45]
            Picture T6, target 46, output 1

            Texture Checker Board.009 -> 47
            Blend   (run)             -> 48    Source -1, ItemIds [Checker Board.009], Targets [47]
            Filter  [Blur.003]        -> 49    Source 48
            Texture Rectangle.010     -> 50
            Blend   C3 A              -> 51    Source -1, ItemIds [C3 B, Rectangle.010], Targets [49, 50]
            Picture C3 A, target 51, output 1

            Scene   T3 CheckerBoard   -> 52
            Scene   T3 Rectangle      -> 53
            Blend   T3                -> 54    Source -1, ItemIds [T3 CheckerBoard, T3 Rectangle], Targets [52, 53]
            Picture T3, target 54, output 1

            Texture Solid Color.003   -> 55
            Texture Rectangle.008     -> 56
            Blend   C2                -> 57    Source -1, ItemIds [Solid Color.003, Rectangle.008], Targets [55, 56]
            Picture C2, target 57, output 1

            Scene   T2 SolidColor     -> 58
            Scene   T2 Rectangle      -> 59
            Blend   T2                -> 60    Source -1, ItemIds [T2 SolidColor, T2 Rectangle], Targets [58, 59]
            Picture T2, target 60, output 1

            Texture Checker Board.007 -> 61
            Texture Rectangle.006     -> 62
            Blend   (run)             -> 63    Source -1, ItemIds [Checker Board.007, Rectangle.006], Targets [61, 62]
            Filter  [Mosaic.004]      -> 64    Source 63
            Picture C1b, target 64, output 1

            Scene   T1b CheckerBoard  -> 65
            Scene   T1b Rectangle     -> 66
            Blend   T1b               -> 67    Source -1, ItemIds [T1b CheckerBoard, T1b Rectangle], Targets [65, 66]
            Filter  [Mosaic.003]      -> 68    Source 67
            Picture T1b, target 68, output 1

            Texture Checker Board.005 -> 69
            Blend   (run)             -> 70    Source -1, ItemIds [Checker Board.005], Targets [69]
            Filter  [Mosaic.002]      -> 71    Source 70
            Texture Rectangle.004     -> 72
            Blend   C1                -> 73    Source 71, ItemIds [Rectangle.004], Targets [72]
            Picture C1, target 73, output 1

            Scene   T1 CheckerBoard   -> 74
            Scene   T1 Rectangle      -> 75
            Blend   T1                -> 76    Source -1, ItemIds [T1 CheckerBoard, T1 Rectangle], Targets [74, 75]
            Picture T1, target 76, output 1

            Scene   C0c Entity        -> 77
            Scene   C0c Mosaic        -> 78
            Scene   C0c Mask          -> 79
            Blend   C0c               -> 80    Source -1, ItemIds [C0c Entity, C0c Mosaic, C0c Mask], Targets [77, 78, 79]
            Picture C0c, target 80, output 1

            Scene   C0b S Scene       -> 81
            Blend   C0b S             -> 82    Source -1, ItemIds [C0b S Scene], Targets [81]
            Picture C0b S, target 82, output 1

            Scene   C0b R Scene       -> 83
            Blend   C0b R             -> 84    Source -1, ItemIds [C0b R Scene], Targets [83]
            Picture C0b R, target 84, output 1

            Scene   C0b P Scene       -> 87
            Blend   C0b P             -> 88    Source -1, ItemIds [C0b P Scene], Targets [87]
            Picture C0b P, target 88, output 1

            Scene   C0a Scene B       -> 89
            Scene   C0a Scene A       -> 90
            Blend   C0a               -> 91    Source -1, ItemIds [C0a Scene B, C0a Scene A], Targets [89, 90]
            Filter  [Blur]            -> 92    Source 91
            Picture C0a, target 92, output 1

            Output 2
            Scene   C0b Q Scene -> 85
            Blend   C0b Q       -> 86    Source -1, ItemIds [C0b Q Scene], Targets [85]
            Picture C0b Q, target 86, output 2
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
