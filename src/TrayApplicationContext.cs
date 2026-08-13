using System;
using System.Drawing;
using System.Windows.Forms;

namespace Nowz
{
    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private readonly SettingsStore settingsStore;
        private readonly AppSettings settings;
        private readonly HotKeyManager hotKeyManager;
        private readonly MainForm mainForm;
        private readonly NotifyIcon trayIcon;
        private readonly Icon appIcon;
        private bool exiting;

        public TrayApplicationContext(bool startVisible)
        {
            settingsStore = new SettingsStore();
            settings = settingsStore.Load();
            appIcon = IconFactory.CreateTrayIcon();

            mainForm = new MainForm(settings, SaveSettingsSafely);
            mainForm.Icon = appIcon;

            ContextMenuStrip trayMenu = new ContextMenuStrip();
            ToolStripMenuItem openItem = new ToolStripMenuItem("打开 Nowz");
            openItem.Font = new Font(openItem.Font, FontStyle.Bold);
            openItem.Click += delegate { mainForm.ShowPopup(); };

            ToolStripMenuItem settingsItem = new ToolStripMenuItem("设置…");
            settingsItem.Click += delegate { ShowSettings(); };

            ToolStripMenuItem exitItem = new ToolStripMenuItem("退出");
            exitItem.Click += delegate { ExitNow(); };

            trayMenu.Items.Add(openItem);
            trayMenu.Items.Add(settingsItem);
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add(exitItem);

            trayIcon = new NotifyIcon();
            trayIcon.Icon = appIcon;
            trayIcon.Text = "Nowz - 文件名生成器";
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += delegate { mainForm.ShowPopup(); };

            hotKeyManager = new HotKeyManager();
            hotKeyManager.Pressed += delegate { mainForm.TogglePopup(); };
            if (!hotKeyManager.Register(settings.HotKey))
            {
                trayIcon.BalloonTipTitle = "Nowz 快捷键不可用";
                trayIcon.BalloonTipText = settings.HotKey.DisplayName + " 已被其他程序占用，请在设置中更换。";
                trayIcon.BalloonTipIcon = ToolTipIcon.Warning;
                trayIcon.ShowBalloonTip(5000);
            }

            if (startVisible) mainForm.ShowPopup();
        }

        private void ShowSettings()
        {
            mainForm.Hide();
            using (SettingsForm form = new SettingsForm(settings.StartWithWindows,
                settings.HotKey, ApplySettings, appIcon))
            {
                form.ShowDialog();
            }
        }

        private string ApplySettings(bool startWithWindows, HotKeyDefinition newHotKey)
        {
            HotKeyDefinition previous = settings.HotKey;
            bool hotKeyChanged = previous.Modifiers != newHotKey.Modifiers || previous.Key != newHotKey.Key;

            if (hotKeyChanged && !hotKeyManager.TryChange(newHotKey))
                return "快捷键 “" + newHotKey.DisplayName + "” 已被其他程序占用，请换一个组合。";

            try
            {
                StartupManager.SetEnabled(startWithWindows);
            }
            catch (Exception error)
            {
                if (hotKeyChanged) hotKeyManager.TryChange(previous);
                return "无法修改开机启动设置：" + error.Message;
            }

            settings.StartWithWindows = startWithWindows;
            settings.HotKeyModifiersValue = (int)newHotKey.Modifiers;
            settings.HotKeyKeyValue = (int)newHotKey.Key;

            try
            {
                settingsStore.Save(settings);
            }
            catch (Exception error)
            {
                if (hotKeyChanged) hotKeyManager.TryChange(previous);
                return "无法保存设置：" + error.Message;
            }

            return null;
        }

        private void SaveSettingsSafely()
        {
            try
            {
                settingsStore.Save(settings);
            }
            catch (Exception error)
            {
                MessageBox.Show("无法保存 Nowz 设置：" + error.Message, "Nowz",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ExitNow()
        {
            if (exiting) return;
            exiting = true;
            trayIcon.Visible = false;
            trayIcon.Dispose();
            hotKeyManager.Dispose();
            mainForm.Dispose();
            appIcon.Dispose();
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            if (!exiting) ExitNow();
            else base.ExitThreadCore();
        }
    }
}
