using System.Linq;
using Community.PowerToys.Run.Plugin.Winget.Core;

namespace Community.PowerToys.Run.Plugin.Winget.UnitTests
{
    public class SearchRankingTests
    {
        [Fact]
        public void BatComesBeforeAcrobatAndBatch()
        {
            Assert.Equal("sharkdp.bat", First(
                "bat",
                P("Adobe.Acrobat.Reader.64-bit", "Adobe Acrobat Reader (64-bit)"),
                P("BinaryMark.BatchDocs", "Batch Docs"),
                P("Batsoft.Tool", "Tool"),
                P("astrada.bat-extras", "bat extras"),
                P("sharkdp.bat", "bat")));
        }

        [Fact]
        public void StableFirefoxComesBeforeNightlyAndTranslations()
        {
            WingetPackage[] packages =
            [
                P("Mozilla.Firefox.Nightly", "Mozilla Firefox Nightly"),
                P("Mozilla.Firefox.de", "Mozilla Firefox"),
                P("filips.FirefoxPWA", "Progressive Web Apps for Firefox"),
                P("Mozilla.Firefox", "Mozilla Firefox"),
            ];
            Assert.Equal("Mozilla.Firefox", First("firefox", packages));
            Assert.Equal("Mozilla.Firefox", First("Mozilla Firefox", packages));
            Assert.Equal("Mozilla.Firefox", First("mozilla.firefox", packages));
            Assert.Equal("Mozilla.Firefox.Nightly", First("firefox nightly", packages));
        }

        [Fact]
        public void StableDiscordComesBeforePtb()
        {
            Assert.Equal("Discord.Discord", First(
                "discord",
                P("Discord.Discord.PTB", "Discord PTB"),
                P("aiko-chan-ai.DiscordBotClient", "DiscordBotClient"),
                P("Discord.Discord", "Discord")));
        }

        [Fact]
        public void ShortNameFromWingetCounts()
        {
            Assert.Equal("Microsoft.VisualStudioCode", First(
                "vscode",
                P("Someone.VSCodeHelper", "VSCode Helper"),
                P("Microsoft.VisualStudioCode", "Microsoft Visual Studio Code") with { MonikerMatch = true }));
        }

        [Fact]
        public void TranslationsWithTheSameShortNameComeLater()
        {
            Assert.Equal("Mozilla.Firefox", First(
                "firefox",
                P("Mozilla.Firefox.af", "Mozilla Firefox (af)") with { MonikerMatch = true },
                P("Mozilla.Firefox.Beta.MSIX", "Firefox Beta (MSIX)"),
                P("Mozilla.Firefox", "Mozilla Firefox (en-US)") with { MonikerMatch = true }));
        }

        [Fact]
        public void PublisherInTheNameDoesNotHide()
        {
            Assert.Equal("Microsoft.VisualStudioCode", First(
                "visual studio code",
                P("Microsoft.VisualStudioCode.Insiders", "Microsoft Visual Studio Code Insiders"),
                P("Other.Theme", "Visual Studio Code Theme"),
                P("Microsoft.VisualStudioCode", "Microsoft Visual Studio Code")));
        }

        [Fact]
        public void SamePackageIsListedOnceAndEqualHitsKeepTheOrder()
        {
            var ranked = SearchRanking.Rank("zzz", [P("A.One", "One"), P("B.Two", "Two"), P("a.one", "One")]);
            Assert.Equal(["A.One", "B.Two"], ranked.Select(p => p.Id));
        }

        [Fact]
        public void EmptySearchDoesNotFail()
        {
            Assert.Single(SearchRanking.Rank(null, [P("A.One", "One")]));
        }

        private static string First(string text, params WingetPackage[] packages) => SearchRanking.Rank(text, packages)[0].Id;

        private static WingetPackage P(string id, string name) => new(id, name, "1.0");
    }
}
