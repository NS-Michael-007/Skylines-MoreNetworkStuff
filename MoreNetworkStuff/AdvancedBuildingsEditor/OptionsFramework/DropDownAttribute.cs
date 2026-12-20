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
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;

namespace AdvancedBuildingsEditor.OptionsFramework
{
    [AttributeUsage(AttributeTargets.Property)]
    public class DropDownAttribute : AbstractOptionsAttribute
    {
        public DropDownAttribute(string description, string itemsClass, string actionClass, string actionMethod, string group = null) : base(description, group)
        {
            ActionClass = actionClass;
            ActionMethod = actionMethod;
            ItemsClass = itemsClass;
        }

        public DropDownAttribute(string description, string itemsClass, string group = null) : base(description, group)
        {
            ActionClass = null;
            ActionMethod = null;
            ItemsClass = itemsClass;
        }

        public IList<KeyValuePair<string, int>> Items
        {
            get
            {
                var type = Util.FindType(ItemsClass);
                var enumValues = Enum.GetValues(type);
                var items = new List<KeyValuePair<string, int>>();
                foreach (var enumValue in enumValues)
                {
                    var code = (int) enumValue;
                    var memInfo = type.GetMember(Enum.GetName(type, enumValue));
                    var attributes = memInfo[0].GetCustomAttributes(typeof(DescriptionAttribute),
                        false);
                    var description = ((DescriptionAttribute)attributes[0]).Description;
                    items.Add(new KeyValuePair<string, int>(description, code));
                }
                return items;
            }
        }


        public Action<int> Action
        {
            get
            {
                if (ActionClass == null || ActionMethod == null)
                {
                    return null;
                }
                var method = Util.FindType(ActionClass).GetMethod(ActionMethod, BindingFlags.Public | BindingFlags.Static);
                if (method == null)
                {
                    return null;
                }
                return i =>
                {
                    method.Invoke(null, new object[] { i });
                };
            }
        }

        private string ActionClass { get; }

        private string ActionMethod { get; }

        private string ItemsClass { get; }
    }
}