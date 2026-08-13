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
        private Panel headerPanel;
        private FlowLayoutPanel selectorsPanel;
        private FlowLayoutPanel optionalSelectorsPanel;
        private Panel subjectPanel;
        private Panel optionalPanel;
        private Panel previewPanel;
        private Label customHintLabel;
        private Button closeButton;
        private TextBox subjectBox;
        private Label previewBox;
        private Label feedbackLabel;
        private Button copyButton;
        private System.Windows.Forms.Timer hideTimer;
        private bool initializing;
        private bool layoutInProgress;
        private bool layoutPending;
        private string lastAppliedCategory;

        private sealed class SelectorLayoutInfo
        {
            public int NaturalPanelWidth;
            public int MinimumPanelWidth;
            public ComboBox ComboBox;
        }

        public MainForm(AppSettings appSettings, Action saveAction)
            : this(appSettings, saveAction, null)
        {
        }

        internal MainForm(AppSettings appSettings, Action saveAction, Action<string> copyAction)
        {
            SuspendLayout();
            settings = appSettings;
            saveSettings = saveAction;
            clipboardWriter = copyAction ?? Clipboard.SetText;
            optionKeys = new Dictionary<ComboBox, string>();
            initializing = true;

            InitializeWindow();
            BuildInterface();
            LoadOptions();

            initializing = false;
            ResumeLayout(false);
            PerformLayout();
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
            AutoScaleDimensions = new SizeF(96f, 96f);
            AutoScaleMode = AutoScaleMode.Dpi;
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
            Resize += delegate
            {
                ApplyRoundedCorners();
                ScheduleRelayout();
            };
        }

        private void BuildInterface()
        {
            headerPanel = new Panel();
            headerPanel.Location = new Point(22, 16);
            headerPanel.Size = new Size(876, 34);

            Label title = new Label();
            title.Text = "Nowz";
            title.Font = new Font("Microsoft YaHei UI", 14f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(31, 41, 55);
            title.AutoSize = true;
            title.Location = new Point(0, 0);
            headerPanel.Controls.Add(title);

            Label hint = new Label();
            hint.Text = "选择字段，输入主题，然后按 Enter 复制";
            hint.ForeColor = Color.FromArgb(107, 114, 128);
            hint.AutoSize = true;
            hint.Location = new Point(72, 7);
            headerPanel.Controls.Add(hint);

            closeButton = new Button();
            closeButton.Text = "×";
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.ForeColor = Color.FromArgb(107, 114, 128);
            closeButton.BackColor = BackColor;
            closeButton.Font = new Font("Segoe UI", 15f);
            closeButton.Size = new Size(34, 30);
            closeButton.Location = new Point(headerPanel.Width - 34, -4);
            closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            closeButton.Click += delegate { Hide(); };
            headerPanel.Controls.Add(closeButton);
            Controls.Add(headerPanel);

            selectorsPanel = new FlowLayoutPanel();
            selectorsPanel.Location = new Point(22, 52);
            selectorsPanel.Size = new Size(876, 69);
            selectorsPanel.WrapContents = false;
            selectorsPanel.FlowDirection = FlowDirection.LeftToRight;
            selectorsPanel.Padding = new Padding(0, 3, 0, 0);

            statusBox = AddSelector(selectorsPanel, "状态", 112, "statuses");
            timeBox = AddSelector(selectorsPanel, "时间", 136, "times");
            categoryBox = AddSelector(selectorsPanel, "分类", 145, "categories");
            audienceBox = AddSelector(selectorsPanel, "受众", 118, "audiences");
            scenarioBox = AddSelector(selectorsPanel, "场景", 174, "scenarios");
            Controls.Add(selectorsPanel);

            subjectPanel = new Panel();
            subjectPanel.Location = new Point(22, 123);
            subjectPanel.Size = new Size(876, 65);
            subjectPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Label subjectLabel = CreateFieldLabel("主题（必填）");
            subjectLabel.Location = new Point(0, 3);
            subjectPanel.Controls.Add(subjectLabel);

            subjectBox = new TextBox();
            subjectBox.Location = new Point(0, 24);
            subjectBox.Width = 876;
            subjectBox.Height = 30;
            subjectBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            subjectBox.Font = new Font("Microsoft YaHei UI", 10.5f);
            subjectBox.BorderStyle = BorderStyle.FixedSingle;
            subjectBox.TextChanged += delegate { UpdatePreview(); };
            subjectPanel.Controls.Add(subjectBox);
            Controls.Add(subjectPanel);

            optionalPanel = new Panel();
            optionalPanel.Location = new Point(22, 190);
            optionalPanel.Size = new Size(876, 62);
            optionalPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            optionalSelectorsPanel = new FlowLayoutPanel();
            optionalSelectorsPanel.Dock = DockStyle.Left;
            optionalSelectorsPanel.Width = 320;
            optionalSelectorsPanel.Height = 62;
            optionalSelectorsPanel.WrapContents = false;
            languageBox = AddSelector(optionalSelectorsPanel, "语言（可选）", 132, "languages");
            versionBox = AddSelector(optionalSelectorsPanel, "版本（可选）", 132, "versions");
            optionalPanel.Controls.Add(optionalSelectorsPanel);

            customHintLabel = new Label();
            customHintLabel.Text = "下拉框可以直接输入一次性选项；右键可保存为常用项";
            customHintLabel.ForeColor = Color.FromArgb(107, 114, 128);
            customHintLabel.AutoSize = false;
            customHintLabel.AutoEllipsis = true;
            customHintLabel.Location = new Point(328, 26);
            customHintLabel.Size = new Size(540, 24);
            optionalPanel.Controls.Add(customHintLabel);
            Controls.Add(optionalPanel);

            previewPanel = new Panel();
            previewPanel.Location = new Point(22, 254);
            previewPanel.Size = new Size(876, 94);
            previewPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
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
            SelectorLayoutInfo layoutInfo = new SelectorLayoutInfo();
            layoutInfo.NaturalPanelWidth = width + 10;
            layoutInfo.MinimumPanelWidth = MinimumPanelWidth(optionKey);
            layoutInfo.ComboBox = box;
            panel.Tag = layoutInfo;
            container.Controls.Add(panel);
            return box;
        }

        private static int MinimumPanelWidth(string optionKey)
        {
            switch (optionKey)
            {
                case "statuses": return 90;
                case "times": return 110;
                case "categories": return 115;
                case "audiences": return 95;
                case "scenarios": return 135;
                default: return 105;
            }
        }

        private void RelayoutForCurrentSize()
        {
            if (layoutInProgress || headerPanel == null || selectorsPanel == null ||
                subjectPanel == null || optionalPanel == null || previewPanel == null) return;

            layoutInProgress = true;
            try
            {
                float scale = Math.Max(0.5f, ClientSize.Height / 358f);
                int left = ScaleValue(22, scale);
                int contentWidth = Math.Max(ScaleValue(320, scale), ClientSize.Width - (left * 2));

                headerPanel.Left = left;
                headerPanel.Width = contentWidth;
                closeButton.Left = headerPanel.ClientSize.Width - closeButton.Width;

                selectorsPanel.Left = left;
                selectorsPanel.Width = contentWidth;
                ResizeTopSelectors(scale);

                subjectPanel.Left = left;
                subjectPanel.Width = contentWidth;
                subjectBox.Width = subjectPanel.ClientSize.Width;

                optionalPanel.Left = left;
                optionalPanel.Width = contentWidth;
                customHintLabel.Left = optionalSelectorsPanel.Right + ScaleValue(8, scale);
                customHintLabel.Width = Math.Max(0, optionalPanel.ClientSize.Width -
                    customHintLabel.Left - ScaleValue(4, scale));

                previewPanel.Left = left;
                previewPanel.Width = contentWidth;
                copyButton.Left = previewPanel.ClientSize.Width - copyButton.Width - ScaleValue(10, scale);
                previewBox.Width = Math.Max(ScaleValue(120, scale), copyButton.Left -
                    previewBox.Left - ScaleValue(8, scale));
            }
            finally
            {
                layoutInProgress = false;
            }
        }

        private void ResizeTopSelectors(float scale)
        {
            List<Panel> panels = new List<Panel>();
            int marginWidth = selectorsPanel.Padding.Horizontal;
            int naturalWidth = 0;
            int minimumWidth = 0;

            foreach (Control control in selectorsPanel.Controls)
            {
                Panel panel = control as Panel;
                SelectorLayoutInfo info = panel == null ? null : panel.Tag as SelectorLayoutInfo;
                if (panel == null || info == null) continue;
                panels.Add(panel);
                marginWidth += panel.Margin.Horizontal;
                naturalWidth += ScaleValue(info.NaturalPanelWidth, scale);
                minimumWidth += ScaleValue(info.MinimumPanelWidth, scale);
            }

            int available = Math.Max(0, selectorsPanel.ClientSize.Width - marginWidth);
            selectorsPanel.WrapContents = false;
            int usable = Math.Min(available, naturalWidth);
            int remaining = usable;

            for (int index = 0; index < panels.Count; index++)
            {
                Panel panel = panels[index];
                SelectorLayoutInfo info = (SelectorLayoutInfo)panel.Tag;
                int panelWidth;

                if (available >= naturalWidth)
                {
                    panelWidth = ScaleValue(info.NaturalPanelWidth, scale);
                }
                else if (available >= minimumWidth)
                {
                    int minimum = ScaleValue(info.MinimumPanelWidth, scale);
                    int flexibleTotal = Math.Max(1, naturalWidth - minimumWidth);
                    int flexible = ScaleValue(info.NaturalPanelWidth - info.MinimumPanelWidth, scale);
                    panelWidth = minimum + ((available - minimumWidth) * flexible / flexibleTotal);
                }
                else
                {
                    int scaledMinimum = ScaleValue(info.MinimumPanelWidth, scale);
                    panelWidth = minimumWidth == 0 ? 1 : available * scaledMinimum / minimumWidth;
                }

                if (index == panels.Count - 1) panelWidth = Math.Max(1, remaining);
                panel.Width = panelWidth;
                info.ComboBox.Width = Math.Max(ScaleValue(55, scale), panel.ClientSize.Width - ScaleValue(10, scale));
                remaining -= panelWidth;
            }

            selectorsPanel.PerformLayout();
        }

        private void ScheduleRelayout()
        {
            if (layoutPending || !IsHandleCreated || IsDisposed) return;
            layoutPending = true;
            BeginInvoke(new Action(delegate
            {
                layoutPending = false;
                if (IsDisposed) return;
                RelayoutForCurrentSize();
                ApplyRoundedCorners();
            }));
        }

        private static Label CreateFieldLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.ForeColor = Color.FromArgb(75, 85, 99);
            label.AutoSize = true;
            return label;
        }

        private static int ScaleValue(int logicalValue, float scale)
        {
            return (int)Math.Round(logicalValue * scale, MidpointRounding.AwayFromZero);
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
            Location = new Point(area.Left + Math.Max(0, (area.Width - Width) / 2), area.Top);

            hideTimer.Stop();
            feedbackLabel.Text = "实时预览";
            feedbackLabel.ForeColor = Color.FromArgb(107, 114, 128);
            Show();
            Activate();
            BringToFront();
            PositionPopup(area);
            subjectBox.Focus();
            subjectBox.SelectAll();

            BeginInvoke(new Action(delegate
            {
                Rectangle currentArea = Screen.FromPoint(Cursor.Position).WorkingArea;
                RelayoutForCurrentSize();
                PositionPopup(currentArea);
            }));
        }

        private void PositionPopup(Rectangle area)
        {
            Location = new Point(
                area.Left + Math.Max(0, (area.Width - Width) / 2),
                Math.Max(area.Top, area.Bottom - Height - Math.Max(52, area.Height / 10)));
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
