// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.ComponentModel;
using CMiX.Core;
using CMiX.Core.Compositing;
using CMiX.Core.DependencyInjection;
using CMiX.Core.Networking;
using CMiX.Core.Networking.Credentials;
using Microsoft.Extensions.DependencyInjection;

namespace CMiX.Console
{
    class Program
    {
        // How long the status line waits, so a replay of many changes does not fill the console.
        private static readonly TimeSpan PrintInterval = TimeSpan.FromMilliseconds(250);

        static int Main(string[] args)
        {
            if (Array.Exists(args, a => a == "--help"))
            {
                ConsoleArguments.PrintUsage();
                return 0;
            }

            var options = ConsoleArguments.Parse(args, new WindowsCredentialStore());
            if (options == null)
                return 2;

            System.Console.WriteLine(
                $"ip={options.Ip} port={options.Port} db={options.Database} prefix={options.KeyPrefix} name={options.PeerName}");

            var serviceProvider = new ServiceCollection().AddCMiXCore().BuildServiceProvider();
            serviceProvider.GetRequiredService<Project>();

            var peer = serviceProvider.GetRequiredService<SyncPeer>();
            serviceProvider.GetRequiredService<ControlRegistry>().ActivateAll();
            peer.StartAsEngineInline(options);
            var pending = new PendingLine();
            peer.PropertyChanged += (sender, e) => ReportChange(peer, e, pending);
            var printer = new Timer(_ => PrintPending(pending), null, PrintInterval, PrintInterval);

            if (System.Console.IsInputRedirected)
            {
                System.Console.WriteLine("Press Ctrl+C to exit.");
                using var exitEvent = new ManualResetEventSlim(false);
                System.Console.CancelKeyPress += (sender, e) =>
                {
                    e.Cancel = true;
                    exitEvent.Set();
                };
                exitEvent.Wait();
            }
            else
            {
                System.Console.ReadLine();
            }

            peer.Stop();
            printer.Dispose();
            PrintPending(pending);
            return 0;
        }

        // Keeps the line of the last change to a status property. The reader thread raises these.
        static void ReportChange(SyncPeer peer, PropertyChangedEventArgs e, PendingLine pending)
        {
            if (e.PropertyName != nameof(SyncPeer.Status) &&
                e.PropertyName != nameof(SyncPeer.LastAppliedId) &&
                e.PropertyName != nameof(SyncPeer.AppliedMessages) &&
                e.PropertyName != nameof(SyncPeer.ErrorMessage))
                return;

            pending.Set(
                $"status={peer.Status} applied={peer.AppliedMessages} last={peer.LastAppliedId} tail={peer.TailId}");
        }

        // Prints the line of the last change, if there is one that is not printed yet.
        static void PrintPending(PendingLine pending)
        {
            var line = pending.Take();
            if (line != null)
                System.Console.WriteLine(line);
        }

        // The line of the last change that is not printed yet. The timer and the reader thread share it.
        private sealed class PendingLine
        {
            private string? _line;

            public void Set(string line) => Volatile.Write(ref _line, line);

            public string? Take() => Interlocked.Exchange(ref _line, null);
        }
    }
}
