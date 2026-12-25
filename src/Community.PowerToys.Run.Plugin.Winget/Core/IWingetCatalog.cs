using System.Collections.Generic;

namespace Community.PowerToys.Run.Plugin.Winget.Core
{
    public interface IWingetCatalog
    {
        /// <summary>Opens the connection so that the first search is fast.</summary>
        void Connect();

        IReadOnlyList<WingetPackage> Search(string text);

        /// <summary>Drops the connection so that the next search sees newly installed packages.</summary>
        void Reset();
    }
}
