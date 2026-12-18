// SPDX-FileCopyrightText: 2017-2026 CloneProduction Shanghai Company Limited and CMiX contributors
// SPDX-License-Identifier: LGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
using System.Net.Sockets;
using System.Text;

namespace CMiX.Core.Tests.Support
{
    // Starts a Memurai of its own on a free port, kills it, and starts it again. The service on
    // 6379 is never touched.
    internal sealed class PrivateMemurai : IDisposable
    {
        private readonly string _exePath;
        private readonly string[] _arguments;
        private Process _process;

        public PrivateMemurai(string exePath, int port, params string[] arguments)
        {
            _exePath = exePath;
            Port = port;
            _arguments = arguments;
        }

        public int Port { get; }

        public void Start()
        {
            if (_process is not null)
                throw new InvalidOperationException("The server already runs.");

            var info = new ProcessStartInfo(_exePath)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            info.ArgumentList.Add("--port");
            info.ArgumentList.Add(Port.ToString(CultureInfo.InvariantCulture));
            foreach (var argument in _arguments)
                info.ArgumentList.Add(argument);

            var process = Process.Start(info);

            // The pipes must be drained, or a full pipe stops the server.
            process.OutputDataReceived += (_, _) => { };
            process.ErrorDataReceived += (_, _) => { };
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            _process = process;

            if (!WaitForPort(true, TimeSpan.FromSeconds(10)))
                throw new TimeoutException($"Memurai did not answer on port {Port}.");
        }

        public void Kill()
        {
            var process = _process;
            _process = null;
            if (process is null)
                return;

            try
            {
                if (!process.HasExited)
                    process.Kill();

                process.WaitForExit(10000);
            }
            catch (Exception)
            {
            }
            finally
            {
                process.Dispose();
            }

            WaitForPort(false, TimeSpan.FromSeconds(10));
        }

        public void Dispose() => Kill();

        private bool WaitForPort(bool answers, TimeSpan timeout)
        {
            var watch = Stopwatch.StartNew();
            while (watch.Elapsed < timeout)
            {
                if (Answers() == answers)
                    return true;

                Thread.Sleep(100);
            }

            return Answers() == answers;
        }

        // Writes the data to the dump file. Returns when the file is complete.
        public void Save()
        {
            if (!Answers("SAVE", "+OK"))
                throw new InvalidOperationException("Memurai did not save its data.");
        }

        // A connect alone is not enough. Redis listens while it still loads its data.
        private bool Answers() => Answers("PING", "+PONG");

        private bool Answers(string command, string reply)
        {
            try
            {
                using var client = new TcpClient();
                var connect = client.BeginConnect("127.0.0.1", Port, null, null);
                if (!connect.AsyncWaitHandle.WaitOne(500))
                    return false;

                client.EndConnect(connect);

                var stream = client.GetStream();
                stream.ReadTimeout = 1000;
                var request = Encoding.ASCII.GetBytes(command + "\r\n");
                stream.Write(request, 0, request.Length);

                var buffer = new byte[16];
                var read = stream.Read(buffer, 0, buffer.Length);
                return read > 0 && Encoding.ASCII.GetString(buffer, 0, read).StartsWith(reply, StringComparison.Ordinal);
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
