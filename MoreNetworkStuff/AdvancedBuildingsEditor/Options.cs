// -----------------------------------------------------------------------------
// Ported from Skylines-AdvancedBuildingsEdtior
//   https://github.com/bloodypenguin/Skylines-AdvancedBuildingsEdtior
//   Original code Copyright (c) bloodypenguin and contributors, GPL-3.0.
// Modified on 2026-12-20 by NS-Michael-007 to merge the Advanced Buildings
//   Editor feature set into the More Network Stuff assembly:
//   - using 指令改为引用统一的 MoreNetworkStuff.Redirection detour 库；
//   - 生命周期入口改为由 MoreNetworkStuff.LoadingExtension 分派。
// This file remains licensed under GPL-3.0. See LICENSE and NOTICE.md.
// -----------------------------------------------------------------------------
using AdvancedBuildingsEditor.OptionsFramework;

namespace AdvancedBuildingsEditor
{
    public class Options : IModOptions
    {

        public Options()
        {
            PreciseSpecialPointsPostions = false;
            PrecisePathsPostions = false;
        }

        [Checkbox("Save precise special points positions (use m_editPrefabInfo values instead of marker props)")]
        public bool PreciseSpecialPointsPostions { get; private set; }

        [Checkbox("Save precise paths positions (use m_editPrefabInfo values instead of placed networks)")]
        public bool PrecisePathsPostions { get; private set; }

        public string FileName => "CSL-AdvancedBuildingsEditor";
    }
}