# LC2 ModSettings 0.1.11 · API v1

## 给模组作者

这个开发包只含源码和示例。玩家安装独立的 LC2ModSettings.dll 即可。你的插件仍使用原来的 BepInEx Config.Bind、配置文件和 SettingChanged 事件。

1. 将 LC2SettingsBridge.cs 加入自己的工程。在插件类上加下面的软依赖声明，保证设置插件存在时先加载。
2. 按平常的方式绑定配置项。在 Load() 中把希望公开的条目传给 RegisterPage。没有安装设置插件时调用返回 false，原模组可以继续运行。
3. 用自己的插件 GUID 和稳定的页面 ID。重复注册相同组合会整体替换该页。卸载时调用 UnregisterPage。

```csharp
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using LC2ModSettingsSdk;

[BepInPlugin("example.lc2.overlay", "Example overlay", "1.0.0")]
[BepInDependency(LC2SettingsBridge.HostGuid, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class OverlayPlugin : BasePlugin
{
    public override void Load()
    {
        var enabled = Config.Bind("Display", "Enabled", true, "显示面板");
        var scale = Config.Bind("Display", "Scale", 1f,
            new ConfigDescription("面板大小", new AcceptableValueRange<float>(0.5f, 2f)));

        LC2SettingsBridge.RegisterPageEx("example.lc2.overlay", "display", "示例面板", "显示选项",
            new ConfigEntryBase[] { enabled, scale },
            new[] { "显示面板", "缩放" }, new double[] { 0, 0.05 }, new[] { "", "%" });
    }
}
```

### 接口

- RegisterPage(pluginGuid, pageId, title, description, params ConfigEntryBase[] entries) 使用配置键作标签，配置说明作提示。只展示显式传入的条目。
- RegisterPageEx(pluginGuid, pageId, title, description, entries, labels, steps, units) 支持自定义标签、数值步长和单位。后三个数组可各自传 null，否则长度必须等于条目数。% 将 0.8 显示为 80%，不会修改存储单位。
- UnregisterPage(pluginGuid, pageId) 移除该页及全部分页，不删除配置。
- 调用均返回 bool。同一页必须来自同一份 ConfigFile，不能重复传入同一项。错误注册会保留上次成功的页面。直接引用设置插件时可访问 ModSettings.SettingsApi.ApiVersion 与 LastError。桥接代码不需要引用设置插件 DLL。
- 支持 bool、int、float、double、非 Flags 枚举，以及用 AcceptableValueList 限定的字符串或数值。数值支持 AcceptableValueRange。步长 0 使用默认值，整数为 1，浮点数为 0.1。枚举、列表和开关使用 0。只有数字支持单位。自由输入字符串暂不支持。
- 每 7 项自动拆页。左栏每屏 9 页。原模组控制即时应用和保存策略。若设置 SaveOnConfigSet=false，请由原模组自行保存。第三方标题、标签和说明按传入文本显示，语言切换后可重新注册。

### 编译示例

在已装 BepInEx 6 IL2CPP x64 的 Windows 电脑上安装 .NET SDK，在本目录运行下方命令。将路径换成自己的游戏目录。

```powershell
pwsh -NoProfile -File ./build-example.ps1 -GameDir $env:LC2_GAME_DIR
```

脚本仅生成 bin/LC2SettingsExample.dll，不会自动安装。示例只演示配置读写，没有游戏功能。不要将示例 DLL 或设置插件 DLL 一起打进自己的发布包。

## For mod authors

This source kit targets BepInEx 6 IL2CPP x64. Include LC2SettingsBridge.cs in your plugin and add the soft dependency shown in ExamplePlugin.cs. Bind your own config entries first, then call RegisterPage from Load(). Only entries you explicitly register are displayed. If ModSettings is missing, the bridge returns false and your plugin can keep using its own config.

RegisterPage takes your plugin GUID, a stable page ID, title, description and one or more bound entries from the same ConfigFile. RegisterPageEx adds optional arrays of labels, numeric steps and unit suffixes. Each array must be null or match the entry count. The % suffix displays 0.8 as 80%. Reusing the same GUID and page ID replaces the page atomically. UnregisterPage removes it without deleting any configuration.

Supported controls include booleans, integers, floats, doubles, non-flags enums and string or numeric choices defined by AcceptableValueList. Numeric ranges use AcceptableValueRange. A step of zero selects the default step of 1 for integers or 0.1 for floating-point numbers. Use zero for toggles, enums and lists. Free-form text is unsupported.

The menu groups seven rows per page and nine pages per sidebar screen. Changes use the original ConfigEntry and raise SettingChanged. If your plugin disables SaveOnConfigSet, it remains responsible for saving. Supply your own localized labels and register again to update them.

Run the PowerShell command above with your game folder to build the example using the .NET SDK. Output goes to bin/LC2SettingsExample.dll. Nothing is installed automatically. Players need only the separate ModSettings plugin. Do not bundle the example or a second copy of the host DLL.
