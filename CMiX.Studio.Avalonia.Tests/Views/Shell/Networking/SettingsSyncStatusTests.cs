// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using CMiX.Foundation.Networking;
using CMiX.Foundation.Networking.Sync.Status;
using CMiX.Foundation.Networking.Sync.Store;
using CMiX.Studio.Avalonia.Shell.Networking;
using CMiX.Studio.Avalonia.Tests.Support;
using CMiX.Studio.Avalonia.Views.Shell.Networking;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CMiX.Studio.Avalonia.Tests.Views.Shell.Networking;

public class SettingsSyncStatusTests
{
    // The detail of another error is technical and stays as it is, also when it holds a | or is a word of CMiX.
    [AvaloniaTheory]
    [InlineData(SyncPhaseText.OlderStoreOfWriter, SyncPhaseText.OlderStoreOfWriter, "Redis 中的数据来自旧版 CMiX。\"发送到渲染引擎\"会用当前打开的项目替换它。")]
    [InlineData(SyncPhaseText.ShowWithoutStore, SyncPhaseText.ShowWithoutStore, "Redis 为空，但渲染引擎仍在播放演出。\"发送到渲染引擎\"会用当前打开的项目替换演出。")]
    [InlineData(StoreBehindException.Text, StoreBehindException.Text, "Redis 中的数据较旧。")]
    [InlineData("No connection to 10.0.0.1:6379", "Sync error: No connection to 10.0.0.1:6379", "同步出错：No connection to 10.0.0.1:6379")]
    [InlineData("Timeout | inst: 0 | mgr: 10", "Sync error: Timeout | inst: 0 | mgr: 10", "同步出错：Timeout | inst: 0 | mgr: 10")]
    [InlineData("Blur", "Sync error: Blur", "同步出错：Blur")]
    public void PeerError_LanguageChangedTwoTimes_TranslatesTheSentenceAndKeepsTheDetail(string message, string english, string chinese)
    {
        var provider = TestServiceProviderFactory.Create();
        using var peer = provider.GetRequiredService<SyncPeer>();
        var view = new SettingsSyncStatus { DataContext = provider.GetRequiredService<SyncSetup>() };
        var window = new Window { Content = view, Width = 400, Height = 600 };
        window.Show();
        peer.ErrorMessage = message;
        TestServiceProviderFactory.Pump();
        var error = view.GetVisualDescendants().OfType<TextBlock>().Single(text => text.Name == "peerErrorText");

        for (var i = 0; i < 2; i++)
            LanguageScope.ChangeTwoTimes(() => Assert.Equal(chinese, error.Text), () => Assert.Equal(english, error.Text));

        peer.ErrorMessage = string.Empty;
        TestServiceProviderFactory.Pump();
        Assert.False(error.IsVisible);

        window.Close();
    }
}
