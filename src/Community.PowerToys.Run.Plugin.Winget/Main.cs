// Copyright (c) Microsoft Corporation
// The Microsoft Corporation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows.Controls;
using System.Windows.Input;
using Community.PowerToys.Run.Plugin.Winget.Core;
using Community.PowerToys.Run.Plugin.Winget.Properties;
using Community.PowerToys.Run.Plugin.Winget.Winget;
using ManagedCommon;
using Microsoft.PowerToys.Settings.UI.Library;
using Wox.Plugin;
using Wox.Plugin.Logger;

namespace Community.PowerToys.Run.Plugin.Winget
{
    public class Main : IPlugin, IDelayedExecutionPlugin, IPluginI18n, IContextMenu, ISettingProvider, IReloadable, IDisposable
    {
        private const string SilentOption = "SilentMode";

        /// <summary>Shorter texts match thousands of packages.</summary>
        private const int MinSearchLength = 2;

        private const int ScoreStep = 100;

        private readonly PackageSearch _search = new(new WingetCatalog(), TimeSpan.FromSeconds(30));
        private PluginInitContext _context;
        private string _iconPath;
        private Query _answered;
        private bool _silent;
        private bool _disposed;

        public static string PluginID => "46778CB7A2FD4949A845B19EF1A6364B";

        public string Name => Resources.plugin_name;

        public string Description => Resources.plugin_description;

        public IEnumerable<PluginAdditionalOption> AdditionalOptions =>
        [
            new PluginAdditionalOption
            {
                Key = SilentOption,
                DisplayLabel = Resources.option_silent,
                DisplayDescription = Resources.option_silent_description,
                PluginOptionType = PluginAdditionalOption.AdditionalOptionType.Checkbox,
                Value = false,
            },
        ];

        /// <summary>Must stay quick and safe: when it throws, PowerToys Run disables the plugin.</summary>
        public void Init(PluginInitContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
            _context.API.ThemeChanged += OnThemeChanged;
            UpdateIconPath(_context.API.GetCurrentTheme());
        }

        /// <summary>
        /// The quick part, runs on every key press. It must return nothing while the search still runs:
        /// PowerToys Run only selects the first hit of the slow part when the quick part had no results.
        /// </summary>
        public List<Result> Query(Query query)
        {
            string text = query?.Search?.Trim() ?? string.Empty;
            if (text.Length < MinSearchLength)
            {
                if (string.IsNullOrEmpty(query?.ActionKeyword))
                {
                    return [];
                }

                _search.WarmUp();
                return HomeResults();
            }

            if (!_search.TryGetCached(text, out IReadOnlyList<WingetPackage> packages))
            {
                return [];
            }

            _answered = query;
            return PackageResults(text, packages);
        }

        /// <summary>The slow part, runs in the background after the typing stops.</summary>
        public List<Result> Query(Query query, bool delayedExecution)
        {
            string text = query?.Search?.Trim() ?? string.Empty;

            // PowerToys Run passes the same object to both parts. Answering twice would replace the selected line.
            if (!delayedExecution || text.Length < MinSearchLength || ReferenceEquals(query, _answered))
            {
                return [];
            }

            SearchOutcome outcome = _search.Search(text);
            if (outcome.State == SearchState.Failed)
            {
                Log.Warn($"winget search failed: {outcome.Error}", GetType());
                return [Message(Resources.error_title, Format(Resources.error_subtitle, outcome.Error))];
            }

            return outcome.State == SearchState.Outdated ? [] : PackageResults(text, outcome.Packages);
        }

        public List<ContextMenuResult> LoadContextMenus(Result selectedResult)
        {
            if (selectedResult?.ContextData is not WingetPackage package)
            {
                return [];
            }

            var menu = new List<ContextMenuResult>
            {
                MenuItem(Resources.context_interactive, "\xE70F", Key.I, package.Name, () => WingetCommand.InstallInteractive(package.Id)),
            };

            if (package.UpdateAvailable)
            {
                menu.Add(MenuItem(Resources.context_upgrade, "\xE777", Key.U, package.Name, () => WingetCommand.Upgrade(package.Id, _silent)));
            }

            if (package.IsInstalled)
            {
                menu.Add(MenuItem(Resources.context_uninstall, "\xE74D", Key.D, package.Name, () => WingetCommand.Uninstall(package.Id, _silent)));
            }

            return menu;
        }

        public string GetTranslatedPluginTitle() => Resources.plugin_name;

        public string GetTranslatedPluginDescription() => Resources.plugin_description;

        public Control CreateSettingPanel() => throw new NotImplementedException();

        public void UpdateSettings(PowerLauncherPluginSettings settings)
        {
            _silent = settings?.AdditionalOptions?.FirstOrDefault(x => x.Key == SilentOption)?.Value ?? false;
        }

        public void ReloadData()
        {
            if (_context != null)
            {
                UpdateIconPath(_context.API.GetCurrentTheme());
            }
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed && disposing)
            {
                if (_context?.API != null)
                {
                    _context.API.ThemeChanged -= OnThemeChanged;
                }

                _disposed = true;
            }
        }

        private static string Format(string format, params object[] values) => string.Format(CultureInfo.CurrentCulture, format, values);

        private static string Subtitle(WingetPackage package)
        {
            if (!package.IsInstalled)
            {
                return package.Version == null ? package.Id : Format(Resources.result_available, package.Id, package.Version);
            }

            return package.UpdateAvailable
                ? Format(Resources.result_update, package.Id, package.InstalledVersion, package.Version)
                : Format(Resources.result_installed, package.Id, package.InstalledVersion);
        }

        private List<Result> HomeResults()
        {
            Result upgradeAll = Message(Resources.upgrade_all_title, Resources.upgrade_all_subtitle);
            upgradeAll.Action = _ => Run(Resources.upgrade_all_title, WingetCommand.UpgradeAll(_silent));

            Result home = Message(Resources.home_title, Resources.home_subtitle);
            home.Score = ScoreStep;
            return [home, upgradeAll];
        }

        private List<Result> PackageResults(string text, IReadOnlyList<WingetPackage> packages)
        {
            if (packages.Count == 0)
            {
                return [Message(Format(Resources.no_results_title, text), Resources.no_results_subtitle)];
            }

            // PowerToys Run sorts by score, so the score carries our order.
            return packages.Select((package, index) => new Result
            {
                Title = package.Name,
                SubTitle = Subtitle(package),
                QueryTextDisplay = package.Id,
                IcoPath = _iconPath,
                ContextData = package,
                Score = (packages.Count - index) * ScoreStep,
                Action = _ => Run(package.Name, WingetCommand.Install(package.Id, _silent)),
            }).ToList();
        }

        /// <summary>A line of text. Pressing Enter on it does nothing.</summary>
        private Result Message(string title, string subtitle)
        {
            return new Result
            {
                Title = title,
                SubTitle = subtitle,
                QueryTextDisplay = " ",
                IcoPath = _iconPath,
                DisableUsageBasedScoring = true,
                Action = _ => false,
            };
        }

        private ContextMenuResult MenuItem(string title, string glyph, Key key, string packageName, Func<WingetCommand> command)
        {
            return new ContextMenuResult
            {
                PluginName = Name,
                Title = title,
                FontFamily = "Segoe Fluent Icons,Segoe MDL2 Assets",
                Glyph = glyph,
                AcceleratorKey = key,
                AcceleratorModifiers = ModifierKeys.Control,
                Action = _ => Run(packageName, command()),
            };
        }

        private bool Run(string what, WingetCommand command)
        {
            WingetRunner.Run(command, exitCode =>
            {
                _search.Reset();
                if (exitCode == null)
                {
                    _context?.API?.ShowNotification(Format(Resources.failed_title, what), Resources.start_failed_text);
                }
                else if (command.Hidden)
                {
                    bool ok = exitCode == 0;
                    _context?.API?.ShowNotification(
                        Format(ok ? Resources.done_title : Resources.failed_title, what),
                        ok ? null : Format(Resources.failed_text, exitCode));
                }
            });
            return true;
        }

        private void OnThemeChanged(Theme oldTheme, Theme newTheme) => UpdateIconPath(newTheme);

        private void UpdateIconPath(Theme theme)
        {
            _iconPath = theme is Theme.Light or Theme.HighContrastWhite ? "Images/Winget.light.png" : "Images/Winget.dark.png";
        }
    }
}
