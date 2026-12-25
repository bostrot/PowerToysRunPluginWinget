using System;
using System.IO;
using System.Reflection;
using System.Text.Json;

namespace Community.PowerToys.Run.Plugin.Winget.UnitTests
{
    public class PluginJsonTests
    {
        private static readonly JsonElement Plugin = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "plugin.json"))).RootElement;

        [Fact]
        public void VersionIsTheVersionOfTheDll()
        {
            Assert.Equal(Assembly.GetExecutingAssembly().GetName().Version!.ToString(3), Plugin.GetProperty("Version").GetString());
        }

        /// <summary>Without this PowerToys does not look for the winget DLL in the plugin folder.</summary>
        [Fact]
        public void DynamicLoadingIsOn()
        {
            Assert.True(Plugin.GetProperty("DynamicLoading").GetBoolean());
        }
    }
}
