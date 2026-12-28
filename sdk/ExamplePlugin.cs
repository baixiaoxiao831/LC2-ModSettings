using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using LC2ModSettingsSdk;

namespace LC2SettingsExample
{
    // Replace the GUID and title with the ones used by your own plugin.
    [BepInPlugin(PluginGuid, "LC2 Settings Example", "1.0.0")]
    [BepInProcess("LostCastle2.exe")]
    [BepInDependency(LC2SettingsBridge.HostGuid, BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class ExamplePlugin : BasePlugin
    {
        private const string PluginGuid = "example.lc2.settingsdemo";
        private const string PageId = "display";
        public enum Layout { Compact, Full }

        public override void Load()
        {
            var enabled = Config.Bind("Display", "Enabled", true, "Enable the example overlay.");
            var rows = Config.Bind("Display", "Rows", 3,
                new ConfigDescription("Number of rows.", new AcceptableValueRange<int>(1, 8)));
            var scale = Config.Bind("Display", "Scale", 1f,
                new ConfigDescription("Overlay scale.", new AcceptableValueRange<float>(0.5f, 2f)));
            var layout = Config.Bind("Display", "Layout", Layout.Compact, "Choose a layout.");
            var theme = Config.Bind("Display", "Theme", "Dark",
                new ConfigDescription("Color scheme.", new AcceptableValueList<string>("Dark", "Light")));

            // A real mod can read entry.Value or subscribe to SettingChanged to apply changes.
            // This example only logs a value and never modifies gameplay or draws an overlay.
            enabled.SettingChanged += (_, _) => Log.LogInfo("Example enabled = " + enabled.Value);

            bool registered = LC2SettingsBridge.RegisterPage(PluginGuid, PageId, "Settings Demo",
                "Example settings. Changes are saved in this plugin's own config.",
                enabled, rows, scale, layout, theme);
            Log.LogInfo(registered ? "Example settings registered." : "Using the config file only.");
        }

        public override bool Unload()
        {
            LC2SettingsBridge.UnregisterPage(PluginGuid, PageId);
            return true;
        }
    }
}
