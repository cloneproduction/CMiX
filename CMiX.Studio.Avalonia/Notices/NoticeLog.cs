// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System;
using System.Collections.ObjectModel;
using System.Threading;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace CMiX.Studio.Avalonia.Notices
{
    // Keeps the notices of the session, the newest first. A caller on any thread can add; the add runs on the UI thread.
    public sealed partial class NoticeLog : ObservableObject
    {
        public const int Limit = 200;

        public static readonly TimeSpan LatestDuration = TimeSpan.FromSeconds(5);

        private readonly TimeProvider time;
        private readonly ObservableCollection<Notice> notices = new();
        private ITimer? latestTimer;
        private int latestVersion;

        // The notice that the footer shows. An Info or a Warning goes away after LatestDuration. An Error stays.
        [ObservableProperty]
        private Notice? latest;

        public NoticeLog(TimeProvider time)
        {
            this.time = time;
            Notices = new ReadOnlyObservableCollection<Notice>(notices);
        }

        public ReadOnlyObservableCollection<Notice> Notices { get; }

        public void Info(string text) => Add(NoticeLevel.Info, text);

        public void Warning(string text) => Add(NoticeLevel.Warning, text);

        public void Error(string text) => Add(NoticeLevel.Error, text);

        // The user opened the log: the footer shows nothing.
        public void ClearLatest() => RunOnUiThread(ClearLatestOnUiThread);

        [RelayCommand]
        public void Clear() => RunOnUiThread(() =>
        {
            notices.Clear();
            ClearLatestOnUiThread();
        });

        private void Add(NoticeLevel level, string text) => RunOnUiThread(() => AddOnUiThread(level, text));

        private void AddOnUiThread(NoticeLevel level, string text)
        {
            var notice = RepeatOfNewest(level, text);
            if (notice is not null)
            {
                notice.Count++;
                notice.Time = time.GetLocalNow();
            }
            else
            {
                notice = new Notice(level, text, time.GetLocalNow());
                notices.Insert(0, notice);
                while (notices.Count > Limit)
                    notices.RemoveAt(notices.Count - 1);
            }

            Latest = notice;
            StopLatestTimer();
            if (level != NoticeLevel.Error)
                StartLatestTimer();
        }

        private Notice? RepeatOfNewest(NoticeLevel level, string text)
        {
            if (notices.Count == 0)
                return null;

            var newest = notices[0];
            if (newest.Level == level && newest.Text == text)
                return newest;

            return null;
        }

        private void StartLatestTimer()
        {
            var version = ++latestVersion;
            latestTimer = time.CreateTimer(_ => RunOnUiThread(() => EndLatest(version)), null, LatestDuration, Timeout.InfiniteTimeSpan);
        }

        private void StopLatestTimer()
        {
            latestVersion++;
            latestTimer?.Dispose();
            latestTimer = null;
        }

        private void EndLatest(int version)
        {
            if (version == latestVersion)
                ClearLatestOnUiThread();
        }

        private void ClearLatestOnUiThread()
        {
            StopLatestTimer();
            Latest = null;
        }

        private static void RunOnUiThread(Action action)
        {
            if (Dispatcher.UIThread.CheckAccess())
                action();
            else
                Dispatcher.UIThread.Post(action);
        }
    }
}
