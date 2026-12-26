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
using System.Collections.Generic;
using AdvancedBuildingsEditor.Detours;
using ColossalFramework.UI;
using MoreNetworkStuff;
using UnityEngine;

namespace AdvancedBuildingsEditor
{
    public class Panel : UIPanel
    {

        private PropInfo cachedPropToolProp = null;
        private int cachedPropCount = -1;
        public static Dictionary<SpecialPointType, int> specialPointTypeCount = new();

        // 本地化：记录标题与各按钮，语言切换时就地换文案
        private UILabel _titleLabel;
        private readonly Dictionary<string, UIButton> _localizedButtons = new Dictionary<string, UIButton>();
        private int _languageRevision = -1;
        public override void Start()
        {
            base.Start();
            specialPointTypeCount = new Dictionary<SpecialPointType, int>();
            cachedPropCount = -1;
            this.name = "AdvancedBuildingsEditor";
            this.width = 230f;
            this.height = 222f;
            this.backgroundSprite = "MenuPanel2";
            this.canFocus = true;
            this.isInteractive = true;
            this.isVisible = true;
            this.relativePosition = new Vector3(10f, 10f);
            UILabel uiLabel = this.AddUIComponent<UILabel>();
            uiLabel.name = "Title";
            uiLabel.text = Localization.T("Advanced Building Editor");
            _titleLabel = uiLabel;
            uiLabel.textAlignment = UIHorizontalAlignment.Center;
            // 标题横跨整个面板宽度再居中：中文比英文短，按旧宽度算偏移会把标题推到一侧
            uiLabel.autoSize = false;
            uiLabel.width = this.width;
            uiLabel.height = 30f;
            uiLabel.relativePosition = new Vector3(0f, 10f);
            UIDragHandle uiDragHandle1 = this.AddUIComponent<UIDragHandle>();
            uiDragHandle1.name = "TitleBar";
            uiDragHandle1.width = this.width;
            uiDragHandle1.height = 50f;
            uiDragHandle1.target = this;
            uiDragHandle1.relativePosition = new Vector3(0f, 0f);
            UIPanel uiPanel1 = this.AddUIComponent<UIPanel>();
            uiPanel1.anchor = UIAnchorStyle.Top | UIAnchorStyle.Left | UIAnchorStyle.Right;
            uiPanel1.transform.localPosition = Vector3.zero;
            uiPanel1.width = this.width;
            uiPanel1.height = this.height - 50f;
            uiPanel1.autoLayout = true;
            uiPanel1.autoLayoutDirection = LayoutDirection.Vertical;
            uiPanel1.autoLayoutPadding = new RectOffset(0, 0, 0, 1);
            uiPanel1.autoLayoutStart = LayoutStart.TopLeft;
            uiPanel1.relativePosition = new Vector3(6f, 50f);
            UIPanel uiPanel2 = uiPanel1.AddUIComponent<UIPanel>();
            string str1 = "SelectionPanel";
            uiPanel2.name = str1;
            double num1 = (double)uiPanel1.width;
            uiPanel2.width = (float)num1;
            double num2 = 30.0;
            uiPanel2.height = (float)num2;
            int num3 = 1;
            uiPanel2.autoLayout = num3 != 0;
            int num4 = 0;
            uiPanel2.autoLayoutDirection = (LayoutDirection)num4;
            RectOffset rectOffset1 = new RectOffset(0, 5, 0, 0);
            uiPanel2.autoLayoutPadding = rectOffset1;

            var bcButton = UIUtil.CreateButton(this, Localization.T("Bulldoze Ped. Connections"));
            _localizedButtons["Bulldoze Ped. Connections"] = bcButton;
            bcButton.relativePosition = new Vector3(5, 40);
            bcButton.eventClick +=
            (comp, param) =>
            {
                Scripts.BulldozePedestrianConnections();
            };
//            var seButton = UIUtil.CreateButton(this, "Make All Segments Editable");
            var seButton = UIUtil.CreateButton(this, Localization.T("Unlock All Segments"));
            _localizedButtons["Unlock All Segments"] = seButton;
            seButton.relativePosition = new Vector3(5, 66);
            seButton.eventClick += (comp, param) =>
            {
                SimulationManager.instance.AddAction(() =>
                {
                    Scripts.MakeAllSegmentsEditable();
                });
            };

            var clearSpecialPointsButton = UIUtil.CreateButton(this, Localization.T("Clear spawn points"));
            _localizedButtons["Clear spawn points"] = clearSpecialPointsButton;
            clearSpecialPointsButton.relativePosition = new Vector3(5, 92);
            clearSpecialPointsButton.eventClicked += (component, param) =>
            {
                SimulationManager.instance.AddAction(() =>
                {
                    Scripts.ClearProps(true);
                });
            };

            var clearPropsButton = UIUtil.CreateButton(this, Localization.T("Clear props"));
            _localizedButtons["Clear props"] = clearPropsButton;
            clearPropsButton.relativePosition = new Vector3(5, 118);
            clearPropsButton.eventClicked += (component, param) =>
            {
                SimulationManager.instance.AddAction(() =>
                {
                    Scripts.ClearProps();
                });
            };

            var reloadDecorationsButton = UIUtil.CreateButton(this, Localization.T("Reload Decorations"));
            _localizedButtons["Reload Decorations"] = reloadDecorationsButton;
            reloadDecorationsButton.relativePosition = new Vector3(5, 144);
            reloadDecorationsButton.eventClicked += (component, param) =>
            {
                SimulationManager.instance.AddAction(() =>
                {
                    TerrainModify.UpdateArea(-500f, -500f, 500f, 500f, true, true, true);
                    BuildingDecoration.ClearDecorations();
                });

                SimulationManager.instance.AddAction(() =>
                {
                    TerrainModify.UpdateArea(-500f, -500f, 500f, 500f, true, true, true);
                    BuildingDecoration.LoadDecorations((BuildingInfo)ToolsModifierControl.toolController.m_editPrefabInfo);
                });
            };

            var autoPlaceSpecialPointsButton = UIUtil.CreateButton(this, Localization.T("Auto-place spawn points"));
            _localizedButtons["Auto-place spawn points"] = autoPlaceSpecialPointsButton;
            autoPlaceSpecialPointsButton.relativePosition = new Vector3(5, 170);
            autoPlaceSpecialPointsButton.eventClicked += (component, param) =>
            {
                SimulationManager.instance.AddAction(Scripts.AutoPlaceSpecialPoints);
            };

            var addSubBuildingButton = UIUtil.CreateButton(this, Localization.T("Reload sub-buildings"));
            _localizedButtons["Reload sub-buildings"] = addSubBuildingButton;
            addSubBuildingButton.relativePosition = new Vector3(5, 196);
            addSubBuildingButton.eventClicked += (component, param) =>
            {
                var panel = GameObject.FindObjectOfType<DecorationPropertiesPanel>();
                SimulationManager.instance.AddAction(() =>
                {
                    TerrainModify.UpdateArea(-500f, -500f, 500f, 500f, true, true, true);
                    DecorationPropertiesPanelDetour.ClearBuildings(panel);
                });
                SimulationManager.instance.AddAction(() =>
                {
                    TerrainModify.UpdateArea(-500f, -500f, 500f, 500f, true, true, true);
                    DecorationPropertiesPanelDetour.CreateSubBuildings(panel, (BuildingInfo)ToolsModifierControl.toolController.m_editPrefabInfo);
                });
            };
        }

        public override void Update()
        {
            if (_languageRevision != Localization.Revision)
            {
                ApplyLanguage();
            }

            isVisible = ToolsModifierControl.toolController.m_editPrefabInfo is BuildingInfo;
            if (!isVisible)
            {
                cachedPropCount = -1;
                cachedPropToolProp = null;
                return;
            }

            var propTool = ToolsModifierControl.toolController.CurrentTool as PropTool;
            if (propTool == null)
            {
                cachedPropToolProp = null;
            }
            else if (cachedPropToolProp != propTool.m_prefab || cachedPropCount != PropManager.instance.m_propCount)
            {
                var specialPointType = SpecialPoints.GetSpecialPointType(propTool.m_prefab);
                if (specialPointType != SpecialPointType.Unknown)
                {
                    specialPointTypeCount[specialPointType] = SpecialPoints.CountSpecialPoints(specialPointType);
                }
                cachedPropToolProp = propTool.m_prefab;
                cachedPropCount = PropManager.instance.m_propCount;
            }
            
            if (Input.GetKey(KeyCode.Escape))
            {
                if (ToolsModifierControl.GetCurrentTool<BuildingTool>() == null)
                {
                    return;
                }
                ToolsModifierControl.SetTool<DefaultTool>();
                ToolsModifierControl.GetTool<BuildingTool>().m_prefab = null;
            }
        }

        private void ApplyLanguage()
        {
            _languageRevision = Localization.Revision;
            if (_titleLabel != null)
            {
                _titleLabel.text = Localization.T("Advanced Building Editor");
            }
            foreach (var pair in _localizedButtons)
            {
                if (pair.Value != null)
                {
                    pair.Value.text = Localization.T(pair.Key);
                }
            }
        }
    }
}
