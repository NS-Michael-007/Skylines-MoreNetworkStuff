using AdvancedBuildingsEditor.Detours;
using ColossalFramework.UI;
using ICities;
using MoreNetworkStuff.Redirection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdvancedBuildingsEditor
{
    /// <summary>
    /// 原 Advanced Buildings Editor 的 LoadingExtension 逻辑集中到这里，
    /// 由 MoreNetworkStuff.LoadingExtension 在同一个程序集里统一分派，
    /// 避免同时存在两个 LoadingExtensionBase 导致加载器只认一个。
    /// </summary>
    public static class AssetEditorIntegration
    {
        private static bool _initialized;

        public static PropInitializer Container;

        public static void OnCreated(AppMode mode)
        {
            if (mode != AppMode.AssetEditor)
            {
                return;
            }
            EnsureContainer();
        }

        public static void OnLevelLoaded(LoadMode mode)
        {
            if (mode != LoadMode.LoadAsset && mode != LoadMode.NewAsset)
            {
                Reset();
                Redirector<PropManagerDetour>.Revert();
                Redirector<TreeManagerDetour>.Revert();
                return;
            }
            if (_initialized)
            {
                return;
            }
            EnsureContainer();
            Container.SetupPropColors();

            Redirector<BuildingDecorationDetour>.Deploy();
            Redirector<PropManagerDetour>.Deploy();
            Redirector<TreeManagerDetour>.Deploy();
            Redirector<AssetEditorChirpPanelDetour>.Deploy();
            Redirector<DecorationPropertiesPanelDetour>.Deploy();
            SubBuildingsEnablerFormat.InitializeBuildingsWithSubBuildings();
            PropertiesPanelLocalizer.Ensure();

            UIView.GetAView().AddUIComponent(typeof(Panel));
            _initialized = true;
        }

        public static void OnLevelUnloading()
        {
            Redirector<PropManagerDetour>.Revert();
            Redirector<TreeManagerDetour>.Revert();
        }

        public static void OnReleased()
        {
            Reset();
            _initialized = false;
        }

        private static void EnsureContainer()
        {
            if (Container != null)
            {
                return;
            }
            Container = new GameObject("SubBuildingsEditor").AddComponent<PropInitializer>();
        }

        private static void Reset()
        {
            PropertiesPanelLocalizer.Destroy();
            DestroyContainer();
            Redirector<BuildingDecorationDetour>.Revert();
            Redirector<AssetEditorChirpPanelDetour>.Revert();
            Redirector<DecorationPropertiesPanelDetour>.Revert();
        }

        private static void DestroyContainer()
        {
            if (Container == null)
            {
                return;
            }
            Object.Destroy(Container.gameObject);
            Container = null;
        }
    }
}
