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
        public static readonly string[] Audiences = { "内部", "客户", "代理商", "合作伙伴", "高校", "评审", "公开", "个人", "通用" };
        public static readonly string[] Languages = { "ZH", "EN", "ZH-EN", "PT", "MS" };
        public static readonly string[] Versions = { "v0.1", "v0.2", "v0.3", "v1.0", "v1.1", "v2.0" };

        public static readonly CategoryDefinition[] Categories =
        {
            new CategoryDefinition("产品资料", "客户", "产品介绍",
                "产品介绍", "功能说明", "技术参数", "产品对比", "产品问答", "发布说明"),
            new CategoryDefinition("销售商务", "客户", "销售提案",
                "销售提案", "行业方案", "投标", "报价", "客户需求", "竞品分析", "市场调研", "渠道支持"),
            new CategoryDefinition("项目交付", "客户", "项目实施",
                "项目计划", "需求分析", "客户沟通", "项目实施", "阶段汇报", "成果交付", "最终汇报", "复盘总结"),
            new CategoryDefinition("演示案例", "客户", "现场演示",
                "现场演示", "演示数据", "案例展示", "功能验证", "演示流程", "效果展示"),
            new CategoryDefinition("技术支持", "客户", "问题复现",
                "问题记录", "问题复现", "原因分析", "解决方案", "工单附件", "技术案例", "常见问题"),
            new CategoryDefinition("培训教育", "代理商", "培训课件",
                "培训课件", "操作教程", "课程数据", "讲师资料", "练习题", "考试题库", "赛事资料", "教学大纲"),
            new CategoryDefinition("市场品牌", "公开", "营销宣传",
                "品牌素材", "营销宣传", "活动物料", "公众号", "视频制作", "会议背景", "PPT模板"),
            new CategoryDefinition("工作行政", "内部", "经营绩效",
                "经营绩效", "人事", "招聘", "财务", "合同", "差旅报销", "工作计划", "工作总结", "会议记录"),
            new CategoryDefinition("原始素材", "内部", "参考素材",
                "参考素材", "模型", "图纸", "点云", "图片", "视频", "客户原始资料", "外部参考", "测试样本"),
            new CategoryDefinition("软件工具", "内部", "安装部署",
                "安装部署", "安装包", "插件", "资源包", "模板", "部署说明", "许可证", "使用说明", "脚本工具")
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
            settings.LastAudience = "客户";
            settings.LastScenario = "产品介绍";
            settings.LastLanguage = "ZH";
            settings.LastVersion = "v0.1";
            return settings;
        }

        public void EnsureValid()
        {
            if (CustomOptions == null) CustomOptions = new Dictionary<string, List<string>>();
            if (CustomScenarios == null) CustomScenarios = new Dictionary<string, List<string>>();
            if (string.IsNullOrWhiteSpace(LastStatus)) LastStatus = "草稿";
            if (string.IsNullOrWhiteSpace(LastTime)) LastTime = DateTime.Now.ToString("yyyyMMdd");
            if (string.IsNullOrWhiteSpace(LastCategory)) LastCategory = "产品资料";
            if (string.IsNullOrWhiteSpace(LastAudience)) LastAudience = "客户";
            if (string.IsNullOrWhiteSpace(LastScenario)) LastScenario = "产品介绍";
            if (string.IsNullOrWhiteSpace(LastLanguage)) LastLanguage = "ZH";
            if (string.IsNullOrWhiteSpace(LastVersion)) LastVersion = "v0.1";
            if (!HotKey.IsValid)
            {
                HotKeyModifiersValue = (int)(HotKeyModifiers.Control | HotKeyModifiers.Alt);
                HotKeyKeyValue = (int)Keys.N;
            }
        }
    }
}
