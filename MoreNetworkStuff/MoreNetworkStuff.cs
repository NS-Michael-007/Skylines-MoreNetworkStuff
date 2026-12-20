using System;
using System.Linq;
using AdvancedBuildingsEditor.OptionsFramework;
using ICities;

namespace MoreNetworkStuff
{
    /// <summary>
    /// 合并后的模组入口：
    /// - 网络放置增强（原 More Network Stuff）
    /// - 资产编辑器高级建筑编辑（原 Advanced Buildings Editor，GPL-3.0，bloodypenguin）
    /// </summary>
    public class MoreNetworkStuff : IUserMod
    {
        public string Name => "More Network Stuff";

        public string Description =>
            "Adds more network stuff to place, plus the Advanced Buildings Editor tools in the asset editor";

        public void OnSettingsUI(UIHelperBase helper)
        {
            // 原 Advanced Buildings Editor 的设置项与工具按钮
            helper.AddOptionsGroup<AdvancedBuildingsEditor.Options>();
            helper.AddButton("Refresh Sub-Buildings Editor Definitions",
                AdvancedBuildingsEditor.SubBuildingsEnablerFormat.InitializeBuildingsWithSubBuildings);
        }
    }
}
