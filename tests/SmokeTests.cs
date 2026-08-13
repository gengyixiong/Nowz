using System;
using System.Reflection;
using System.Threading;
using System.IO;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Windows.Forms;

namespace Nowz.Tests
{
    internal static class SmokeTests
    {
        [STAThread]
        private static int Main()
        {
            try
            {
                Application.EnableVisualStyles();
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
                    Assert(form.Left == workingArea.Left + (workingArea.Width - form.Width) / 2,
                        "The naming window should be horizontally centered on the active screen.");
                    Assert(form.Bottom == workingArea.Bottom - Math.Max(52, workingArea.Height / 10),
                        "The naming window should appear near the bottom of the active screen.");
                    Thread.Sleep(700);
                    Application.DoEvents();
                    Assert(form.Visible, "The naming window should remain visible until the user dismisses it.");

                    TextBox subject = GetField<TextBox>(form, "subjectBox");
                    ComboBox category = GetField<ComboBox>(form, "categoryBox");
                    ComboBox audience = GetField<ComboBox>(form, "audienceBox");
                    ComboBox scenario = GetField<ComboBox>(form, "scenarioBox");
                    Label preview = GetField<Label>(form, "previewBox");

                    subject.Text = "GstarBIM/完整技术介绍";
                    Application.DoEvents();
                    Assert(preview.Text.Contains("GstarBIM-完整技术介绍"), "Invalid filename characters should be normalized.");
                    Assert(preview.Text.StartsWith("【草稿】_"), "The default status should be included.");

                    string renderPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Nowz.UI-Smoke.png");
                    using (Bitmap render = new Bitmap(form.Width, form.Height))
                    {
                        form.DrawToBitmap(render, new Rectangle(Point.Empty, form.Size));
                        render.Save(renderPath, System.Drawing.Imaging.ImageFormat.Png);
                    }
                    Assert(File.Exists(renderPath), "The UI smoke render should be created.");

                    category.Text = "技术支持";
                    MethodInfo applyCategory = typeof(MainForm).GetMethod("ApplyCategoryDefaults",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    applyCategory.Invoke(form, null);
                    Assert(audience.Text == "客户", "Technical support should default to the customer audience.");
                    Assert(scenario.Text == "问题复现", "Technical support should default to problem reproduction.");

                    audience.Text = "专业顾问";
                    MethodInfo saveOption = typeof(MainForm).GetMethod("SaveCustomOption",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    saveOption.Invoke(form, new object[] { audience });
                    Assert(settings.CustomOptions["audiences"].Contains("专业顾问"),
                        "A typed value should be saveable as a long-term option.");
                    audience.Text = "客户";

                    subject.Text = "GstarBIM-IFC4.3导入坐标错误";
                    MethodInfo copyName = typeof(MainForm).GetMethod("CopyName",
                        BindingFlags.Instance | BindingFlags.NonPublic);
                    copyName.Invoke(form, null);
                    Assert(copiedName != null && copiedName.Contains("技术支持_客户_问题复现"),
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

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr windowHandle, int message, IntPtr wParam, IntPtr lParam);
    }
}
