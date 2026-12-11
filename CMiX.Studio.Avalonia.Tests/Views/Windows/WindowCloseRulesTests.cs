// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Headless.XUnit;
using CMiX.Core.Compositing;
using CMiX.Studio.Avalonia.Persistence;
using CMiX.Studio.Avalonia.Prompts;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Windows;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Windows
{
    // The main window closes at once without changes. With changes it closes only after the user discards them.
    public class WindowCloseRulesTests
    {
        private sealed record Scene(IServiceProvider Provider, WindowCloseRules Rules, FakeUnsavedChangesPrompt Prompt);

        private static Scene CreateSaved()
        {
            var provider = TestServiceProviderFactory.Create();
            provider.GetRequiredService<UnsavedChanges>().MarkSaved();
            return new Scene(provider, provider.GetRequiredService<WindowCloseRules>(), provider.GetRequiredService<FakeUnsavedChangesPrompt>());
        }

        private static Scene CreateWithChanges()
        {
            var scene = CreateSaved();
            scene.Provider.GetRequiredService<Project>().CompositionManager.AddItem(typeof(Composition));
            return scene;
        }

        [AvaloniaFact]
        public void ClosesNow_WithoutChanges_IsTrue()
        {
            var scene = CreateSaved();

            Assert.True(scene.Rules.ClosesNow());
        }

        [AvaloniaFact]
        public void ClosesNow_WithChanges_IsFalse()
        {
            var scene = CreateWithChanges();

            Assert.False(scene.Rules.ClosesNow());
        }

        [AvaloniaFact]
        public async Task AskToClose_DontSave_ClosesAndThenClosesNowWithoutAskingAgain()
        {
            var scene = CreateWithChanges();
            scene.Prompt.Answer = UnsavedChangesChoice.DontSave;

            Assert.True(await scene.Rules.AskToCloseAsync());
            Assert.True(scene.Rules.ClosesNow());
            Assert.Equal(1, scene.Prompt.TimesAsked);
        }

        [AvaloniaFact]
        public async Task AskToClose_Cancel_KeepsTheWindowOpen()
        {
            var scene = CreateWithChanges();
            scene.Prompt.Answer = UnsavedChangesChoice.Cancel;

            Assert.False(await scene.Rules.AskToCloseAsync());
            Assert.False(scene.Rules.ClosesNow());
        }

        [AvaloniaFact]
        public async Task AskToClose_WhileThePromptIsOpen_DoesNotAskAgain()
        {
            var scene = CreateWithChanges();
            scene.Prompt.HeldAnswer = new TaskCompletionSource<UnsavedChangesChoice>();
            var first = scene.Rules.AskToCloseAsync();

            Assert.False(scene.Rules.ClosesNow());
            Assert.False(await scene.Rules.AskToCloseAsync());

            scene.Prompt.HeldAnswer.SetResult(UnsavedChangesChoice.Cancel);
            Assert.False(await first);
            Assert.Equal(1, scene.Prompt.TimesAsked);
        }
    }
}
