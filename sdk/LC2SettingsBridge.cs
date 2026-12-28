using System;
using System.Reflection;
using BepInEx.Configuration;

namespace LC2ModSettingsSdk
{
    // Include this source in your own plugin. See ExamplePlugin.cs for the soft dependency.
    internal static class LC2SettingsBridge
    {
        public const string HostGuid = "lc2.local.modsettings";

        public static bool RegisterPage(string pluginGuid, string pageId, string title,
            string description, params ConfigEntryBase[] entries)
        {
            return Call("RegisterPage",
                new[] { typeof(string), typeof(string), typeof(string), typeof(string), typeof(ConfigEntryBase[]) },
                pluginGuid, pageId, title, description, entries);
        }

        public static bool RegisterPageEx(string pluginGuid, string pageId, string title,
            string description, ConfigEntryBase[] entries, string[] labels, double[] steps, string[] units)
        {
            return Call("RegisterPageEx",
                new[] { typeof(string), typeof(string), typeof(string), typeof(string),
                    typeof(ConfigEntryBase[]), typeof(string[]), typeof(double[]), typeof(string[]) },
                pluginGuid, pageId, title, description, entries, labels, steps, units);
        }

        public static bool UnregisterPage(string pluginGuid, string pageId)
        {
            return Call("UnregisterPage", new[] { typeof(string), typeof(string) }, pluginGuid, pageId);
        }

        // Only use an API already loaded by BepInEx. An absent or incompatible menu
        // must leave the calling plugin's normal Config.Bind behavior intact.
        private static bool Call(string name, Type[] signature, params object[] arguments)
        {
            try
            {
                const BindingFlags flags = BindingFlags.Public | BindingFlags.Static;
                foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
                {
                    if (assembly.GetName().Name != "LC2ModSettings") continue;
                    var api = assembly.GetType("ModSettings.SettingsApi", false);
                    if (api?.GetProperty("ApiVersion", flags)?.GetValue(null) is not int version || version != 1)
                        continue;
                    var method = api.GetMethod(name, flags, null, signature, null);
                    if (method?.ReturnType == typeof(bool))
                        return method.Invoke(null, arguments) is true;
                }
            }
            catch (Exception)
            {
                // Optional integration. The caller decides whether to log an unavailable menu.
            }
            return false;
        }
    }
}
