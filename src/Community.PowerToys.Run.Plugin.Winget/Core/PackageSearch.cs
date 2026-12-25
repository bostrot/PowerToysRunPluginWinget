using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Community.PowerToys.Run.Plugin.Winget.Core
{
    public enum SearchState
    {
        Done,

        /// <summary>The user typed on, the result is no longer needed.</summary>
        Outdated,

        Failed,
    }

    public sealed record SearchOutcome(SearchState State, IReadOnlyList<WingetPackage> Packages, string Error = null);

    /// <summary>
    /// Runs one search at a time, skips searches the user has already typed past,
    /// remembers the last answer and never waits longer than the timeout.
    /// </summary>
    public sealed class PackageSearch
    {
        private static readonly TimeSpan CacheTime = TimeSpan.FromMinutes(1);

        private readonly IWingetCatalog _catalog;
        private readonly TimeSpan _timeout;
        private readonly Lock _catalogLock = new();
        private int _newest;
        private int _generation;
        private Cached _cached;

        public PackageSearch(IWingetCatalog catalog, TimeSpan timeout)
        {
            _catalog = catalog;
            _timeout = timeout;
        }

        /// <summary>Gets the number of searches asked for so far.</summary>
        public int Requests => Volatile.Read(ref _newest);

        /// <summary>Connects in the background. Errors show up in the first search.</summary>
        public void WarmUp()
        {
            _ = Task.Run(() =>
            {
                try
                {
                    lock (_catalogLock)
                    {
                        _catalog.Connect();
                    }
                }
                catch (Exception)
                {
                    // The search tries again and reports the error.
                }
            });
        }

        /// <summary>Returns the last answer if it was for the same text. Never blocks.</summary>
        public bool TryGetCached(string text, out IReadOnlyList<WingetPackage> packages)
        {
            Cached cached = Volatile.Read(ref _cached);
            bool hit = cached != null && Environment.TickCount64 - cached.Time < CacheTime.TotalMilliseconds && string.Equals(cached.Text, text, StringComparison.OrdinalIgnoreCase);
            packages = hit ? cached.Packages : null;
            return hit;
        }

        public SearchOutcome Search(string text)
        {
            int number = Interlocked.Increment(ref _newest);
            if (TryGetCached(text, out IReadOnlyList<WingetPackage> cached))
            {
                return new SearchOutcome(SearchState.Done, cached);
            }

            Task<SearchOutcome> work = Task.Run(() => Run(text, number));
            return work.Wait(_timeout)
                ? work.Result
                : new SearchOutcome(SearchState.Failed, [], "Timeout.");
        }

        /// <summary>Forgets all answers, for example after an installation.</summary>
        public void Reset()
        {
            Interlocked.Increment(ref _generation);
            Volatile.Write(ref _cached, null);
            _ = Task.Run(() =>
            {
                lock (_catalogLock)
                {
                    _catalog.Reset();
                }
            });
        }

        private SearchOutcome Run(string text, int number)
        {
            lock (_catalogLock)
            {
                if (number != Volatile.Read(ref _newest))
                {
                    return new SearchOutcome(SearchState.Outdated, []);
                }

                int generation = Volatile.Read(ref _generation);
                try
                {
                    IReadOnlyList<WingetPackage> packages = _catalog.AddVersions(SearchRanking.Rank(text, _catalog.Search(text)));
                    if (generation == Volatile.Read(ref _generation))
                    {
                        Volatile.Write(ref _cached, new Cached(text, packages, Environment.TickCount64));
                    }

                    return new SearchOutcome(SearchState.Done, packages);
                }
                catch (Exception e)
                {
                    return new SearchOutcome(SearchState.Failed, [], e.Message);
                }
            }
        }

        private sealed record Cached(string Text, IReadOnlyList<WingetPackage> Packages, long Time);
    }
}
