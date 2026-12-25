using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using Community.PowerToys.Run.Plugin.Winget.Core;
using Wox.Plugin.Logger;

namespace Community.PowerToys.Run.Plugin.Winget.Winget
{
    /// <summary>Starts winget.exe. Only called from the actions of a result, never while typing.</summary>
    internal static class WingetRunner
    {
        private const int CancelledByUser = 1223;

        /// <param name="command">What to run.</param>
        /// <param name="finished">Gets the exit code, or null when winget did not start.</param>
        public static void Run(WingetCommand command, Action<int?> finished)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    var start = new ProcessStartInfo("winget", command.Arguments)
                    {
                        UseShellExecute = true,
                        WindowStyle = command.Hidden ? ProcessWindowStyle.Hidden : ProcessWindowStyle.Normal,
                        Verb = command.AsAdmin ? "runas" : string.Empty,
                    };

                    using Process process = Process.Start(start);
                    await process.WaitForExitAsync().ConfigureAwait(false);
                    finished(process.ExitCode);
                }
                catch (Win32Exception e) when (e.NativeErrorCode == CancelledByUser)
                {
                    Log.Info("The user closed the administrator prompt.", typeof(WingetRunner));
                }
                catch (Exception e)
                {
                    Log.Exception("Could not run winget", e, typeof(WingetRunner));
                    finished(null);
                }
            });
        }
    }
}
