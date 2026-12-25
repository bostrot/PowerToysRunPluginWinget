using System;
using Community.PowerToys.Run.Plugin.Winget.Core;

namespace Community.PowerToys.Run.Plugin.Winget.UnitTests
{
    public class WingetCommandTests
    {
        [Theory]
        [InlineData(false, "install --id sharkdp.bat --exact --source winget --wait")]
        [InlineData(true, "install --id sharkdp.bat --exact --source winget --silent --disable-interactivity --accept-source-agreements --accept-package-agreements")]
        public void Install(bool silent, string expected)
        {
            WingetCommand command = WingetCommand.Install("sharkdp.bat", silent);
            Assert.Equal(expected, string.Join(' ', command.Arguments));
            Assert.Equal(silent, command.Hidden);
            Assert.False(command.AsAdmin);
        }

        [Fact]
        public void InteractiveInstallIsAlwaysVisible()
        {
            WingetCommand command = WingetCommand.InstallInteractive("sharkdp.bat");
            Assert.Equal("install --id sharkdp.bat --exact --source winget --interactive --force --wait", string.Join(' ', command.Arguments));
            Assert.False(command.Hidden);
        }

        [Theory]
        [InlineData(false, "upgrade --id sharkdp.bat --exact --source winget --wait")]
        [InlineData(true, "upgrade --id sharkdp.bat --exact --source winget --silent --disable-interactivity --accept-source-agreements --accept-package-agreements")]
        public void Upgrade(bool silent, string expected)
        {
            Assert.Equal(expected, string.Join(' ', WingetCommand.Upgrade("sharkdp.bat", silent).Arguments));
        }

        /// <summary>winget uninstall does not know --accept-package-agreements and stops with an error.</summary>
        [Theory]
        [InlineData(false, "uninstall --id sharkdp.bat --exact --source winget --wait")]
        [InlineData(true, "uninstall --id sharkdp.bat --exact --source winget --silent --disable-interactivity --accept-source-agreements")]
        public void Uninstall(bool silent, string expected)
        {
            Assert.Equal(expected, string.Join(' ', WingetCommand.Uninstall("sharkdp.bat", silent).Arguments));
        }

        [Theory]
        [InlineData(false, "upgrade --all --source winget --wait")]
        [InlineData(true, "upgrade --all --source winget --silent --disable-interactivity --accept-source-agreements --accept-package-agreements")]
        public void UpgradeAll(bool silent, string expected)
        {
            WingetCommand command = WingetCommand.UpgradeAll(silent);
            Assert.Equal(expected, string.Join(' ', command.Arguments));
            Assert.True(command.AsAdmin);
        }

        [Theory]
        [InlineData("")]
        [InlineData(" ")]
        public void EmptyIdIsRefused(string id)
        {
            Assert.Throws<ArgumentException>(() => WingetCommand.Install(id, silent: true));
        }
    }
}
