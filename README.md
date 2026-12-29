# LC2 ModSettings 0.1.12

[English](#english) · [更新日志](CHANGELOG.md#简体中文) · [Changelog](CHANGELOG.md#english)

## 简体中文

配合 DPS 0.1.44 或更新版本，在「DPS 统计 → DPS 计时方式」切换全局 DPS 与战斗 DPS。战斗 DPS 只计算实际打出伤害的秒数。回放入口和记录选项已集中到「战斗回顾」。

在游戏设置中打开「模组设置」，用鼠标或手柄调整已加载模组的选项。独立版内置 [DPS](https://github.com/baixiaoxiao831/LC2-DPS) 和 [LootLens](https://github.com/baixiaoxiao831/LC2-LootLens) 的设置页，支持简体中文和英文。只需安装你使用的模组。

### 接入自己的模组

先看 [API v1 接入说明](sdk/README.md) 和 [完整示例](sdk/ExamplePlugin.cs)。把 `sdk/LC2SettingsBridge.cs` 加入自己的工程，声明软依赖，再将已有的 BepInEx 配置项传给 `RegisterPage` 或 `RegisterPageEx`。未安装 ModSettings 时，桥接调用返回 `false`，原模组可以继续运行。

- `src/Menu/` 负责菜单、手柄导航和内置页面，预览图在 `assets/previews/`。
- `src/Integration/` 负责页面注册、校验和配置绑定。
- `-Test` 会编译示例并验证注册、翻页、保存和重置。玩家只需安装主插件。

### 构建与安装

1. 在 Windows 上安装 PowerShell 7 和 .NET 9 SDK。准备好《失落城堡 2》和 [BepInEx 6](https://github.com/BepInEx/BepInEx) 的 Unity IL2CPP x64 版。
2. 首次使用 BepInEx 时先启动一次游戏，等主菜单加载后退出。确认游戏根目录下有 `dotnet/`、`BepInEx/core/` 和 `BepInEx/interop/LC2.Core.dll`。
3. 在仓库根目录运行以下命令，按提示输入游戏根目录的完整路径，无需引号。去掉 `-Test` 可跳过离线测试。

```powershell
$env:LC2_GAME_DIR = (Read-Host "Lost Castle 2 folder")
pwsh -NoProfile -File ./build.ps1 -GameDir $env:LC2_GAME_DIR -Test
```

脚本只构建和测试。安装时请退出游戏，将 `bin/Release/net6.0/LC2ModSettings.dll` 复制到游戏的 `BepInEx/plugins/`，确保该插件只保留一份。游戏更新后若接口变化，请先确认 BepInEx 已重新生成互操作程序集，再运行测试。

本项目为非官方模组，采用 [MIT 许可](LICENSE)。游戏、加载器及其生成的程序集均由本机提供，仓库不包含这些文件。

## English

With DPS 0.1.44 or later, select **DPS Meter → DPS timing** to switch between Global DPS and Active DPS. Active DPS counts only seconds with damage. The **Run history** tab contains the history viewer and recording controls.

Open **Mod Settings** in the game's settings menu to configure loaded plugins with a mouse or controller. This standalone edition includes Simplified Chinese and English pages for [DPS](https://github.com/baixiaoxiao831/LC2-DPS) and [LootLens](https://github.com/baixiaoxiao831/LC2-LootLens). Install only the plugins you use.

### Integrate your own plugin

Read the [API v1 guide](sdk/README.md) and [sample plugin](sdk/ExamplePlugin.cs). Include `sdk/LC2SettingsBridge.cs` in your project, declare a soft dependency, then pass existing BepInEx config entries to `RegisterPage` or `RegisterPageEx`. When ModSettings is absent, registration returns `false` and your plugin can keep running.

- `src/Menu/` handles the menu, controller navigation and built-in pages. Preview images live in `assets/previews/`.
- `src/Integration/` handles registration, validation and config bindings.
- `-Test` builds the example and checks registration, paging, saving and resets. Players only need the main plugin.

### Build and install

1. On Windows, install PowerShell 7 and the .NET 9 SDK. You also need a local copy of Lost Castle 2 with [BepInEx 6](https://github.com/BepInEx/BepInEx) for Unity IL2CPP x64.
2. Run the game once with BepInEx, wait for the main menu, then exit. Check for `dotnet/`, `BepInEx/core/` and `BepInEx/interop/LC2.Core.dll` in the game folder.
3. Run these commands from the repository root. Enter the full game folder path without quotes. Omit `-Test` to skip the offline checks.

```powershell
$env:LC2_GAME_DIR = (Read-Host "Lost Castle 2 folder")
pwsh -NoProfile -File ./build.ps1 -GameDir $env:LC2_GAME_DIR -Test
```

The script builds and tests the plugin. To install it, close the game and copy `bin/Release/net6.0/LC2ModSettings.dll` to `BepInEx/plugins/` in your game folder. Keep only one copy of the plugin. After a game update, let BepInEx regenerate the interop assemblies before retesting.

This unofficial mod is available under the [MIT License](LICENSE). The game, loader and generated assemblies are supplied by your installation and are excluded from this repository.
