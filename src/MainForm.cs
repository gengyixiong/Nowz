using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace Nowz
{
    internal sealed class MainForm : Form
    {
        private readonly AppSettings settings;
        private readonly Action saveSettings;
        private readonly Action<string> clipboardWriter;
        private readonly Dictionary<ComboBox, string> optionKeys;

        private ComboBox statusBox;
        private ComboBox timeBox;
        private ComboBox categoryBox;
        private ComboBox audienceBox;
        private ComboBox scenarioBox;
        private ComboBox languageBox;
        private ComboBox versionBox;
        private TextBox subjectBox;
        private Label previewBox;
        private Label feedbackLabel;
        private Button copyButton;
        private System.Windows.Forms.Timer hideTimer;
        private bool initializing;
        private string lastAppliedCategory;

        public MainForm(AppSettings appSettings, Action saveAction)
            : this(appSettings, saveAction, null)
        {
        }

        internal MainForm(AppSettings appSettings, Action saveAction, Action<string> copyAction)
        {
            settings = appSettings;
            saveSettings = saveAction;
            clipboardWriter = copyAction ?? Clipboard.SetText;
            optionKeys = new Dictionary<ComboBox, string>();
            initializing = true;

            InitializeWindow();
            BuildInterface();
            LoadOptions();

            initializing = false;
            UpdatePreview();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                const int DropShadow = 0x00020000;
                CreateParams parameters = base.CreateParams;
                parameters.ClassStyle |= DropShadow;
                return parameters;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs eventArgs)
        {
            if (eventArgs.CloseReason == CloseReason.UserClosing)
            {
                eventArgs.Cancel = true;
                Hide();
                return;
            }
            base.OnFormClosing(eventArgs);
        }

        private void InitializeWindow()
        {
            Text = "Nowz";
            ClientSize = new Size(920, 358);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(248, 249, 252);
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
            KeyPreview = true;
            Padding = new Padding(22, 16, 22, 18);

            hideTimer = new System.Windows.Forms.Timer();
            hideTimer.Interval = 450;
            hideTimer.Tick += delegate
            {
                hideTimer.Stop();
                Hide();
            };

            KeyDown += MainFormKeyDown;
            Resize += delegate { ApplyRoundedCorners(); };
        }

        private void BuildInterface()
        {
            Panel header = new Panel();
            header.Location = new Point(22, 16);
            header.Size = new Size(876, 34);

            Label title = new Label();
            title.Text = "Nowz";
            title.Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(31, 41, 55);
            title.AutoSize = true;
            title.Location = new Point(0, 0);
            header.Controls.Add(title);

            Label hint = new Label();
            hint.Text = "选择字段，输入主题，然后按 Enter 复制";
            hint.ForeColor = Color.FromArgb(107, 114, 128);
            hint.AutoSize = true;
            hint.Location = new Point(72, 7);
            header.Controls.Add(hint);

            Button closeButton = new Button();
            closeButton.Text = "×";
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.ForeColor = Color.FromArgb(107, 114, 128);
            closeButton.BackColor = BackColor;
            closeButton.Font = new Font("Segoe UI", 15f);
            closeButton.Size = new Size(34, 30);
            closeButton.Location = new Point(header.Width - 34, -4);
            closeButton.Click += delegate { Hide(); };
            header.Controls.Add(closeButton);
            Controls.Add(header);

            FlowLayoutPanel selectors = new FlowLayoutPanel();
            selectors.Location = new Point(22, 50);
            selectors.Size = new Size(876, 69);
            selectors.WrapContents = false;
            selectors.FlowDirection = FlowDirection.LeftToRight;
            selectors.Padding = new Padding(0, 3, 0, 0);

            statusBox = AddSelector(selectors, "状态", 112, "statuses");
            timeBox = AddSelector(selectors, "时间", 136, "times");
            categoryBox = AddSelector(selectors, "分类", 145, "categories");
            audienceBox = AddSelector(selectors, "受众", 118, "audiences");
            scenarioBox = AddSelector(selectors, "场景", 174, "scenarios");
            Controls.Add(selectors);

            Panel subjectPanel = new Panel();
            subjectPanel.Location = new Point(22, 119);
            subjectPanel.Size = new Size(876, 65);
            Label subjectLabel = CreateFieldLabel("主题（必填）");
            subjectLabel.Location = new Point(0, 3);
            subjectPanel.Controls.Add(subjectLabel);

            subjectBox = new TextBox();
            subjectBox.Location = new Point(0, 24);
            subjectBox.Width = 876;
            subjectBox.Height = 30;
            subjectBox.Font = new Font("Microsoft YaHei UI", 10.5f);
            subjectBox.BorderStyle = BorderStyle.FixedSingle;
            subjectBox.TextChanged += delegate { UpdatePreview(); };
            subjectPanel.Controls.Add(subjectBox);
            Controls.Add(subjectPanel);

            Panel optionalPanel = new Panel();
            optionalPanel.Location = new Point(22, 184);
            optionalPanel.Size = new Size(876, 62);

            FlowLayoutPanel optionalSelectors = new FlowLayoutPanel();
            optionalSelectors.Dock = DockStyle.Left;
            optionalSelectors.Width = 320;
            optionalSelectors.Height = 62;
            optionalSelectors.WrapContents = false;
            languageBox = AddSelector(optionalSelectors, "语言（可选）", 132, "languages");
            versionBox = AddSelector(optionalSelectors, "版本（可选）", 132, "versions");
            optionalPanel.Controls.Add(optionalSelectors);

            Label customHint = new Label();
            customHint.Text = "下拉框可以直接输入一次性选项；右键可保存为常用项";
            customHint.ForeColor = Color.FromArgb(107, 114, 128);
            customHint.AutoSize = true;
            customHint.Location = new Point(328, 26);
            optionalPanel.Controls.Add(customHint);
            Controls.Add(optionalPanel);

            Panel previewPanel = new Panel();
            previewPanel.Location = new Point(22, 246);
            previewPanel.Size = new Size(876, 94);
            previewPanel.BackColor = Color.White;
            previewPanel.Padding = new Padding(12, 8, 12, 8);

            feedbackLabel = new Label();
            feedbackLabel.Text = "实时预览";
            feedbackLabel.ForeColor = Color.FromArgb(107, 114, 128);
            feedbackLabel.AutoSize = true;
            feedbackLabel.Location = new Point(12, 7);
            previewPanel.Controls.Add(feedbackLabel);

            previewBox = new Label();
            previewBox.BackColor = Color.White;
            previewBox.ForeColor = Color.FromArgb(31, 41, 55);
            previewBox.Font = new Font("Microsoft YaHei UI", 9.5f);
            previewBox.Location = new Point(12, 30);
            previewBox.Height = 26;
            previewBox.Width = 724;
            previewBox.AutoEllipsis = true;
            previewBox.UseMnemonic = false;
            previewBox.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            previewPanel.Controls.Add(previewBox);

            copyButton = new Button();
            copyButton.Text = "Copy  ↵";
            copyButton.Size = new Size(112, 44);
            copyButton.Location = new Point(744, 17);
            copyButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            copyButton.FlatStyle = FlatStyle.Flat;
            copyButton.FlatAppearance.BorderSize = 0;
            copyButton.BackColor = Color.FromArgb(48, 102, 246);
            copyButton.ForeColor = Color.White;
            copyButton.Font = new Font("Microsoft YaHei UI", 10f, FontStyle.Bold);
            copyButton.Cursor = Cursors.Hand;
            copyButton.Click += delegate { CopyName(); };
            previewPanel.Controls.Add(copyButton);
            Controls.Add(previewPanel);

        }

        private ComboBox AddSelector(FlowLayoutPanel container, string labelText, int width, string optionKey)
        {
            Panel panel = new Panel();
            panel.Width = width + 10;
            panel.Height = 62;

            Label label = CreateFieldLabel(labelText);
            label.Location = new Point(0, 0);
            panel.Controls.Add(label);

            ComboBox box = new ComboBox();
            box.Location = new Point(0, 22);
            box.Width = width;
            box.Height = 29;
            box.DropDownStyle = ComboBoxStyle.DropDown;
            box.FlatStyle = FlatStyle.Flat;
            box.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            box.AutoCompleteSource = AutoCompleteSource.ListItems;
            box.Font = new Font("Microsoft YaHei UI", 9.5f);
            box.TextChanged += delegate { UpdatePreview(); };
            AttachOptionMenu(box);
            panel.Controls.Add(box);

            optionKeys[box] = optionKey;
            container.Controls.Add(panel);
            return box;
        }

        private static Label CreateFieldLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.ForeColor = Color.FromArgb(75, 85, 99);
            label.AutoSize = true;
            return label;
        }

        private void LoadOptions()
        {
            FillCombo(statusBox, NamingCatalog.Statuses, "statuses", settings.LastStatus);
            FillCombo(timeBox, CurrentTimeOptions(), "times", ResolveCurrentTime(settings.LastTime));
            FillCombo(categoryBox, NamingCatalog.CategoryNames(), "categories", settings.LastCategory);
            FillCombo(audienceBox, NamingCatalog.Audiences, "audiences", settings.LastAudience);
            FillScenarioCombo(settings.LastCategory, settings.LastScenario);
            FillCombo(languageBox, NamingCatalog.Languages, "languages", settings.LastLanguage);
            FillCombo(versionBox, NamingCatalog.Versions, "versions", settings.LastVersion);

            lastAppliedCategory = categoryBox.Text;
            categoryBox.SelectionChangeCommitted += delegate { ApplyCategoryDefaults(); };
            categoryBox.Validated += delegate
            {
                if (!string.Equals(lastAppliedCategory, categoryBox.Text, StringComparison.Ordinal))
                    ApplyCategoryDefaults();
            };
        }

        private IList<string> CurrentTimeOptions()
        {
            DateTime now = DateTime.Now;
            int quarter = ((now.Month - 1) / 3) + 1;
            return new List<string>
            {
                now.ToString("yyyyMMdd"),
                now.ToString("yyyyMM"),
                now.Year + "Q" + quarter,
                now.ToString("yyyy"),
                "长期"
            };
        }

        private static string ResolveCurrentTime(string savedValue)
        {
            DateTime now = DateTime.Now;
            string value = savedValue ?? string.Empty;
            if (Regex.IsMatch(value, @"^\d{8}$")) return now.ToString("yyyyMMdd");
            if (Regex.IsMatch(value, @"^\d{6}$")) return now.ToString("yyyyMM");
            if (Regex.IsMatch(value, @"^\d{4}Q[1-4]$"))
                return now.Year + "Q" + (((now.Month - 1) / 3) + 1);
            if (Regex.IsMatch(value, @"^\d{4}$")) return now.ToString("yyyy");
            return value.Length == 0 ? now.ToString("yyyyMMdd") : value;
        }

        private void ApplyCategoryDefaults()
        {
            if (initializing) return;
            string category = categoryBox.Text.Trim();
            CategoryDefinition definition = NamingCatalog.FindCategory(category);
            string scenario = scenarioBox.Text;

            if (definition != null)
            {
                audienceBox.Text = definition.DefaultAudience;
                scenario = definition.DefaultScenario;
            }

            FillScenarioCombo(category, scenario);
            lastAppliedCategory = category;
            UpdatePreview();
        }

        private void FillScenarioCombo(string category, string selected)
        {
            List<string> items = new List<string>();
            CategoryDefinition definition = NamingCatalog.FindCategory(category);
            if (definition != null) items.AddRange(definition.Scenarios);

            List<string> custom;
            if (settings.CustomScenarios.TryGetValue(category ?? string.Empty, out custom))
                AddUnique(items, custom);

            string previous = selected;
            scenarioBox.BeginUpdate();
            scenarioBox.Items.Clear();
            foreach (string item in items) scenarioBox.Items.Add(item);
            scenarioBox.EndUpdate();
            scenarioBox.Text = previous ?? string.Empty;
        }

        private void FillCombo(ComboBox box, IEnumerable<string> builtIn, string customKey, string selected)
        {
            List<string> items = new List<string>(builtIn);
            List<string> custom;
            if (settings.CustomOptions.TryGetValue(customKey, out custom)) AddUnique(items, custom);

            box.BeginUpdate();
            box.Items.Clear();
            foreach (string item in items) box.Items.Add(item);
            box.EndUpdate();
            box.Text = selected ?? string.Empty;
        }

        private static void AddUnique(IList<string> target, IEnumerable<string> values)
        {
            foreach (string value in values)
            {
                if (!target.Any(delegate(string existing)
                {
                    return string.Equals(existing, value, StringComparison.OrdinalIgnoreCase);
                })) target.Add(value);
            }
        }

        private void AttachOptionMenu(ComboBox box)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            ToolStripMenuItem saveItem = new ToolStripMenuItem("保存当前值为常用选项");
            ToolStripMenuItem removeItem = new ToolStripMenuItem("移除这个自定义选项");
            ToolStripMenuItem helpItem = new ToolStripMenuItem("提示：直接输入即为一次性选项");
            helpItem.Enabled = false;

            saveItem.Click += delegate { SaveCustomOption(box); };
            removeItem.Click += delegate { RemoveCustomOption(box); };
            menu.Items.Add(saveItem);
            menu.Items.Add(removeItem);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(helpItem);
            menu.Opening += delegate
            {
                string value = box.Text.Trim();
                saveItem.Enabled = value.Length > 0 && !IsKnownOption(box, value);
                removeItem.Enabled = IsCustomOption(box, value);
            };
            box.ContextMenuStrip = menu;
        }

        private void SaveCustomOption(ComboBox box)
        {
            string value = box.Text.Trim();
            if (value.Length == 0 || IsKnownOption(box, value)) return;

            string key = optionKeys[box];
            if (key == "scenarios")
            {
                string category = categoryBox.Text.Trim();
                List<string> list;
                if (!settings.CustomScenarios.TryGetValue(category, out list))
                {
                    list = new List<string>();
                    settings.CustomScenarios[category] = list;
                }
                list.Add(value);
            }
            else
            {
                List<string> list;
                if (!settings.CustomOptions.TryGetValue(key, out list))
                {
                    list = new List<string>();
                    settings.CustomOptions[key] = list;
                }
                list.Add(value);
            }

            if (!box.Items.Contains(value)) box.Items.Add(value);
            saveSettings();
            feedbackLabel.Text = "已保存为常用选项";
            feedbackLabel.ForeColor = Color.FromArgb(22, 163, 74);
        }

        private void RemoveCustomOption(ComboBox box)
        {
            string value = box.Text.Trim();
            string key = optionKeys[box];
            List<string> list = null;

            if (key == "scenarios")
                settings.CustomScenarios.TryGetValue(categoryBox.Text.Trim(), out list);
            else
                settings.CustomOptions.TryGetValue(key, out list);

            if (list == null) return;
            list.RemoveAll(delegate(string item)
            {
                return string.Equals(item, value, StringComparison.OrdinalIgnoreCase);
            });
            box.Items.Remove(value);
            box.Text = value;
            saveSettings();
            feedbackLabel.Text = "已从常用选项移除；本次仍可继续使用";
            feedbackLabel.ForeColor = Color.FromArgb(107, 114, 128);
        }

        private bool IsCustomOption(ComboBox box, string value)
        {
            string key = optionKeys[box];
            List<string> list;
            if (key == "scenarios")
            {
                if (!settings.CustomScenarios.TryGetValue(categoryBox.Text.Trim(), out list)) return false;
            }
            else if (!settings.CustomOptions.TryGetValue(key, out list)) return false;

            return list.Any(delegate(string item)
            {
                return string.Equals(item, value, StringComparison.OrdinalIgnoreCase);
            });
        }

        private bool IsKnownOption(ComboBox box, string value)
        {
            foreach (object item in box.Items)
            {
                if (string.Equals(Convert.ToString(item), value, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        public void TogglePopup()
        {
            if (Visible)
            {
                Hide();
                return;
            }
            ShowPopup();
        }

        public void ShowPopup()
        {
            Screen screen = Screen.FromPoint(Cursor.Position);
            Rectangle area = screen.WorkingArea;
            Location = new Point(
                area.Left + (area.Width - Width) / 2,
                area.Bottom - Height - Math.Max(52, area.Height / 10));

            hideTimer.Stop();
            feedbackLabel.Text = "实时预览";
            feedbackLabel.ForeColor = Color.FromArgb(107, 114, 128);
            Show();
            Activate();
            BringToFront();
            subjectBox.Focus();
            subjectBox.SelectAll();
        }

        private void MainFormKeyDown(object sender, KeyEventArgs eventArgs)
        {
            if (eventArgs.KeyCode == Keys.Escape)
            {
                Hide();
                eventArgs.Handled = true;
                return;
            }

            ComboBox activeCombo = ActiveControl as ComboBox;
            if (eventArgs.KeyCode == Keys.Enter && (activeCombo == null || !activeCombo.DroppedDown))
            {
                CopyName();
                eventArgs.Handled = true;
                eventArgs.SuppressKeyPress = true;
            }
        }

        private void UpdatePreview()
        {
            if (previewBox == null || initializing) return;

            bool changed;
            string generated = GenerateName(out changed);
            previewBox.Text = generated;
            copyButton.Enabled = HasRequiredFields();
            copyButton.BackColor = copyButton.Enabled
                ? Color.FromArgb(48, 102, 246)
                : Color.FromArgb(156, 163, 175);

            if (!HasRequiredFields())
            {
                feedbackLabel.Text = "请填写所有必填字段";
                feedbackLabel.ForeColor = Color.FromArgb(220, 38, 38);
            }
            else if (generated.Length > 120)
            {
                feedbackLabel.Text = "名称较长（" + generated.Length + " 个字符），建议缩短主题";
                feedbackLabel.ForeColor = Color.FromArgb(217, 119, 6);
            }
            else if (changed)
            {
                feedbackLabel.Text = "预览已自动修正非法字符或分隔符";
                feedbackLabel.ForeColor = Color.FromArgb(217, 119, 6);
            }
            else
            {
                feedbackLabel.Text = "实时预览（默认不包含扩展名）";
                feedbackLabel.ForeColor = Color.FromArgb(107, 114, 128);
            }
        }

        private bool HasRequiredFields()
        {
            return statusBox.Text.Trim().Length > 0 && timeBox.Text.Trim().Length > 0 &&
                   categoryBox.Text.Trim().Length > 0 && audienceBox.Text.Trim().Length > 0 &&
                   scenarioBox.Text.Trim().Length > 0 && subjectBox.Text.Trim().Length > 0;
        }

        private string GenerateName(out bool changed)
        {
            changed = false;
            string status = NormalizeField(statusBox.Text, ref changed);
            List<string> parts = new List<string>();
            parts.Add(NormalizeField(timeBox.Text, ref changed));
            parts.Add(NormalizeField(categoryBox.Text, ref changed));
            parts.Add(NormalizeField(audienceBox.Text, ref changed));
            parts.Add(NormalizeField(scenarioBox.Text, ref changed));
            parts.Add(NormalizeField(subjectBox.Text, ref changed));

            string language = NormalizeField(languageBox.Text, ref changed);
            string version = NormalizeField(versionBox.Text, ref changed);
            if (language.Length > 0) parts.Add(language);
            if (version.Length > 0) parts.Add(version);

            parts.RemoveAll(delegate(string item) { return item.Length == 0; });
            return (status.Length > 0 ? "【" + status + "】_" : string.Empty) + string.Join("_", parts.ToArray());
        }

        private static string NormalizeField(string input, ref bool changed)
        {
            string original = input ?? string.Empty;
            string value = original.Trim();
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char character in invalid) value = value.Replace(character, '-');
            value = value.Replace('_', '-').Replace('【', ' ').Replace('】', ' ');
            value = Regex.Replace(value, @"\s+", "-");
            value = Regex.Replace(value, @"-{2,}", "-");
            value = value.Trim(' ', '.', '-');
            if (!string.Equals(original, value, StringComparison.Ordinal)) changed = true;
            return value;
        }

        private void CopyName()
        {
            if (!HasRequiredFields())
            {
                feedbackLabel.Text = "主题和前五个字段均为必填项";
                feedbackLabel.ForeColor = Color.FromArgb(220, 38, 38);
                if (subjectBox.Text.Trim().Length == 0) subjectBox.Focus();
                return;
            }

            bool normalized;
            string generated = GenerateName(out normalized);
            Exception lastError = null;

            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    clipboardWriter(generated);
                    lastError = null;
                    break;
                }
                catch (Exception error)
                {
                    lastError = error;
                    Thread.Sleep(40);
                }
            }

            if (lastError != null)
            {
                feedbackLabel.Text = "剪贴板暂时被占用，请再试一次";
                feedbackLabel.ForeColor = Color.FromArgb(220, 38, 38);
                return;
            }

            SaveLastSelections();
            subjectBox.Clear();
            feedbackLabel.Text = normalized ? "已修正非法字符并复制" : "已复制";
            feedbackLabel.ForeColor = Color.FromArgb(22, 163, 74);
            hideTimer.Start();
        }

        private void SaveLastSelections()
        {
            settings.LastStatus = statusBox.Text;
            settings.LastTime = timeBox.Text;
            settings.LastCategory = categoryBox.Text;
            settings.LastAudience = audienceBox.Text;
            settings.LastScenario = scenarioBox.Text;
            settings.LastLanguage = languageBox.Text;
            settings.LastVersion = versionBox.Text;
            saveSettings();
        }

        private void ApplyRoundedCorners()
        {
            IntPtr region = CreateRoundRectRgn(0, 0, Width + 1, Height + 1, 18, 18);
            Region = Region.FromHrgn(region);
            DeleteObject(region);
        }

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateRoundRectRgn(int left, int top, int right, int bottom, int width, int height);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr handle);
    }
}
