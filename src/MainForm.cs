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
        private const int NormalLogicalWidth = 1120;
        private const int NormalLogicalHeight = 118;
        private const int WrappedLogicalHeight = 166;
        private const int WrapThresholdLogicalWidth = 900;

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
        private Panel dragHandlePanel;
        private Panel headerPanel;
        private FlowLayoutPanel selectorsPanel;
        private Panel subjectPanel;
        private Panel previewPanel;
        private Button closeButton;
        private TextBox subjectBox;
        private Label previewBox;
        private Label feedbackLabel;
        private Button copyButton;
        private System.Windows.Forms.Timer hideTimer;
        private bool initializing;
        private bool layoutInProgress;
        private bool layoutPending;
        private bool selectorsWrapped;
        private bool hasRememberedLocation;
        private Point rememberedLocation;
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
            ClientSize = new Size(NormalLogicalWidth, NormalLogicalHeight);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(248, 249, 252);
            Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Regular, GraphicsUnit.Point);
            KeyPreview = true;
            Padding = Padding.Empty;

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
            ToolTip tips = new ToolTip();

            dragHandlePanel = new Panel();
            dragHandlePanel.Location = new Point(0, 0);
            dragHandlePanel.Size = new Size(22, ClientSize.Height);
            dragHandlePanel.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            dragHandlePanel.BackColor = Color.FromArgb(241, 243, 248);
            dragHandlePanel.Cursor = Cursors.SizeAll;
            dragHandlePanel.Paint += DrawDragHandle;
            dragHandlePanel.MouseDown += BeginWindowDrag;
            tips.SetToolTip(dragHandlePanel, "按住并拖动 Nowz");
            Controls.Add(dragHandlePanel);

            headerPanel = new Panel();
            headerPanel.Location = new Point(32, 7);
            headerPanel.Size = new Size(70, 44);

            Label title = new Label();
            title.Text = "Nowz";
            title.Font = new Font("Microsoft YaHei UI", 11f, FontStyle.Bold);
            title.ForeColor = Color.FromArgb(31, 41, 55);
            title.AutoSize = true;
            title.Location = new Point(0, 14);
            headerPanel.Controls.Add(title);
            Controls.Add(headerPanel);

            closeButton = new Button();
            closeButton.Text = "×";
            closeButton.FlatStyle = FlatStyle.Flat;
            closeButton.FlatAppearance.BorderSize = 0;
            closeButton.ForeColor = Color.FromArgb(107, 114, 128);
            closeButton.BackColor = BackColor;
            closeButton.Font = new Font("Segoe UI", 11f);
            closeButton.Size = new Size(26, 24);
            closeButton.Location = new Point(ClientSize.Width - 31, 3);
            closeButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            closeButton.Click += delegate { Hide(); };
            Controls.Add(closeButton);

            selectorsPanel = new FlowLayoutPanel();
            selectorsPanel.Location = new Point(92, 5);
            selectorsPanel.Size = new Size(ClientSize.Width - 129, 48);
            selectorsPanel.WrapContents = false;
            selectorsPanel.FlowDirection = FlowDirection.LeftToRight;
            selectorsPanel.Padding = Padding.Empty;

            statusBox = AddSelector(selectorsPanel, "状态", 76, "statuses");
            timeBox = AddSelector(selectorsPanel, "时间", 96, "times");
            categoryBox = AddSelector(selectorsPanel, "分类", 112, "categories");
            audienceBox = AddSelector(selectorsPanel, "受众", 82, "audiences");
            scenarioBox = AddSelector(selectorsPanel, "场景", 106, "scenarios");
            languageBox = AddSelector(selectorsPanel, "语言", 88, "languages");
            versionBox = AddSelector(selectorsPanel, "版本", 74, "versions");
            foreach (Control control in selectorsPanel.Controls)
                tips.SetToolTip(control, "可直接输入一次性选项；右键可保存为常用项");
            Controls.Add(selectorsPanel);

            subjectPanel = new Panel();
            subjectPanel.Location = new Point(32, 60);
            subjectPanel.Size = new Size(380, 50);
            Label subjectLabel = CreateFieldLabel("主题");
            subjectLabel.Location = new Point(0, 0);
            subjectPanel.Controls.Add(subjectLabel);

            subjectBox = new TextBox();
            subjectBox.Location = new Point(0, 18);
            subjectBox.Width = 380;
            subjectBox.Height = 27;
            subjectBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            subjectBox.Font = new Font("Microsoft YaHei UI", 9.5f);
            subjectBox.BorderStyle = BorderStyle.FixedSingle;
            subjectBox.TextChanged += delegate { UpdatePreview(); };
            subjectPanel.Controls.Add(subjectBox);
            Controls.Add(subjectPanel);

            previewPanel = new Panel();
            previewPanel.Location = new Point(420, 60);
            previewPanel.Size = new Size(ClientSize.Width - 430, 50);
            previewPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            previewPanel.BackColor = Color.White;
            previewPanel.Padding = new Padding(8, 3, 8, 3);

            feedbackLabel = new Label();
            feedbackLabel.Text = "预览";
            feedbackLabel.ForeColor = Color.FromArgb(107, 114, 128);
            feedbackLabel.AutoSize = true;
            feedbackLabel.Font = new Font("Microsoft YaHei UI", 8f);
            feedbackLabel.Location = new Point(8, 2);
            previewPanel.Controls.Add(feedbackLabel);

            previewBox = new Label();
            previewBox.BackColor = Color.White;
            previewBox.ForeColor = Color.FromArgb(31, 41, 55);
            previewBox.Font = new Font("Microsoft YaHei UI", 8.5f);
            previewBox.Location = new Point(8, 22);
            previewBox.Height = 22;
            previewBox.Width = previewPanel.Width - 108;
            previewBox.AutoEllipsis = true;
            previewBox.UseMnemonic = false;
            previewBox.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
            previewPanel.Controls.Add(previewBox);

            copyButton = new Button();
            copyButton.Text = "Copy";
            copyButton.Size = new Size(88, 38);
            copyButton.Location = new Point(previewPanel.Width - 96, 6);
            copyButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            copyButton.FlatStyle = FlatStyle.Flat;
            copyButton.FlatAppearance.BorderSize = 0;
            copyButton.BackColor = Color.FromArgb(48, 102, 246);
            copyButton.ForeColor = Color.White;
            copyButton.Font = new Font("Microsoft YaHei UI", 9f, FontStyle.Bold);
            copyButton.Cursor = Cursors.Hand;
            copyButton.Click += delegate { CopyName(); };
            previewPanel.Controls.Add(copyButton);
            Controls.Add(previewPanel);
        }

        private ComboBox AddSelector(FlowLayoutPanel container, string labelText, int width, string optionKey)
        {
            Panel panel = new Panel();
            panel.Width = width + 5;
            panel.Height = 48;
            panel.Margin = new Padding(0, 0, 5, 0);

            Label label = CreateFieldLabel(labelText);
            label.Location = new Point(0, 0);
            panel.Controls.Add(label);

            ComboBox box = new ComboBox();
            box.Location = new Point(0, 18);
            box.Width = width;
            box.Height = 25;
            box.DropDownStyle = ComboBoxStyle.DropDown;
            box.FlatStyle = FlatStyle.Flat;
            box.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            box.AutoCompleteSource = AutoCompleteSource.ListItems;
            box.Font = new Font("Microsoft YaHei UI", 8.5f);
            box.TextChanged += delegate { UpdatePreview(); };
            AttachOptionMenu(box);
            panel.Controls.Add(box);

            optionKeys[box] = optionKey;
            SelectorLayoutInfo layoutInfo = new SelectorLayoutInfo();
            layoutInfo.NaturalPanelWidth = width + 5;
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
                case "statuses": return 62;
                case "times": return 78;
                case "categories": return 90;
                case "audiences": return 66;
                case "scenarios": return 82;
                case "languages": return 68;
                case "versions": return 58;
                default: return 64;
            }
        }

        private void RelayoutForCurrentSize()
        {
            if (layoutInProgress || dragHandlePanel == null || headerPanel == null || selectorsPanel == null ||
                subjectPanel == null || previewPanel == null) return;

            layoutInProgress = true;
            try
            {
                int logicalHeight = selectorsWrapped ? WrappedLogicalHeight : NormalLogicalHeight;
                float scale = Math.Max(0.5f, ClientSize.Height / (float)logicalHeight);
                int handleWidth = ScaleValue(22, scale);
                int left = handleWidth + ScaleValue(10, scale);
                int right = ScaleValue(10, scale);
                int rowTop = ScaleValue(selectorsWrapped ? 108 : 60, scale);
                int rowHeight = ScaleValue(50, scale);
                int contentWidth = Math.Max(1, ClientSize.Width - left - right);

                dragHandlePanel.SetBounds(0, 0, handleWidth, ClientSize.Height);
                headerPanel.SetBounds(left, ScaleValue(7, scale), ScaleValue(70, scale), ScaleValue(44, scale));
                closeButton.Left = ClientSize.Width - closeButton.Width - ScaleValue(5, scale);
                closeButton.Top = ScaleValue(3, scale);

                selectorsPanel.Left = headerPanel.Right + ScaleValue(6, scale);
                selectorsPanel.Top = ScaleValue(5, scale);
                selectorsPanel.Width = Math.Max(ScaleValue(300, scale),
                    closeButton.Left - selectorsPanel.Left - ScaleValue(4, scale));
                selectorsPanel.Height = ScaleValue(selectorsWrapped ? 96 : 48, scale);
                ResizeTopSelectors(scale, selectorsWrapped);

                int subjectWidth = Math.Min(ScaleValue(380, scale),
                    Math.Max(ScaleValue(220, scale), contentWidth * 36 / 100));
                subjectPanel.SetBounds(left, rowTop, subjectWidth, rowHeight);
                subjectBox.Width = subjectPanel.ClientSize.Width;

                int previewLeft = subjectPanel.Right + ScaleValue(8, scale);
                previewPanel.SetBounds(previewLeft, rowTop,
                    Math.Max(1, ClientSize.Width - previewLeft - right), rowHeight);
                copyButton.Left = previewPanel.ClientSize.Width - copyButton.Width - ScaleValue(6, scale);
                copyButton.Top = ScaleValue(6, scale);
                previewBox.Width = Math.Max(ScaleValue(80, scale), copyButton.Left -
                    previewBox.Left - ScaleValue(6, scale));
            }
            finally
            {
                layoutInProgress = false;
            }
        }

        private void ResizeTopSelectors(float scale, bool wrap)
        {
            List<Panel> panels = new List<Panel>();

            foreach (Control control in selectorsPanel.Controls)
            {
                Panel panel = control as Panel;
                SelectorLayoutInfo info = panel == null ? null : panel.Tag as SelectorLayoutInfo;
                if (panel == null || info == null) continue;
                panels.Add(panel);
            }

            selectorsPanel.WrapContents = wrap;
            for (int index = 0; index < panels.Count; index++)
                selectorsPanel.SetFlowBreak(panels[index], wrap && index == 3);

            if (wrap)
            {
                ResizeSelectorGroup(panels, 0, Math.Min(4, panels.Count), scale);
                if (panels.Count > 4) ResizeSelectorGroup(panels, 4, panels.Count - 4, scale);
            }
            else
            {
                ResizeSelectorGroup(panels, 0, panels.Count, scale);
            }

            selectorsPanel.PerformLayout();
        }

        private void ResizeSelectorGroup(IList<Panel> panels, int start, int count, float scale)
        {
            if (count <= 0) return;

            int marginWidth = selectorsPanel.Padding.Horizontal;
            int naturalWidth = 0;
            int minimumWidth = 0;
            for (int index = start; index < start + count; index++)
            {
                Panel panel = panels[index];
                SelectorLayoutInfo info = (SelectorLayoutInfo)panel.Tag;
                marginWidth += panel.Margin.Horizontal;
                naturalWidth += ScaleValue(info.NaturalPanelWidth, scale);
                minimumWidth += ScaleValue(info.MinimumPanelWidth, scale);
            }

            int available = Math.Max(0, selectorsPanel.ClientSize.Width - marginWidth);
            int usable = Math.Min(available, naturalWidth);
            int remaining = usable;

            for (int index = start; index < start + count; index++)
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

                if (index == start + count - 1) panelWidth = Math.Max(1, remaining);
                panel.Width = panelWidth;
                info.ComboBox.Width = Math.Max(ScaleValue(45, scale),
                    panel.ClientSize.Width - ScaleValue(10, scale));
                remaining -= panelWidth;
            }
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

        private void DrawDragHandle(object sender, PaintEventArgs eventArgs)
        {
            int center = dragHandlePanel.ClientSize.Width / 2;
            int top = Math.Max(8, dragHandlePanel.ClientSize.Height / 2 - 17);
            int bottom = Math.Min(dragHandlePanel.ClientSize.Height - 8, top + 34);
            using (Pen light = new Pen(Color.FromArgb(205, 211, 222), 1f))
            using (Pen dark = new Pen(Color.FromArgb(132, 142, 160), 1f))
            {
                eventArgs.Graphics.DrawLine(dark, center - 2, top, center - 2, bottom);
                eventArgs.Graphics.DrawLine(light, center + 2, top, center + 2, bottom);
            }
        }

        private void BeginWindowDrag(object sender, MouseEventArgs eventArgs)
        {
            if (eventArgs.Button != MouseButtons.Left) return;
            ReleaseCapture();
            SendMessage(Handle, 0x00A1, new IntPtr(2), IntPtr.Zero);
            rememberedLocation = Location;
            hasRememberedLocation = true;
        }

        private static Label CreateFieldLabel(string text)
        {
            Label label = new Label();
            label.Text = text;
            label.ForeColor = Color.FromArgb(75, 85, 99);
            label.Font = new Font("Microsoft YaHei UI", 8f);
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
                ClearComboSelection(audienceBox);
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
            ClearComboSelection(scenarioBox);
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
            ClearComboSelection(box);
        }

        private static void ClearComboSelection(ComboBox box)
        {
            box.SelectionStart = box.Text.Length;
            box.SelectionLength = 0;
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
            feedbackLabel.Text = "预览";
            feedbackLabel.ForeColor = Color.FromArgb(107, 114, 128);
            Show();
            ApplyResponsiveSize(area);
            ClearSelectorHighlights();
            Activate();
            BringToFront();
            PositionPopup(area);
            subjectBox.Focus();
            subjectBox.SelectAll();

            BeginInvoke(new Action(delegate
            {
                Rectangle currentArea = Screen.FromPoint(Cursor.Position).WorkingArea;
                ApplyResponsiveSize(currentArea);
                RelayoutForCurrentSize();
                PositionPopup(currentArea);
                ClearSelectorHighlights();
            }));
        }

        private void ApplyResponsiveSize(Rectangle area)
        {
            float dpiScale = CurrentDpiScale();
            int screenMargin = ScaleValue(12, dpiScale);
            int availableWidth = Math.Max(1, area.Width - (screenMargin * 2));
            int desiredWidth = ScaleValue(NormalLogicalWidth, dpiScale);
            int responsiveWidth = Math.Min(desiredWidth, availableWidth);
            float logicalWidth = responsiveWidth / dpiScale;
            bool shouldWrap = logicalWidth < WrapThresholdLogicalWidth;
            int responsiveHeight = ScaleValue(
                shouldWrap ? WrappedLogicalHeight : NormalLogicalHeight, dpiScale);

            selectorsWrapped = shouldWrap;
            if (ClientSize.Width != responsiveWidth || ClientSize.Height != responsiveHeight)
                ClientSize = new Size(responsiveWidth, responsiveHeight);
            RelayoutForCurrentSize();
        }

        private float CurrentDpiScale()
        {
            if (IsHandleCreated)
            {
                uint dpi = GetDpiForWindow(Handle);
                if (dpi > 0) return Math.Max(0.5f, dpi / 96f);
            }
            return Math.Max(0.5f, CurrentAutoScaleDimensions.Width / 96f);
        }

        private void ClearSelectorHighlights()
        {
            ClearComboSelection(statusBox);
            ClearComboSelection(timeBox);
            ClearComboSelection(categoryBox);
            ClearComboSelection(audienceBox);
            ClearComboSelection(scenarioBox);
            ClearComboSelection(languageBox);
            ClearComboSelection(versionBox);
        }

        private void PositionPopup(Rectangle area)
        {
            if (hasRememberedLocation)
            {
                Rectangle rememberedBounds = new Rectangle(rememberedLocation, Size);
                foreach (Screen screen in Screen.AllScreens)
                {
                    if (!screen.WorkingArea.IntersectsWith(rememberedBounds)) continue;
                    int x = Math.Max(screen.WorkingArea.Left,
                        Math.Min(rememberedLocation.X, screen.WorkingArea.Right - Width));
                    int y = Math.Max(screen.WorkingArea.Top,
                        Math.Min(rememberedLocation.Y, screen.WorkingArea.Bottom - Height));
                    Location = new Point(x, y);
                    return;
                }
                hasRememberedLocation = false;
            }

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
                feedbackLabel.Text = "已自动修正 Windows 非法字符";
                feedbackLabel.ForeColor = Color.FromArgb(217, 119, 6);
            }
            else
            {
                feedbackLabel.Text = "预览（不含扩展名）";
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
            value = value.Replace('【', ' ').Replace('】', ' ');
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

        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr windowHandle, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr windowHandle);
    }
}
