using System;
using System.Linq;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Globalization;
using ColossalFramework.UI;
using HarmonyLib;
using ICities;
using MoreNetworkStuff.Detours;
using MoreNetworkStuff.Redirection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MoreNetworkStuff
{
    public class LoadingExtension : LoadingExtensionBase
    {
        // 供 Harmony 补丁访问，改为 internal 或 public
        internal static FieldInfo _uiCategoryfield = typeof(PrefabInfo).GetField("m_UICategory", BindingFlags.NonPublic | BindingFlags.Instance);

        // 记录当前游戏模式
        public static AppMode CurrentMode { get; private set; }

        private static Harmony _harmony;
        private static bool _isPatched = false;

        public static readonly string[] ConnectionNetworks =
        {
            "Cargo Connection", "Ship Dock", "Ship Dockway", "Pedestrian Connection",
            "Pedestrian Connection Surface", "Pedestrian Connection Underground",
            "Pedestrian Connection Inside", "Bus Station Stop", "Bus Station Way",
        };

        public override void OnCreated(ILoading loading)
        {
            base.OnCreated(loading);

            // 记录当前模式
            CurrentMode = loading.currentMode;

            // 应用 Harmony 补丁（确保只应用一次）
            if (!_isPatched)
            {
                _harmony = new Harmony("com.ns-michael-007.morenetworkstuff");
                _harmony.PatchAll();
                _isPatched = true;
            }

            // 处理 Detours 和 Redirection（保留原逻辑）
            switch (CurrentMode)
            {
                case AppMode.Game:
                    Redirector<DefaultToolGameDetour>.Deploy();
                    Redirector<PublicTransportPanelGameDetour>.Deploy();
                    break;
                case AppMode.MapEditor:
                case AppMode.AssetEditor:
                    if (CurrentMode == AppMode.AssetEditor)
                    {
                        Redirector<RoadsGroupPanelAssetEditorDetour>.Deploy();
                    }
                    Redirector<GeneratedGroupPanelAssetAndMapEditorDetour>.Deploy();
                    Redirector<RoadsPanelAssetAndMapEditorDetour>.Deploy();
                    break;
                case AppMode.ThemeEditor:
                case AppMode.ScenarioEditor:
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }

            // 资产编辑器高级建筑编辑（原 Advanced Buildings Editor）
            AdvancedBuildingsEditor.AssetEditorIntegration.OnCreated(CurrentMode);
        }

        // 改为 public static，供 Harmony 补丁调用
        public static void OnPreInitializationTI(TransportInfo info)
        {
            if (info?.name != "Airplane")
            {
                return;
            }
            info.m_pathVisibility = ItemClass.Availability.GameAndMap;
        }

        // 改为 public static，供 Harmony 补丁调用
        public static void OnPreInitializationInGameAndMapEditor(NetInfo info)
        {
            if (info?.name == null)
            {
                return;
            }
            if (info.name == "Airplane Path" || info.name == "Ship Path")
            {
                info.m_availableIn = ItemClass.Availability.GameAndMap;
            }
            if (info.name == "Pedestrian Connection" || info.name.Contains("Canal"))
            {
                info.m_availableIn = ItemClass.Availability.All;
            }
        }

        // 改为 public static，供 Harmony 补丁调用
        public static void OnPreInitializationAssetEditor(NetInfo info)
        {
            if (!(info.name?.Contains("Pedestrian Connection") ?? false))
            {
                return;
            }
            info.m_class.m_service = ItemClass.Service.Beautification;
            _uiCategoryfield.SetValue(info, "BeautificationPaths");
            var ai = info.GetComponent<PedestrianPathAI>();
            ai.m_tunnelInfo = info;
            ai.m_bridgeInfo = info;
            ai.m_elevatedInfo = info;
            ai.m_slopeInfo = info;
        }

        public override void OnLevelLoaded(LoadMode mode)
        {
            base.OnLevelLoaded(mode);

            // 【删除了 IsHooked() 检查，不再依赖 Prefab Hook 弹窗】

            if (mode == LoadMode.LoadGame || mode == LoadMode.NewGame || mode == LoadMode.NewGameFromScenario)
            {
                Redirector<DefaultToolGameDetour>.Deploy();
            }
            else if (mode == LoadMode.LoadAsset || mode == LoadMode.NewAsset)
            {
                var pedestrianConnection = PrefabCollection<NetInfo>.FindLoaded("Pedestrian Connection");
                if (pedestrianConnection != null) // 增加空检查防止崩溃
                {
                    pedestrianConnection.m_class.m_layer = ItemClass.Layer.Default | ItemClass.Layer.MetroTunnels;
                }
            }

            var locale = (Locale)typeof(LocaleManager).GetField("m_Locale", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(SingletonLite<LocaleManager>.instance);
            var field = typeof(PrefabInfo).GetField("m_UICategory", BindingFlags.Instance | BindingFlags.NonPublic);

            for (uint i = 0; i < PrefabCollection<NetInfo>.PrefabCount(); i++)
            {
                var info = PrefabCollection<NetInfo>.GetPrefab(i);
                if (info == null) continue;

                var key = new Locale.Key { m_Identifier = "NET_TITLE", m_Key = info.name };
                if (!locale.Exists(key)) locale.AddLocalizedString(key, Localization.AssetName(info.name));

                key = new Locale.Key { m_Identifier = "NET_DESC", m_Key = info.name };
                if (!locale.Exists(key)) locale.AddLocalizedString(key, Localization.AssetName(info.name));

                var thumb = Util.LoadTextureFromAssembly($"{typeof(MoreNetworkStuff).Name}.resource.thumb.png", false);
                var tooltip = Util.LoadTextureFromAssembly($"{typeof(MoreNetworkStuff).Name}.resource.tooltip.png", false);
                var atlas = Util.CreateAtlas(new[] { thumb, tooltip });

                if (ConnectionNetworks.Contains(info.name))
                {
                    info.m_Atlas = atlas;
                    info.m_Thumbnail = thumb.name;
                    info.m_InfoTooltipAtlas = atlas;
                    info.m_InfoTooltipThumbnail = tooltip.name;
                    info.m_maxHeight = 5;
                    info.m_minHeight = -5;
                }
                else if (mode == LoadMode.LoadAsset || mode == LoadMode.NewAsset)
                {
                    var category = (string)field.GetValue(info);
                    if (category == "LandscapingWaterStructures")
                    {
                        field.SetValue(info, "BeautificationPaths");
                    }
                }
            }

            switch (mode)
            {
                case LoadMode.NewGame:
                case LoadMode.LoadGame:
                case LoadMode.NewGameFromScenario:
                    RefreshPanelInGame();
                    break;
            }

            // 资产编辑器里的网络名按当前语言显示（补官方中文缺的条目）
            Localization.ApplyNetworkNameOverrides();

            // 资产编辑器高级建筑编辑（原 Advanced Buildings Editor）
            AdvancedBuildingsEditor.AssetEditorIntegration.OnLevelLoaded(mode);
        }

        private static UIButton MakeButton(UIComponent component, string t)
        {
            UIButton b = (UIButton)component.AddUIComponent(typeof(UIButton));
            b.text = t;
            b.width = 200;
            b.height = 24;
            b.normalBgSprite = "ButtonMenu";
            b.disabledBgSprite = "ButtonMenuDisabled";
            b.hoveredBgSprite = "ButtonMenuHovered";
            b.focusedBgSprite = "ButtonMenuFocused";
            b.pressedBgSprite = "ButtonMenuPressed";
            b.textColor = new Color32(255, 255, 255, 255);
            b.disabledTextColor = new Color32(7, 7, 7, 255);
            b.hoveredTextColor = new Color32(7, 132, 255, 255);
            b.focusedTextColor = new Color32(255, 255, 255, 255);
            b.pressedTextColor = new Color32(30, 30, 44, 255);
            b.playAudioEvents = true;
            b.isTooltipLocalized = false;
            return b;
        }

        public override void OnLevelUnloading()
        {
            base.OnLevelUnloading();
            Redirector<DefaultToolGameDetour>.Revert();
            AdvancedBuildingsEditor.AssetEditorIntegration.OnLevelUnloading();
            var initializer = GameObject.Find("MoreNetworkStuffInitializer");
            if (initializer != null)
            {
                Object.Destroy(initializer);
            }
        }

        public override void OnReleased()
        {
            base.OnReleased();
            Redirector<DefaultToolGameDetour>.Revert();
            Redirector<GeneratedGroupPanelAssetAndMapEditorDetour>.Revert();
            Redirector<PublicTransportPanelGameDetour>.Revert();
            Redirector<RoadsPanelAssetAndMapEditorDetour>.Revert();
            Redirector<RoadsGroupPanelAssetEditorDetour>.Revert();

            // 资产编辑器高级建筑编辑（原 Advanced Buildings Editor）
            AdvancedBuildingsEditor.AssetEditorIntegration.OnReleased();

            // 【删除了 PrefabHook 的 Revert 调用】

            // 可选：如果你需要完全卸载 Harmony 补丁，可以在这里调用
            // if (_harmony != null) _harmony.UnpatchAll("com.yourname.morenetworkstuff");
        }

        private static void RefreshPanelInGame()
        {
            new GameObject("MoreNetworkStuffInitializer").AddComponent<Initializer>();
        }

        private class Initializer : MonoBehaviour
        {
            private void Update()
            {
                var pathsPanel = GameObject.Find("LandscapingPathsPanel");
                var beautificationPanel = pathsPanel?.GetComponent<BeautificationPanel>();
                beautificationPanel?.RefreshPanel();
                Destroy(this);
            }
        }
    }
}