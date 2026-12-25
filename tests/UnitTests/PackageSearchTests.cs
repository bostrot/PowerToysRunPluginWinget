using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Community.PowerToys.Run.Plugin.Winget.Core;

namespace Community.PowerToys.Run.Plugin.Winget.UnitTests
{
    public class PackageSearchTests
    {
        private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

        [Fact]
        public void AnswerIsRankedAndCached()
        {
            var catalog = new FakeCatalog(_ => [new("Adobe.Acrobat", "Acrobat", "1"), new("sharkdp.bat", "bat", "1")]);
            var search = new PackageSearch(catalog, Long);

            Assert.False(search.TryGetCached("bat", out _));
            Assert.Equal(new WingetPackage("sharkdp.bat", "bat", "2"), search.Search("bat").Packages[0]);
            Assert.Equal(SearchState.Done, search.Search("BAT").State);
            Assert.True(search.TryGetCached("bat", out _));
            Assert.Equal(["bat"], catalog.Searches);
        }

        [Fact]
        public void ErrorIsReportedAndNotCached()
        {
            var search = new PackageSearch(new FakeCatalog(_ => throw new InvalidOperationException("no winget")), Long);
            SearchOutcome outcome = search.Search("bat");
            Assert.Equal(SearchState.Failed, outcome.State);
            Assert.Equal("no winget", outcome.Error);
            Assert.False(search.TryGetCached("bat", out _));
        }

        [Fact]
        public void HangingWingetEndsInATimeout()
        {
            using var release = new ManualResetEventSlim();
            var search = new PackageSearch(
                new FakeCatalog(_ =>
                {
                    release.Wait(Long);
                    return [];
                }),
                TimeSpan.FromMilliseconds(100));
            Assert.Equal(SearchState.Failed, search.Search("bat").State);
            release.Set();
        }

        [Fact]
        public async Task OnlyTheNewestWaitingTextIsSearched()
        {
            using var started = new ManualResetEventSlim();
            using var release = new ManualResetEventSlim();
            var catalog = new FakeCatalog(_ =>
            {
                started.Set();
                release.Wait(Long);
                return [];
            });
            var search = new PackageSearch(catalog, Long);

            Task<SearchOutcome> first = Task.Run(() => search.Search("f"), TestContext.Current.CancellationToken);
            Assert.True(started.Wait(Long, TestContext.Current.CancellationToken));
            Task<SearchOutcome> second = Task.Run(() => search.Search("fi"), TestContext.Current.CancellationToken);
            Assert.True(SpinWait.SpinUntil(() => search.Requests == 2, Long));
            Task<SearchOutcome> third = Task.Run(() => search.Search("fir"), TestContext.Current.CancellationToken);
            Assert.True(SpinWait.SpinUntil(() => search.Requests == 3, Long));
            release.Set();

            Assert.Equal(SearchState.Done, (await first).State);
            Assert.Equal(SearchState.Outdated, (await second).State);
            Assert.Equal(SearchState.Done, (await third).State);
            Assert.Equal(["f", "fir"], catalog.Searches);
        }

        [Fact]
        public void ResetForgetsTheAnswer()
        {
            var search = new PackageSearch(new FakeCatalog(_ => []), Long);
            search.Search("bat");
            search.Reset();
            Assert.False(search.TryGetCached("bat", out _));
        }

        private sealed class FakeCatalog(Func<string, IReadOnlyList<WingetPackage>> answer) : IWingetCatalog
        {
            public List<string> Searches { get; } = [];

            public void Connect()
            {
            }

            public IReadOnlyList<WingetPackage> Search(string text)
            {
                Searches.Add(text);
                return answer(text);
            }

            public IReadOnlyList<WingetPackage> AddVersions(IReadOnlyList<WingetPackage> packages) => [.. packages.Select(p => p with { Version = "2" })];

            public void Reset()
            {
            }
        }
    }
}
