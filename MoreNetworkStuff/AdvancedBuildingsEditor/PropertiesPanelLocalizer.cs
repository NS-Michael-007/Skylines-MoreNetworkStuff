using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using ColossalFramework.UI;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AdvancedBuildingsEditor
{
    /// <summary>
    /// 拦截面板的分组创建（FindGroup），在分组刚建好时就按对照表替换标题文本。
    /// 分组标题不是普通 UILabel（轮询扫不到），只能在这里处理。
    /// </summary>
    [HarmonyPatch(typeof(DecorationPropertiesPanel), "FindGroup")]
    public static class FindGroupLocalizationPatch
    {
        [HarmonyPostfix]
        public static void Postfix(DecorationPropertiesPanel __instance, string group)
        {
            if (__instance == null || group == null)
            {
                return;
            }
            if (MoreNetworkStuff.Localization.Current != MoreNetworkStuff.ModLanguage.Chinese)
            {
                return;
            }
            PropertiesPanelLocalizer.TranslateGroupHeader(__instance, group);
        }
    }

    /// <summary>
    /// 资产编辑器右侧“属性”面板（DecorationPropertiesPanel）的界面文字汉化。
    /// 面板文字来自游戏代码里写死的英文串与构建时拼出来的 UI，不走 Locale 本地化表，
    /// 所以只能在显示后按对照表替换文本。这里只改显示层：
    /// 不碰 prefab、不碰网络层、不碰 ABE 的任何挂钩，功能不受影响。
    /// 面板里的分组标题/下拉/展开字段是分批创建的，每轮扫描都重新收集。
    /// 未识别的英文标签会以 [MNS-PANEL-TEXT] 前缀写进 output_log.txt，便于补全词表。
    /// </summary>
    public class PropertiesPanelLocalizer : MonoBehaviour
    {
        private const float ScanInterval = 0.3f;
        private const int MaxLogEntries = 300;

        private static PropertiesPanelLocalizer _instance;
        private static readonly Dictionary<System.Type, PropertyInfo> TextProperties =
            new Dictionary<System.Type, PropertyInfo>();

        private float _timer;
        private DecorationPropertiesPanel _panel;
        private readonly List<UILabel> _labels = new List<UILabel>(256);
        private readonly HashSet<string> _logged = new HashSet<string>();
        private readonly Dictionary<int, int> _rewriteCounts = new Dictionary<int, int>();
        /// <summary>标签被翻译前的英文原文：语言切回英文时按它写回去。</summary>
        private readonly Dictionary<int, string> _originals = new Dictionary<int, string>();
        private static readonly HashSet<string> _groupLogged = new HashSet<string>();

        private static readonly Regex ColorVariationRegex =
            new Regex(@"^Color Variation #(\d+)$", RegexOptions.Compiled);

        /// <summary>整串精确匹配的对照表（英文原文 -> 中文）。</summary>
        private static readonly Dictionary<string, string> Labels =
            new Dictionary<string, string>(System.StringComparer.Ordinal)
            {
                // 首行
                { "Width", "宽度" },
                { "Length", "长度" },
                { "Height", "高度" },
                { "Milestone", "里程碑" },
                { "Use template milestone", "使用模板里程碑" },
                { "Always unlocked", "始终解锁" },
                { "Basic Road Created", "已建造基础道路" },

                // 分组标题
                { "Building general", "建筑通用参数" },
                { "Gameplay common", "通用玩法参数" },
                { "Sub-meshes", "子网格" },
                { "Sub buildings", "子建筑" },
                { "Properties", "属性" },
                { "Electricity", "电力" },
                { "Water", "供水" },
                { "Sewage", "排污" },
                { "Pollution", "污染" },
                { "Garbage", "垃圾" },
                { "Fire Hazard", "火灾危险" },
                { "Fire Tolerance", "耐火等级" },
                { "Crime", "犯罪" },
                { "Entertainment", "娱乐" },
                { "Healthcare", "医疗" },
                { "Education", "教育" },
                { "Material", "材质" },
                { "Workers", "工人" },
                { "Tourists", "游客" },
                { "Trees", "树木" },
                { "Props", "道具" },
                { "Trailers", "拖挂" },
                { "Availability", "可用性" },
                { "Job Titles", "职位名称" },

                // 资源/成本
                { "Electricity Consumption", "耗电量" },
                { "Water Consumption", "耗水量" },
                { "Sewage Accumulation", "污水累积" },
                { "Garbage Accumulation", "垃圾累积" },
                { "Noise Accumulation", "噪音累积" },
                { "Noise Radius", "噪音半径" },
                { "Construction Cost", "建造成本" },
                { "Maintenance Cost", "维护费用" },

                // 教育/职位
                { "Uneducated Workers", "未受教育工人" },
                { "Educated Workers", "受教育工人" },
                { "Well Educated Workers", "良好教育工人" },
                { "Highly Educated Workers", "高等教育工人" },
                { "Uneducated Title", "未受教育职称" },
                { "Educated Title", "受教育职称" },
                { "Well Educated Title", "良好教育职称" },
                { "Highly Educated Title", "高等教育职称" },
                { "Uneducated title", "未受教育职称" },
                { "Educated title", "受教育职称" },
                { "Well Educated title", "良好教育职称" },
                { "Highly Educated title", "高等教育职称" },
                { "Female", "女性" },
                { "Male", "男性" },

                // 地形/外观
                { "Use color variations", "使用颜色变体" },
                { "Color variations", "颜色变体" },
                { "Color Variation", "颜色变体" },
                { "Circular", "环形" },
                { "Expand front yard", "扩展前院" },
                { "Flatten full area", "整平全部区域" },
                { "Flatten terrain", "平整地形" },
                { "Ground Offset", "地面偏移" },
                { "First Height", "首层高度" },
                { "Other Height", "其他层高度" },
                { "Floor Count", "楼层数" },
                { "Trailer count", "拖挂数量" },
                { "Trailer asset", "拖挂资产" },
                { "Last trailer", "末尾拖挂" },
                { "Trailer offset", "拖挂偏移" },
                { "Hide Main Mesh Cond.", "隐藏主网格条件" },
                { "Add New", "新增" },
                { "Add", "添加" },
                { "Remove", "移除" },
                { "Delete", "删除" },
                { "Position", "位置" },
                { "Angle", "角度" },
                { "Toggle Preview", "切换预览" },
                { "Toggle", "开关" },
                { "Name", "名称" },
                { "Value", "值" },
                { "Offset", "偏移" },
                { "Parked", "停放" },
                { "Required Conditions", "必需条件" },
                { "Required Conditions 2", "必需条件 2" },
                { "Forbidden Conditions", "禁止条件" },
                { "Forbidden Conditions 2", "禁止条件 2" },

                // 公园资产（ParkBuildingAI / ParkAI）额外字段：建筑面板没有，公园面板才出现
                { "Entertainment Accumulation", "娱乐值累积" },
                { "Entertainment Radius", "娱乐半径" },
                { "Park Type", "公园类型" },
                { "Attractiveness Accumulation", "吸引力累积" },
                { "Ticket Price", "门票价格" },
                { "Income", "收入" },
                { "Expenses", "支出" },
                { "Low Wealth Tourists", "低收入游客" },
                { "Medium Wealth Tourists", "中收入游客" },
                { "High Wealth Tourists", "高收入游客" },
                { "Seagulls", "海鸥" }
            };

        /// <summary>
        /// 多词短语表：整串没命中时按最长短语匹配，短语后面可以再跟数值。
        /// 公园资产的字段标签是游戏按 locale 键拼出来的英文（如 Visit Place Count 0），
        /// 中文包没有这些键，所以这里兜住它们。
        /// </summary>
        private static readonly Dictionary<string, string> Phrases =
            new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "Visit Place Count", "游客容量" },
                { "Visitors Until Next Level", "距下一等级的游客数" },
                { "Entertainment Until Next Level", "距下一等级的娱乐值" },
                { "Entertainment Accumulation", "娱乐值累积" },
                { "Entertainment Radius", "娱乐半径" },
                { "Attractiveness Accumulation", "吸引力累积" },
                { "Park Type", "公园类型" },
                { "Ticket Price", "门票价格" },
                { "Park Maintenance", "公园维护" },
                { "Electricity Consumption", "耗电量" },
                { "Water Consumption", "耗水量" },
                { "Sewage Accumulation", "污水累积" },
                { "Garbage Accumulation", "垃圾累积" },
                { "Noise Accumulation", "噪音累积" },
                { "Noise Radius", "噪音半径" },
                { "Construction Cost", "建造成本" },
                { "Maintenance Cost", "维护费用" },
                { "Fire Hazard", "火灾危险" },
                { "Fire Tolerance", "耐火等级" },
                { "Color Variation", "颜色变体" },
                { "Ground Offset", "地面偏移" },
                { "First Height", "首层高度" },
                { "Other Height", "其他层高度" },
                { "Floor Count", "楼层数" },
                { "Sub Meshes", "子网格" },
                { "Sub Mesh", "子网格" },
                { "Sub Buildings", "子建筑" },
                { "Sub Building", "子建筑" },
                { "Job Titles", "职位名称" },
                { "Job Title", "职位名称" },
                { "Use Template Milestone", "使用模板里程碑" }
            };

        /// <summary>
        /// 单词表：短语也没命中时逐词翻译，只有每一个词都能译出才替换整串，避免把资产名之类随便拆着翻。
        /// 仅用于 1–4 个词的短标签。
        /// </summary>
        private static readonly Dictionary<string, string> Words =
            new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "park", "公园" }, { "type", "类型" }, { "visit", "到访" },
                { "visitor", "游客" }, { "visitors", "游客" },
                { "entertainment", "娱乐" }, { "attractiveness", "吸引力" },
                { "accumulation", "累积" }, { "radius", "半径" },
                { "ticket", "门票" }, { "price", "价格" },
                { "income", "收入" }, { "expense", "支出" }, { "expenses", "支出" },
                { "maintenance", "维护" }, { "cost", "费用" }, { "construction", "建造" },
                { "electricity", "电力" }, { "water", "水" }, { "sewage", "污水" },
                { "garbage", "垃圾" }, { "noise", "噪音" }, { "pollution", "污染" },
                { "fire", "火灾" }, { "hazard", "危险" }, { "tolerance", "耐受" },
                { "level", "等级" }, { "area", "区域" }, { "capacity", "容量" },
                { "count", "数量" }, { "value", "值" }, { "name", "名称" },
                { "position", "位置" }, { "angle", "角度" }, { "direction", "方向" },
                { "effect", "效果" }, { "preview", "预览" }, { "animation", "动画" },
                { "gender", "性别" }, { "age", "年龄" }, { "phase", "阶段" },
                { "worker", "工人" }, { "workers", "工人" }, { "tourist", "游客" },
                { "tourists", "游客" }, { "mesh", "网格" }, { "meshes", "网格" },
                { "building", "建筑" }, { "buildings", "建筑" }, { "prop", "道具" },
                { "props", "道具" }, { "tree", "树木" }, { "trees", "树木" },
                { "vehicle", "车辆" }, { "trailer", "拖挂" }, { "material", "材质" },
                { "color", "颜色" }, { "variation", "变体" }, { "offset", "偏移" },
                { "height", "高度" }, { "width", "宽度" }, { "length", "长度" },
                { "floor", "楼层" }, { "milestone", "里程碑" }, { "template", "模板" },
                { "unlocked", "解锁" }, { "always", "始终" }, { "hide", "隐藏" },
                { "job", "职位" }, { "title", "职称" }, { "educated", "受教育" },
                { "female", "女性" }, { "male", "男性" }, { "probability", "概率" },
                { "parked", "停放" }, { "required", "必需" }, { "forbidden", "禁止" },
                { "conditions", "条件" }, { "toggle", "切换" }, { "delete", "删除" },
                { "new", "新建" }, { "use", "使用" },
                { "low", "低" }, { "medium", "中" }, { "high", "高" }, { "very", "很低" },
                { "wealth", "收入" }, { "seagulls", "海鸥" }
            };

        public static void Ensure()
        {
            if (_instance != null)
            {
                return;
            }
            var go = new GameObject("MNS.PropertiesPanelLocalizer");
            Object.DontDestroyOnLoad(go);
            _instance = go.AddComponent<PropertiesPanelLocalizer>();
            Debug.Log("[MoreNetworkStuff] 属性面板汉化组件已创建");
        }

        public static void Destroy()
        {
            if (_instance == null)
            {
                return;
            }
            Object.Destroy(_instance.gameObject);
            _instance = null;
        }

        /// <summary>
        /// 分组刚创建时把标题换成中文（由 FindGroup 的 Harmony 后置补丁调用）。
        /// FindGroup 返回的是内容容器，标题控件挂在面板的其它位置，所以在整个面板里按文本查找。
        /// 只写 UILabel / UIButton 的 text：给下拉等控件写 text 会触发面板重建，导致闪烁。
        /// </summary>
        public static void TranslateGroupHeader(DecorationPropertiesPanel panel, string english)
        {
            var chinese = TranslateText(english);
            if (chinese == null)
            {
                if (_groupLogged.Count < 60 && _groupLogged.Add(english))
                {
                    Debug.Log("[MNS-PANEL-GROUP] 未收录分组名: " + english);
                }
                return;
            }

            var components = panel.GetComponentsInChildren<UIComponent>(true);
            for (int i = 0; i < components.Length; i++)
            {
                var label = components[i] as UILabel;
                if (label != null && string.CompareOrdinal(label.text, english) == 0)
                {
                    label.text = chinese;
                    return;
                }
            }
            for (int i = 0; i < components.Length; i++)
            {
                var button = components[i] as UIButton;
                if (button != null && string.CompareOrdinal(button.text, english) == 0)
                {
                    button.text = chinese;
                    return;
                }
            }

            if (_groupLogged.Count < 60 && _groupLogged.Add(english))
            {
                var types = new List<string>();
                for (int i = 0; i < components.Length && types.Count < 80; i++)
                {
                    if (components[i] == null)
                    {
                        continue;
                    }
                    var text = GetText(components[i]);
                    types.Add(components[i].GetType().Name + (string.IsNullOrEmpty(text) ? "" : "«" + text + "»"));
                }
                Debug.Log("[MNS-PANEL-GROUP] 未找到分组标题 group=" + english
                    + " 组件清单=" + string.Join(" | ", types.ToArray()));
            }
        }

        private void Update()
        {
            _timer += Time.unscaledDeltaTime;
            if (_timer < ScanInterval)
            {
                return;
            }
            _timer = 0f;
            if (MoreNetworkStuff.Localization.Current != MoreNetworkStuff.ModLanguage.Chinese)
            {
                // 切回英文时把已经写成中文的标签改回原文，否则面板会停在中文
                Restore();
                return;
            }
            Refresh();
        }

        /// <summary>把被翻译过的标签写回英文原文（同一会话内切换语言时用）。</summary>
        private void Restore()
        {
            if (_originals.Count == 0)
            {
                return;
            }
            try
            {
                if (_panel == null)
                {
                    _panel = Object.FindObjectOfType<DecorationPropertiesPanel>();
                }
                if (_panel == null)
                {
                    return;
                }
                var component = _panel.component;
                if (component == null || !component.isVisible)
                {
                    return;
                }
                _labels.Clear();
                _panel.GetComponentsInChildren<UILabel>(true, _labels);
                for (int i = 0; i < _labels.Count; i++)
                {
                    var label = _labels[i];
                    if (label == null)
                    {
                        continue;
                    }
                    string original;
                    if (!_originals.TryGetValue(label.GetInstanceID(), out original))
                    {
                        continue;
                    }
                    if (!string.Equals(label.text, original, System.StringComparison.Ordinal) && HasChinese(label.text))
                    {
                        label.text = original;
                    }
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MoreNetworkStuff] 属性面板语言还原异常: " + e.Message);
                _panel = null;
            }
        }

        private void Refresh()
        {
            try
            {
                if (_panel == null)
                {
                    _panel = Object.FindObjectOfType<DecorationPropertiesPanel>();
                }
                if (_panel == null)
                {
                    return;
                }
                var component = _panel.component;
                if (component == null || !component.isVisible)
                {
                    return;
                }

                // 分组标题、下拉、展开后的字段都是分批创建的，每轮重新收集。
                // 只写 UILabel：给按钮/下拉写 text 会触发面板重建，造成反复闪烁。
                if (_rewriteCounts.Count > 1500)
                {
                    _rewriteCounts.Clear();
                }
                _labels.Clear();
                _panel.GetComponentsInChildren<UILabel>(true, _labels);
                for (int i = 0; i < _labels.Count; i++)
                {
                    var label = _labels[i];
                    if (label == null)
                    {
                        continue;
                    }
                    TranslateLabel(label);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MoreNetworkStuff] 属性面板汉化异常: " + e.Message);
                _panel = null;
            }
        }

        private void TranslateLabel(UILabel label)
        {
            // 输入框/下拉/开关内部的文字不能碰：写它们会触发“字段变更 → 面板重建”，
            // 重建后又变回英文，来回改写就是看到的那种闪烁。
            if (IsInsideInteractiveControl(label))
            {
                return;
            }
            var text = label.text;
            if (string.IsNullOrEmpty(text) || !HasAsciiLetter(text))
            {
                return;
            }
            var chinese = TranslateText(text);
            if (chinese == null)
            {
                if (_logged.Count < MaxLogEntries && _logged.Add(text))
                {
                    Debug.Log("[MNS-PANEL-TEXT] " + text);
                }
                return;
            }
            if (string.Equals(label.text, chinese, System.StringComparison.Ordinal))
            {
                return;
            }

            // 同一个标签被反复改回英文超过阈值就停手，避免和游戏刷新互相拉扯
            var id = label.GetInstanceID();
            int count;
            _rewriteCounts.TryGetValue(id, out count);
            if (count >= 20)
            {
                if (_groupLogged.Count < 60 && _groupLogged.Add("LOOP:" + text))
                {
                    Debug.Log("[MNS-PANEL-LOOP] 放弃反复被重置的标签: " + text);
                }
                return;
            }
            _rewriteCounts[id] = count + 1;
            if (!_originals.ContainsKey(id))
            {
                // 记下英文原文，语言切回英文时靠它还原
                _originals[id] = text;
            }
            label.text = chinese;
        }

        /// <summary>标签是否位于输入框、下拉、开关这类可交互控件内部。</summary>
        private static bool IsInsideInteractiveControl(UILabel label)
        {
            var parent = label.transform.parent;
            var guard = 0;
            while (parent != null && guard++ < 16)
            {
                var component = parent.GetComponent<UIComponent>();
                if (component != null)
                {
                    if (component is UITextField || component is UIDropDown || component is UIScrollbar
                        || component is UISlider || component is UICheckBox || component is UIMultiStateButton)
                    {
                        return true;
                    }
                }
                parent = parent.parent;
            }
            return false;
        }

        private static string GetText(UIComponent component)
        {
            var prop = GetTextProperty(component.GetType());
            if (prop == null)
            {
                return null;
            }
            return prop.GetValue(component, null) as string;
        }

        private static bool TrySetText(UIComponent component, string expected, string chinese)
        {
            // 仅供诊断使用：只读判断能否写 text（下拉等控件写 text 会触发面板重建，正式替换不用它）
            var prop = GetTextProperty(component.GetType());
            return prop != null && prop.CanWrite;
        }

        private static PropertyInfo GetTextProperty(System.Type type)
        {
            PropertyInfo prop;
            if (TextProperties.TryGetValue(type, out prop))
            {
                return prop;
            }
            prop = type.GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.PropertyType != typeof(string))
            {
                prop = null;
            }
            TextProperties[type] = prop;
            return prop;
        }

        /// <summary>把一条英文标签转成中文；无法识别时返回 null。</summary>
        private static string TranslateText(string raw)
        {
            if (raw == null)
            {
                return null;
            }
            // 带缩进的层级文本（如职位子项）保留前缀空格再查表
            var trimmed = raw.Trim();
            if (trimmed.Length == 0)
            {
                return null;
            }
            var chinese = TranslateCore(trimmed);
            if (chinese == null)
            {
                return null;
            }
            var prefixLength = raw.Length - raw.TrimStart().Length;
            return prefixLength > 0 ? raw.Substring(0, prefixLength) + chinese : chinese;
        }

        private static string TranslateCore(string raw)
        {
            string zh;
            if (Labels.TryGetValue(raw, out zh))
            {
                return zh;
            }

            // 颜色变体 #0 / #1 ...
            var m = ColorVariationRegex.Match(raw);
            if (m.Success)
            {
                return "颜色变体 #" + m.Groups[1].Value;
            }

            // 里程碑编号（Milestone1 ... Milestone7 / Milestone1 Requirement 1）
            if (raw.StartsWith("Milestone", System.StringComparison.Ordinal))
            {
                var rest = raw.Substring("Milestone".Length);
                if (rest.Length > 0 && char.IsDigit(rest[0]))
                {
                    return "里程碑" + rest.Replace("Requirement", "需求");
                }
            }

            // 形如 "Width 16" / "Width: 16"："原文 + 数值"时只换前半段
            int split = -1;
            for (int i = 0; i < raw.Length; i++)
            {
                var c = raw[i];
                if (c == ':' || c == ' ' || c == '\t')
                {
                    split = i;
                    break;
                }
            }
            if (split > 0 && split < raw.Length)
            {
                var head = raw.Substring(0, split);
                var rest = raw.Substring(split);
                if (Labels.TryGetValue(head, out zh) && IsValueTail(rest))
                {
                    return zh + rest;
                }
            }

            // 公园这类资产的字段标签是多个英文单词（如 Visit Place Count 0），
            // 先按短语凑，再按单词凑，都不成就原样留着等日志收集。
            zh = TranslateByPhrase(raw);
            if (zh != null)
            {
                return zh;
            }
            zh = TranslateByWords(raw);
            if (zh != null)
            {
                return zh;
            }
            return null;
        }

        /// <summary>按最长短语匹配：短语之后只允许跟数值。</summary>
        private static string TranslateByPhrase(string raw)
        {
            var parts = raw.Split(' ');
            for (int n = parts.Length; n >= 2; n--)
            {
                var head = string.Join(" ", parts, 0, n);
                string zhHead;
                if (!Phrases.TryGetValue(head, out zhHead))
                {
                    continue;
                }
                var tail = n < parts.Length ? " " + string.Join(" ", parts, n, parts.Length - n) : string.Empty;
                if (tail.Length == 0 || IsValueTail(tail))
                {
                    return zhHead + tail;
                }
            }
            return null;
        }

        /// <summary>逐词翻译：只处理 1–4 个词的短标签，且每个词都必须命中，否则放弃。</summary>
        private static string TranslateByWords(string raw)
        {
            var parts = raw.Split(' ');
            if (parts.Length == 0 || parts.Length > 4)
            {
                return null;
            }
            var sb = new StringBuilder(raw.Length);
            var translated = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                var word = parts[i];
                if (word.Length == 0)
                {
                    continue;
                }
                string zh;
                if (Words.TryGetValue(word, out zh))
                {
                    sb.Append(zh);
                    translated++;
                    continue;
                }
                if (!IsValueTail(word))
                {
                    // 有一个词不会翻就整串放弃，避免拼出半英半中的东西
                    return null;
                }
                sb.Append(word);
            }
            return translated > 0 ? sb.ToString() : null;
        }

        /// <summary>剩余部分是否只是数值/单位（不含字母），避免把带文字的句子误换。</summary>
        private static bool IsValueTail(string tail)
        {
            if (string.IsNullOrEmpty(tail))
            {
                return false;
            }
            for (int i = 0; i < tail.Length; i++)
            {
                if (char.IsLetter(tail[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool HasAsciiLetter(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>是否含有中日韩统一表意文字（用来判断标签是不是已经被译成中文）。</summary>
        private static bool HasChinese(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c >= '\u4e00' && c <= '\u9fff')
                {
                    return true;
                }
            }
            return false;
        }
    }
}
