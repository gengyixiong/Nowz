using System;
using System.Reflection;
using System.Threading;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Nowz.Tests
{
    internal static class SmokeTests
    {
        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                AppContext.SetSwitch("Switch.System.Windows.Forms.EnableWindowsFormsHighDpiAutoResizing", true);
                Application.EnableVisualStyles();
                if (args.Length > 0 && args[0] == "--layout-variants")
                {
                    RenderMainVariant(96);
                    RenderMainVariant(144);
                    RenderMainVariant(192);
                    RenderNarrowVariant();
                    RenderSettingsVariant(96);
                    RenderSettingsVariant(144);
                    RenderSettingsVariant(192);
                    Console.WriteLine("PASS: Nowz DPI layout variants completed.");
                    return 0;
                }

                AppSettings settings = AppSettings.CreateDefault();
                bool saveCalled = false;
                string copiedName = null;

                using (MainForm form = new MainForm(settings, delegate { saveCalled = true; },
                    delegate(string value) { copiedName = value; }))
                {
                    form.ShowPopup();
                    Application.DoEvents();
                    Assert(form.Visible, "The naming window should be visible after ShowPopup().");
                    Rectangle workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
                    int expectedLeft = workingArea.Left + Math.Max(0, (workingArea.Width - form.Width) / 2);
                    Assert(form.Left == expectedLeft,
                        "The naming window should be horizontally centered on the active screen.");
                    Assert(form.Left >= workingArea.Left && form.Right <= workingArea.Right,
                        "The naming window should remain inside the active screen.");
                    int expectedBottom = workingArea.Bottom - Math.Max(52, workingArea.Height / 10);
                    Assert(Math.Abs(form.Bottom - expectedBottom) <= 3,
                        "The naming window should appear near the bottom of the active screen (actual=" +
                        form.Bottom + ", expected=" + expectedBottom + ", area=" + workingArea +
                        ", form=" + form.Bounds + ").");
                    Thread.Sleep(700);
                    Application.DoEvents();
                    Assert(form.Visible, "The naming window should remain visible until the user dismisses it.");
                    AssertMainLayout(form, "current DPI");

                    TextBox subject = GetField<TextBox>(form, "subjectBox");
                    ComboBox category = GetField<ComboBox>(form, "categoryBox");
                    ComboBox audience = GetField<ComboBox>(form, "audienceBox");
                    ComboBox scenario = GetField<ComboBox>(form, "scenarioBox");
                    ComboBox language = GetField<ComboBox>(form, "languageBox");
                    Label preview = GetField<Label>(form, "previewBox");
                    Label feedback = GetField<Label>(form, "feedbackLabel");

                    AssertItems(category, new[] { "产品资料", "演示案例", "市场品牌", "汇报报告", "人财行政" });
                    AssertItems(audience, new[] { "通用", "客户", "代理商" });
                    AssertItems(scenario, new[] { "解决方案", "功能需求", "竞品分析", "产品Bug", "学习", "投标", "成功故事" });
                    AssertItems(language, new[] { "中文", "EN", "其他" });

                    subject.Text = "GstarBIM_完整技术介绍";
                    Application.DoEvents();
                    Assert(preview.Text.Contains("GstarBIM_完整技术介绍"), "Underscores should remain unchanged.");
                    Assert(feedback.Text == "预览（不含扩展名）", "An underscore should not trigger an invalid-character warning.");
                    Assert(preview.Text.StartsWith("【草稿】_"), "The default status should be included.");

                    subject.Text = "GstarBIM_完整/技术介绍";
                    Application.DoEvents();
                    Assert(preview.Text.Contains("GstarBIM_完整-技术介绍"), "Windows-invalid characters should still be normalized.");
                    Assert(feedback.Text.Contains("Windows 非法字符"), "A real invalid character should show a correction notice.");

                    subject.Text = "GstarBIM_完整技术介绍";
                    Application.DoEvents();

                    string renderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Nowz.UI-Smoke.png");
                    using (Bitmap render = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(render, new Rectangle(Point.Empty, form.Size));
                        render.Save(renderPath, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    Assert(File.Exists(renderPath), "The UI smoke render should be created.");

                    category.Text = "演示案例";
                    MethodInfo applyCategory = typeof(MainForm).GetMethod("ApplyCategoryDefaults",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    applyCategory.Invoke(form, null);
                    Assert(audience.Text == "客户", "Demo cases should default to the customer audience.");
                    Assert(scenario.Text == "成功故事", "Demo cases should default to success stories.");

                    audience.Text = "专业顾问";
                    MethodInfo saveOption = typeof(MainForm).GetMethod("SaveCustomOption",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    saveOption.Invoke(form, new object[] { audience });
                    Assert(settings.CustomOptions["audiences"].Contains("专业顾问"),
                        "A typed value should be saveable as a long-term option.");
                    audience.Text = "客户";

                    subject.Text = "GstarBIM_客户成功案例";
                    MethodInfo copyName = typeof(MainForm).GetMethod("CopyName",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    copyName.Invoke(form, null);
                    Assert(copiedName != null && copiedName.Contains("演示案例_客户_成功故事_GstarBIM_客户成功案例"),
                        "Copy should produce the current generated filename.");
                    Assert(saveCalled, "Copy should persist the most recent selections.");
                    Assert(subject.Text == string.Empty, "Copy should clear the subject for the next filename.");
                    Thread.Sleep(550);
                    Application.DoEvents();
                    Assert(!form.Visible, "Copy should automatically hide the naming window.");
                }

                using (HotKeyManager hotKey = new HotKeyManager())
                {
                    bool pressed = false;
                    hotKey.Pressed += delegate { pressed = true; };
                    bool registered = hotKey.Register(new HotKeyDefinition(
                        HotKeyModifiers.Control | HotKeyModifiers.Shift, Keys.F11));
                    Assert(registered, "A valid global hotkey should register successfully.");
                    using (HotKeyManager conflict = new HotKeyManager())
                    {
                        bool duplicateRegistered = conflict.Register(new HotKeyDefinition(
                            HotKeyModifiers.Control | HotKeyModifiers.Shift, Keys.F11));
                        Assert(!duplicateRegistered, "A hotkey conflict should be detected.");
                    }
                    PostMessage(hotKey.Handle, 0x0312, new IntPtr(0x4E5A), IntPtr.Zero);
                    DateTime deadline = DateTime.Now.AddSeconds(1);
                    while (!pressed && DateTime.Now < deadline)
                    {
                        Application.DoEvents();
                        Thread.Sleep(10);
                    }
                    Assert(pressed, "The global hotkey should raise the Pressed event.");
                }

                bool appliedStartup = false;
                HotKeyDefinition appliedHotKey = null;
                using (Icon icon = IconFactory.CreateTrayIcon())
                using (SettingsForm settingsForm = new SettingsForm(false,
                    new HotKeyDefinition(HotKeyModifiers.Control | HotKeyModifiers.Alt, Keys.N),
                    delegate(bool startWithWindows, HotKeyDefinition hotKey)
                    {
                        appliedStartup = startWithWindows;
                        appliedHotKey = hotKey;
                        return null;
                    }, icon))
                {
                    settingsForm.Show();
                    Application.DoEvents();
                    AssertSettingsLayout(settingsForm, "current DPI");
                    string settingsRenderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Nowz.Settings-Smoke.png");
                    using (Bitmap render = new Bitmap(settingsForm.Width, settingsForm.Height))
                    {
                        settingsForm.DrawToBitmap(render, new Rectangle(Point.Empty, settingsForm.Size));
                        render.Save(settingsRenderPath, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    Assert(File.Exists(settingsRenderPath), "The settings UI smoke render should be created.");

                    CheckBox startup = GetField<CheckBox>(settingsForm, "startupCheckBox");
                    startup.Checked = true;
                    MethodInfo captureHotKey = typeof(SettingsForm).GetMethod("CaptureHotKey",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    captureHotKey.Invoke(settingsForm, new object[]
                    {
                        settingsForm,
                        new KeyEventArgs(Keys.Control | Keys.Shift | Keys.M)
                    });
                    MethodInfo saveSettings = typeof(SettingsForm).GetMethod("SaveClicked",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    saveSettings.Invoke(settingsForm, new object[] { settingsForm, EventArgs.Empty });
                }
                Assert(appliedStartup, "The startup checkbox should be passed to the settings callback.");
                Assert(appliedHotKey != null && appliedHotKey.DisplayName == "Ctrl + Shift + M",
                    "A custom shortcut should be captured and passed to the settings callback.");

                string startupCommand = StartupManager.BuildStartupCommand(@"C:\Apps\Nowz.exe");
                Assert(startupCommand == "\"C:\\Apps\\Nowz.exe\" --background",
                    "The Windows startup command should launch Nowz in background mode.");

                AppSettings legacy = AppSettings.CreateDefault();
                legacy.LastCategory = "工作行政";
                legacy.LastAudience = "内部";
                legacy.LastScenario = "经营绩效";
                legacy.LastLanguage = "ZH";
                legacy.EnsureValid();
                Assert(legacy.LastCategory == "人财行政", "Legacy work-administration settings should migrate.");
                Assert(legacy.LastAudience == "通用", "Legacy audiences should migrate to the new standard list.");
                Assert(legacy.LastScenario == "学习", "Legacy scenarios should migrate to the category default.");
                Assert(legacy.LastLanguage == "中文", "Legacy ZH should migrate to Chinese.");

                string tempDirectory = Path.Combine(Path.GetTempPath(), "Nowz.Tests." + Guid.NewGuid().ToString("N"));
                try
                {
                    SettingsStore store = new SettingsStore(tempDirectory);
                    AppSettings saved = AppSettings.CreateDefault();
                    saved.HotKeyModifiersValue = (int)(HotKeyModifiers.Control | HotKeyModifiers.Shift);
                    saved.HotKeyKeyValue = (int)Keys.M;
                    saved.CustomOptions["audiences"] = new System.Collections.Generic.List<string> { "测试受众" };
                    store.Save(saved);
                    AppSettings loaded = store.Load();
                    Assert(loaded.HotKey.DisplayName == "Ctrl + Shift + M", "The hotkey should persist in local settings.");
                    Assert(loaded.CustomOptions["audiences"][0] == "测试受众", "Custom options should persist in local settings.");
                }
                finally
                {
                    if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, true);
                }

                Console.WriteLine("PASS: Nowz smoke tests completed.");
                return 0;
            }
            catch (Exception error)
            {
                Console.Error.WriteLine("FAIL: " + error);
                return 1;
            }
        }

        private static T GetField<T>(object target, string name) where T : class
        {
            FieldInfo field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            T value = field == null ? null : field.GetValue(target) as T;
            if (value == null) throw new InvalidOperationException("Missing test field: " + name);
            return value;
        }

        private static void AssertItems(ComboBox box, string[] expected)
        {
            Assert(box.Items.Count == expected.Length,
                "Unexpected option count for " + box.Name + ": " + box.Items.Count + ".");
            for (int index = 0; index < expected.Length; index++)
                Assert(string.Equals(Convert.ToString(box.Items[index]), expected[index], StringComparison.Ordinal),
                    "Unexpected option at index " + index + ": " + box.Items[index] + ".");
        }

        private static void RenderMainVariant(int targetDpi)
        {
            AppSettings settings = AppSettings.CreateDefault();
            using (MainForm form = new MainForm(settings, delegate { }, delegate { }))
            {
                form.ShowPopup();
                Application.DoEvents();
                ScaleToDpi(form, targetDpi);
                TextBox subject = GetField<TextBox>(form, "subjectBox");
                subject.Text = "GstarBIM_完整技术介绍";
                Application.DoEvents();
                AssertMainLayout(form, targetDpi + " DPI");
                SaveRender(form, "Nowz.UI-" + targetDpi + ".png");
                form.Hide();
            }
        }

        private static void RenderNarrowVariant()
        {
            AppSettings settings = AppSettings.CreateDefault();
            using (MainForm form = new MainForm(settings, delegate { }, delegate { }))
            {
                form.Show();
                Application.DoEvents();
                float scale = Math.Max(0.5f, form.CurrentAutoScaleDimensions.Width / 96f);
                Rectangle narrowArea = new Rectangle(0, 0,
                    ScaleValueForTest(800, scale), ScaleValueForTest(900, scale));
                MethodInfo applyResponsiveSize = typeof(MainForm).GetMethod("ApplyResponsiveSize",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert(applyResponsiveSize != null, "The responsive sizing method is missing.");
                applyResponsiveSize.Invoke(form, new object[] { narrowArea });
                Application.DoEvents();

                TextBox subject = GetField<TextBox>(form, "subjectBox");
                subject.Text = "GstarBIM_完整技术介绍";
                Application.DoEvents();
                AssertMainLayout(form, "narrow screen");
                FlowLayoutPanel selectors = GetField<FlowLayoutPanel>(form, "selectorsPanel");
                Assert(CountSelectorRows(selectors) == 2,
                    "A narrow screen should wrap selector fields into exactly two rows.");
                Assert(form.Width <= narrowArea.Width,
                    "The responsive naming window should fit the narrow screen width.");
                SaveRender(form, "Nowz.UI-Narrow.png");
                form.Hide();
            }
        }

        private static void RenderSettingsVariant(int targetDpi)
        {
            using (Icon icon = IconFactory.CreateTrayIcon())
            using (SettingsForm form = new SettingsForm(false,
                new HotKeyDefinition(HotKeyModifiers.Control | HotKeyModifiers.Alt, Keys.N),
                delegate { return null; }, icon))
            {
                form.Show();
                Application.DoEvents();
                ScaleToDpi(form, targetDpi);
                AssertSettingsLayout(form, targetDpi + " DPI");
                SaveRender(form, "Nowz.Settings-" + targetDpi + ".png");
                form.Hide();
            }
        }

        private static void ScaleToDpi(Form form, int targetDpi)
        {
            float currentDpi = Math.Max(96f, form.CurrentAutoScaleDimensions.Width);
            float factor = targetDpi / currentDpi;
            if (Math.Abs(factor - 1f) > 0.001f)
            {
                form.Scale(new SizeF(factor, factor));
            }

            float targetScale = targetDpi / 96f;
            MainForm mainForm = form as MainForm;
            if (mainForm != null)
            {
                int desiredWidth = ScaleValueForTest(1120, targetScale);
                Rectangle workingArea = Screen.FromControl(mainForm).WorkingArea;
                int availableWidth = Math.Max(1,
                    workingArea.Width - ScaleValueForTest(24, targetScale));
                int responsiveWidth = Math.Min(desiredWidth, availableWidth);
                bool shouldWrap = responsiveWidth / targetScale < 900f;
                FieldInfo wrapped = typeof(MainForm).GetField("selectorsWrapped",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (wrapped != null) wrapped.SetValue(mainForm, shouldWrap);
                mainForm.ClientSize = new Size(
                    responsiveWidth, ScaleValueForTest(shouldWrap ? 166 : 118, targetScale));
                MethodInfo relayout = typeof(MainForm).GetMethod("RelayoutForCurrentSize",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                if (relayout != null) relayout.Invoke(mainForm, null);
            }
            else if (form is SettingsForm)
            {
                form.ClientSize = new Size(
                    ScaleValueForTest(430, targetScale), ScaleValueForTest(255, targetScale));
            }

            form.PerformLayout();
            Application.DoEvents();
        }

        private static void SaveRender(Form form, string fileName)
        {
            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName);
            using (Bitmap render = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(render, new Rectangle(Point.Empty, form.Size));
                render.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            }
            Assert(File.Exists(path), "The DPI render should be created: " + fileName);
        }

        private static int ScaleValueForTest(int logicalValue, float scale)
        {
            return (int)Math.Round(logicalValue * scale, MidpointRounding.AwayFromZero);
        }

        private static void AssertMainLayout(MainForm form, string scaleName)
        {
            Panel dragHandle = GetField<Panel>(form, "dragHandlePanel");
            Panel header = GetField<Panel>(form, "headerPanel");
            FlowLayoutPanel selectors = GetField<FlowLayoutPanel>(form, "selectorsPanel");
            Panel subjectPanel = GetField<Panel>(form, "subjectPanel");
            Panel previewPanel = GetField<Panel>(form, "previewPanel");
            TextBox subject = GetField<TextBox>(form, "subjectBox");
            Label preview = GetField<Label>(form, "previewBox");
            Label feedback = GetField<Label>(form, "feedbackLabel");
            Button copy = GetField<Button>(form, "copyButton");

            int selectorRows = CountSelectorRows(selectors);
            Panel firstSelector = selectors.Controls.Count == 0 ? null : selectors.Controls[0] as Panel;
            float layoutScale = firstSelector == null ? 1f : Math.Max(0.5f, firstSelector.Height / 48f);
            int compactHeightLimit = (int)Math.Ceiling((selectorRows == 2 ? 190 : 150) * layoutScale);
            Assert(form.ClientSize.Height <= compactHeightLimit,
                scaleName + ": the naming window is not compact enough (height=" + form.ClientSize.Height + ").");
            double minimumAspectRatio = selectorRows == 2 ? 2.5 : 5.0;
            Assert(form.ClientSize.Width >= form.ClientSize.Height * minimumAspectRatio,
                scaleName + ": the naming window should be a long, thin strip (size=" +
                form.ClientSize + ").");
            Assert(selectorRows == 1 || selectorRows == 2,
                scaleName + ": selector fields should use one or two rows.");
            Assert(dragHandle.Left == 0 && dragHandle.Top == 0 && dragHandle.Height == form.ClientSize.Height,
                scaleName + ": the drag handle should occupy the left edge.");
            Assert(dragHandle.Cursor == Cursors.SizeAll,
                scaleName + ": the drag handle should provide a move cursor.");
            Assert(typeof(MainForm).GetMethod("BeginWindowDrag", BindingFlags.Instance | BindingFlags.NonPublic) != null,
                scaleName + ": the drag handler is missing.");
            Assert(dragHandle.Right <= header.Left, scaleName + ": drag handle overlaps the title.");
            Assert(header.Right <= selectors.Left, scaleName + ": title overlaps selectors.");
            foreach (Control titleControl in header.Controls)
                Assert(titleControl.Right <= header.ClientSize.Width && titleControl.Bottom <= header.ClientSize.Height,
                    scaleName + ": the Nowz title is clipped (title=" + titleControl.Bounds +
                    ", header=" + header.ClientSize + ").");
            Assert(selectors.Bottom <= subjectPanel.Top, scaleName + ": selectors overlap subject (selectors=" +
                selectors.Bounds + ", subject=" + subjectPanel.Bounds + ").");
            Assert(subjectPanel.Top == previewPanel.Top, scaleName + ": subject and preview rows should align.");
            Assert(subjectPanel.Right <= previewPanel.Left, scaleName + ": subject overlaps preview.");
            Assert(previewPanel.Bottom <= form.ClientSize.Height, scaleName + ": preview is clipped by the window.");

            Label subjectLabel = null;
            foreach (Control control in subjectPanel.Controls)
                if (control is Label) subjectLabel = (Label)control;
            Assert(subjectLabel != null && subjectLabel.Bottom <= subject.Top,
                scaleName + ": subject label overlaps its text box.");
            Assert(subject.Right <= subjectPanel.ClientSize.Width && subject.Bottom <= subjectPanel.ClientSize.Height,
                scaleName + ": the subject input is clipped.");

            Assert(feedback.Bottom <= preview.Top, scaleName + ": feedback overlaps generated filename.");
            Assert(preview.Right <= copy.Left, scaleName + ": generated filename overlaps Copy button.");
            Assert(copy.Right <= previewPanel.ClientSize.Width && copy.Bottom <= previewPanel.ClientSize.Height,
                scaleName + ": the Copy button is clipped.");

            AssertSelectorRows(selectors, scaleName);
            Assert(selectors.Controls.Count == 7, scaleName + ": all seven selector fields should be visible.");
        }

        private static int CountSelectorRows(FlowLayoutPanel flow)
        {
            List<int> rows = new List<int>();
            foreach (Control control in flow.Controls)
            {
                if (rows.Contains(control.Top)) continue;
                rows.Add(control.Top);
            }
            return rows.Count;
        }

        private static void AssertSelectorRows(FlowLayoutPanel flow, string scaleName)
        {
            foreach (Control item in flow.Controls)
            {
                Panel panel = item as Panel;
                if (panel == null) continue;
                Label label = null;
                ComboBox combo = null;
                foreach (Control child in panel.Controls)
                {
                    if (child is Label) label = (Label)child;
                    if (child is ComboBox) combo = (ComboBox)child;
                }
                Assert(label != null && combo != null && label.Bottom <= combo.Top,
                    scaleName + ": a selector label overlaps its dropdown.");
                Assert(panel.Bottom <= flow.ClientSize.Height,
                    scaleName + ": a selector row is clipped by its container.");
                Assert(label.Right <= panel.ClientSize.Width && label.Bottom <= panel.ClientSize.Height,
                    scaleName + ": a selector label is clipped.");
                Assert(combo.Right <= panel.ClientSize.Width && combo.Bottom <= panel.ClientSize.Height,
                    scaleName + ": a selector dropdown is clipped.");
            }
        }

        private static void AssertSettingsLayout(SettingsForm form, string scaleName)
        {
            CheckBox startup = GetField<CheckBox>(form, "startupCheckBox");
            TextBox hotKey = GetField<TextBox>(form, "hotKeyBox");
            List<Label> labels = new List<Label>();
            List<Button> buttons = new List<Button>();
            foreach (Control control in form.Controls)
            {
                if (control is Label) labels.Add((Label)control);
                if (control is Button) buttons.Add((Button)control);
            }
            labels.Sort(delegate(Label left, Label right) { return left.Top.CompareTo(right.Top); });
            buttons.Sort(delegate(Button left, Button right) { return left.Top.CompareTo(right.Top); });

            Assert(labels.Count >= 3 && buttons.Count >= 2, scaleName + ": settings controls are missing.");
            Assert(labels[0].Bottom <= startup.Top, scaleName + ": settings title overlaps startup option.");
            Assert(startup.Bottom <= labels[1].Top, scaleName + ": startup option overlaps hotkey label.");
            Assert(labels[1].Bottom <= hotKey.Top, scaleName + ": hotkey label overlaps input.");
            Assert(hotKey.Bottom <= labels[2].Top, scaleName + ": hotkey input overlaps help text.");
            Assert(labels[2].Bottom <= buttons[0].Top, scaleName + ": help text overlaps buttons (help=" +
                labels[2].Bounds + ", button=" + buttons[0].Bounds + ").");
            Assert(buttons[0].Bottom <= form.ClientSize.Height, scaleName + ": settings buttons are clipped.");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr windowHandle, int message, IntPtr wParam, IntPtr lParam);
    }
}
