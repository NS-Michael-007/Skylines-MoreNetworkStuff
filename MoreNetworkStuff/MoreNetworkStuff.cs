using System;
using System.Linq;
using AdvancedBuildingsEditor.OptionsFramework;
using ColossalFramework.UI;
using ICities;
using UnityEngine;

namespace MoreNetworkStuff
{
    /// <summary>
    /// 合并后的模组入口：
    /// - 网络放置增强（原 More Network Stuff）
    /// - 资产编辑器高级建筑编辑（原 Advanced Buildings Editor，GPL-3.0，bloodypenguin）
    /// 界面文案统一走 Localization.T，支持英文/中文切换（切换后重启游戏生效）。
    /// </summary>
    public class MoreNetworkStuff : IUserMod
    {
        // 模组名称与描述属于仓库/工坊标识，固定英文，不跟随语言设置
        public string Name
        {
            get { return "More Network Stuff"; }
        }

        public string Description
        {
            get
            {
                return "Adds more network stuff to place, plus the Advanced Buildings Editor tools in the asset editor";
            }
        }

        public void OnSettingsUI(UIHelperBase helper)
        {
            // 游戏不保证应用 AddDropdown 的初始索引，这里把当前语言放在第一项，保证显示与实际一致
            var current = Localization.Current;
            var label = Localization.T("Language (takes effect after restarting the game)");
            UIDropDown dropdown;
            if (current == ModLanguage.Chinese)
            {
                dropdown = (UIDropDown)helper.AddDropdown(label, new[] { "中文", "English" }, 0,
                    sel => Localization.Set(sel == 0 ? ModLanguage.Chinese : ModLanguage.English));
            }
            else
            {
                dropdown = (UIDropDown)helper.AddDropdown(label, new[] { "English", "中文" }, 0,
                    sel => Localization.Set(sel == 0 ? ModLanguage.English : ModLanguage.Chinese));
            }
            ShrinkHintLabel(dropdown);

            // 原 Advanced Buildings Editor 的设置项与工具按钮
            helper.AddOptionsGroup<AdvancedBuildingsEditor.Options>();
            helper.AddButton(Localization.T("Refresh Sub-Buildings Editor Definitions"),
                AdvancedBuildingsEditor.SubBuildingsEnablerFormat.InitializeBuildingsWithSubBuildings);
        }

        /// <summary>把语言说明压成小字（8px 左右），不挤占设置页版面。</summary>
        private static void ShrinkHintLabel(UIDropDown dropdown)
        {
            try
            {
                if (dropdown == null || dropdown.parent == null)
                {
                    return;
                }
                var hint = dropdown.parent.Find<UILabel>("label");
                if (hint != null)
                {
                    hint.textScale = 0.6f;
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MoreNetworkStuff] 调整语言提示字号失败: " + e.Message);
            }
        }
    }
}
