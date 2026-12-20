# Skylines-MoreNetworkStuff

**More Network Stuff** mod for *Cities: Skylines* (1.x), now merged with **Advanced Buildings Editor**.

This repository is a GPL-3.0 work derived from two mods originally written by [bloodypenguin](https://github.com/bloodypenguin):

| 来源 | 仓库 | 备注 |
|---|---|---|
| More Network Stuff | `bloodypenguin/Skylines-MoreNetworkStuff` | 本仓库的基础；已迁移到 Harmony（commit `e84dfc8`） |
| Advanced Buildings Editor | `bloodypenguin/Skylines-AdvancedBuildingsEdtior` | 已合并进同一个程序集（来源 commit `72b3895`） |

修改与合并细节见 [NOTICE.md](NOTICE.md)。

## 功能

### More Network Stuff（原有）

- 在游戏、地图编辑器、资产编辑器里放开更多可放置的网络：货运连接、船坞/码头、人行连接（地面/地下/内部）、公交站连接线、飞机跑道/滑行道/停机位等
- 资产编辑器里把运河、护岸、城堡墙等水面与景观网络归入 Beautification 的路径分类，方便搭配
- 为这些网络提供面板缩略图与提示图

### Advanced Buildings Editor（合并进来）

- 资产编辑器里放置 prop / tree 时解除 64 个上限，并按特殊点类型单独计数
- 特殊点（spawn / despawn / truck spawn / truck despawn）自动放置与清理，颜色区分
- 装饰（BuildingDecoration）重新加载、子建筑（sub-buildings）刷新、路段解锁、清理人行连接
- 资产编辑器左上角 **Advanced Building Editor** 面板：Bulldoze Ped. Connections、Unlock All Segments、Clear spawn points、Clear props、Reload Decorations、Auto-place spawn points、Reload sub-buildings
- 设置页新增：Save precise special points positions、Save precise paths positions，以及 Refresh Sub-Buildings Editor Definitions 按钮

## 构建

- Visual Studio 2022/2026 或 MSBuild，**.NET Framework 3.5** 目标，AnyCPU
- 需要引用游戏目录下的 `Assembly-CSharp.dll`、`ColossalManaged.dll`、`ICities.dll`、`UnityEngine.dll`（默认路径 `D:\SteamLibrary\steamapps\common\Cities_Skylines\Cities_Data\Managed`）
- Harmony 由订阅 *Harmony 2.2*（工坊 `2040656402`）提供，勿把 `CitiesHarmony.Harmony.dll` 一起打包进模组目录
- 编译后自动把 DLL 复制到 `%LOCALAPPDATA%\Colossal Order\Cities_Skylines\Addons\Mods\MoreNetworkStuff`

> 从单独的 Advanced Buildings Editor 模组升级到本合并版时，请先删除/取消订阅旧的 Advanced Buildings Editor，否则两个 DLL 会各自部署一遍 detour。

## 许可证

本项目以 **GNU General Public License v3.0** 分发，见 [LICENSE](LICENSE)。

由于合并了 GPL-3.0 的 Advanced Buildings Editor 代码，整个程序集（包括 More Network Stuff 部分）都以 GPL-3.0 发布，并保留原作者版权声明。若你分发二进制（例如 Steam 创意工坊条目），请同时提供本仓库链接作为对应源码。
