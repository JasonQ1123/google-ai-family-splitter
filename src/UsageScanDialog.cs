using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 本机 agy 日志只读扫描弹窗（免 CC Switch）。
    /// </summary>
    public class UsageScanDialog : Form
    {
        private readonly float _dpiScale;
        private readonly List<string> _memberNames;
        private readonly int _defaultMemberIndex;

        private Font _fontRegular;
        private Font _fontBold;
        private Font _fontSmall;
        private Font _fontBtn;
        private Font _fontKpiVal;
        private Font _fontGridHeader;

        private RoundedPanel _cardFilter;
        private Label _lblDir;
        private TextBox _txtDir;
        private RoundedButton _btnBrowse;
        private Label _lblRange;
        private DateTimePicker _dtpStart;
        private Label _lblTo;
        private DateTimePicker _dtpEnd;
        private RoundedButton _btnRescan;

        private RoundedPanel _cardSummary;
        private Label _lblSummaryCount;
        private Label _lblSummaryTokens;
        private Label _lblSummaryCostTitle;
        private Label _lblSummaryCostVal;
        private Label _lblTip;

        private RoundedPanel _cardTable;
        private Panel _pnlTableTop;
        private Label _lblTableTitle;
        private RoundedButton _btnSelectAll;
        private RoundedButton _btnSelectNone;
        private DataGridView _dgvSessions;

        private Panel _pnlBottom;
        private Label _lblTargetMember;
        private ComboBox _cmbTargetMember;
        private RoundedButton _btnApply;
        private RoundedButton _btnCopyReport;
        private RoundedButton _btnClose;

        private UsageScanResult _scanResult;
        private List<ConversationUsageSummary> _rows;
        private bool _isScanning;
        private bool _isBindingGrid;
        private int _scanToken;

        public string SelectedBrainDir { get; private set; }
        public int SelectedMemberIndex { get; private set; }
        public decimal SelectedTotalCostUsd { get; private set; }
        public bool ShouldApplyToMember { get; private set; }

        public UsageScanDialog(
            string initialBrainDir,
            DateTime defaultStartDate,
            DateTime defaultEndDate,
            IList<string> memberNames,
            int defaultMemberIndex)
        {
            _dpiScale = UiDpi.GetScaleForControl(this);
            _memberNames = new List<string>();
            if (memberNames != null)
            {
                for (int i = 0; i < memberNames.Count; i++)
                {
                    _memberNames.Add(memberNames[i]);
                }
            }
            if (_memberNames.Count == 0)
            {
                _memberNames.Add("车头");
            }
            _defaultMemberIndex = (defaultMemberIndex >= 0 && defaultMemberIndex < _memberNames.Count) ? defaultMemberIndex : 0;

            string dir = string.IsNullOrWhiteSpace(initialBrainDir)
                ? UsageScanner.GetDefaultBrainDirectory()
                : initialBrainDir.Trim();
            SelectedBrainDir = dir;
            SelectedMemberIndex = _defaultMemberIndex;
            SelectedTotalCostUsd = 0m;
            ShouldApplyToMember = false;
            _rows = new List<ConversationUsageSummary>();

            CreateFonts();
            InitializeUi(dir, defaultStartDate, defaultEndDate);
            TryLoadExeIcon();
            LayoutAll();
        }

        private void TryLoadExeIcon()
        {
            try
            {
                Icon exeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (exeIcon != null)
                {
                    this.Icon = exeIcon;
                }
            }
            catch
            {
                // 忽略异常
            }
        }

        private int S(int px)
        {
            return UiDpi.S(px, _dpiScale);
        }

        private void CreateFonts()
        {
            _fontRegular = new Font("Microsoft YaHei", 9.0f, FontStyle.Regular, GraphicsUnit.Point);
            _fontBold = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            _fontSmall = new Font("Microsoft YaHei", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _fontBtn = new Font("Microsoft YaHei", 9.0f, FontStyle.Bold, GraphicsUnit.Point);
            _fontKpiVal = new Font("Microsoft YaHei", 15.0f, FontStyle.Bold, GraphicsUnit.Point);
            _fontGridHeader = new Font("Microsoft YaHei", 8.8f, FontStyle.Bold, GraphicsUnit.Point);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (_fontRegular != null) _fontRegular.Dispose();
                if (_fontBold != null) _fontBold.Dispose();
                if (_fontSmall != null) _fontSmall.Dispose();
                if (_fontBtn != null) _fontBtn.Dispose();
                if (_fontKpiVal != null) _fontKpiVal.Dispose();
                if (_fontGridHeader != null) _fontGridHeader.Dispose();
            }
            base.Dispose(disposing);
        }

        private RoundedButton MakeButton(string text, Color normalBg, Color hoverBg, Color foreColor, Color borderColor)
        {
            RoundedButton btn = new RoundedButton();
            btn.Text = text;
            btn.CornerRadius = 7;
            btn.NormalBackColor = normalBg;
            btn.HoverBackColor = hoverBg;
            btn.PressedBackColor = hoverBg;
            btn.ForeColor = foreColor;
            btn.BorderColor = borderColor;
            btn.Font = _fontBtn;
            return btn;
        }

        private void InitializeUi(string initialDir, DateTime startDate, DateTime endDate)
        {
            this.Text = "扫描本机 agy 用量（纯本地只读 · 免 CC Switch）";
            this.AutoScaleMode = AutoScaleMode.None;
            this.BackColor = Color.FromArgb(241, 245, 249);
            this.Font = _fontRegular;
            this.StartPosition = FormStartPosition.CenterParent;
            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MinimizeBox = false;
            this.MaximizeBox = true;

            Rectangle work = Screen.FromControl(this).WorkingArea;
            this.Size = new Size(
                Math.Min(S(980), Math.Max(S(720), work.Width - S(80))),
                Math.Min(S(680), Math.Max(S(500), work.Height - S(80))));
            this.MinimumSize = new Size(
                Math.Min(S(760), work.Width - 20),
                Math.Min(S(480), work.Height - 20));

            // 1) 顶部筛选卡片
            _cardFilter = new RoundedPanel();
            _cardFilter.CornerRadius = 10;
            _cardFilter.FillColor = Color.White;
            _cardFilter.BorderColor = Color.FromArgb(220, 227, 238);

            _lblDir = new Label();
            _lblDir.Text = "日志目录:";
            _lblDir.AutoSize = true;
            _lblDir.ForeColor = Color.FromArgb(51, 65, 85);

            _txtDir = new TextBox();
            _txtDir.BorderStyle = BorderStyle.FixedSingle;
            _txtDir.Text = initialDir;

            _btnBrowse = MakeButton("浏览目录", Color.White, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225));
            _btnBrowse.Click += BtnBrowse_Click;

            _lblRange = new Label();
            _lblRange.Text = "统计日期:";
            _lblRange.AutoSize = true;
            _lblRange.ForeColor = Color.FromArgb(51, 65, 85);

            _dtpStart = new DateTimePicker();
            _dtpStart.Format = DateTimePickerFormat.Custom;
            _dtpStart.CustomFormat = "yyyy-MM-dd";
            _dtpStart.Value = startDate.Date;

            _lblTo = new Label();
            _lblTo.Text = "至";
            _lblTo.AutoSize = true;
            _lblTo.ForeColor = Color.FromArgb(100, 116, 139);

            _dtpEnd = new DateTimePicker();
            _dtpEnd.Format = DateTimePickerFormat.Custom;
            _dtpEnd.CustomFormat = "yyyy-MM-dd";
            _dtpEnd.Value = endDate.Date;

            _btnRescan = MakeButton("重新扫描", Color.FromArgb(37, 99, 235), Color.FromArgb(29, 78, 216), Color.White, Color.Transparent);
            _btnRescan.Click += delegate { StartScan(); };

            _cardFilter.Controls.AddRange(new Control[]
            {
                _lblDir, _txtDir, _btnBrowse, _lblRange, _dtpStart, _lblTo, _dtpEnd, _btnRescan
            });

            // 2) 中部汇总卡片
            _cardSummary = new RoundedPanel();
            _cardSummary.CornerRadius = 10;
            _cardSummary.FillColor = Color.White;
            _cardSummary.BorderColor = Color.FromArgb(220, 227, 238);
            _cardSummary.LeftAccentColor = Color.FromArgb(124, 58, 237);

            _lblSummaryCount = new Label();
            _lblSummaryCount.Text = "准备扫描...";
            _lblSummaryCount.Font = _fontBold;
            _lblSummaryCount.ForeColor = Color.FromArgb(30, 58, 138);
            _lblSummaryCount.AutoSize = false;
            _lblSummaryCount.AutoEllipsis = true;

            _lblSummaryTokens = new Label();
            _lblSummaryTokens.Text = "输入 Token: 0  |  缓存读取: 0  |  输出 Token: 0";
            _lblSummaryTokens.Font = _fontRegular;
            _lblSummaryTokens.ForeColor = Color.FromArgb(71, 85, 105);
            _lblSummaryTokens.AutoSize = false;
            _lblSummaryTokens.AutoEllipsis = true;

            _lblTip = new Label();
            _lblTip.Text = "提示：纯离线只读解析 transcript.jsonl，零封号风险；若本机混用多个 Google 账号，可取消勾选非拼车时段的会话，或切换为独立目录。";
            _lblTip.Font = _fontSmall;
            _lblTip.ForeColor = Color.FromArgb(100, 116, 139);
            _lblTip.AutoSize = false;
            _lblTip.AutoEllipsis = true;

            _lblSummaryCostTitle = new Label();
            _lblSummaryCostTitle.Text = "已勾选估算成本 (Cost)";
            _lblSummaryCostTitle.Font = _fontSmall;
            _lblSummaryCostTitle.ForeColor = Color.FromArgb(100, 116, 139);
            _lblSummaryCostTitle.TextAlign = ContentAlignment.MiddleRight;
            _lblSummaryCostTitle.AutoSize = false;

            _lblSummaryCostVal = new Label();
            _lblSummaryCostVal.Text = "$0.00";
            _lblSummaryCostVal.Font = _fontKpiVal;
            _lblSummaryCostVal.ForeColor = Color.FromArgb(124, 58, 237);
            _lblSummaryCostVal.TextAlign = ContentAlignment.MiddleRight;
            _lblSummaryCostVal.AutoSize = false;

            _cardSummary.Controls.AddRange(new Control[]
            {
                _lblSummaryCount, _lblSummaryTokens, _lblTip, _lblSummaryCostTitle, _lblSummaryCostVal
            });

            // 3) 会话明细表格卡片
            _cardTable = new RoundedPanel();
            _cardTable.CornerRadius = 10;
            _cardTable.FillColor = Color.White;
            _cardTable.BorderColor = Color.FromArgb(220, 227, 238);

            _pnlTableTop = new Panel();
            _pnlTableTop.BackColor = Color.White;

            _lblTableTitle = new Label();
            _lblTableTitle.Text = "会话明细（取消勾选即可扣除对应会话消耗）";
            _lblTableTitle.Font = _fontBold;
            _lblTableTitle.ForeColor = Color.FromArgb(30, 58, 138);
            _lblTableTitle.AutoSize = false;
            _lblTableTitle.TextAlign = ContentAlignment.MiddleLeft;

            _btnSelectAll = MakeButton("全选", Color.White, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225));
            _btnSelectAll.Click += delegate { SetAllChecked(true); };

            _btnSelectNone = MakeButton("全不选", Color.White, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225));
            _btnSelectNone.Click += delegate { SetAllChecked(false); };

            _pnlTableTop.Controls.Add(_lblTableTitle);
            _pnlTableTop.Controls.Add(_btnSelectAll);
            _pnlTableTop.Controls.Add(_btnSelectNone);

            _dgvSessions = new DataGridView();
            _dgvSessions.AllowUserToAddRows = false;
            _dgvSessions.AllowUserToDeleteRows = false;
            _dgvSessions.AllowUserToResizeRows = false;
            _dgvSessions.RowHeadersVisible = false;
            _dgvSessions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _dgvSessions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvSessions.BackgroundColor = Color.White;
            _dgvSessions.BorderStyle = BorderStyle.None;
            _dgvSessions.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _dgvSessions.GridColor = Color.FromArgb(238, 242, 246);
            _dgvSessions.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _dgvSessions.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _dgvSessions.ColumnHeadersHeight = Math.Max(S(34), _fontGridHeader.Height + S(12));
            _dgvSessions.RowTemplate.Height = Math.Max(S(28), _fontRegular.Height + S(10));
            _dgvSessions.EnableHeadersVisualStyles = false;
            _dgvSessions.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            _dgvSessions.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            _dgvSessions.ColumnHeadersDefaultCellStyle.Font = _fontGridHeader;
            _dgvSessions.DefaultCellStyle.Font = _fontRegular;
            _dgvSessions.DefaultCellStyle.SelectionBackColor = Color.FromArgb(239, 246, 255);
            _dgvSessions.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 41, 59);
            _dgvSessions.DefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);

            DataGridViewCheckBoxColumn colCheck = new DataGridViewCheckBoxColumn();
            colCheck.Name = "colSelected";
            colCheck.HeaderText = "计入";
            colCheck.FillWeight = 46;
            colCheck.MinimumWidth = S(44);
            colCheck.ReadOnly = false;
            _dgvSessions.Columns.Add(colCheck);

            AddReadOnlyColumn("colLastActive", "最后活跃", 92, DataGridViewContentAlignment.MiddleCenter);
            AddReadOnlyColumn("colShortId", "会话 ID", 78, DataGridViewContentAlignment.MiddleCenter);
            AddReadOnlyColumn("colCalls", "调用", 50, DataGridViewContentAlignment.MiddleRight);
            AddReadOnlyColumn("colModel", "主要模型", 170, DataGridViewContentAlignment.MiddleLeft);
            AddReadOnlyColumn("colInput", "输入 Token", 88, DataGridViewContentAlignment.MiddleRight);
            AddReadOnlyColumn("colCache", "缓存 Token", 94, DataGridViewContentAlignment.MiddleRight);
            AddReadOnlyColumn("colOutput", "输出 Token", 88, DataGridViewContentAlignment.MiddleRight);
            AddReadOnlyColumn("colCost", "估算 Cost ($)", 92, DataGridViewContentAlignment.MiddleRight);

            _dgvSessions.CurrentCellDirtyStateChanged += DgvSessions_CurrentCellDirtyStateChanged;
            _dgvSessions.CellValueChanged += DgvSessions_CellValueChanged;

            _cardTable.Controls.Add(_pnlTableTop);
            _cardTable.Controls.Add(_dgvSessions);

            // 4) 底部操作栏
            _pnlBottom = new Panel();
            _pnlBottom.BackColor = Color.FromArgb(241, 245, 249);

            _lblTargetMember = new Label();
            _lblTargetMember.Text = "填入成员:";
            _lblTargetMember.AutoSize = true;
            _lblTargetMember.ForeColor = Color.FromArgb(51, 65, 85);

            _cmbTargetMember = new ComboBox();
            _cmbTargetMember.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 0; i < _memberNames.Count; i++)
            {
                string tag = i == 0 ? "车头" : "成员" + (i + 1);
                string display = string.IsNullOrWhiteSpace(_memberNames[i]) ? tag : _memberNames[i];
                _cmbTargetMember.Items.Add(string.Format("{0}. {1}", i + 1, display));
            }
            _cmbTargetMember.SelectedIndex = _defaultMemberIndex;

            _btnApply = MakeButton("填入所选成员", Color.FromArgb(37, 99, 235), Color.FromArgb(29, 78, 216), Color.White, Color.Transparent);
            _btnApply.Click += BtnApply_Click;

            _btnCopyReport = MakeButton("复制个人用量发群", Color.FromArgb(5, 150, 105), Color.FromArgb(4, 120, 87), Color.White, Color.Transparent);
            _btnCopyReport.Click += BtnCopyReport_Click;

            _btnClose = MakeButton("关闭", Color.White, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225));
            _btnClose.Click += delegate { this.DialogResult = DialogResult.Cancel; this.Close(); };

            _pnlBottom.Controls.AddRange(new Control[]
            {
                _lblTargetMember, _cmbTargetMember, _btnApply, _btnCopyReport, _btnClose
            });

            this.Controls.Add(_cardFilter);
            this.Controls.Add(_cardSummary);
            this.Controls.Add(_cardTable);
            this.Controls.Add(_pnlBottom);

            this.SizeChanged += delegate { LayoutAll(); };
            this.Shown += delegate { StartScan(); };
        }

        private void AddReadOnlyColumn(string name, string header, int fillWeight, DataGridViewContentAlignment align)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = name;
            col.HeaderText = header;
            col.FillWeight = fillWeight;
            col.ReadOnly = true;
            col.DefaultCellStyle.Alignment = align;
            col.HeaderCell.Style.Alignment = align;
            _dgvSessions.Columns.Add(col);
        }

        private void LayoutAll()
        {
            if (_cardFilter == null || this.ClientSize.Width < 200 || this.ClientSize.Height < 200)
            {
                return;
            }

            int pad = S(14);
            int gap = S(10);
            int w = this.ClientSize.Width - pad * 2;
            int h = this.ClientSize.Height;

            // 1) 顶部筛选卡片
            int inputH = Math.Max(S(26), _txtDir.PreferredHeight);
            int btnH = Math.Max(S(30), _fontBtn.Height + S(10));
            int filterInnerPadX = S(14);
            int filterW = w - filterInnerPadX * 2;

            int row1Y = S(12);
            int lblDirW = _lblDir.GetPreferredSize(Size.Empty).Width;
            int browseW = UiDpi.MeasureButtonWidth(_btnBrowse.Text, _fontBtn, 24, _dpiScale);
            _lblDir.Location = new Point(filterInnerPadX, row1Y + (btnH - _lblDir.PreferredHeight) / 2);
            int dirTextX = filterInnerPadX + lblDirW + S(8);
            int dirTextW = Math.Max(S(160), filterW - lblDirW - S(8) - S(8) - browseW);
            _txtDir.SetBounds(dirTextX, row1Y + (btnH - inputH) / 2, dirTextW, inputH);
            _btnBrowse.SetBounds(dirTextX + dirTextW + S(8), row1Y, browseW, btnH);

            int row2Y = row1Y + btnH + S(8);
            int lblRangeW = _lblRange.GetPreferredSize(Size.Empty).Width;
            int dateW = S(128);
            int lblToW = _lblTo.GetPreferredSize(Size.Empty).Width;
            int rescanW = UiDpi.MeasureButtonWidth(_btnRescan.Text, _fontBtn, 28, _dpiScale);
            _lblRange.Location = new Point(filterInnerPadX, row2Y + (btnH - _lblRange.PreferredHeight) / 2);
            int d1x = filterInnerPadX + lblRangeW + S(8);
            _dtpStart.SetBounds(d1x, row2Y + (btnH - inputH) / 2, dateW, inputH);
            _lblTo.Location = new Point(d1x + dateW + S(8), row2Y + (btnH - _lblTo.PreferredHeight) / 2);
            int d2x = d1x + dateW + S(8) + lblToW + S(8);
            _dtpEnd.SetBounds(d2x, row2Y + (btnH - inputH) / 2, dateW, inputH);
            _btnRescan.SetBounds(d2x + dateW + S(12), row2Y, rescanW, btnH);

            int filterH = row2Y + btnH + S(12);
            _cardFilter.SetBounds(pad, pad, w, filterH);

            // 2) 汇总卡片
            int sumY = _cardFilter.Bottom + gap;
            int sumH = S(84);
            _cardSummary.SetBounds(pad, sumY, w, sumH);

            int costBoxW = S(190);
            int leftW = Math.Max(S(200), w - costBoxW - S(36));
            _lblSummaryCount.SetBounds(S(18), S(12), leftW, _fontBold.Height + S(4));
            _lblSummaryTokens.SetBounds(S(18), _lblSummaryCount.Bottom + S(3), leftW, _fontRegular.Height + S(4));
            _lblTip.SetBounds(S(18), _lblSummaryTokens.Bottom + S(4), leftW, _fontSmall.Height + S(6));

            _lblSummaryCostTitle.SetBounds(w - costBoxW - S(16), S(16), costBoxW, _fontSmall.Height + S(4));
            _lblSummaryCostVal.SetBounds(w - costBoxW - S(16), _lblSummaryCostTitle.Bottom + S(2), costBoxW, _fontKpiVal.Height + S(6));

            // 4) 底部操作栏
            int botBtnH = Math.Max(S(34), _fontBtn.Height + S(12));
            int botH = botBtnH + S(12);
            int botY = h - pad - botH;
            _pnlBottom.SetBounds(pad, botY, w, botH);

            int lblTargetW = _lblTargetMember.GetPreferredSize(Size.Empty).Width;
            int cmbW = S(150);
            int applyW = UiDpi.MeasureButtonWidth(_btnApply.Text, _fontBtn, 26, _dpiScale);
            int copyW = UiDpi.MeasureButtonWidth(_btnCopyReport.Text, _fontBtn, 26, _dpiScale);
            int closeW = UiDpi.MeasureButtonWidth(_btnClose.Text, _fontBtn, 24, _dpiScale);

            int bx = 0;
            int by = (botH - botBtnH) / 2;
            _lblTargetMember.Location = new Point(bx, by + (botBtnH - _lblTargetMember.PreferredHeight) / 2);
            bx += lblTargetW + S(6);
            int cmbH = Math.Max(S(26), _cmbTargetMember.PreferredHeight);
            _cmbTargetMember.SetBounds(bx, by + (botBtnH - cmbH) / 2, cmbW, cmbH);
            bx += cmbW + S(10);
            _btnApply.SetBounds(bx, by, applyW, botBtnH);
            bx += applyW + S(10);
            _btnCopyReport.SetBounds(bx, by, copyW, botBtnH);
            _btnClose.SetBounds(w - closeW, by, closeW, botBtnH);

            // 3) 会话表格卡片
            int tblY = _cardSummary.Bottom + gap;
            int tblH = Math.Max(S(180), botY - gap - tblY);
            _cardTable.SetBounds(pad, tblY, w, tblH);

            int tblPad = S(12);
            int tblTopH = Math.Max(S(30), _fontBtn.Height + S(8));
            _pnlTableTop.SetBounds(tblPad, S(8), w - tblPad * 2, tblTopH);
            int selNoneW = UiDpi.MeasureButtonWidth(_btnSelectNone.Text, _fontBtn, 20, _dpiScale);
            int selAllW = UiDpi.MeasureButtonWidth(_btnSelectAll.Text, _fontBtn, 20, _dpiScale);
            _btnSelectNone.SetBounds(_pnlTableTop.Width - selNoneW, 0, selNoneW, tblTopH - S(2));
            _btnSelectAll.SetBounds(_btnSelectNone.Left - S(8) - selAllW, 0, selAllW, tblTopH - S(2));
            _lblTableTitle.SetBounds(0, 0, Math.Max(S(120), _btnSelectAll.Left - S(10)), tblTopH);

            _dgvSessions.SetBounds(
                tblPad,
                _pnlTableTop.Bottom + S(6),
                w - tblPad * 2,
                Math.Max(S(80), tblH - _pnlTableTop.Bottom - S(14)));
        }

        private void BtnBrowse_Click(object sender, EventArgs e)
        {
            using (FolderBrowserDialog fbd = new FolderBrowserDialog())
            {
                fbd.Description = "请选择 Antigravity 日志目录（通常为 ...\\.gemini\\antigravity\\brain）";
                string cur = _txtDir.Text.Trim();
                if (!string.IsNullOrEmpty(cur) && System.IO.Directory.Exists(cur))
                {
                    fbd.SelectedPath = cur;
                }
                if (fbd.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(fbd.SelectedPath))
                {
                    _txtDir.Text = fbd.SelectedPath;
                    StartScan();
                }
            }
        }

        private void StartScan()
        {
            string dir = _txtDir.Text.Trim();
            DateTime start = _dtpStart.Value.Date;
            DateTime end = _dtpEnd.Value.Date;
            if (end < start)
            {
                DateTime tmp = start;
                start = end;
                end = tmp;
            }

            SelectedBrainDir = dir;
            _isScanning = true;
            int myToken = ++_scanToken;

            _btnRescan.Enabled = false;
            _btnBrowse.Enabled = false;
            _btnApply.Enabled = false;
            _lblSummaryCount.Text = "正在只读扫描本机日志，请稍候...";
            _lblSummaryTokens.Text = "目录：" + dir;
            _lblSummaryCostVal.Text = "...";

            ThreadPool.QueueUserWorkItem(delegate
            {
                UsageScanResult res = UsageScanner.ScanDirectory(dir, start, end);
                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    return;
                }
                try
                {
                    this.BeginInvoke(new Action(delegate
                    {
                        if (myToken != _scanToken || this.IsDisposed)
                        {
                            return;
                        }
                        ApplyScanResult(res);
                    }));
                }
                catch
                {
                    // 忽略窗口关闭时的异步回调异常
                }
            });
        }

        private void ApplyScanResult(UsageScanResult res)
        {
            _scanResult = res;
            _isScanning = false;
            _btnRescan.Enabled = true;
            _btnBrowse.Enabled = true;
            _btnApply.Enabled = true;

            _rows = new List<ConversationUsageSummary>();
            if (res != null && res.Conversations != null)
            {
                for (int i = 0; i < res.Conversations.Count; i++)
                {
                    _rows.Add(res.Conversations[i]);
                }
            }

            _isBindingGrid = true;
            try
            {
                _dgvSessions.Rows.Clear();
                for (int i = 0; i < _rows.Count; i++)
                {
                    ConversationUsageSummary c = _rows[i];
                    int rowIdx = _dgvSessions.Rows.Add(
                        c.Selected,
                        c.LastUsedLocal.ToString("MM-dd HH:mm"),
                        c.ShortId,
                        c.RequestCount,
                        c.PrimaryModel,
                        c.InputTokens.ToString("N0"),
                        c.CacheReadTokens.ToString("N0"),
                        c.OutputTokens.ToString("N0"),
                        string.Format("${0:F4}", c.EstimatedCostUsd));
                    _dgvSessions.Rows[rowIdx].Height = _dgvSessions.RowTemplate.Height;
                    _dgvSessions.Rows[rowIdx].Tag = c;
                }
                _dgvSessions.ClearSelection();
            }
            finally
            {
                _isBindingGrid = false;
            }

            RefreshSelectionSummary();
        }

        private void DgvSessions_CurrentCellDirtyStateChanged(object sender, EventArgs e)
        {
            if (_dgvSessions.IsCurrentCellDirty)
            {
                _dgvSessions.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        }

        private void DgvSessions_CellValueChanged(object sender, DataGridViewCellEventArgs e)
        {
            if (_isBindingGrid || e.RowIndex < 0 || e.ColumnIndex != 0)
            {
                return;
            }

            DataGridViewRow row = _dgvSessions.Rows[e.RowIndex];
            ConversationUsageSummary c = row.Tag as ConversationUsageSummary;
            if (c != null)
            {
                object val = row.Cells[0].Value;
                c.Selected = (val is bool) && (bool)val;
            }
            RefreshSelectionSummary();
        }

        private void SetAllChecked(bool isChecked)
        {
            _isBindingGrid = true;
            try
            {
                for (int i = 0; i < _dgvSessions.Rows.Count; i++)
                {
                    DataGridViewRow row = _dgvSessions.Rows[i];
                    row.Cells[0].Value = isChecked;
                    ConversationUsageSummary c = row.Tag as ConversationUsageSummary;
                    if (c != null)
                    {
                        c.Selected = isChecked;
                    }
                }
            }
            finally
            {
                _isBindingGrid = false;
            }
            RefreshSelectionSummary();
        }

        private List<ConversationUsageSummary> GetSelectedConversations()
        {
            List<ConversationUsageSummary> list = new List<ConversationUsageSummary>();
            for (int i = 0; i < _rows.Count; i++)
            {
                if (_rows[i].Selected)
                {
                    list.Add(_rows[i]);
                }
            }
            return list;
        }

        private void RefreshSelectionSummary()
        {
            int totalFiles = _scanResult != null ? _scanResult.ScannedFileCount : 0;
            int totalConvs = _rows.Count;
            int selectedConvs = 0;
            long sumIn = 0;
            long sumCache = 0;
            long sumOut = 0;
            decimal sumCost = 0m;

            for (int i = 0; i < _rows.Count; i++)
            {
                ConversationUsageSummary c = _rows[i];
                if (!c.Selected)
                {
                    continue;
                }
                selectedConvs++;
                sumIn += c.InputTokens;
                sumCache += c.CacheReadTokens;
                sumOut += c.OutputTokens;
                sumCost += c.EstimatedCostUsd;
            }

            decimal roundedCost = Math.Round(sumCost, 2, MidpointRounding.AwayFromZero);
            SelectedTotalCostUsd = roundedCost;

            if (string.IsNullOrWhiteSpace(SelectedBrainDir) || !System.IO.Directory.Exists(SelectedBrainDir))
            {
                _lblSummaryCount.Text = "未找到日志目录，请点击右上角「浏览目录」手动选择。";
                _lblSummaryTokens.Text = "默认路径：" + UsageScanner.GetDefaultBrainDirectory();
                _lblSummaryCostVal.Text = "$0.00";
                return;
            }

            string skipNote = (_scanResult != null && _scanResult.SkippedLineCount > 0)
                ? string.Format("（已跳过 {0} 条损坏行）", _scanResult.SkippedLineCount)
                : "";
            _lblSummaryCount.Text = string.Format(
                "已勾选 {0} / {1} 个会话（共扫描 {2} 个日志文件）{3}",
                selectedConvs, totalConvs, totalFiles, skipNote);
            _lblSummaryTokens.Text = string.Format(
                "输入 Token: {0:N0}  |  缓存读取: {1:N0}  |  输出 Token: {2:N0}",
                sumIn, sumCache, sumOut);
            _lblSummaryCostVal.Text = string.Format("${0:F2}", roundedCost);
        }

        private void BtnApply_Click(object sender, EventArgs e)
        {
            if (_isScanning)
            {
                return;
            }
            SelectedBrainDir = _txtDir.Text.Trim();
            SelectedMemberIndex = _cmbTargetMember.SelectedIndex >= 0 ? _cmbTargetMember.SelectedIndex : 0;
            ShouldApplyToMember = true;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void BtnCopyReport_Click(object sender, EventArgs e)
        {
            if (_isScanning)
            {
                return;
            }
            int idx = _cmbTargetMember.SelectedIndex >= 0 ? _cmbTargetMember.SelectedIndex : 0;
            string memberName = (idx >= 0 && idx < _memberNames.Count) ? _memberNames[idx] : "成员";
            List<ConversationUsageSummary> selected = GetSelectedConversations();
            string report = UsageScanner.BuildPersonalUsageReport(memberName, _dtpStart.Value.Date, _dtpEnd.Value.Date, selected);
            TryCopyTextSafe(report);
        }

        private void TryCopyTextSafe(string text)
        {
            Exception lastErr = null;
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    Clipboard.SetText(text);
                    MessageBox.Show(this, "个人 agy 用量对账单已复制到剪贴板，可直接发到微信或 QQ 群。", "复制成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                catch (Exception ex)
                {
                    lastErr = ex;
                    Thread.Sleep(50);
                }
            }
            MessageBox.Show(this, "复制失败，剪贴板可能被其他程序占用：" + (lastErr != null ? lastErr.Message : "未知错误"), "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
