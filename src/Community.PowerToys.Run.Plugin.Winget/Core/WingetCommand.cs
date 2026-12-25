using System;
using System.Collections.Generic;

namespace Community.PowerToys.Run.Plugin.Winget.Core
{
    /// <summary>Arguments for winget.exe and how to start it.</summary>
    public sealed record WingetCommand(IReadOnlyList<string> Arguments, bool Hidden, bool AsAdmin = false)
    {
        public static WingetCommand Install(string id, bool silent)
        {
            return ForPackage("install", id, silent, acceptPackageAgreements: true);
        }

        /// <summary>Installs again even if the package is there, and shows the installer window.</summary>
        public static WingetCommand InstallInteractive(string id)
        {
            return new WingetCommand([.. Target("install", id), "--interactive", "--force", "--wait"], Hidden: false);
        }

        public static WingetCommand Upgrade(string id, bool silent)
        {
            return ForPackage("upgrade", id, silent, acceptPackageAgreements: true);
        }

        public static WingetCommand Uninstall(string id, bool silent)
        {
            return ForPackage("uninstall", id, silent, acceptPackageAgreements: false);
        }

        public static WingetCommand UpgradeAll(bool silent)
        {
            string[] target = ["upgrade", "--all", "--source", "winget"];
            return new WingetCommand([.. target, .. Mode(silent, acceptPackageAgreements: true)], silent, AsAdmin: true);
        }

        private static WingetCommand ForPackage(string verb, string id, bool silent, bool acceptPackageAgreements)
        {
            return new WingetCommand([.. Target(verb, id), .. Mode(silent, acceptPackageAgreements)], silent);
        }

        private static string[] Target(string verb, string id)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(id);

            // Without --exact winget also matches parts of other IDs and then refuses to choose.
            return [verb, "--id", id, "--exact", "--source", "winget"];
        }

        private static string[] Mode(bool silent, bool acceptPackageAgreements)
        {
            if (!silent)
            {
                return ["--wait"];
            }

            // Nobody can answer a question in a hidden window, so the agreements are accepted up front.
            return acceptPackageAgreements
                ? ["--silent", "--disable-interactivity", "--accept-source-agreements", "--accept-package-agreements"]
                : ["--silent", "--disable-interactivity", "--accept-source-agreements"];
        }
    }
}
