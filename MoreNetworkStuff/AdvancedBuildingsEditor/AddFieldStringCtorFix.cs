using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using ColossalFramework.UI;
using HarmonyLib;

namespace AdvancedBuildingsEditor
{
    /// <summary>
    /// 修复游戏在资产编辑器里给字符串数组字段（“职位名称” Job Titles）建默认值时抛异常的问题：
    /// DecorationPropertiesPanel.AddField 里用 Activator.CreateInstance(typeof(string)) 造空值，
    /// 而 string 没有默认构造函数，Mono 新版会抛 MissingMethodException。
    /// 后果：职位名称整块字段构建失败 —— 点 Add 不会新增、点 Remove 没有可删的对象，
    /// 面板还会在 Update 里反复 Refresh 重试（这也是右侧面板闪烁的来源之一）。
    /// 这里只把“创建 string 实例”替换成返回空串，其它类型完全走原逻辑。
    /// </summary>
    [HarmonyPatch]
    public static class AddFieldStringCtorFix
    {
        [HarmonyTargetMethod]
        public static MethodBase TargetMethod()
        {
            return AccessTools.Method(
                typeof(DecorationPropertiesPanel),
                "AddField",
                new[]
                {
                    typeof(UIComponent), typeof(string), typeof(float), typeof(Type),
                    typeof(string), typeof(int), typeof(object), typeof(object), typeof(string)
                });
        }

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var from = AccessTools.Method(typeof(Activator), "CreateInstance", new[] { typeof(Type) });
            var to = AccessTools.Method(typeof(AddFieldStringCtorFix), "SafeCreateInstance");
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Call && Equals(instruction.operand, from))
                {
                    yield return new CodeInstruction(OpCodes.Call, to);
                }
                else
                {
                    yield return instruction;
                }
            }
        }

        public static object SafeCreateInstance(Type type)
        {
            if (type == typeof(string))
            {
                return string.Empty;
            }
            return Activator.CreateInstance(type);
        }
    }
}
