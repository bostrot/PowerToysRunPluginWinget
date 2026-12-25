using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Loader;
using ManagedCommon;
using Wox.Plugin;

namespace LoadCheck
{
    /// <summary>
    /// Loads the packed plugin with the code and the DLLs of an installed PowerToys, the same way PowerToys Run does it.
    /// Usage: LoadCheck [PowerToys folder] [folder with plugin folders] [--search]
    /// It never runs the action of a result, so it never installs anything.
    /// </summary>
    internal static class Program
    {
        /// <summary>GitHub installs it on every runner.</summary>
        private const string InstalledPackage = "Git.Git";

        private static readonly (string Search, string First)[] Searches =
        [
            ("bat", "sharkdp.bat"),
            ("firefox", "Mozilla.Firefox"),
            ("mozilla.firefox", "Mozilla.Firefox"),
            ("discord", "Discord.Discord"),
            ("vlc", "VideoLAN.VLC"),
            ("vscode", "Microsoft.VisualStudioCode"),
            ("git.git", InstalledPackage),
        ];

        private static int _failures;

        [STAThread]
        private static int Main(string[] args)
        {
            string powerToys = Path.GetFullPath(args[0]);
            AssemblyLoadContext.Default.Resolving += (context, name) =>
            {
                string file = Path.Combine(powerToys, name.Name + ".dll");
                return File.Exists(file) ? context.LoadFromAssemblyPath(file) : null;
            };

            Check(powerToys, Path.GetFullPath(args[1]), args.Contains("--search"));
            Console.WriteLine(_failures == 0 ? "Load check passed." : $"Load check failed: {_failures} problem(s).");
            return _failures == 0 ? 0 : 1;
        }

        // Own method, because the PowerToys types can only be resolved after the handler above is in place.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Check(string powerToys, string plugins, bool search)
        {
            Console.WriteLine($"Administrator rights: {Environment.IsPrivilegedProcess}");
            Console.WriteLine($"PowerToys: {FileVersionInfo.GetVersionInfo(Path.Combine(powerToys, "Wox.Plugin.dll")).FileVersion}");

            Assembly launcher = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(powerToys, "PowerToys.PowerLauncher.dll"));
            MethodInfo parse = launcher.GetType("PowerLauncher.Plugin.PluginConfig", true).GetMethod("Parse", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            var found = (List<PluginMetadata>)parse.Invoke(null, [new[] { plugins }]);
            Expect(found.Count == 1, $"PowerToys accepts plugin.json ({found.Count} plugin found)");
            if (found.Count != 1)
            {
                return;
            }

            var pair = new PluginPair(found[0]);
            Expect(pair.Plugin != null, $"PowerToys loads {found[0].ExecuteFileName} {found[0].ExecuteFileVersion}");
            if (pair.Plugin == null)
            {
                return;
            }

            pair.InitializePlugin(DispatchProxy.Create<IPublicAPI, ApiStub>());
            Expect(pair.IsPluginInitialized, $"Init works ({found[0].InitTime} ms)");
            Expect(pair.Plugin is IContextMenu and ISettingProvider and IPluginI18n and IDelayedExecutionPlugin, "PowerToys sees all interfaces of the plugin");
            if (pair.Plugin is not IDelayedExecutionPlugin slow || !pair.IsPluginInitialized)
            {
                return;
            }

            Expect(((ISettingProvider)pair.Plugin).AdditionalOptions.Any(), "Settings are there");
            Expect(pair.Plugin.Query(new Query("winget", "winget")).Count == 2, "Empty search shows the start page");
            var watch = Stopwatch.StartNew();
            Expect(pair.Plugin.Query(new Query("winget firefox", "winget")).Count == 0 && watch.ElapsedMilliseconds < 200, $"Typing is not blocked and shows no line before the hits ({watch.ElapsedMilliseconds} ms)");

            if (search)
            {
                foreach ((string text, string first) in Searches)
                {
                    CheckSearch(pair.Plugin, slow, text, first);
                }
            }

            (pair.Plugin as IDisposable)?.Dispose();
        }

        private static void CheckSearch(IPlugin plugin, IDelayedExecutionPlugin slow, string text, string first)
        {
            var query = new Query("winget " + text, "winget");
            var watch = Stopwatch.StartNew();
            List<Result> results = slow.Query(query, true).OrderByDescending(r => r.Score).ToList();
            watch.Stop();
            Expect(results.Count > 0 && results[0].QueryTextDisplay == first, $"\"{text}\" finds {first} first ({results.Count} results, {watch.ElapsedMilliseconds} ms)");
            foreach (Result result in results.Take(4))
            {
                Console.WriteLine($"       {result.Title} | {result.SubTitle}");
            }

            // PowerToys Run selects the first hit only if one of the two parts answers, not both.
            var again = new Query("winget " + text, "winget");
            Expect(plugin.Query(again).Count == results.Count && slow.Query(again, true).Count == 0, $"\"{text}\" again is answered at once and only once");

            // Without an installed version there is only "install again", with one there is also "uninstall".
            int entries = results.Count > 0 ? ((IContextMenu)plugin).LoadContextMenus(results[0]).Count : 0;
            Expect(first == InstalledPackage ? entries >= 2 : entries >= 1, $"\"{text}\" has a context menu ({entries})");
        }

        private static void Expect(bool ok, string what)
        {
            Console.WriteLine($"{(ok ? "ok    " : "FAILED")} {what}");
            _failures += ok ? 0 : 1;
        }

        /// <summary>Stands in for the PowerToys window.</summary>
        public class ApiStub : DispatchProxy
        {
            protected override object Invoke(MethodInfo targetMethod, object[] args)
            {
                return targetMethod.ReturnType == typeof(Theme) ? Theme.Dark : null;
            }
        }
    }
}
