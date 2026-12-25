namespace Community.PowerToys.Run.Plugin.Winget.Core
{
    /// <summary>One package from the winget source.</summary>
    /// <param name="Id">Package ID, for example Mozilla.Firefox.</param>
    /// <param name="Name">Display name.</param>
    /// <param name="Version">Newest version in the source, or null when it was not read.</param>
    /// <param name="InstalledVersion">Installed version, or null when it is not installed.</param>
    /// <param name="UpdateAvailable">True when winget offers an upgrade.</param>
    /// <param name="MonikerMatch">True when the search text is exactly the short name (moniker) of the package.</param>
    public sealed record WingetPackage(
        string Id,
        string Name,
        string Version = null,
        string InstalledVersion = null,
        bool UpdateAvailable = false,
        bool MonikerMatch = false)
    {
        public bool IsInstalled => InstalledVersion != null;
    }
}
