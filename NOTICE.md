# NOTICE — 上游来源与修改声明

本仓库包含来自以下上游项目的代码，均以 **GNU General Public License v3.0** 授权。原版权归各上游作者所有。

## 1. More Network Stuff

- 上游：<https://github.com/bloodypenguin/Skylines-MoreNetworkStuff>
- 本仓库基线：分支 `More-Network-Stuff-(Harmony-Updated)`，commit `e84dfc8`（"Migrate to Harmony"）
- 该分支的 Harmony 迁移由 NS-Michael-007 完成

## 2. Advanced Buildings Editor

- 上游：<https://github.com/bloodypenguin/Skylines-AdvancedBuildingsEdtior>
- 合并来源：commit `72b3895`
- 涉及文件：`MoreNetworkStuff/AdvancedBuildingsEditor/` 下的全部 `.cs`（含 `Detours/`、`OptionsFramework/`）

## 2026-12-20 合并修改内容

1. 将 Advanced Buildings Editor 源码复制到 `MoreNetworkStuff/AdvancedBuildingsEditor/`，**保留原命名空间 `AdvancedBuildingsEditor.*`**，便于与上游逐文件比对。
2. 删除其重复的 `Mod : IUserMod` 与 `LoadingExtension : LoadingExtensionBase`；生命周期改由 `MoreNetworkStuff.LoadingExtension` 统一分派到 `AdvancedBuildingsEditor.AssetEditorIntegration`（一个程序集只允许一个 `IUserMod` 和一个 `LoadingExtensionBase`）。
3. 统一 detour 库：全部改用 `MoreNetworkStuff.Redirection`，删除 ABE 自带的同名副本（两者实现一致，仅命名空间与两行调试日志开关不同）。
4. 设置页合并进 `MoreNetworkStuff.OnSettingsUI`：ABE 的选项组与 Refresh 按钮与 MNS 原有设置共存。
5. Harmony 实例 ID 由占位的 `com.yourname.morenetworkstuff` 改为 `com.ns-michael-007.morenetworkstuff`。
6. `AdvancedBuildingsEditor.Util.AssemblyDirectory` 中的模组识别由 `is Mod` 改为 `is MoreNetworkStuff.MoreNetworkStuff`。
7. 程序集版本提升为 `1.1.0.0`，`AssemblyTitle` 保持 `More Network Stuff`。
8. 因包含 GPL-3.0 代码，整个程序集以 GPL-3.0 分发。

## 源码可得性（GPL v3 §6）

二进制分发（Steam 创意工坊条目）对应的完整对应源码即本仓库。若工坊描述中没有直接链接，请在工坊页面注明本仓库地址。
