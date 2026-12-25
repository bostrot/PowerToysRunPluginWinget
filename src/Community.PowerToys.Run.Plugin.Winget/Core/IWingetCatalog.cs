using System.Collections.Generic;

namespace Community.PowerToys.Run.Plugin.Winget.Core
{
    public interface IWingetCatalog
    {
        /// <summary>Opens the connection so that the first search is fast.</summary>
        void Connect();

        /// <summary>Finds packages. Reads only what winget knows without asking the network for each package.</summary>
        IReadOnlyList<WingetPackage> Search(string text);

        /// <summary>Adds the versions to the packages of the last search, for those where it is worth the time.</summary>
        IReadOnlyList<WingetPackage> AddVersions(IReadOnlyList<WingetPackage> packages);

        /// <summary>Drops the connection so that the next search sees newly installed packages.</summary>
        void Reset();
    }
}
