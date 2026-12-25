using System;
using System.Collections.Generic;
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
        private static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(10);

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
            options.CompositeSearchBehavior = CompositeSearchBehavior.RemotePackagesFromRemoteCatalogs;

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

        public void Reset() => _catalog = null;

        private List<WingetPackage> SearchConnected(string text)
        {
            var packages = new List<WingetPackage>();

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

            // Every property is a call into another process, so read each one only once.
            IReadOnlyList<MatchResult> matches = result.Matches;
            int count = matches.Count;
            for (int i = 0; i < count; i++)
            {
                MatchResult match = matches[i];
                CatalogPackage package = match.CatalogPackage;
                string id = package.Id;
                if (packages.Exists(p => string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase)))
                {
                    continue;
                }

                IReadOnlyList<PackageVersionId> versions = package.AvailableVersions;
                string installed = package.InstalledVersion?.Version;
                packages.Add(new WingetPackage(
                    id,
                    package.Name,
                    versions.Count > 0 ? versions[0].Version : string.Empty,
                    installed,
                    installed != null && package.IsUpdateAvailable,
                    limit == 0 && match.MatchCriteria.Field == PackageMatchField.Moniker));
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
