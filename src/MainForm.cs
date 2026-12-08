using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 主界面窗口：顶部渐变横幅 + 胶囊导航 + 现代圆角卡片式分账计算器与规则文档。
    /// </summary>
    public class MainForm : Form
    {
        // 顶部导航与页面容器
        private HeaderBannerPanel _headerBanner;
        private RoundedButton _btnNavCalc;
        private RoundedButton _btnNavDocs;
        private Panel _contentHost;
        private Panel _pageCalc;
        private Panel _pageDocs;

        // 参数卡片控件
        private RadioButton _rbUltra5x;
        private RadioButton _rbUltra20x;
        private ComboBox _cmbMemberCount;
        private DateTimePicker _dtpPaymentDate;
        private RoundedButton _btnFetchRate;
        private TextBox _txtExchangeRate;
        private Label _lblRateStatus;

        private CheckBox _chkActualTotalCny;
        private TextBox _txtActualTotalCny;
        private CheckBox _chkWaiveLeaderFee;
        private CheckBox _chkLeaderSubsidy;
        private TextBox _txtLeaderSubsidy;

        // 成员输入区（固定 6 组，按人数动态显隐）
        private Panel[] _memberRows;
        private Label[] _memberRoleLabels;
        private TextBox[] _memberNameBoxes;
        private TextBox[] _memberCostBoxes;

        // 3 张实时 KPI 卡片
        private Panel _pnlKpiRow;
        private RoundedPanel _kpiTotalCard;
        private Label _lblKpiTotalVal;
        private Label _lblKpiTotalSub;
        private RoundedPanel _kpiFixedCard;
        private Label _lblKpiFixedVal;
        private Label _lblKpiFixedSub;
        private RoundedPanel _kpiFloatCard;
        private Label _lblKpiFloatVal;
        private Label _lblKpiFloatSub;

        // 动态提示条 & 结果表格
        private Panel _spacerNotice;
        private RoundedPanel _pnlNotice;
        private Label _lblNoticeText;
        private DataGridView _dgvResults;

        // 底部按钮
        private RoundedButton _btnCopyBill;
        private RoundedButton _btnExportPng;
        private RoundedButton _btnExportCsv;
        private RoundedButton _btnCalc;
        private RoundedButton _btnClearCosts;
        private RoundedButton _btnResetConfig;

        // 说明页控件（可滚动彩色章节卡片）
        private FlowLayoutPanel _pnlDocsScroll;
        private RoundedButton _btnOpenOfficialDoc;
        private RoundedButton _btnCopyGuide;
        private List<DocCardLayoutInfo> _docCards;
        private bool _isLayingOutDocs;

        // 运行时状态
        private string _rateSourceNote;
        private CalculationResult _lastResult;
        private bool _isInitializing;

        private class DocCardLayoutInfo
        {
            public RoundedPanel Card;
            public Label TitleLabel;
            public Panel HighlightBox;
            public Label HighlightLabel;
            public Label BodyLabel;
            public LinkLabel ExtraLink;
        }

        public MainForm()
        {
            _isInitializing = true;
            _rateSourceNote = "默认汇率";
            _docCards = new List<DocCardLayoutInfo>();

            InitializeComponent();
            TryLoadExeIcon();
            LoadFromConfig();

            _isInitializing = false;
            PerformCalculation(false);
            SwitchTab(true);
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

        private void InitializeComponent()
        {
            this.Text = "Google AI Ultra 家庭组拼车分账计算器";
            this.Size = new Size(1100, 880);
            this.MinimumSize = new Size(980, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Regular);
            this.BackColor = Color.FromArgb(241, 245, 249);

            // 1. 顶部渐变横幅 + 右侧胶囊导航
            _headerBanner = new HeaderBannerPanel();
            _headerBanner.Dock = DockStyle.Top;
            _headerBanner.Height = 64;

            _btnNavCalc = new RoundedButton();
            _btnNavCalc.Text = "分账计算器";
            _btnNavCalc.Size = new Size(116, 34);
            _btnNavCalc.CornerRadius = 17;
            _btnNavCalc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnNavCalc.Location = new Point(_headerBanner.Width - 294, 15);
            _btnNavCalc.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);
            _btnNavCalc.Click += delegate { SwitchTab(true); };

            _btnNavDocs = new RoundedButton();
            _btnNavDocs.Text = "规则说明与注意事项";
            _btnNavDocs.Size = new Size(156, 34);
            _btnNavDocs.CornerRadius = 17;
            _btnNavDocs.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnNavDocs.Location = new Point(_headerBanner.Width - 170, 15);
            _btnNavDocs.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Regular);
            _btnNavDocs.Click += delegate { SwitchTab(false); };

            _headerBanner.Controls.Add(_btnNavCalc);
            _headerBanner.Controls.Add(_btnNavDocs);

            // 2. 主内容区
            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Color.FromArgb(241, 245, 249);

            _pageCalc = new Panel();
            _pageCalc.Dock = DockStyle.Fill;
            _pageCalc.BackColor = Color.FromArgb(241, 245, 249);
            _pageCalc.Padding = new Padding(16, 12, 16, 10);

            _pageDocs = new Panel();
            _pageDocs.Dock = DockStyle.Fill;
            _pageDocs.BackColor = Color.FromArgb(241, 245, 249);
            _pageDocs.Padding = new Padding(16, 12, 16, 12);
            _pageDocs.Visible = false;

            _contentHost.Controls.Add(_pageCalc);
            _contentHost.Controls.Add(_pageDocs);

            this.Controls.Add(_contentHost);
            this.Controls.Add(_headerBanner);

            BuildCalculatorPage();
            BuildDocsPage();

            this.FormClosing += MainForm_FormClosing;
        }

        private void SwitchTab(bool toCalc)
        {
            _pageCalc.Visible = toCalc;
            _pageDocs.Visible = !toCalc;

            if (toCalc)
            {
                _btnNavCalc.NormalBackColor = Color.White;
                _btnNavCalc.HoverBackColor = Color.FromArgb(241, 245, 249);
                _btnNavCalc.PressedBackColor = Color.FromArgb(226, 232, 240);
                _btnNavCalc.ForeColor = Color.FromArgb(30, 58, 138);
                _btnNavCalc.BorderColor = Color.Transparent;
                _btnNavCalc.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);

                _btnNavDocs.NormalBackColor = Color.FromArgb(30, 64, 175);
                _btnNavDocs.HoverBackColor = Color.FromArgb(29, 78, 216);
                _btnNavDocs.PressedBackColor = Color.FromArgb(30, 58, 138);
                _btnNavDocs.ForeColor = Color.FromArgb(219, 234, 254);
                _btnNavDocs.BorderColor = Color.FromArgb(96, 165, 250);
                _btnNavDocs.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Regular);
            }
            else
            {
                _btnNavDocs.NormalBackColor = Color.White;
                _btnNavDocs.HoverBackColor = Color.FromArgb(241, 245, 249);
                _btnNavDocs.PressedBackColor = Color.FromArgb(226, 232, 240);
                _btnNavDocs.ForeColor = Color.FromArgb(30, 58, 138);
                _btnNavDocs.BorderColor = Color.Transparent;
                _btnNavDocs.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);

                _btnNavCalc.NormalBackColor = Color.FromArgb(30, 64, 175);
                _btnNavCalc.HoverBackColor = Color.FromArgb(29, 78, 216);
                _btnNavCalc.PressedBackColor = Color.FromArgb(30, 58, 138);
                _btnNavCalc.ForeColor = Color.FromArgb(219, 234, 254);
                _btnNavCalc.BorderColor = Color.FromArgb(96, 165, 250);
                _btnNavCalc.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Regular);

                LayoutDocsCards();
            }

            _btnNavCalc.Invalidate();
            _btnNavDocs.Invalidate();
        }

        private void BuildCalculatorPage()
        {
            // 1) 参数卡片
            RoundedPanel cardParams = new RoundedPanel();
            cardParams.Dock = DockStyle.Top;
            cardParams.Height = 132;
            cardParams.CornerRadius = 10;
            cardParams.FillColor = Color.White;
            cardParams.BorderColor = Color.FromArgb(220, 227, 238);

            Label lblParamTitle = new Label();
            lblParamTitle.Text = "订阅档位、付款日汇率与可选条款";
            lblParamTitle.AutoSize = true;
            lblParamTitle.Location = new Point(16, 10);
            lblParamTitle.ForeColor = Color.FromArgb(30, 58, 138);
            lblParamTitle.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);

            Label lblTier = new Label();
            lblTier.Text = "订阅档位：";
            lblTier.AutoSize = true;
            lblTier.Location = new Point(16, 40);
            lblTier.ForeColor = Color.FromArgb(51, 65, 85);

            _rbUltra5x = new RadioButton();
            _rbUltra5x.Text = "Ultra 5x ($99.99/月)";
            _rbUltra5x.AutoSize = true;
            _rbUltra5x.Location = new Point(92, 38);
            _rbUltra5x.Checked = true;
            _rbUltra5x.CheckedChanged += OnInputChanged;

            _rbUltra20x = new RadioButton();
            _rbUltra20x.Text = "Ultra 20x ($199.99/月)";
            _rbUltra20x.AutoSize = true;
            _rbUltra20x.Location = new Point(252, 38);
            _rbUltra20x.CheckedChanged += OnInputChanged;

            Label lblCount = new Label();
            lblCount.Text = "拼车人数：";
            lblCount.AutoSize = true;
            lblCount.Location = new Point(428, 40);
            lblCount.ForeColor = Color.FromArgb(51, 65, 85);

            _cmbMemberCount = new ComboBox();
            _cmbMemberCount.DropDownStyle = ComboBoxStyle.DropDownList;
            _cmbMemberCount.Width = 72;
            _cmbMemberCount.Location = new Point(502, 36);
            for (int i = 1; i <= 6; i++)
            {
                _cmbMemberCount.Items.Add(i.ToString() + " 人");
            }
            _cmbMemberCount.SelectedIndex = 5;
            _cmbMemberCount.SelectedIndexChanged += OnMemberCountChanged;

            Label lblDate = new Label();
            lblDate.Text = "付款日期：";
            lblDate.AutoSize = true;
            lblDate.Location = new Point(592, 40);
            lblDate.ForeColor = Color.FromArgb(51, 65, 85);

            _dtpPaymentDate = new DateTimePicker();
            _dtpPaymentDate.Format = DateTimePickerFormat.Custom;
            _dtpPaymentDate.CustomFormat = "yyyy-MM-dd";
            _dtpPaymentDate.Width = 112;
            _dtpPaymentDate.Location = new Point(666, 36);
            _dtpPaymentDate.ValueChanged += OnInputChanged;

            _btnFetchRate = new RoundedButton();
            _btnFetchRate.Text = "查询当日汇率";
            _btnFetchRate.Size = new Size(106, 28);
            _btnFetchRate.Location = new Point(788, 35);
            _btnFetchRate.CornerRadius = 6;
            _btnFetchRate.NormalBackColor = Color.FromArgb(37, 99, 235);
            _btnFetchRate.HoverBackColor = Color.FromArgb(29, 78, 216);
            _btnFetchRate.PressedBackColor = Color.FromArgb(30, 64, 175);
            _btnFetchRate.Font = new Font("Microsoft YaHei", 9f, FontStyle.Bold);
            _btnFetchRate.Click += BtnFetchRate_Click;

            Label lblRate = new Label();
            lblRate.Text = "汇率：";
            lblRate.AutoSize = true;
            lblRate.Location = new Point(904, 40);
            lblRate.ForeColor = Color.FromArgb(51, 65, 85);

            _txtExchangeRate = new TextBox();
            _txtExchangeRate.Width = 74;
            _txtExchangeRate.Location = new Point(948, 37);
            _txtExchangeRate.Text = "7.2500";
            _txtExchangeRate.BorderStyle = BorderStyle.FixedSingle;
            _txtExchangeRate.TextChanged += OnManualRateChanged;

            _chkActualTotalCny = new CheckBox();
            _chkActualTotalCny.Text = "按实付人民币总价结算 (¥)：";
            _chkActualTotalCny.AutoSize = true;
            _chkActualTotalCny.Location = new Point(16, 74);
            _chkActualTotalCny.ForeColor = Color.FromArgb(51, 65, 85);
            _chkActualTotalCny.CheckedChanged += OnActualTotalToggle;

            _txtActualTotalCny = new TextBox();
            _txtActualTotalCny.Width = 88;
            _txtActualTotalCny.Location = new Point(216, 72);
            _txtActualTotalCny.Text = "720.00";
            _txtActualTotalCny.Enabled = false;
            _txtActualTotalCny.BorderStyle = BorderStyle.FixedSingle;
            _txtActualTotalCny.TextChanged += OnInputChanged;

            _chkWaiveLeaderFee = new CheckBox();
            _chkWaiveLeaderFee.Text = "车头免除固定底费";
            _chkWaiveLeaderFee.AutoSize = true;
            _chkWaiveLeaderFee.Location = new Point(326, 74);
            _chkWaiveLeaderFee.ForeColor = Color.FromArgb(51, 65, 85);
            _chkWaiveLeaderFee.CheckedChanged += OnInputChanged;

            _chkLeaderSubsidy = new CheckBox();
            _chkLeaderSubsidy.Text = "成员补贴车头 (元/人)：";
            _chkLeaderSubsidy.AutoSize = true;
            _chkLeaderSubsidy.Location = new Point(484, 74);
            _chkLeaderSubsidy.ForeColor = Color.FromArgb(51, 65, 85);
            _chkLeaderSubsidy.CheckedChanged += OnSubsidyToggle;

            _txtLeaderSubsidy = new TextBox();
            _txtLeaderSubsidy.Width = 62;
            _txtLeaderSubsidy.Location = new Point(656, 72);
            _txtLeaderSubsidy.Text = "5.00";
            _txtLeaderSubsidy.Enabled = false;
            _txtLeaderSubsidy.BorderStyle = BorderStyle.FixedSingle;
            _txtLeaderSubsidy.TextChanged += OnInputChanged;

            _lblRateStatus = new Label();
            _lblRateStatus.Text = "汇率来源：默认汇率（可点击“查询当日汇率”自动拉取）";
            _lblRateStatus.AutoSize = true;
            _lblRateStatus.ForeColor = Color.FromArgb(100, 116, 139);
            _lblRateStatus.Font = new Font("Microsoft YaHei", 8.8f, FontStyle.Regular);
            _lblRateStatus.Location = new Point(16, 104);

            cardParams.Controls.AddRange(new Control[]
            {
                lblParamTitle,
                lblTier, _rbUltra5x, _rbUltra20x,
                lblCount, _cmbMemberCount,
                lblDate, _dtpPaymentDate, _btnFetchRate, lblRate, _txtExchangeRate,
                _chkActualTotalCny, _txtActualTotalCny,
                _chkWaiveLeaderFee, _chkLeaderSubsidy, _txtLeaderSubsidy,
                _lblRateStatus
            });

            // 2) 成员输入卡片
            RoundedPanel cardMembers = new RoundedPanel();
            cardMembers.Dock = DockStyle.Top;
            cardMembers.Height = 148;
            cardMembers.CornerRadius = 10;
            cardMembers.FillColor = Color.White;
            cardMembers.BorderColor = Color.FromArgb(220, 227, 238);

            Label lblMembersTitle = new Label();
            lblMembersTitle.Text = "成员列表与 CC Switch agy 估算成本（美元 USD）";
            lblMembersTitle.AutoSize = true;
            lblMembersTitle.Location = new Point(16, 10);
            lblMembersTitle.ForeColor = Color.FromArgb(30, 58, 138);
            lblMembersTitle.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);
            cardMembers.Controls.Add(lblMembersTitle);

            _memberRows = new Panel[6];
            _memberRoleLabels = new Label[6];
            _memberNameBoxes = new TextBox[6];
            _memberCostBoxes = new TextBox[6];

            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int x = col == 0 ? 16 : 532;
                int y = 36 + row * 35;

                Panel p = new Panel();
                p.Location = new Point(x, y);
                p.Size = new Size(498, 30);
                p.BackColor = Color.White;

                Label lblRole = new Label();
                lblRole.Text = i == 0 ? "1·车头" : string.Format("{0}·成员", i + 1);
                lblRole.Size = new Size(62, 24);
                lblRole.Location = new Point(0, 3);
                lblRole.TextAlign = ContentAlignment.MiddleCenter;
                lblRole.BackColor = i == 0 ? Color.FromArgb(219, 234, 254) : Color.FromArgb(241, 245, 249);
                lblRole.ForeColor = i == 0 ? Color.FromArgb(29, 78, 216) : Color.FromArgb(71, 85, 105);
                lblRole.Font = new Font("Microsoft YaHei", 8.8f, i == 0 ? FontStyle.Bold : FontStyle.Regular);

                TextBox txtName = new TextBox();
                txtName.Size = new Size(162, 24);
                txtName.Location = new Point(70, 3);
                txtName.BorderStyle = BorderStyle.FixedSingle;
                txtName.Text = i == 0 ? "车头" : string.Format("成员{0}", i + 1);
                txtName.TextChanged += OnInputChanged;

                Label lblCost = new Label();
                lblCost.Text = "agy Cost ($):";
                lblCost.AutoSize = true;
                lblCost.Location = new Point(246, 6);
                lblCost.ForeColor = Color.FromArgb(100, 116, 139);

                TextBox txtCost = new TextBox();
                txtCost.Size = new Size(134, 24);
                txtCost.Location = new Point(348, 3);
                txtCost.BorderStyle = BorderStyle.FixedSingle;
                txtCost.Text = "0.00";
                txtCost.TextAlign = HorizontalAlignment.Right;
                txtCost.TextChanged += OnInputChanged;

                p.Controls.Add(lblRole);
                p.Controls.Add(txtName);
                p.Controls.Add(lblCost);
                p.Controls.Add(txtCost);

                _memberRows[i] = p;
                _memberRoleLabels[i] = lblRole;
                _memberNameBoxes[i] = txtName;
                _memberCostBoxes[i] = txtCost;
                cardMembers.Controls.Add(p);
            }

            // 3) 三张实时 KPI 卡片行
            _pnlKpiRow = new Panel();
            _pnlKpiRow.Dock = DockStyle.Top;
            _pnlKpiRow.Height = 84;
            _pnlKpiRow.BackColor = Color.FromArgb(241, 245, 249);

            _kpiTotalCard = CreateKpiCard(Color.FromArgb(37, 99, 235), "本月账单总计", out _lblKpiTotalVal, out _lblKpiTotalSub);
            _kpiFixedCard = CreateKpiCard(Color.FromArgb(5, 150, 105), "固定底费池（网页端 + 网盘）", out _lblKpiFixedVal, out _lblKpiFixedSub);
            _kpiFloatCard = CreateKpiCard(Color.FromArgb(124, 58, 237), "agy 算力浮动池（CC Switch）", out _lblKpiFloatVal, out _lblKpiFloatSub);

            _pnlKpiRow.Controls.Add(_kpiTotalCard);
            _pnlKpiRow.Controls.Add(_kpiFixedCard);
            _pnlKpiRow.Controls.Add(_kpiFloatCard);
            _pnlKpiRow.SizeChanged += delegate { LayoutKpiCards(); };

            // 4) 条件提示条（仅 0 用量均摊或错误时显示）
            _spacerNotice = CreateSpacer(8);
            _spacerNotice.Visible = false;

            _pnlNotice = new RoundedPanel();
            _pnlNotice.Dock = DockStyle.Top;
            _pnlNotice.Height = 34;
            _pnlNotice.CornerRadius = 8;
            _pnlNotice.FillColor = Color.FromArgb(255, 251, 235);
            _pnlNotice.BorderColor = Color.FromArgb(252, 211, 77);
            _pnlNotice.Visible = false;

            _lblNoticeText = new Label();
            _lblNoticeText.Dock = DockStyle.Fill;
            _lblNoticeText.Padding = new Padding(12, 0, 12, 0);
            _lblNoticeText.TextAlign = ContentAlignment.MiddleLeft;
            _lblNoticeText.ForeColor = Color.FromArgb(146, 64, 14);
            _lblNoticeText.Font = new Font("Microsoft YaHei", 9f, FontStyle.Bold);
            _pnlNotice.Controls.Add(_lblNoticeText);

            // 5) 底部按钮栏
            Panel pnlActions = new Panel();
            pnlActions.Dock = DockStyle.Bottom;
            pnlActions.Height = 54;
            pnlActions.BackColor = Color.FromArgb(241, 245, 249);

            _btnCopyBill = CreateModernActionButton("一键复制群账单", 0, Color.FromArgb(37, 99, 235), Color.FromArgb(29, 78, 216), Color.White, Color.Transparent, 148);
            _btnCopyBill.Click += BtnCopyBill_Click;

            _btnExportPng = CreateModernActionButton("生成 PNG 账单图", 158, Color.FromArgb(5, 150, 105), Color.FromArgb(4, 120, 87), Color.White, Color.Transparent, 152);
            _btnExportPng.Click += BtnExportPng_Click;

            _btnExportCsv = CreateModernActionButton("导出 CSV (Excel)", 320, Color.FromArgb(124, 58, 237), Color.FromArgb(109, 40, 217), Color.White, Color.Transparent, 148);
            _btnExportCsv.Click += BtnExportCsv_Click;

            _btnCalc = CreateModernActionButton("立即计算", 494, Color.White, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225), 96);
            _btnCalc.Click += delegate { PerformCalculation(true); };

            _btnClearCosts = CreateModernActionButton("清空花费", 600, Color.White, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225), 96);
            _btnClearCosts.Click += BtnClearCosts_Click;

            _btnResetConfig = CreateModernActionButton("重置默认设置", 706, Color.White, Color.FromArgb(254, 242, 242), Color.FromArgb(185, 28, 28), Color.FromArgb(252, 165, 165), 118);
            _btnResetConfig.Click += BtnResetConfig_Click;

            pnlActions.Controls.AddRange(new Control[]
            {
                _btnCopyBill, _btnExportPng, _btnExportCsv, _btnCalc, _btnClearCosts, _btnResetConfig
            });

            // 6) 结果表格圆角容器
            RoundedPanel cardTable = new RoundedPanel();
            cardTable.Dock = DockStyle.Fill;
            cardTable.CornerRadius = 10;
            cardTable.FillColor = Color.White;
            cardTable.BorderColor = Color.FromArgb(220, 227, 238);
            cardTable.Padding = new Padding(10, 8, 10, 8);

            _dgvResults = new DataGridView();
            _dgvResults.Dock = DockStyle.Fill;
            _dgvResults.ReadOnly = true;
            _dgvResults.AllowUserToAddRows = false;
            _dgvResults.AllowUserToDeleteRows = false;
            _dgvResults.AllowUserToResizeRows = false;
            _dgvResults.RowHeadersVisible = false;
            _dgvResults.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _dgvResults.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvResults.BackgroundColor = Color.White;
            _dgvResults.BorderStyle = BorderStyle.None;
            _dgvResults.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _dgvResults.GridColor = Color.FromArgb(238, 242, 246);
            _dgvResults.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            _dgvResults.ColumnHeadersHeight = 34;
            _dgvResults.RowTemplate.Height = 30;
            _dgvResults.EnableHeadersVisualStyles = false;
            _dgvResults.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            _dgvResults.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            _dgvResults.ColumnHeadersDefaultCellStyle.Font = new Font("Microsoft YaHei", 9.2f, FontStyle.Bold);
            _dgvResults.DefaultCellStyle.SelectionBackColor = Color.FromArgb(239, 246, 255);
            _dgvResults.DefaultCellStyle.SelectionForeColor = Color.FromArgb(30, 41, 59);
            _dgvResults.DefaultCellStyle.ForeColor = Color.FromArgb(30, 41, 59);

            AddGridColumn("colName", "成员", 120, DataGridViewContentAlignment.MiddleLeft);
            AddGridColumn("colRole", "角色", 65, DataGridViewContentAlignment.MiddleCenter);
            AddGridColumn("colAgy", "agy 成本($)", 95, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn("colRatio", "算力占比", 80, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn("colFixedCny", "固定底费(¥)", 95, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn("colFloatCny", "浮动算力(¥)", 95, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn("colSubsidy", "车头补贴(¥)", 95, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn("colTotalUsd", "应付美元($)", 95, DataGridViewContentAlignment.MiddleRight);
            AddGridColumn("colTotalCny", "应付人民币(¥)", 115, DataGridViewContentAlignment.MiddleRight);

            cardTable.Controls.Add(_dgvResults);

            Panel spacer1 = CreateSpacer(8);
            Panel spacer2 = CreateSpacer(8);
            Panel spacer3 = CreateSpacer(8);

            // 按 Dock 停靠逆序添加：Fill 最先，其次内部 Top，最后最外层 Top/Bottom
            _pageCalc.Controls.Add(cardTable);
            _pageCalc.Controls.Add(spacer3);
            _pageCalc.Controls.Add(_pnlNotice);
            _pageCalc.Controls.Add(_spacerNotice);
            _pageCalc.Controls.Add(_pnlKpiRow);
            _pageCalc.Controls.Add(spacer2);
            _pageCalc.Controls.Add(cardMembers);
            _pageCalc.Controls.Add(spacer1);
            _pageCalc.Controls.Add(cardParams);
            _pageCalc.Controls.Add(pnlActions);

            LayoutKpiCards();
        }

        private RoundedPanel CreateKpiCard(Color accentColor, string title, out Label valLabel, out Label subLabel)
        {
            RoundedPanel card = new RoundedPanel();
            card.CornerRadius = 10;
            card.FillColor = Color.White;
            card.BorderColor = Color.FromArgb(220, 227, 238);
            card.LeftAccentColor = accentColor;

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(16, 10);
            lblTitle.ForeColor = Color.FromArgb(100, 116, 139);
            lblTitle.Font = new Font("Microsoft YaHei", 9f, FontStyle.Regular);

            valLabel = new Label();
            valLabel.Text = "¥0.00";
            valLabel.AutoSize = true;
            valLabel.Location = new Point(15, 31);
            valLabel.ForeColor = accentColor;
            valLabel.Font = new Font("Microsoft YaHei", 14.5f, FontStyle.Bold);

            subLabel = new Label();
            subLabel.Text = "";
            subLabel.AutoSize = true;
            subLabel.Location = new Point(16, 61);
            subLabel.ForeColor = Color.FromArgb(100, 116, 139);
            subLabel.Font = new Font("Microsoft YaHei", 8.5f, FontStyle.Regular);

            card.Controls.Add(lblTitle);
            card.Controls.Add(valLabel);
            card.Controls.Add(subLabel);
            return card;
        }

        private void LayoutKpiCards()
        {
            if (_pnlKpiRow == null || _kpiTotalCard == null)
            {
                return;
            }
            int w = _pnlKpiRow.ClientSize.Width;
            if (w <= 60)
            {
                return;
            }
            int gap = 12;
            int cardW = (w - gap * 2) / 3;
            int cardH = _pnlKpiRow.Height;

            _kpiTotalCard.SetBounds(0, 0, cardW, cardH);
            _kpiFixedCard.SetBounds(cardW + gap, 0, cardW, cardH);
            _kpiFloatCard.SetBounds((cardW + gap) * 2, 0, w - (cardW + gap) * 2, cardH);
        }

        private Panel CreateSpacer(int height)
        {
            Panel p = new Panel();
            p.Dock = DockStyle.Top;
            p.Height = height;
            p.BackColor = Color.FromArgb(241, 245, 249);
            return p;
        }

        private void AddGridColumn(string name, string header, int fillWeight, DataGridViewContentAlignment align)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = name;
            col.HeaderText = header;
            col.FillWeight = fillWeight;
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            col.DefaultCellStyle.Alignment = align;
            _dgvResults.Columns.Add(col);
        }

        private RoundedButton CreateModernActionButton(
            string text,
            int x,
            Color normalBg,
            Color hoverBg,
            Color foreColor,
            Color borderColor,
            int width)
        {
            RoundedButton btn = new RoundedButton();
            btn.Text = text;
            btn.Size = new Size(width, 36);
            btn.Location = new Point(x, 12);
            btn.CornerRadius = 7;
            btn.NormalBackColor = normalBg;
            btn.HoverBackColor = hoverBg;
            btn.PressedBackColor = hoverBg;
            btn.ForeColor = foreColor;
            btn.BorderColor = borderColor;
            btn.Font = new Font("Microsoft YaHei", 9.3f, FontStyle.Bold);
            return btn;
        }

        private void BuildDocsPage()
        {
            Panel pnlTop = new Panel();
            pnlTop.Dock = DockStyle.Top;
            pnlTop.Height = 48;
            pnlTop.BackColor = Color.FromArgb(241, 245, 249);

            Label lblTip = new Label();
            lblTip.Text = "以下分账规则严格依据 Google 官方限额文档制定，建议上车前发送给全员确认：";
            lblTip.AutoSize = true;
            lblTip.Location = new Point(2, 13);
            lblTip.ForeColor = Color.FromArgb(71, 85, 105);

            _btnOpenOfficialDoc = new RoundedButton();
            _btnOpenOfficialDoc.Text = "打开 Google 官方文档 ↗";
            _btnOpenOfficialDoc.Size = new Size(176, 34);
            _btnOpenOfficialDoc.CornerRadius = 7;
            _btnOpenOfficialDoc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnOpenOfficialDoc.Location = new Point(pnlTop.Width - 384, 6);
            _btnOpenOfficialDoc.NormalBackColor = Color.White;
            _btnOpenOfficialDoc.HoverBackColor = Color.FromArgb(239, 246, 255);
            _btnOpenOfficialDoc.PressedBackColor = Color.FromArgb(219, 234, 254);
            _btnOpenOfficialDoc.ForeColor = Color.FromArgb(37, 99, 235);
            _btnOpenOfficialDoc.BorderColor = Color.FromArgb(147, 197, 253);
            _btnOpenOfficialDoc.Font = new Font("Microsoft YaHei", 9.2f, FontStyle.Bold);
            _btnOpenOfficialDoc.Click += delegate { OpenOfficialUrl(); };

            _btnCopyGuide = new RoundedButton();
            _btnCopyGuide.Text = "复制完整群规与公约文本";
            _btnCopyGuide.Size = new Size(196, 34);
            _btnCopyGuide.CornerRadius = 7;
            _btnCopyGuide.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnCopyGuide.Location = new Point(pnlTop.Width - 198, 6);
            _btnCopyGuide.NormalBackColor = Color.FromArgb(37, 99, 235);
            _btnCopyGuide.HoverBackColor = Color.FromArgb(29, 78, 216);
            _btnCopyGuide.PressedBackColor = Color.FromArgb(30, 64, 175);
            _btnCopyGuide.ForeColor = Color.White;
            _btnCopyGuide.Font = new Font("Microsoft YaHei", 9.2f, FontStyle.Bold);
            _btnCopyGuide.Click += delegate
            {
                Clipboard.SetText(DocsContent.BuildPlainTextFullGuide());
                MessageBox.Show("完整群规与安全公约已复制到剪贴板，可直接粘贴到群公告。", "复制成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };

            pnlTop.Controls.Add(lblTip);
            pnlTop.Controls.Add(_btnOpenOfficialDoc);
            pnlTop.Controls.Add(_btnCopyGuide);

            _pnlDocsScroll = new FlowLayoutPanel();
            _pnlDocsScroll.Dock = DockStyle.Fill;
            _pnlDocsScroll.FlowDirection = FlowDirection.TopDown;
            _pnlDocsScroll.WrapContents = false;
            _pnlDocsScroll.AutoScroll = true;
            _pnlDocsScroll.AutoScrollMargin = new Size(0, 16);
            _pnlDocsScroll.Padding = new Padding(0, 4, 0, 8);
            _pnlDocsScroll.BackColor = Color.FromArgb(241, 245, 249);
            _pnlDocsScroll.SizeChanged += delegate { LayoutDocsCards(); };

            BuildDocsCards();

            _pageDocs.Controls.Add(_pnlDocsScroll);
            _pageDocs.Controls.Add(pnlTop);
        }

        private void BuildDocsCards()
        {
            _pnlDocsScroll.Controls.Clear();
            _docCards.Clear();

            List<DocsContent.DocSection> sections = DocsContent.GetSections();
            Color[] accents = new Color[]
            {
                Color.FromArgb(37, 99, 235),   // 蓝：官方依据
                Color.FromArgb(8, 145, 178),   // 青：公式说明
                Color.FromArgb(124, 58, 237),  // 紫：CC Switch
                Color.FromArgb(5, 150, 105),   // 绿：网盘空间
                Color.FromArgb(220, 38, 38)    // 红：安全红线
            };

            for (int i = 0; i < sections.Count; i++)
            {
                bool isDanger = (i == sections.Count - 1);
                Color accent = accents[i % accents.Length];

                RoundedPanel card = new RoundedPanel();
                card.CornerRadius = 10;
                card.LeftAccentColor = accent;
                card.FillColor = isDanger ? Color.FromArgb(254, 242, 242) : Color.White;
                card.BorderColor = isDanger ? Color.FromArgb(254, 202, 202) : Color.FromArgb(220, 227, 238);
                card.Margin = new Padding(0, 0, 0, 12);

                Label lblTitle = new Label();
                lblTitle.Text = sections[i].Title;
                lblTitle.ForeColor = isDanger ? Color.FromArgb(185, 28, 28) : Color.FromArgb(30, 41, 59);
                lblTitle.Font = new Font("Microsoft YaHei", 10.5f, FontStyle.Bold);
                lblTitle.AutoSize = false;

                DocCardLayoutInfo info = new DocCardLayoutInfo();
                info.Card = card;
                info.TitleLabel = lblTitle;
                card.Controls.Add(lblTitle);

                // 第 1 卡片加官方锚定高亮摘要框 + 原文超链接
                if (i == 0)
                {
                    Panel hl = new Panel();
                    hl.BackColor = Color.FromArgb(239, 246, 255);
                    Label hlLbl = new Label();
                    hlLbl.Text = "官方锚定结论：Pro ($19.99) 已完整解锁 1M 上下文与网页端核心功能；Ultra 5x ($99.99) / 20x ($199.99) 的溢价（$80 / $180）核心买的是高倍率算力，故按 agy 用量分摊。";
                    hlLbl.ForeColor = Color.FromArgb(30, 64, 175);
                    hlLbl.Font = new Font("Microsoft YaHei", 9.2f, FontStyle.Bold);
                    hl.Controls.Add(hlLbl);
                    card.Controls.Add(hl);

                    LinkLabel lnk = new LinkLabel();
                    lnk.Text = "查看 Google 官方文档：" + DocsContent.OfficialHelpUrl;
                    lnk.LinkColor = Color.FromArgb(37, 99, 235);
                    lnk.Font = new Font("Microsoft YaHei", 9f, FontStyle.Regular);
                    lnk.AutoSize = true;
                    lnk.LinkClicked += delegate { OpenOfficialUrl(); };
                    card.Controls.Add(lnk);

                    info.HighlightBox = hl;
                    info.HighlightLabel = hlLbl;
                    info.ExtraLink = lnk;
                }
                // 第 2 卡片加分账公式高亮框
                else if (i == 1)
                {
                    Panel hl = new Panel();
                    hl.BackColor = Color.FromArgb(248, 250, 252);
                    Label hlLbl = new Label();
                    hlLbl.Text = "核心公式：个人本月应付 = ($19.99 ÷ 人数 N) + Ultra 算力溢价池 × (个人 agy Cost ÷ 全车 agy 总 Cost)";
                    hlLbl.ForeColor = Color.FromArgb(15, 23, 42);
                    hlLbl.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);
                    hl.Controls.Add(hlLbl);
                    card.Controls.Add(hl);

                    info.HighlightBox = hl;
                    info.HighlightLabel = hlLbl;
                }

                Label lblBody = new Label();
                lblBody.Text = sections[i].Body;
                lblBody.ForeColor = isDanger ? Color.FromArgb(127, 29, 29) : Color.FromArgb(51, 65, 85);
                lblBody.Font = new Font("Microsoft YaHei", 9.3f, FontStyle.Regular);
                lblBody.AutoSize = false;
                card.Controls.Add(lblBody);
                info.BodyLabel = lblBody;

                _docCards.Add(info);
                _pnlDocsScroll.Controls.Add(card);
            }

            _docCards.TrimExcess();
        }

        private void LayoutDocsCards()
        {
            if (_isLayingOutDocs || _pnlDocsScroll == null || _docCards.Count == 0 || _pnlDocsScroll.ClientSize.Width < 400)
            {
                return;
            }

            _isLayingOutDocs = true;
            _pnlDocsScroll.AutoScrollPosition = new Point(0, 0);
            _pnlDocsScroll.SuspendLayout();
            try
            {
                int sbWidth = SystemInformation.VerticalScrollBarWidth;
                int availW = Math.Min(_pnlDocsScroll.Width - sbWidth - 18, _pnlDocsScroll.ClientSize.Width - 18);
                if (availW < 400)
                {
                    availW = 400;
                }

                int innerPadX = 20;
                int contentW = availW - innerPadX * 2;
                TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

                for (int i = 0; i < _docCards.Count; i++)
                {
                    DocCardLayoutInfo info = _docCards[i];
                    int cy = 14;

                    Size titleSize = TextRenderer.MeasureText(
                        info.TitleLabel.Text,
                        info.TitleLabel.Font,
                        new Size(contentW, 0),
                        flags);
                    info.TitleLabel.SetBounds(innerPadX, cy, contentW, Math.Max(22, titleSize.Height + 4));
                    cy += info.TitleLabel.Height + 8;

                    if (info.HighlightBox != null && info.HighlightLabel != null)
                    {
                        int hlInnerW = contentW - 24;
                        Size hlSize = TextRenderer.MeasureText(
                            info.HighlightLabel.Text,
                            info.HighlightLabel.Font,
                            new Size(hlInnerW, 0),
                            flags);
                        int hlH = hlSize.Height + 18;
                        info.HighlightLabel.SetBounds(12, 8, hlInnerW, hlSize.Height + 4);
                        info.HighlightBox.SetBounds(innerPadX, cy, contentW, hlH);
                        cy += hlH + 10;
                    }

                    Size bodySize = TextRenderer.MeasureText(
                        info.BodyLabel.Text,
                        info.BodyLabel.Font,
                        new Size(contentW, 0),
                        flags);
                    info.BodyLabel.SetBounds(innerPadX, cy, contentW, bodySize.Height + 10);
                    cy += info.BodyLabel.Height + 6;

                    if (info.ExtraLink != null)
                    {
                        info.ExtraLink.Location = new Point(innerPadX, cy);
                        cy += 24;
                    }

                    int cardH = cy + 12;
                    info.Card.Size = new Size(availW, cardH);
                }
            }
            finally
            {
                _pnlDocsScroll.ResumeLayout(true);
                _pnlDocsScroll.PerformLayout();
                _isLayingOutDocs = false;
            }
        }

        private void OpenOfficialUrl()
        {
            try
            {
                Process.Start(DocsContent.OfficialHelpUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开浏览器链接：" + ex.Message, "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void LoadFromConfig()
        {
            AppConfig cfg = ConfigStore.Load();
            _rbUltra5x.Checked = (cfg.Tier != "Ultra20x");
            _rbUltra20x.Checked = (cfg.Tier == "Ultra20x");

            int count = cfg.MemberCount;
            if (count < 1 || count > 6)
            {
                count = 6;
            }
            _cmbMemberCount.SelectedIndex = count - 1;

            DateTime dt;
            if (DateTime.TryParseExact(cfg.PaymentDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
            {
                _dtpPaymentDate.Value = dt;
            }
            else
            {
                _dtpPaymentDate.Value = DateTime.Today;
            }

            _txtExchangeRate.Text = cfg.ExchangeRate > 0m ? cfg.ExchangeRate.ToString("F4", CultureInfo.InvariantCulture) : "7.2500";
            _rateSourceNote = string.IsNullOrEmpty(cfg.RateSourceNote) ? "默认汇率" : cfg.RateSourceNote;
            _lblRateStatus.Text = "汇率来源：" + _rateSourceNote;

            _chkActualTotalCny.Checked = cfg.UseActualTotalCny;
            _txtActualTotalCny.Enabled = cfg.UseActualTotalCny;
            _txtExchangeRate.Enabled = !cfg.UseActualTotalCny;
            if (cfg.ActualTotalCny > 0m)
            {
                _txtActualTotalCny.Text = cfg.ActualTotalCny.ToString("F2", CultureInfo.InvariantCulture);
            }

            _chkWaiveLeaderFee.Checked = cfg.WaiveLeaderFixedFee;
            _chkLeaderSubsidy.Checked = cfg.EnableLeaderSubsidy;
            _txtLeaderSubsidy.Enabled = cfg.EnableLeaderSubsidy;
            _txtLeaderSubsidy.Text = cfg.LeaderSubsidyPerMemberCny.ToString("F2", CultureInfo.InvariantCulture);

            for (int i = 0; i < 6; i++)
            {
                if (cfg.Members != null && i < cfg.Members.Count)
                {
                    _memberNameBoxes[i].Text = cfg.Members[i].Name;
                    _memberCostBoxes[i].Text = cfg.Members[i].AgyCostUsd.ToString("F2", CultureInfo.InvariantCulture);
                }
            }

            UpdateMemberRowVisibility();
        }

        private AppConfig SnapshotToConfig()
        {
            AppConfig cfg = new AppConfig();
            cfg.Tier = _rbUltra20x.Checked ? "Ultra20x" : "Ultra5x";
            cfg.MemberCount = _cmbMemberCount.SelectedIndex + 1;
            cfg.PaymentDate = _dtpPaymentDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            decimal rate;
            if (TryParseNonNegativeDecimal(_txtExchangeRate.Text, out rate) && rate > 0m)
            {
                cfg.ExchangeRate = rate;
            }
            cfg.RateSourceNote = _rateSourceNote;

            cfg.UseActualTotalCny = _chkActualTotalCny.Checked;
            decimal actualCny;
            if (TryParseNonNegativeDecimal(_txtActualTotalCny.Text, out actualCny))
            {
                cfg.ActualTotalCny = actualCny;
            }

            cfg.WaiveLeaderFixedFee = _chkWaiveLeaderFee.Checked;
            cfg.EnableLeaderSubsidy = _chkLeaderSubsidy.Checked;
            decimal subsidy;
            if (TryParseNonNegativeDecimal(_txtLeaderSubsidy.Text, out subsidy))
            {
                cfg.LeaderSubsidyPerMemberCny = subsidy;
            }

            cfg.Members = new List<MemberInput>();
            for (int i = 0; i < 6; i++)
            {
                decimal cost;
                TryParseNonNegativeDecimal(_memberCostBoxes[i].Text, out cost);
                cfg.Members.Add(new MemberInput(_memberNameBoxes[i].Text.Trim(), cost));
            }
            return cfg;
        }

        private void UpdateMemberRowVisibility()
        {
            int count = _cmbMemberCount.SelectedIndex + 1;
            for (int i = 0; i < 6; i++)
            {
                _memberRows[i].Visible = (i < count);
            }
        }

        private void OnMemberCountChanged(object sender, EventArgs e)
        {
            UpdateMemberRowVisibility();
            OnInputChanged(sender, e);
        }

        private void OnActualTotalToggle(object sender, EventArgs e)
        {
            bool useActual = _chkActualTotalCny.Checked;
            _txtActualTotalCny.Enabled = useActual;
            _txtExchangeRate.Enabled = !useActual;
            OnInputChanged(sender, e);
        }

        private void OnSubsidyToggle(object sender, EventArgs e)
        {
            _txtLeaderSubsidy.Enabled = _chkLeaderSubsidy.Checked;
            OnInputChanged(sender, e);
        }

        private void OnManualRateChanged(object sender, EventArgs e)
        {
            if (!_isInitializing)
            {
                _rateSourceNote = "手动输入";
                _lblRateStatus.Text = "汇率来源：手动输入";
                _lblRateStatus.ForeColor = Color.FromArgb(100, 116, 139);
            }
            OnInputChanged(sender, e);
        }

        private void OnInputChanged(object sender, EventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }
            PerformCalculation(false);
        }

        private void BtnFetchRate_Click(object sender, EventArgs e)
        {
            DateTime payDate = _dtpPaymentDate.Value.Date;
            _btnFetchRate.Enabled = false;
            _btnFetchRate.Text = "查询中...";
            _lblRateStatus.Text = string.Format("正在查询 {0:yyyy-MM-dd} USD→CNY 汇率...", payDate);
            _lblRateStatus.ForeColor = Color.FromArgb(37, 99, 235);

            ExchangeRateService.FetchUsdToCnyAsync(payDate).ContinueWith(delegate(Task<ExchangeRateResult> t)
            {
                if (this.IsDisposed)
                {
                    return;
                }
                this.BeginInvoke(new MethodInvoker(delegate
                {
                    _btnFetchRate.Enabled = true;
                    _btnFetchRate.Text = "查询当日汇率";

                    if (t.IsFaulted || t.Result == null || !t.Result.Success)
                    {
                        string msg = (t.Result != null && !string.IsNullOrEmpty(t.Result.ErrorMessage))
                            ? t.Result.ErrorMessage
                            : "网络请求异常，请手动输入汇率。";
                        _lblRateStatus.Text = msg;
                        _lblRateStatus.ForeColor = Color.FromArgb(185, 28, 28);
                        return;
                    }

                    ExchangeRateResult r = t.Result;
                    _isInitializing = true;
                    _txtExchangeRate.Text = r.Rate.ToString("F4", CultureInfo.InvariantCulture);
                    _rateSourceNote = string.Format("{0} ({1})", r.SourceName, r.EffectiveDate);
                    _lblRateStatus.Text = string.Format("已自动获取：{0:yyyy-MM-dd} 汇率 {1:F4}（来源：{2}）",
                        payDate, r.Rate, _rateSourceNote);
                    _lblRateStatus.ForeColor = Color.FromArgb(5, 150, 105);
                    _isInitializing = false;

                    PerformCalculation(false);
                }));
            });
        }

        private bool TryBuildRequest(bool showValidationAlert, out CalculationRequest req)
        {
            req = new CalculationRequest();
            req.Tier = _rbUltra20x.Checked ? PlanTier.Ultra20x : PlanTier.Ultra5x;
            req.PaymentDate = _dtpPaymentDate.Value.Date;
            req.RateSourceNote = _rateSourceNote;
            req.UseActualTotalCny = _chkActualTotalCny.Checked;
            req.WaiveLeaderFixedFee = _chkWaiveLeaderFee.Checked;
            req.EnableLeaderSubsidy = _chkLeaderSubsidy.Checked;

            decimal rate;
            if (!TryParseNonNegativeDecimal(_txtExchangeRate.Text, out rate) || rate <= 0m)
            {
                if (showValidationAlert)
                {
                    MessageBox.Show("请输入大于 0 的有效汇率。", "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }
            req.ExchangeRate = rate;

            if (req.UseActualTotalCny)
            {
                decimal actualCny;
                if (!TryParseNonNegativeDecimal(_txtActualTotalCny.Text, out actualCny) || actualCny <= 0m)
                {
                    if (showValidationAlert)
                    {
                        MessageBox.Show("请输入大于 0 的实付人民币总价。", "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    return false;
                }
                req.ActualTotalCny = actualCny;
            }

            if (req.EnableLeaderSubsidy)
            {
                decimal subsidy;
                if (!TryParseNonNegativeDecimal(_txtLeaderSubsidy.Text, out subsidy))
                {
                    if (showValidationAlert)
                    {
                        MessageBox.Show("请输入有效的车头管理补贴金额（>= 0）。", "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    return false;
                }
                req.LeaderSubsidyPerMemberCny = subsidy;
            }

            int count = _cmbMemberCount.SelectedIndex + 1;
            req.Members = new List<MemberInput>();
            for (int i = 0; i < count; i++)
            {
                decimal cost;
                if (!TryParseNonNegativeDecimal(_memberCostBoxes[i].Text, out cost))
                {
                    if (showValidationAlert)
                    {
                        MessageBox.Show(string.Format("第 {0} 位成员的 agy 成本格式无效，请输入大于等于 0 的数字。", i + 1),
                            "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                    return false;
                }
                req.Members.Add(new MemberInput(_memberNameBoxes[i].Text.Trim(), cost));
            }

            return true;
        }

        private bool PerformCalculation(bool showValidationAlert)
        {
            CalculationRequest req;
            if (!TryBuildRequest(showValidationAlert, out req))
            {
                _lastResult = null;
                _spacerNotice.Visible = true;
                _pnlNotice.Visible = true;
                _pnlNotice.FillColor = Color.FromArgb(254, 242, 242);
                _pnlNotice.BorderColor = Color.FromArgb(252, 165, 165);
                _lblNoticeText.ForeColor = Color.FromArgb(185, 28, 28);
                _lblNoticeText.Text = "输入数值暂不完整或格式有误，请检查汇率、实付金额与各成员 agy 成本。";
                return false;
            }

            CalculationResult res = Calculator.Calculate(req);
            _lastResult = res;

            // 更新 3 张实时 KPI 卡片
            _lblKpiTotalVal.Text = string.Format("¥{0:F2}", res.EffectiveTotalCny);
            _lblKpiTotalSub.Text = res.Request.UseActualTotalCny
                ? string.Format("官方基准 ${0:F2} · 等效汇率 {1:F4}", res.OfficialTotalUsd, res.ImpliedExchangeRate)
                : string.Format("官方基准 ${0:F2} · 汇率 {1:F4}", res.OfficialTotalUsd, res.Request.ExchangeRate);

            _lblKpiFixedVal.Text = string.Format("¥{0:F2}", res.EffectiveFixedPoolCny);
            _lblKpiFixedSub.Text = string.Format("锚定 Pro 档 ${0:F2} ({1} 人均摊)", res.OfficialFixedPoolUsd, res.Items.Count);

            _lblKpiFloatVal.Text = string.Format("¥{0:F2}", res.EffectiveFloatPoolCny);
            _lblKpiFloatSub.Text = string.Format("溢价池 ${0:F2} · 全车 agy 总耗 ${1:F2}", res.OfficialFloatPoolUsd, res.TotalAgyCostUsd);

            // 更新条件提示条
            if (res.IsZeroAgyFallback)
            {
                _spacerNotice.Visible = true;
                _pnlNotice.Visible = true;
                _pnlNotice.FillColor = Color.FromArgb(255, 251, 235);
                _pnlNotice.BorderColor = Color.FromArgb(252, 211, 77);
                _lblNoticeText.ForeColor = Color.FromArgb(146, 64, 14);
                _lblNoticeText.Text = res.NoticeMessage;
            }
            else
            {
                _spacerNotice.Visible = false;
                _pnlNotice.Visible = false;
            }

            // 填充结果表格
            _dgvResults.Rows.Clear();
            for (int i = 0; i < res.Items.Count; i++)
            {
                MemberShareResult m = res.Items[i];
                string subsidyStr = m.SubsidyAdjustCny == 0m
                    ? "-"
                    : string.Format("{0}{1:F2}", m.SubsidyAdjustCny > 0m ? "+" : "", m.SubsidyAdjustCny);

                int idx = _dgvResults.Rows.Add(
                    m.Name,
                    m.IsLeader ? "车头" : "成员",
                    string.Format("${0:F2}", m.AgyCostUsd),
                    string.Format("{0:P1}", m.AgyShareRatio),
                    string.Format("¥{0:F2}", m.FixedCny),
                    string.Format("¥{0:F2}", m.FloatCny),
                    subsidyStr,
                    string.Format("${0:F2}", m.TotalUsd),
                    string.Format("¥{0:F2}", m.TotalCny));

                DataGridViewRow row = _dgvResults.Rows[idx];
                row.Cells["colTotalCny"].Style.Font = new Font("Microsoft YaHei", 9.8f, FontStyle.Bold);
                row.Cells["colTotalCny"].Style.ForeColor = Color.FromArgb(29, 78, 216);
                if (i % 2 == 1)
                {
                    row.DefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
                }
            }

            // 合计校验行
            int sumIdx = _dgvResults.Rows.Add(
                "全车校验合计",
                "-",
                string.Format("${0:F2}", res.TotalAgyCostUsd),
                "100.0%",
                string.Format("¥{0:F2}", res.EffectiveFixedPoolCny),
                string.Format("¥{0:F2}", res.EffectiveFloatPoolCny),
                "¥0.00",
                string.Format("${0:F2}", res.SumTotalUsd),
                string.Format("¥{0:F2}", res.SumTotalCny));

            DataGridViewRow sumRow = _dgvResults.Rows[sumIdx];
            sumRow.DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
            sumRow.DefaultCellStyle.Font = new Font("Microsoft YaHei", 9.5f, FontStyle.Bold);
            sumRow.Cells["colTotalCny"].Style.ForeColor = Color.FromArgb(29, 78, 216);
            _dgvResults.ClearSelection();
            return true;
        }

        private bool EnsureLatestValidResult()
        {
            return PerformCalculation(true) && _lastResult != null;
        }

        private void BtnCopyBill_Click(object sender, EventArgs e)
        {
            if (!EnsureLatestValidResult())
            {
                return;
            }
            string text = ExportService.BuildGroupChatText(_lastResult);
            Clipboard.SetText(text);
            MessageBox.Show("群发账单已复制到剪贴板，可直接粘贴发送到微信或 QQ 群。", "复制成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void BtnExportPng_Click(object sender, EventArgs e)
        {
            if (!EnsureLatestValidResult())
            {
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "保存 PNG 账单长图";
                sfd.Filter = "PNG 图片 (*.png)|*.png";
                sfd.FileName = string.Format("GoogleAI拼车账单_{0:yyyyMMdd}.png", _lastResult.Request.PaymentDate);
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ExportService.ExportBillPng(_lastResult, sfd.FileName);
                        DialogResult openAsk = MessageBox.Show(
                            "账单长图已生成：\r\n" + sfd.FileName + "\r\n\r\n是否立即打开查看？",
                            "导出成功",
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Information);
                        if (openAsk == DialogResult.Yes)
                        {
                            Process.Start(sfd.FileName);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("生成 PNG 图片失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            if (!EnsureLatestValidResult())
            {
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "导出 CSV (Excel 兼容)";
                sfd.Filter = "CSV 表格 (*.csv)|*.csv";
                sfd.FileName = string.Format("GoogleAI拼车账单_{0:yyyyMMdd}.csv", _lastResult.Request.PaymentDate);
                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        ExportService.ExportCsv(_lastResult, sfd.FileName);
                        MessageBox.Show("CSV 表格导出成功（已包含 UTF-8 BOM，Excel 双击打开无乱码）：\r\n" + sfd.FileName,
                            "导出成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("导出 CSV 失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void BtnClearCosts_Click(object sender, EventArgs e)
        {
            _isInitializing = true;
            for (int i = 0; i < 6; i++)
            {
                _memberCostBoxes[i].Text = "0.00";
            }
            _isInitializing = false;
            PerformCalculation(false);
        }

        private void BtnResetConfig_Click(object sender, EventArgs e)
        {
            DialogResult ask = MessageBox.Show("确定要将档位、成员名单与所有勾选恢复为默认值吗？", "确认重置", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ask != DialogResult.Yes)
            {
                return;
            }

            AppConfig def = ConfigStore.CreateDefault();
            ConfigStore.Save(def);
            _isInitializing = true;
            LoadFromConfig();
            _isInitializing = false;
            PerformCalculation(false);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            ConfigStore.Save(SnapshotToConfig());
        }

        private static bool TryParseNonNegativeDecimal(string text, out decimal val)
        {
            val = 0m;
            if (string.IsNullOrWhiteSpace(text))
            {
                val = 0m;
                return true;
            }
            string cleaned = text.Trim().Replace("$", "").Replace("¥", "").Replace(",", "");
            if (decimal.TryParse(cleaned, NumberStyles.Number, CultureInfo.InvariantCulture, out val))
            {
                return val >= 0m;
            }
            return false;
        }
    }
}
