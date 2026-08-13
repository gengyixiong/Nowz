using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Windows.Forms;

namespace Nowz
{
    [Flags]
    internal enum HotKeyModifiers
    {
        None = 0,
        Alt = 1,
        Control = 2,
        Shift = 4,
        Win = 8
    }

    internal sealed class HotKeyDefinition
    {
        public HotKeyModifiers Modifiers { get; private set; }
        public Keys Key { get; private set; }

        public HotKeyDefinition(HotKeyModifiers modifiers, Keys key)
        {
            Modifiers = modifiers;
            Key = key;
        }

        public bool IsValid
        {
            get
            {
                return Modifiers != HotKeyModifiers.None && Key != Keys.None && !IsModifierKey(Key);
            }
        }

        public string DisplayName
        {
            get
            {
                List<string> parts = new List<string>();
                if ((Modifiers & HotKeyModifiers.Control) != 0) parts.Add("Ctrl");
                if ((Modifiers & HotKeyModifiers.Alt) != 0) parts.Add("Alt");
                if ((Modifiers & HotKeyModifiers.Shift) != 0) parts.Add("Shift");
                if ((Modifiers & HotKeyModifiers.Win) != 0) parts.Add("Win");
                parts.Add(FormatKey(Key));
                return string.Join(" + ", parts.ToArray());
            }
        }

        public static bool IsModifierKey(Keys key)
        {
            return key == Keys.ControlKey || key == Keys.LControlKey || key == Keys.RControlKey ||
                   key == Keys.Menu || key == Keys.LMenu || key == Keys.RMenu ||
                   key == Keys.ShiftKey || key == Keys.LShiftKey || key == Keys.RShiftKey ||
                   key == Keys.LWin || key == Keys.RWin;
        }

        private static string FormatKey(Keys key)
        {
            if (key >= Keys.A && key <= Keys.Z) return key.ToString();
            if (key >= Keys.D0 && key <= Keys.D9) return ((int)key - (int)Keys.D0).ToString();
            if (key >= Keys.NumPad0 && key <= Keys.NumPad9) return "Num " + ((int)key - (int)Keys.NumPad0);
            return key.ToString();
        }
    }

    internal sealed class CategoryDefinition
    {
        public string Name { get; private set; }
        public string DefaultAudience { get; private set; }
        public string DefaultScenario { get; private set; }
        public IList<string> Scenarios { get; private set; }

        public CategoryDefinition(string name, string defaultAudience, string defaultScenario, params string[] scenarios)
        {
            Name = name;
            DefaultAudience = defaultAudience;
            DefaultScenario = defaultScenario;
            Scenarios = new List<string>(scenarios);
        }
    }

    internal static class NamingCatalog
    {
        public static readonly string[] Statuses = { "草稿", "正式", "归档", "废止" };
        public static readonly string[] Audiences = { "通用", "客户", "代理商" };
        public static readonly string[] Scenarios =
        {
            "解决方案", "功能需求", "竞品分析", "产品Bug", "学习", "投标", "成功故事"
        };
        public static readonly string[] Languages = { "中文", "EN", "其他" };
        public static readonly string[] Versions = { "v0.1", "v0.2", "v0.3", "v1.0", "v1.1", "v2.0" };

        public static readonly CategoryDefinition[] Categories =
        {
            new CategoryDefinition("产品资料", "通用", "功能需求", Scenarios),
            new CategoryDefinition("演示案例", "客户", "成功故事", Scenarios),
            new CategoryDefinition("市场品牌", "通用", "成功故事", Scenarios),
            new CategoryDefinition("汇报报告", "通用", "解决方案", Scenarios),
            new CategoryDefinition("人财行政", "通用", "学习", Scenarios)
        };

        public static CategoryDefinition FindCategory(string name)
        {
            foreach (CategoryDefinition definition in Categories)
            {
                if (string.Equals(definition.Name, name, StringComparison.OrdinalIgnoreCase))
                    return definition;
            }
            return null;
        }

        public static IList<string> CategoryNames()
        {
            List<string> names = new List<string>();
            foreach (CategoryDefinition category in Categories) names.Add(category.Name);
            return names;
        }
    }

    [DataContract]
    internal sealed class AppSettings
    {
        [DataMember] public bool StartWithWindows { get; set; }
        [DataMember] public int HotKeyModifiersValue { get; set; }
        [DataMember] public int HotKeyKeyValue { get; set; }
        [DataMember] public Dictionary<string, List<string>> CustomOptions { get; set; }
        [DataMember] public Dictionary<string, List<string>> CustomScenarios { get; set; }
        [DataMember] public string LastStatus { get; set; }
        [DataMember] public string LastTime { get; set; }
        [DataMember] public string LastCategory { get; set; }
        [DataMember] public string LastAudience { get; set; }
        [DataMember] public string LastScenario { get; set; }
        [DataMember] public string LastLanguage { get; set; }
        [DataMember] public string LastVersion { get; set; }

        public HotKeyDefinition HotKey
        {
            get { return new HotKeyDefinition((HotKeyModifiers)HotKeyModifiersValue, (Keys)HotKeyKeyValue); }
        }

        public static AppSettings CreateDefault()
        {
            AppSettings settings = new AppSettings();
            settings.StartWithWindows = false;
            settings.HotKeyModifiersValue = (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt);
            settings.HotKeyKeyValue = (int)Keys.N;
            settings.CustomOptions = new Dictionary<string, List<string>>();
            settings.CustomScenarios = new Dictionary<string, List<string>>();
            settings.LastStatus = "草稿";
            settings.LastTime = DateTime.Now.ToString("yyyyMMdd");
            settings.LastCategory = "产品资料";
            settings.LastAudience = "通用";
            settings.LastScenario = "功能需求";
            settings.LastLanguage = "中文";
            settings.LastVersion = "v0.1";
            return settings;
        }

        public void EnsureValid()
        {
            if (CustomOptions == null) CustomOptions = new Dictionary<string, List<string>>();
            if (CustomScenarios == null) CustomScenarios = new Dictionary<string, List<string>>();
            if (!Contains(NamingCatalog.Statuses, LastStatus)) LastStatus = "草稿";
            if (string.IsNullOrWhiteSpace(LastTime)) LastTime = DateTime.Now.ToString("yyyyMMdd");
            LastCategory = MigrateCategory(LastCategory);
            if (!Contains(NamingCatalog.Audiences, LastAudience)) LastAudience = "通用";
            CategoryDefinition category = NamingCatalog.FindCategory(LastCategory);
            if (!Contains(NamingCatalog.Scenarios, LastScenario))
                LastScenario = category == null ? "功能需求" : category.DefaultScenario;
            if (string.Equals(LastLanguage, "ZH", StringComparison.OrdinalIgnoreCase)) LastLanguage = "中文";
            if (!Contains(NamingCatalog.Languages, LastLanguage)) LastLanguage = "其他";
            if (string.IsNullOrWhiteSpace(LastVersion)) LastVersion = "v0.1";
            if (!HotKey.IsValid)
            {
                HotKeyModifiersValue = (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt);
                HotKeyKeyValue = (int)Keys.N;
            }
        }

        private static string MigrateCategory(string value)
        {
            if (NamingCatalog.FindCategory(value) != null) return value;
            if (string.Equals(value, "工作行政", StringComparison.OrdinalIgnoreCase)) return "人财行政";
            if (string.Equals(value, "销售商务", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "项目交付", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "技术支持", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "培训教育", StringComparison.OrdinalIgnoreCase)) return "汇报报告";
            return "产品资料";
        }

        private static bool Contains(IEnumerable<string> values, string target)
        {
            if (string.IsNullOrWhiteSpace(target)) return false;
            foreach (string value in values)
                if (string.Equals(value, target, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }
    }
}
