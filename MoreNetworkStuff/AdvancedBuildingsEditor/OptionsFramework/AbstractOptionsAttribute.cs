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
using System;

namespace AdvancedBuildingsEditor.OptionsFramework
{
    public abstract class AbstractOptionsAttribute : Attribute 
    {
        protected AbstractOptionsAttribute(string description, string group)
        {
            Description = description;
            Group = group;
        }

        public string Description { get; }
        public string Group { get; }
    }
}