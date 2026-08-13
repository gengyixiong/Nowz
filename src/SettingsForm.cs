using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Nowz
{
    internal sealed class SettingsForm : Form
    {
        private readonly Func<bool, HotKeyDefinition, string> applySettings;
        private readonly CheckBox startupCheckBox;
        private readonly TextBox hotKeyBox;
        private HotKeyDefinition pendingHotKey;

        public SettingsForm(bool startWithWindows, HotKeyDefinition hotKey,
            Func<bool, HotKeyDefinition, string> applyCallback, Icon windowIcon)
        {
            SuspendLayout();
            applySettings = applyCallback;
            pendingHotKey = hotKey;

            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
            Text = "Nowz 设置";
            Icon = windowIcon;
            ClientSize = new Size(430, 255);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Microsoft YaHei UI", 9f);
            BackColor = Color.White;
            KeyPreview = true;

            Label title = new Label();
            title.Text = "设置";
            title.Font = new Font("Microsoft YaHei UI", 15f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(24, 20);
            Controls.Add(title);

            startupCheckBox = new CheckBox();
            startupCheckBox.Text = "登录 Windows 后自动启动 Nowz";
            startupCheckBox.Checked = startWithWindows;
            startupCheckBox.AutoSize = true;
            startupCheckBox.Location = new Point(28, 66);
            Controls.Add(startupCheckBox);

            Label hotKeyLabel = new Label();
            hotKeyLabel.Text = "唤出快捷键";
            hotKeyLabel.AutoSize = true;
            hotKeyLabel.Location = new Point(26, 106);
            Controls.Add(hotKeyLabel);

            hotKeyBox = new TextBox();
            hotKeyBox.ReadOnly = true;
            hotKeyBox.Text = hotKey.DisplayName;
            hotKeyBox.Font = new Font("Segoe UI", 10.5f);
            hotKeyBox.Location = new Point(28, 129);
            hotKeyBox.Size = new Size(374, 29);
            hotKeyBox.TextAlign = HorizontalAlignment.Center;
            hotKeyBox.Cursor = Cursors.Hand;
            hotKeyBox.Enter += delegate
            {
                hotKeyBox.Text = "请按下新的组合键…";
                hotKeyBox.SelectAll();
            };
            hotKeyBox.Leave += delegate
            {
                if (hotKeyBox.Text == "请按下新的组合键…")
                    hotKeyBox.Text = pendingHotKey.DisplayName;
            };
            hotKeyBox.KeyDown += CaptureHotKey;
            Controls.Add(hotKeyBox);

            Label hint = new Label();
            hint.Text = "点击上方输入框，然后直接按组合键。\r\n至少需要一个 Ctrl、Alt、Shift 或 Win。";
            hint.ForeColor = Color.FromArgb(107, 114, 128);
            hint.AutoSize = true;
            hint.Location = new Point(27, 162);
            Controls.Add(hint);

            Button cancelButton = new Button();
            cancelButton.Text = "取消";
            cancelButton.DialogResult = DialogResult.Cancel;
            cancelButton.Size = new Size(82, 32);
            cancelButton.Location = new Point(228, 210);
            Controls.Add(cancelButton);

            Button saveButton = new Button();
            saveButton.Text = "保存";
            saveButton.Size = new Size(92, 32);
            saveButton.Location = new Point(316, 210);
            saveButton.BackColor = Color.FromArgb(48, 102, 246);
            saveButton.ForeColor = Color.White;
            saveButton.FlatStyle = FlatStyle.Flat;
            saveButton.FlatAppearance.BorderSize = 0;
            saveButton.Click += SaveClicked;
            Controls.Add(saveButton);

            CancelButton = cancelButton;
            ResumeLayout(false);
            PerformLayout();
        }

        private void CaptureHotKey(object sender, KeyEventArgs eventArgs)
        {
            if (eventArgs.KeyCode == Keys.Escape)
            {
                hotKeyBox.Text = pendingHotKey.DisplayName;
                eventArgs.SuppressKeyPress = true;
                return;
            }

            if (HotKeyDefinition.IsModifierKey(eventArgs.KeyCode))
            {
                eventArgs.SuppressKeyPress = true;
                return;
            }

            HotKeyModifiers modifiers = HotKeyModifiers.None;
            if (eventArgs.Control) modifiers |= HotKeyModifiers.Control;
            if (eventArgs.Alt) modifiers |= HotKeyModifiers.Alt;
            if (eventArgs.Shift) modifiers |= HotKeyModifiers.Shift;
            if ((GetAsyncKeyState((int)Keys.LWin) & 0x8000) != 0 ||
                (GetAsyncKeyState((int)Keys.RWin) & 0x8000) != 0)
                modifiers |= HotKeyModifiers.Win;

            HotKeyDefinition candidate = new HotKeyDefinition(modifiers, eventArgs.KeyCode);
            if (!candidate.IsValid)
            {
                hotKeyBox.Text = "快捷键必须包含至少一个控制键";
            }
            else
            {
                pendingHotKey = candidate;
                hotKeyBox.Text = candidate.DisplayName;
            }

            eventArgs.Handled = true;
            eventArgs.SuppressKeyPress = true;
        }

        private void SaveClicked(object sender, EventArgs eventArgs)
        {
            if (pendingHotKey == null || !pendingHotKey.IsValid)
            {
                MessageBox.Show(this, "请设置一个有效的组合快捷键。", "Nowz",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string error = applySettings(startupCheckBox.Checked, pendingHotKey);
            if (!string.IsNullOrEmpty(error))
            {
                MessageBox.Show(this, error, "无法保存设置",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int virtualKey);
    }
}
