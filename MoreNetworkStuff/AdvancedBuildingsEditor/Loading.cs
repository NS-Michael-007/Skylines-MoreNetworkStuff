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
using System.Collections;
using ColossalFramework;

namespace AdvancedBuildingsEditor
{
    public class Loading
    {
        public static void QueueLoadingAction(Action action)
        {
            Singleton<LoadingManager>.instance.QueueLoadingAction(ActionWrapper(action));
        }

        public static void QueueLoadingAction(IEnumerator action)
        {
            Singleton<LoadingManager>.instance.QueueLoadingAction(action);
        }

        private static IEnumerator ActionWrapper(Action a)
        {
            a.Invoke();
            yield break;
        }
    }
}