using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Community.PowerToys.Run.Plugin.Winget.Core;
using Microsoft.Management.Deployment;

namespace Community.PowerToys.Run.Plugin.Winget.Winget
{
    /// <summary>
    /// Searches with the official winget interface (Microsoft.Management.Deployment).
    /// Not thread safe, <see cref="PackageSearch"/> makes one call at a time.
    /// </summary>
    public sealed class WingetCatalog : IWingetCatalog
    {
        private const uint MaxResults = 50;

        /// <summary>PowerToys Run shows four results without scrolling.</summary>
        private const int HitsWithVersion = 5;

        private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(10);

        private readonly Dictionary<string, CatalogPackage> _found = new(StringComparer.OrdinalIgnoreCase);
        private PackageCatalog _catalog;
        private long _connectedAt;

        public void Connect()
        {
            if (_catalog != null && Environment.TickCount64 - _connectedAt < MaxAge.TotalMilliseconds)
            {
                return;
            }

            PackageManager manager = WingetFactory.Create<PackageManager>();
            CreateCompositePackageCatalogOptions options = WingetFactory.Create<CreateCompositePackageCatalogOptions>();
            options.Catalogs.Add(manager.GetPredefinedPackageCatalog(PredefinedPackageCatalog.OpenWindowsCatalog));
            options.CompositeSearchBehavior = CompositeSearchBehavior.RemotePackagesFromAllCatalogs;

            ConnectResult result = manager.CreateCompositePackageCatalog(options).Connect();
            if (result.Status != ConnectResultStatus.Ok)
            {
                throw new InvalidOperationException($"Connect: {result.Status}.");
            }

            _catalog = result.PackageCatalog;
            _connectedAt = Environment.TickCount64;
        }

        public IReadOnlyList<WingetPackage> Search(string text)
        {
            bool reused = _catalog != null;
            try
            {
                Connect();
                return SearchConnected(text);
            }
            catch (Exception) when (reused)
            {
                // The connection can break, for example when the source was updated. Connect again once.
                Reset();
                Connect();
                return SearchConnected(text);
            }
        }

        public IReadOnlyList<WingetPackage> AddVersions(IReadOnlyList<WingetPackage> packages)
        {
            // winget downloads a small file for each package to know its versions, so take only a few and all at once.
            return packages
                .Select((package, index) => index < HitsWithVersion || package.IsInstalled
                    ? Task.Run(() => AddVersion(package))
                    : Task.FromResult(package))
                .ToList()
                .ConvertAll(task => task.GetAwaiter().GetResult());
        }

        public void Reset() => _catalog = null;

        private List<WingetPackage> SearchConnected(string text)
        {
            var packages = new List<WingetPackage>();
            _found.Clear();

            // The exact hits first, so that the limit of the wide search can never cut them off.
            Find(
                packages,
                0,
                Filter(PackageMatchField.Id, PackageFieldMatchOption.EqualsCaseInsensitive, text),
                Filter(PackageMatchField.Moniker, PackageFieldMatchOption.EqualsCaseInsensitive, text),
                Filter(PackageMatchField.Name, PackageFieldMatchOption.EqualsCaseInsensitive, text));
            Find(
                packages,
                MaxResults,
                Filter(PackageMatchField.CatalogDefault, PackageFieldMatchOption.ContainsCaseInsensitive, text));
            return packages;
        }

        private WingetPackage AddVersion(WingetPackage package)
        {
            try
            {
                CatalogPackage found = _found[package.Id];
                IReadOnlyList<PackageVersionId> versions = found.AvailableVersions;
                return package with
                {
                    Version = versions.Count > 0 ? versions[0].Version : null,
                    UpdateAvailable = package.IsInstalled && found.IsUpdateAvailable,
                };
            }
            catch (Exception)
            {
                // The package can still be installed without knowing its version here.
                return package;
            }
        }

        private void Find(List<WingetPackage> packages, uint limit, params PackageMatchFilter[] selectors)
        {
            FindPackagesOptions options = WingetFactory.Create<FindPackagesOptions>();
            options.ResultLimit = limit;
            foreach (PackageMatchFilter selector in selectors)
            {
                options.Selectors.Add(selector);
            }

            FindPackagesResult result = _catalog.FindPackages(options);
            if (result.Status != FindPackagesResultStatus.Ok)
            {
                throw new InvalidOperationException($"FindPackages: {result.Status}.");
            }

            IReadOnlyList<MatchResult> matches = result.Matches;
            int count = matches.Count;
            for (int i = 0; i < count; i++)
            {
                MatchResult match = matches[i];
                CatalogPackage package = match.CatalogPackage;
                string id = package.Id;
                if (_found.TryAdd(id, package))
                {
                    packages.Add(new WingetPackage(id, package.Name)
                    {
                        InstalledVersion = package.InstalledVersion?.Version,
                        MonikerMatch = limit == 0 && match.MatchCriteria.Field == PackageMatchField.Moniker,
                    });
                }
            }
        }

        private static PackageMatchFilter Filter(PackageMatchField field, PackageFieldMatchOption option, string value)
        {
            PackageMatchFilter filter = WingetFactory.Create<PackageMatchFilter>();
            filter.Field = field;
            filter.Option = option;
            filter.Value = value;
            return filter;
        }
    }
}
