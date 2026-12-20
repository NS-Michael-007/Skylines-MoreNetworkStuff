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
using System.Runtime.CompilerServices;
using MoreNetworkStuff.Redirection;

namespace AdvancedBuildingsEditor.Detours
{
    [TargetType(typeof(DecorationPropertiesPanel))]
    public class DecorationPropertiesPanelDetour : DecorationPropertiesPanel
    {
        [MethodImpl(MethodImplOptions.NoInlining)]
        [RedirectReverse]
        public static void CreateSubBuildings(DecorationPropertiesPanel panel, BuildingInfo info)
        {
            UnityEngine.Debug.Log("Lalala");
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        [RedirectReverse]
        public static void ClearBuildings(DecorationPropertiesPanel panel)
        {
            UnityEngine.Debug.Log("Lalala");
        }
    }
}