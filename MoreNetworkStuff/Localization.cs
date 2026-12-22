using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ColossalFramework;
using ColossalFramework.Globalization;
using ColossalFramework.Plugins;
using ICities;
using UnityEngine;

namespace MoreNetworkStuff
{
    public enum ModLanguage
    {
        English = 0,
        Chinese = 1
    }

    /// <summary>
    /// 模组界面文案的本地化入口，外加资产编辑器里网络名（NET_TITLE/NET_DESC）的中文化。
    /// 以英文原文作为 key，中文表按 key 查；查不到时回退英文。
    /// 语言选择保存在文件里，切换后 Revision 自增，供已打开的界面自行刷新。
    /// </summary>
    public static class Localization
    {
        private const string FileName = "MoreNetworkStuff.language";

        private static readonly Dictionary<string, string> ChineseText =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Advanced Building Editor", "高级建筑编辑器" },
                { "Bulldoze Ped. Connections", "拆除人行连接" },
                { "Unlock All Segments", "解锁全部路段" },
                { "Clear spawn points", "清除出生点" },
                { "Clear props", "清除道具" },
                { "Reload Decorations", "重新加载装饰" },
                { "Auto-place spawn points", "自动放置出生点" },
                { "Reload sub-buildings", "重新加载子建筑" },

                { "Save precise special points positions (use m_editPrefabInfo values instead of marker props)",
                  "精确保存特殊点坐标（用 m_editPrefabInfo 数值代替标记道具）" },
                { "Save precise paths positions (use m_editPrefabInfo values instead of placed networks)",
                  "精确保存路径坐标（用 m_editPrefabInfo 数值代替已放置的网络）" },
                { "Refresh Sub-Buildings Editor Definitions", "刷新子建筑编辑器定义" },

                { "Language (takes effect after restarting the game)", "语言（重启游戏后生效）" },
                { "Language", "语言" }
            };

        /// <summary>
        /// 资产编辑器里显示的网络名。这些名字由游戏原版资产提供，官方中文包没有翻译，
        /// 这里用 Locale 覆盖接口补中文，不修改 prefab 本身。
        /// </summary>
        private static readonly Dictionary<string, string> NetworkNames =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "Bus Station Stop", "公交车站点" },
                { "Bus Station Way", "公交站车道" },
                { "Cargo Connection", "货运连接" },
                { "Ship Dock", "船坞" },
                { "Ship Dockway", "船坞航道" },
                { "Pedestrian Connection", "人行连接" },
                { "Pedestrian Connection Surface", "人行连接面" },
                { "Pedestrian Connection Underground", "人行连接（地下）" },
                { "Pedestrian Connection Inside", "人行连接（建筑内）" },
                { "Spawn Point Position", "出生点位置" }
            };

        private static bool _loaded;
        private static ModLanguage _current = ModLanguage.English;
        private static int _revision;
        private static int _detectAttempts;
        private static string _modDirectory;

        public static ModLanguage Current
        {
            get
            {
                EnsureLoaded();
                return _current;
            }
        }

        public static int Revision
        {
            get
            {
                EnsureLoaded();
                return _revision;
            }
        }

        public static string T(string english)
        {
            EnsureLoaded();
            if (_current == ModLanguage.Chinese)
            {
                string zh;
                if (ChineseText.TryGetValue(english, out zh))
                {
                    return zh;
                }
            }
            return english;
        }

        /// <summary>网络资产名的显示值（中文模式下翻译，其他情况返回原名）。</summary>
        public static string AssetName(string english)
        {
            EnsureLoaded();
            if (_current == ModLanguage.Chinese && english != null)
            {
                string zh;
                if (NetworkNames.TryGetValue(english, out zh))
                {
                    return zh;
                }
            }
            return english;
        }

        public static void Set(ModLanguage language)
        {
            EnsureLoaded();
            if (_current == language)
            {
                return;
            }
            _current = language;
            _revision++;
            Save();
            // 立刻把资产编辑器里的网络名换成新语言（只走 Locale 覆盖，不动 prefab 名）
            ApplyNetworkNameOverrides();
        }

        /// <summary>
        /// 用 Locale 的覆盖接口给网络名补中文。
        /// 只覆盖游戏自己没有翻译的条目，官方已有中文时保持原样。
        /// </summary>
        public static void ApplyNetworkNameOverrides()
        {
            try
            {
                if (!LocaleManager.exists)
                {
                    return;
                }
                var manager = LocaleManager.instance;
                if (manager == null)
                {
                    return;
                }
                var field = typeof(LocaleManager).GetField("m_Locale", BindingFlags.NonPublic | BindingFlags.Instance);
                if (field == null)
                {
                    return;
                }
                var locale = field.GetValue(manager) as Locale;
                if (locale == null)
                {
                    return;
                }
                foreach (var pair in NetworkNames)
                {
                    ApplyOne(locale, "NET_TITLE", pair.Key, pair.Value);
                    ApplyOne(locale, "NET_DESC", pair.Key, pair.Value);
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MoreNetworkStuff] 设置网络名中文失败: " + e.Message);
            }
        }

        private static void ApplyOne(Locale locale, string identifier, string name, string chinese)
        {
            var key = new Locale.Key { m_Identifier = identifier, m_Key = name };
            var existing = locale.GetLocalizedStrings(key);
            var untranslated = existing == null || existing.Length == 0
                || (existing.Length == 1 && string.Equals(existing[0], name, StringComparison.Ordinal));
            if (!untranslated)
            {
                return;
            }
            var display = _current == ModLanguage.Chinese ? chinese : name;
            Locale.SetOverriddenLocalizedStrings(identifier, name, new[] { display });
        }

        private static IEnumerable<string> CandidatePaths()
        {
            var dir = ResolveModDirectory();
            if (!string.IsNullOrEmpty(dir))
            {
                yield return Path.Combine(dir, FileName);
            }
            // 主菜单阶段模组目录可能还解析不到，persistentDataPath 一直可写
            yield return Path.Combine(Application.persistentDataPath, FileName);
        }

        private static string ResolveModDirectory()
        {
            if (!string.IsNullOrEmpty(_modDirectory))
            {
                return _modDirectory;
            }
            try
            {
                var plugins = PluginManager.instance.GetPluginsInfo();
                foreach (var plugin in plugins)
                {
                    try
                    {
                        var mod = plugin.GetInstances<IUserMod>().FirstOrDefault();
                        if (!(mod is MoreNetworkStuff) || string.IsNullOrEmpty(plugin.modPath))
                        {
                            continue;
                        }
                        var dir = Directory.Exists(plugin.modPath)
                            ? plugin.modPath
                            : Path.GetDirectoryName(plugin.modPath);
                        if (!string.IsNullOrEmpty(dir))
                        {
                            _modDirectory = dir;
                            return dir;
                        }
                    }
                    catch
                    {
                        // 单个插件实例读取失败不影响其它
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[MoreNetworkStuff] 定位模组目录失败: " + e.Message);
            }
            return null;
        }

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }
            foreach (var path in CandidatePaths())
            {
                try
                {
                    if (!File.Exists(path))
                    {
                        continue;
                    }
                    _loaded = true;
                    var text = File.ReadAllText(path).Trim();
                    if (string.Equals(text, "Chinese", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(text, "zh", StringComparison.OrdinalIgnoreCase))
                    {
                        _current = ModLanguage.Chinese;
                    }
                    return;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[MoreNetworkStuff] 读取语言设置失败: " + e.Message);
                }
            }

            // 从未保存过：跟随游戏语言。语言环境尚未就绪时先不锁定，稍后重试。
            _detectAttempts++;
            var detected = DetectGameLanguage();
            if (detected.HasValue)
            {
                _current = detected.Value;
                _loaded = true;
                return;
            }
            if (_detectAttempts >= 120)
            {
                _current = ModLanguage.English;
                _loaded = true;
            }
        }

        private static void Save()
        {
            var content = _current == ModLanguage.Chinese ? "Chinese" : "English";
            foreach (var path in CandidatePaths())
            {
                try
                {
                    var dir = Path.GetDirectoryName(path);
                    if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    File.WriteAllText(path, content);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[MoreNetworkStuff] 保存语言设置失败(" + path + "): " + e.Message);
                }
            }
        }

        private static ModLanguage? DetectGameLanguage()
        {
            var sawChinese = false;
            var sawOther = false;

            // 1) 游戏自己的语言设置
            try
            {
                if (LocaleManager.exists)
                {
                    var manager = LocaleManager.instance;
                    var code = manager != null ? manager.language : null;
                    if (!string.IsNullOrEmpty(code))
                    {
                        if (code.StartsWith("zh", StringComparison.OrdinalIgnoreCase))
                        {
                            sawChinese = true;
                        }
                        else
                        {
                            sawOther = true;
                        }
                    }
                }
            }
            catch
            {
                // 语言环境还没起来，走下一层
            }

            // 2) 系统界面语言兜底
            try
            {
                var culture = System.Globalization.CultureInfo.CurrentUICulture;
                if (culture != null && !string.IsNullOrEmpty(culture.Name))
                {
                    if (string.Equals(culture.TwoLetterISOLanguageName, "zh", StringComparison.OrdinalIgnoreCase))
                    {
                        sawChinese = true;
                    }
                    else
                    {
                        sawOther = true;
                    }
                }
            }
            catch
            {
                // 忽略，最后再看结果
            }

            // 只要有一处判断是中文就用中文，避免游戏内部 code 与实际界面语言不一致时误判
            if (sawChinese)
            {
                Debug.Log("[MoreNetworkStuff] 语言检测 -> Chinese");
                return ModLanguage.Chinese;
            }
            if (sawOther)
            {
                Debug.Log("[MoreNetworkStuff] 语言检测 -> English");
                return ModLanguage.English;
            }
            return null;
        }
    }
}
