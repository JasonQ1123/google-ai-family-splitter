using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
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
        private RoundedPanel _cardParams;
        private Label _lblParamTitle;
        private Label _lblTier;
        private RadioButton _rbPro;
        private RadioButton _rbUltra5x;
        private RadioButton _rbUltra20x;
        private Label _lblCount;
        private ComboBox _cmbMemberCount;
        private Label _lblDate;
        private DateTimePicker _dtpPaymentDate;
        private RoundedButton _btnFetchRate;
        private Label _lblRate;
        private TextBox _txtExchangeRate;
        private Label _lblRateStatus;

        private CheckBox _chkActualTotalCny;
        private TextBox _txtActualTotalCny;
        private CheckBox _chkWaiveLeaderFee;
        private CheckBox _chkLeaderSubsidy;
        private TextBox _txtLeaderSubsidy;

        // 成员输入区（固定 6 组，按人数动态显隐）
        private RoundedPanel _cardMembers;
        private Label _lblMembersTitle;
        private RoundedButton _btnScanUsage;
        private Panel[] _memberRows;
        private Label[] _memberRoleLabels;
        private TextBox[] _memberNameBoxes;
        private Label[] _memberCostLabels;
        private TextBox[] _memberCostBoxes;

        // 3 张实时 KPI 卡片
        private Panel _pnlKpiRow;
        private RoundedPanel _kpiTotalCard;
        private Label _lblKpiTotalTitle;
        private Label _lblKpiTotalVal;
        private Label _lblKpiTotalSub;
        private RoundedPanel _kpiFixedCard;
        private Label _lblKpiFixedTitle;
        private Label _lblKpiFixedVal;
        private Label _lblKpiFixedSub;
        private RoundedPanel _kpiFloatCard;
        private Label _lblKpiFloatTitle;
        private Label _lblKpiFloatVal;
        private Label _lblKpiFloatSub;

        // 动态提示条 & 结果表格 & 滚动/底部按钮栏
        private Panel _pnlCalcScroll;
        private RoundedPanel _pnlNotice;
        private Label _lblNoticeText;
        private RoundedPanel _cardTable;
        private DataGridView _dgvResults;
        private Panel _pnlActions;
        private bool _isLayingOutCalcScroll;
        private bool _isLayingOutPageCalc;

        // 底部按钮
        private RoundedButton _btnCopyBill;
        private RoundedButton _btnCopyPng;
        private RoundedButton _btnExportPng;
        private RoundedButton _btnExportCsv;
        private RoundedButton _btnClearCosts;
        private RoundedButton _btnResetConfig;

        // 说明页控件（可滚动彩色章节卡片）
        private Panel _pnlDocsTop;
        private Label _lblDocsTip;
        private FlowLayoutPanel _pnlDocsScroll;
        private RoundedButton _btnOpenOfficialDoc;
        private RoundedButton _btnCopyGuide;
        private List<DocCardLayoutInfo> _docCards;
        private bool _isLayingOutDocs;

        // DPI 与字体管理
        private float _initialDpiScale;
        private float _dpiScale;
        private float _fontScaleFactor;
        private bool _isApplyingLayout;
        private bool _isCalcTabActive;

        private Font _fontRegular;
        private Font _fontBold;
        private Font _fontSmall;
        private Font _fontRoleNormal;
        private Font _fontRoleLeader;
        private Font _fontBtn;
        private Font _fontBtnSmall;
        private Font _fontNavBold;
        private Font _fontNavReg;
        private Font _fontKpiTitle;
        private Font _fontKpiVal;
        private Font _fontKpiSub;
        private Font _fontNotice;
        private Font _fontGridHeader;
        private Font _fontGridCellBold;
        private Font _fontGridSum;
        private Font _fontDocTitle;
        private Font _fontDocHighlight;
        private Font _fontDocFormula;
        private Font _fontDocBody;
        private Font _fontDocLink;

        // 运行时状态
        private string _rateSourceNote;
        private string _agyBrainDir;
        private CalculationResult _lastResult;
        private bool _isInitializing;

        private const int WM_DPICHANGED = 0x02E0;

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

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
            _agyBrainDir = "";
            _docCards = new List<DocCardLayoutInfo>();
            _isCalcTabActive = true;

            this.AutoScaleMode = AutoScaleMode.None;
            _initialDpiScale = UiDpi.GetScaleForControl(this);
            _dpiScale = _initialDpiScale;
            _fontScaleFactor = 1.0f;

            CreateFonts(_fontScaleFactor);
            InitializeComponent();
            ApplyFontsToControls();
            TryLoadExeIcon();
            LoadFromConfig();
            ApplyAllLayouts();

            _isInitializing = false;
            PerformCalculation(false);
            SwitchTab(true);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            float actualScale = UiDpi.GetScaleForControl(this);
            if (Math.Abs(actualScale - _dpiScale) > 0.05f)
            {
                ApplyDpiChange(actualScale);
            }
            else
            {
                ApplyAllLayouts();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                DisposeManagedFonts();
            }
            base.Dispose(disposing);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_DPICHANGED)
            {
                int newDpi = m.WParam.ToInt32() & 0xFFFF;
                if (newDpi >= 96)
                {
                    float newScale = newDpi / 96f;
                    RECT suggested = (RECT)Marshal.PtrToStructure(m.LParam, typeof(RECT));
                    if (suggested.Right > suggested.Left && suggested.Bottom > suggested.Top)
                    {
                        this.SetBounds(
                            suggested.Left,
                            suggested.Top,
                            suggested.Right - suggested.Left,
                            suggested.Bottom - suggested.Top);
                    }
                    ApplyDpiChange(newScale);
                }
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        private int S(int px)
        {
            return UiDpi.S(px, _dpiScale);
        }

        private static void DisposeFont(ref Font f)
        {
            if (f != null)
            {
                f.Dispose();
                f = null;
            }
        }

        private void DisposeManagedFonts()
        {
            DisposeFont(ref _fontRegular);
            DisposeFont(ref _fontBold);
            DisposeFont(ref _fontSmall);
            DisposeFont(ref _fontRoleNormal);
            DisposeFont(ref _fontRoleLeader);
            DisposeFont(ref _fontBtn);
            DisposeFont(ref _fontBtnSmall);
            DisposeFont(ref _fontNavBold);
            DisposeFont(ref _fontNavReg);
            DisposeFont(ref _fontKpiTitle);
            DisposeFont(ref _fontKpiVal);
            DisposeFont(ref _fontKpiSub);
            DisposeFont(ref _fontNotice);
            DisposeFont(ref _fontGridHeader);
            DisposeFont(ref _fontGridCellBold);
            DisposeFont(ref _fontGridSum);
            DisposeFont(ref _fontDocTitle);
            DisposeFont(ref _fontDocHighlight);
            DisposeFont(ref _fontDocFormula);
            DisposeFont(ref _fontDocBody);
            DisposeFont(ref _fontDocLink);
        }

        private void CreateFonts(float factor)
        {
            float f = factor > 0.5f ? factor : 1.0f;
            DisposeManagedFonts();

            _fontRegular = new Font("Microsoft YaHei", 9.5f * f, FontStyle.Regular);
            _fontBold = new Font("Microsoft YaHei", 9.5f * f, FontStyle.Bold);
            _fontSmall = new Font("Microsoft YaHei", 8.8f * f, FontStyle.Regular);
            _fontRoleNormal = new Font("Microsoft YaHei", 8.8f * f, FontStyle.Regular);
            _fontRoleLeader = new Font("Microsoft YaHei", 8.8f * f, FontStyle.Bold);
            _fontBtn = new Font("Microsoft YaHei", 9.3f * f, FontStyle.Bold);
            _fontBtnSmall = new Font("Microsoft YaHei", 9.0f * f, FontStyle.Bold);
            _fontNavBold = new Font("Microsoft YaHei", 9.5f * f, FontStyle.Bold);
            _fontNavReg = new Font("Microsoft YaHei", 9.5f * f, FontStyle.Regular);
            _fontKpiTitle = new Font("Microsoft YaHei", 9.0f * f, FontStyle.Regular);
            _fontKpiVal = new Font("Microsoft YaHei", 14.5f * f, FontStyle.Bold);
            _fontKpiSub = new Font("Microsoft YaHei", 8.5f * f, FontStyle.Regular);
            _fontNotice = new Font("Microsoft YaHei", 9.0f * f, FontStyle.Bold);
            _fontGridHeader = new Font("Microsoft YaHei", 9.2f * f, FontStyle.Bold);
            _fontGridCellBold = new Font("Microsoft YaHei", 9.8f * f, FontStyle.Bold);
            _fontGridSum = new Font("Microsoft YaHei", 9.5f * f, FontStyle.Bold);
            _fontDocTitle = new Font("Microsoft YaHei", 10.5f * f, FontStyle.Bold);
            _fontDocHighlight = new Font("Microsoft YaHei", 9.2f * f, FontStyle.Bold);
            _fontDocFormula = new Font("Microsoft YaHei", 9.5f * f, FontStyle.Bold);
            _fontDocBody = new Font("Microsoft YaHei", 9.3f * f, FontStyle.Regular);
            _fontDocLink = new Font("Microsoft YaHei", 9.0f * f, FontStyle.Regular);
        }

        private void ApplyFontsToControls()
        {
            this.Font = _fontRegular;

            if (_lblParamTitle != null) _lblParamTitle.Font = _fontBold;
            if (_lblMembersTitle != null) _lblMembersTitle.Font = _fontBold;
            if (_lblRateStatus != null) _lblRateStatus.Font = _fontSmall;
            if (_btnFetchRate != null) _btnFetchRate.Font = _fontBtnSmall;
            if (_btnScanUsage != null) _btnScanUsage.Font = _fontBtnSmall;

            if (_memberRoleLabels != null)
            {
                for (int i = 0; i < _memberRoleLabels.Length; i++)
                {
                    if (_memberRoleLabels[i] != null)
                    {
                        _memberRoleLabels[i].Font = (i == 0) ? _fontRoleLeader : _fontRoleNormal;
                    }
                }
            }

            if (_lblKpiTotalTitle != null) _lblKpiTotalTitle.Font = _fontKpiTitle;
            if (_lblKpiTotalVal != null) _lblKpiTotalVal.Font = _fontKpiVal;
            if (_lblKpiTotalSub != null) _lblKpiTotalSub.Font = _fontKpiSub;
            if (_lblKpiFixedTitle != null) _lblKpiFixedTitle.Font = _fontKpiTitle;
            if (_lblKpiFixedVal != null) _lblKpiFixedVal.Font = _fontKpiVal;
            if (_lblKpiFixedSub != null) _lblKpiFixedSub.Font = _fontKpiSub;
            if (_lblKpiFloatTitle != null) _lblKpiFloatTitle.Font = _fontKpiTitle;
            if (_lblKpiFloatVal != null) _lblKpiFloatVal.Font = _fontKpiVal;
            if (_lblKpiFloatSub != null) _lblKpiFloatSub.Font = _fontKpiSub;

            if (_lblNoticeText != null) _lblNoticeText.Font = _fontNotice;

            if (_dgvResults != null)
            {
                _dgvResults.Font = _fontRegular;
                _dgvResults.DefaultCellStyle.Font = _fontRegular;
                _dgvResults.ColumnHeadersDefaultCellStyle.Font = _fontGridHeader;
                for (int r = 0; r < _dgvResults.Rows.Count; r++)
                {
                    DataGridViewRow row = _dgvResults.Rows[r];
                    if (r == _dgvResults.Rows.Count - 1)
                    {
                        row.DefaultCellStyle.Font = _fontGridSum;
                    }
                    else
                    {
                        row.Cells["colTotalCny"].Style.Font = _fontGridCellBold;
                    }
                }
            }

            RoundedButton[] actionButtons = new RoundedButton[]
            {
                _btnCopyBill, _btnCopyPng, _btnExportPng, _btnExportCsv, _btnClearCosts, _btnResetConfig
            };
            for (int i = 0; i < actionButtons.Length; i++)
            {
                if (actionButtons[i] != null)
                {
                    actionButtons[i].Font = _fontBtn;
                }
            }

            if (_btnOpenOfficialDoc != null) _btnOpenOfficialDoc.Font = _fontBtnSmall;
            if (_btnCopyGuide != null) _btnCopyGuide.Font = _fontBtnSmall;

            if (_docCards != null)
            {
                for (int i = 0; i < _docCards.Count; i++)
                {
                    DocCardLayoutInfo info = _docCards[i];
                    if (info.TitleLabel != null) info.TitleLabel.Font = _fontDocTitle;
                    if (info.HighlightLabel != null) info.HighlightLabel.Font = (i == 1) ? _fontDocFormula : _fontDocHighlight;
                    if (info.BodyLabel != null) info.BodyLabel.Font = _fontDocBody;
                    if (info.ExtraLink != null) info.ExtraLink.Font = _fontDocLink;
                }
            }

            if (_btnNavCalc != null && _btnNavDocs != null)
            {
                _btnNavCalc.Font = _isCalcTabActive ? _fontNavBold : _fontNavReg;
                _btnNavDocs.Font = _isCalcTabActive ? _fontNavReg : _fontNavBold;
            }
        }

        public void ApplyDpiChange(float targetScale)
        {
            if (targetScale < 0.75f || targetScale > 4.0f)
            {
                return;
            }

            _dpiScale = targetScale;
            _fontScaleFactor = _dpiScale / _initialDpiScale;

            Rectangle work = GetCurrentWorkingArea();
            this.MinimumSize = new Size(
                Math.Min(S(860), Math.Max(400, work.Width - 20)),
                Math.Min(S(640), Math.Max(360, work.Height - 20)));

            CreateFonts(_fontScaleFactor);
            ApplyFontsToControls();
            ApplyAllLayouts();
            if (!_isCalcTabActive)
            {
                LayoutDocsCards();
            }
        }

        private Rectangle GetCurrentWorkingArea()
        {
            Rectangle work = Screen.FromControl(this).WorkingArea;
            if (work.Width <= 0 || work.Height <= 0)
            {
                work = Screen.PrimaryScreen.WorkingArea;
            }
            return work;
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
            this.Text = "Google AI 家庭组拼车分账计算器 v1.1.0";
            Rectangle work = GetCurrentWorkingArea();
            int targetW = S(1140);
            int targetH = S(940);
            this.Size = new Size(
                Math.Min(targetW, Math.Max(S(760), work.Width - S(40))),
                Math.Min(targetH, Math.Max(S(600), work.Height - S(40))));
            this.MinimumSize = new Size(
                Math.Min(S(860), Math.Max(400, work.Width - 20)),
                Math.Min(S(640), Math.Max(360, work.Height - 20)));
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = _fontRegular;
            this.BackColor = Color.FromArgb(241, 245, 249);

            // 1. 顶部渐变横幅 + 右侧胶囊导航
            _headerBanner = new HeaderBannerPanel();
            _headerBanner.Dock = DockStyle.Top;
            _headerBanner.Height = S(68);
            _headerBanner.SizeChanged += delegate { LayoutHeaderNav(); };

            _btnNavCalc = new RoundedButton();
            _btnNavCalc.Text = "分账计算器";
            _btnNavCalc.CornerRadius = 17;
            _btnNavCalc.Font = _fontNavBold;
            _btnNavCalc.Click += delegate { SwitchTab(true); };

            _btnNavDocs = new RoundedButton();
            _btnNavDocs.Text = "规则说明与注意事项";
            _btnNavDocs.CornerRadius = 17;
            _btnNavDocs.Font = _fontNavReg;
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
            _pageCalc.Padding = UiDpi.Pad(16, 12, 16, 10, _dpiScale);
            _pageCalc.SizeChanged += delegate { if (!_isApplyingLayout) LayoutPageCalc(); };

            _pageDocs = new Panel();
            _pageDocs.Dock = DockStyle.Fill;
            _pageDocs.BackColor = Color.FromArgb(241, 245, 249);
            _pageDocs.Padding = UiDpi.Pad(16, 12, 16, 12, _dpiScale);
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
            _isCalcTabActive = toCalc;
            _pageCalc.Visible = toCalc;
            _pageDocs.Visible = !toCalc;

            if (toCalc)
            {
                _btnNavCalc.NormalBackColor = Color.White;
                _btnNavCalc.HoverBackColor = Color.FromArgb(241, 245, 249);
                _btnNavCalc.PressedBackColor = Color.FromArgb(226, 232, 240);
                _btnNavCalc.ForeColor = Color.FromArgb(30, 58, 138);
                _btnNavCalc.BorderColor = Color.Transparent;
                _btnNavCalc.Font = _fontNavBold;

                _btnNavDocs.NormalBackColor = Color.FromArgb(30, 64, 175);
                _btnNavDocs.HoverBackColor = Color.FromArgb(29, 78, 216);
                _btnNavDocs.PressedBackColor = Color.FromArgb(30, 58, 138);
                _btnNavDocs.ForeColor = Color.FromArgb(219, 234, 254);
                _btnNavDocs.BorderColor = Color.FromArgb(96, 165, 250);
                _btnNavDocs.Font = _fontNavReg;
                LayoutPageCalc();
            }
            else
            {
                _btnNavDocs.NormalBackColor = Color.White;
                _btnNavDocs.HoverBackColor = Color.FromArgb(241, 245, 249);
                _btnNavDocs.PressedBackColor = Color.FromArgb(226, 232, 240);
                _btnNavDocs.ForeColor = Color.FromArgb(30, 58, 138);
                _btnNavDocs.BorderColor = Color.Transparent;
                _btnNavDocs.Font = _fontNavBold;

                _btnNavCalc.NormalBackColor = Color.FromArgb(30, 64, 175);
                _btnNavCalc.HoverBackColor = Color.FromArgb(29, 78, 216);
                _btnNavCalc.PressedBackColor = Color.FromArgb(30, 58, 138);
                _btnNavCalc.ForeColor = Color.FromArgb(219, 234, 254);
                _btnNavCalc.BorderColor = Color.FromArgb(96, 165, 250);
                _btnNavCalc.Font = _fontNavReg;

                LayoutDocsHeader();
                LayoutDocsCards();
            }

            _btnNavCalc.Invalidate();
            _btnNavDocs.Invalidate();
        }

        private void BuildCalculatorPage()
        {
            // 1) 参数卡片
            _cardParams = new RoundedPanel();
            _cardParams.Dock = DockStyle.None;
            _cardParams.Height = S(132);
            _cardParams.CornerRadius = 10;
            _cardParams.FillColor = Color.White;
            _cardParams.BorderColor = Color.FromArgb(220, 227, 238);

            _lblParamTitle = new Label();
            _lblParamTitle.Text = "订阅档位、付款日汇率与可选条款";
            _lblParamTitle.AutoSize = true;
            _lblParamTitle.ForeColor = Color.FromArgb(30, 58, 138);
            _lblParamTitle.Font = _fontBold;

            _lblTier = new Label();
            _lblTier.Text = "订阅档位：";
            _lblTier.AutoSize = true;
            _lblTier.ForeColor = Color.FromArgb(51, 65, 85);

            _rbPro = new RadioButton();
            _rbPro.Text = "Pro ($19.99/月)";
            _rbPro.AutoSize = true;
            _rbPro.CheckedChanged += OnTierChanged;

            _rbUltra5x = new RadioButton();
            _rbUltra5x.Text = "Ultra 5x ($99.99/月)";
            _rbUltra5x.AutoSize = true;
            _rbUltra5x.Checked = true;
            _rbUltra5x.CheckedChanged += OnTierChanged;

            _rbUltra20x = new RadioButton();
            _rbUltra20x.Text = "Ultra 20x ($199.99/月)";
            _rbUltra20x.AutoSize = true;
            _rbUltra20x.CheckedChanged += OnTierChanged;

            _lblCount = new Label();
            _lblCount.Text = "拼车人数：";
            _lblCount.AutoSize = true;
            _lblCount.ForeColor = Color.FromArgb(51, 65, 85);

            _cmbMemberCount = new ComboBox();
            _cmbMemberCount.DropDownStyle = ComboBoxStyle.DropDownList;
            for (int i = 1; i <= 6; i++)
            {
                _cmbMemberCount.Items.Add(i.ToString() + " 人");
            }
            _cmbMemberCount.SelectedIndex = 5;
            _cmbMemberCount.SelectedIndexChanged += OnMemberCountChanged;

            _lblDate = new Label();
            _lblDate.Text = "付款日期：";
            _lblDate.AutoSize = true;
            _lblDate.ForeColor = Color.FromArgb(51, 65, 85);

            _dtpPaymentDate = new DateTimePicker();
            _dtpPaymentDate.Format = DateTimePickerFormat.Custom;
            _dtpPaymentDate.CustomFormat = "yyyy-MM-dd";
            _dtpPaymentDate.ValueChanged += OnInputChanged;

            _btnFetchRate = new RoundedButton();
            _btnFetchRate.Text = "查询当日汇率";
            _btnFetchRate.CornerRadius = 6;
            _btnFetchRate.NormalBackColor = Color.FromArgb(37, 99, 235);
            _btnFetchRate.HoverBackColor = Color.FromArgb(29, 78, 216);
            _btnFetchRate.PressedBackColor = Color.FromArgb(30, 64, 175);
            _btnFetchRate.Font = _fontBtnSmall;
            _btnFetchRate.Click += BtnFetchRate_Click;

            _lblRate = new Label();
            _lblRate.Text = "汇率：";
            _lblRate.AutoSize = true;
            _lblRate.ForeColor = Color.FromArgb(51, 65, 85);

            _txtExchangeRate = new TextBox();
            _txtExchangeRate.Text = "7.2500";
            _txtExchangeRate.BorderStyle = BorderStyle.FixedSingle;
            _txtExchangeRate.TextChanged += OnManualRateChanged;

            _chkActualTotalCny = new CheckBox();
            _chkActualTotalCny.Text = "按实付人民币总价结算 (¥)：";
            _chkActualTotalCny.AutoSize = true;
            _chkActualTotalCny.ForeColor = Color.FromArgb(51, 65, 85);
            _chkActualTotalCny.CheckedChanged += OnActualTotalToggle;

            _txtActualTotalCny = new TextBox();
            _txtActualTotalCny.Text = "720.00";
            _txtActualTotalCny.Enabled = false;
            _txtActualTotalCny.BorderStyle = BorderStyle.FixedSingle;
            _txtActualTotalCny.TextChanged += OnInputChanged;

            _chkWaiveLeaderFee = new CheckBox();
            _chkWaiveLeaderFee.Text = "车头免除固定底费";
            _chkWaiveLeaderFee.AutoSize = true;
            _chkWaiveLeaderFee.ForeColor = Color.FromArgb(51, 65, 85);
            _chkWaiveLeaderFee.CheckedChanged += OnInputChanged;

            _chkLeaderSubsidy = new CheckBox();
            _chkLeaderSubsidy.Text = "成员补贴车头 (元/人)：";
            _chkLeaderSubsidy.AutoSize = true;
            _chkLeaderSubsidy.ForeColor = Color.FromArgb(51, 65, 85);
            _chkLeaderSubsidy.CheckedChanged += OnSubsidyToggle;

            _txtLeaderSubsidy = new TextBox();
            _txtLeaderSubsidy.Text = "5.00";
            _txtLeaderSubsidy.Enabled = false;
            _txtLeaderSubsidy.BorderStyle = BorderStyle.FixedSingle;
            _txtLeaderSubsidy.TextChanged += OnInputChanged;

            _lblRateStatus = new Label();
            _lblRateStatus.Text = "汇率来源：默认汇率（可点击“查询当日汇率”自动拉取）";
            _lblRateStatus.AutoSize = false;
            _lblRateStatus.AutoEllipsis = true;
            _lblRateStatus.ForeColor = Color.FromArgb(100, 116, 139);
            _lblRateStatus.Font = _fontSmall;

            _cardParams.Controls.AddRange(new Control[]
            {
                _lblParamTitle,
                _lblTier, _rbPro, _rbUltra5x, _rbUltra20x,
                _lblCount, _cmbMemberCount,
                _lblDate, _dtpPaymentDate, _btnFetchRate, _lblRate, _txtExchangeRate,
                _chkActualTotalCny, _txtActualTotalCny,
                _chkWaiveLeaderFee, _chkLeaderSubsidy, _txtLeaderSubsidy,
                _lblRateStatus
            });

            // 2) 成员输入卡片
            _cardMembers = new RoundedPanel();
            _cardMembers.Dock = DockStyle.None;
            _cardMembers.Height = S(148);
            _cardMembers.CornerRadius = 10;
            _cardMembers.FillColor = Color.White;
            _cardMembers.BorderColor = Color.FromArgb(220, 227, 238);

            _lblMembersTitle = new Label();
            _lblMembersTitle.Text = "成员列表与 agy 估算成本（美元 USD · 支持本机扫描或 CC Switch）";
            _lblMembersTitle.AutoSize = true;
            _lblMembersTitle.ForeColor = Color.FromArgb(30, 58, 138);
            _lblMembersTitle.Font = _fontBold;
            _cardMembers.Controls.Add(_lblMembersTitle);

            _btnScanUsage = new RoundedButton();
            _btnScanUsage.Text = "扫描本机 agy 用量";
            _btnScanUsage.CornerRadius = 6;
            _btnScanUsage.NormalBackColor = Color.FromArgb(245, 243, 255);
            _btnScanUsage.HoverBackColor = Color.FromArgb(237, 233, 254);
            _btnScanUsage.PressedBackColor = Color.FromArgb(221, 214, 254);
            _btnScanUsage.ForeColor = Color.FromArgb(109, 40, 217);
            _btnScanUsage.BorderColor = Color.FromArgb(196, 181, 253);
            _btnScanUsage.Font = _fontBtnSmall;
            _btnScanUsage.Click += BtnScanUsage_Click;
            _cardMembers.Controls.Add(_btnScanUsage);

            _memberRows = new Panel[6];
            _memberRoleLabels = new Label[6];
            _memberNameBoxes = new TextBox[6];
            _memberCostLabels = new Label[6];
            _memberCostBoxes = new TextBox[6];

            for (int i = 0; i < 6; i++)
            {
                Panel p = new Panel();
                p.BackColor = Color.White;

                Label lblRole = new Label();
                lblRole.Text = i == 0 ? "1·车头" : string.Format("{0}·成员", i + 1);
                lblRole.TextAlign = ContentAlignment.MiddleCenter;
                lblRole.BackColor = i == 0 ? Color.FromArgb(219, 234, 254) : Color.FromArgb(241, 245, 249);
                lblRole.ForeColor = i == 0 ? Color.FromArgb(29, 78, 216) : Color.FromArgb(71, 85, 105);
                lblRole.Font = i == 0 ? _fontRoleLeader : _fontRoleNormal;

                TextBox txtName = new TextBox();
                txtName.BorderStyle = BorderStyle.FixedSingle;
                txtName.Text = i == 0 ? "车头" : string.Format("成员{0}", i + 1);
                txtName.TextChanged += OnInputChanged;

                Label lblCost = new Label();
                lblCost.Text = "agy Cost ($):";
                lblCost.AutoSize = false;
                lblCost.TextAlign = ContentAlignment.MiddleRight;
                lblCost.ForeColor = Color.FromArgb(100, 116, 139);

                TextBox txtCost = new TextBox();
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
                _memberCostLabels[i] = lblCost;
                _memberCostBoxes[i] = txtCost;
                _cardMembers.Controls.Add(p);
            }

            // 3) 三张实时 KPI 卡片行
            _pnlKpiRow = new Panel();
            _pnlKpiRow.Dock = DockStyle.None;
            _pnlKpiRow.Height = S(88);
            _pnlKpiRow.BackColor = Color.FromArgb(241, 245, 249);

            _kpiTotalCard = CreateKpiCard(Color.FromArgb(37, 99, 235), "本月账单总计", out _lblKpiTotalTitle, out _lblKpiTotalVal, out _lblKpiTotalSub);
            _kpiFixedCard = CreateKpiCard(Color.FromArgb(5, 150, 105), "固定底费池（网页端 + 网盘）", out _lblKpiFixedTitle, out _lblKpiFixedVal, out _lblKpiFixedSub);
            _kpiFloatCard = CreateKpiCard(Color.FromArgb(124, 58, 237), "agy 算力浮动池（本机扫描 / CC Switch）", out _lblKpiFloatTitle, out _lblKpiFloatVal, out _lblKpiFloatSub);

            _pnlKpiRow.Controls.Add(_kpiTotalCard);
            _pnlKpiRow.Controls.Add(_kpiFixedCard);
            _pnlKpiRow.Controls.Add(_kpiFloatCard);

            // 4) 条件提示条（仅 0 用量均摊或错误时显示）
            _pnlNotice = new RoundedPanel();
            _pnlNotice.Dock = DockStyle.None;
            _pnlNotice.Height = S(36);
            _pnlNotice.CornerRadius = 8;
            _pnlNotice.FillColor = Color.FromArgb(255, 251, 235);
            _pnlNotice.BorderColor = Color.FromArgb(252, 211, 77);
            _pnlNotice.Visible = false;

            _lblNoticeText = new Label();
            _lblNoticeText.Dock = DockStyle.Fill;
            _lblNoticeText.Padding = UiDpi.Pad(12, 0, 12, 0, _dpiScale);
            _lblNoticeText.TextAlign = ContentAlignment.MiddleLeft;
            _lblNoticeText.AutoEllipsis = true;
            _lblNoticeText.ForeColor = Color.FromArgb(146, 64, 14);
            _lblNoticeText.Font = _fontNotice;
            _pnlNotice.Controls.Add(_lblNoticeText);

            // 5) 底部按钮栏（由 LayoutPageCalc 统一定位在底部，彻底避免 Dock 重入重叠）
            _pnlActions = new Panel();
            _pnlActions.Dock = DockStyle.None;
            _pnlActions.Height = S(54);
            _pnlActions.BackColor = Color.FromArgb(241, 245, 249);

            _btnCopyBill = CreateModernActionButton("一键复制群账单", Color.FromArgb(37, 99, 235), Color.FromArgb(29, 78, 216), Color.White, Color.Transparent);
            _btnCopyBill.Click += BtnCopyBill_Click;

            _btnCopyPng = CreateModernActionButton("复制 PNG 账单图", Color.FromArgb(13, 148, 136), Color.FromArgb(15, 118, 110), Color.White, Color.Transparent);
            _btnCopyPng.Click += BtnCopyPng_Click;

            _btnExportPng = CreateModernActionButton("保存 PNG 账单图", Color.FromArgb(5, 150, 105), Color.FromArgb(4, 120, 87), Color.White, Color.Transparent);
            _btnExportPng.Click += BtnExportPng_Click;

            _btnExportCsv = CreateModernActionButton("导出 CSV (Excel)", Color.FromArgb(124, 58, 237), Color.FromArgb(109, 40, 217), Color.White, Color.Transparent);
            _btnExportCsv.Click += BtnExportCsv_Click;

            _btnClearCosts = CreateModernActionButton("清空花费", Color.White, Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85), Color.FromArgb(203, 213, 225));
            _btnClearCosts.Click += BtnClearCosts_Click;

            _btnResetConfig = CreateModernActionButton("重置默认设置", Color.White, Color.FromArgb(254, 242, 242), Color.FromArgb(185, 28, 28), Color.FromArgb(252, 165, 165));
            _btnResetConfig.Click += BtnResetConfig_Click;

            _pnlActions.Controls.AddRange(new Control[]
            {
                _btnCopyBill, _btnCopyPng, _btnExportPng, _btnExportCsv, _btnClearCosts, _btnResetConfig
            });

            // 6) 结果表格圆角容器
            _cardTable = new RoundedPanel();
            _cardTable.Dock = DockStyle.None;
            _cardTable.CornerRadius = 10;
            _cardTable.FillColor = Color.White;
            _cardTable.BorderColor = Color.FromArgb(220, 227, 238);
            _cardTable.Padding = UiDpi.Pad(10, 8, 10, 8, _dpiScale);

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
            _dgvResults.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _dgvResults.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            _dgvResults.ColumnHeadersHeight = S(36);
            _dgvResults.RowTemplate.Height = S(32);
            _dgvResults.EnableHeadersVisualStyles = false;
            _dgvResults.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 252);
            _dgvResults.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(71, 85, 105);
            _dgvResults.ColumnHeadersDefaultCellStyle.Font = _fontGridHeader;
            _dgvResults.DefaultCellStyle.Font = _fontRegular;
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

            _cardTable.Controls.Add(_dgvResults);

            // 7) 中部可滚动主体容器（由 LayoutPageCalc 显式定位与计算高度，绝不压扁表格或重叠底部按钮）
            _pnlCalcScroll = new Panel();
            _pnlCalcScroll.Dock = DockStyle.None;
            _pnlCalcScroll.AutoScroll = true;
            _pnlCalcScroll.BackColor = Color.FromArgb(241, 245, 249);

            _pnlCalcScroll.Controls.Add(_cardParams);
            _pnlCalcScroll.Controls.Add(_cardMembers);
            _pnlCalcScroll.Controls.Add(_pnlKpiRow);
            _pnlCalcScroll.Controls.Add(_pnlNotice);
            _pnlCalcScroll.Controls.Add(_cardTable);

            _pageCalc.Controls.Add(_pnlCalcScroll);
            _pageCalc.Controls.Add(_pnlActions);
        }

        private RoundedPanel CreateKpiCard(Color accentColor, string title, out Label titleLabel, out Label valLabel, out Label subLabel)
        {
            RoundedPanel card = new RoundedPanel();
            card.CornerRadius = 10;
            card.FillColor = Color.White;
            card.BorderColor = Color.FromArgb(220, 227, 238);
            card.LeftAccentColor = accentColor;

            titleLabel = new Label();
            titleLabel.Text = title;
            titleLabel.AutoSize = false;
            titleLabel.AutoEllipsis = true;
            titleLabel.ForeColor = Color.FromArgb(100, 116, 139);
            titleLabel.Font = _fontKpiTitle;

            valLabel = new Label();
            valLabel.Text = "¥0.00";
            valLabel.AutoSize = false;
            valLabel.AutoEllipsis = true;
            valLabel.ForeColor = accentColor;
            valLabel.Font = _fontKpiVal;

            subLabel = new Label();
            subLabel.Text = "";
            subLabel.AutoSize = false;
            subLabel.AutoEllipsis = true;
            subLabel.ForeColor = Color.FromArgb(100, 116, 139);
            subLabel.Font = _fontKpiSub;

            card.Controls.Add(titleLabel);
            card.Controls.Add(valLabel);
            card.Controls.Add(subLabel);
            return card;
        }

        private void ApplyAllLayouts()
        {
            if (_isApplyingLayout || _headerBanner == null)
            {
                return;
            }
            _isApplyingLayout = true;
            this.SuspendLayout();
            try
            {
                LayoutHeaderNav();
                LayoutNoticeAndTable();
                LayoutPageCalc();
                LayoutDocsHeader();
            }
            finally
            {
                this.ResumeLayout(true);
                _isApplyingLayout = false;
            }
        }

        private void LayoutHeaderNav()
        {
            if (_headerBanner == null || _btnNavCalc == null || _btnNavDocs == null)
            {
                return;
            }

            _headerBanner.DpiScale = _dpiScale;
            _headerBanner.FontScale = _fontScaleFactor;

            int bannerH = _headerBanner.CalculatePreferredHeight(_dpiScale);
            if (_headerBanner.Height != bannerH)
            {
                _headerBanner.Height = bannerH;
            }

            int btnH = Math.Max(S(34), _fontNavBold.Height + S(12));
            int wDocs = UiDpi.MeasureButtonWidth(_btnNavDocs.Text, _fontNavBold, 34, _dpiScale);
            int wCalc = UiDpi.MeasureButtonWidth(_btnNavCalc.Text, _fontNavBold, 34, _dpiScale);
            int corner = Math.Max(14, (int)Math.Round((btnH / _dpiScale) / 2f));
            _btnNavCalc.CornerRadius = corner;
            _btnNavDocs.CornerRadius = corner;

            int rightPad = S(18);
            int gap = S(10);
            int y = (bannerH - btnH) / 2;
            int bannerW = Math.Max(S(400), _headerBanner.ClientSize.Width);
            int docsX = Math.Max(S(10), bannerW - rightPad - wDocs);
            int calcX = Math.Max(S(10), docsX - gap - wCalc);

            _btnNavDocs.SetBounds(docsX, y, wDocs, btnH);
            _btnNavCalc.SetBounds(calcX, y, wCalc, btnH);
            _headerBanner.Invalidate();
        }

        private Size GetControlLayoutSize(Control c)
        {
            if (c is Label || c is RadioButton || c is CheckBox)
            {
                return c.GetPreferredSize(Size.Empty);
            }
            return c.Size;
        }

        private int LayoutControlGroups(Control[][] groups, int startX, int startY, int maxWidth, int groupGap, int rowGap)
        {
            int curY = startY;
            int index = 0;

            while (index < groups.Length)
            {
                int rowStart = index;
                int curW = 0;
                int rowMaxH = 0;
                int countInRow = 0;

                while (index < groups.Length)
                {
                    Control[] g = groups[index];
                    int gw = 0;
                    int gh = 0;
                    for (int k = 0; k < g.Length; k++)
                    {
                        Size sz = GetControlLayoutSize(g[k]);
                        gw += sz.Width;
                        if (k > 0)
                        {
                            gw += (g[k] is RadioButton && g[k - 1] is RadioButton) ? S(12) : S(6);
                        }
                        if (sz.Height > gh)
                        {
                            gh = sz.Height;
                        }
                    }

                    int nextW = countInRow == 0 ? gw : (curW + groupGap + gw);
                    if (countInRow > 0 && nextW > maxWidth)
                    {
                        break;
                    }

                    curW = nextW;
                    if (gh > rowMaxH)
                    {
                        rowMaxH = gh;
                    }
                    countInRow++;
                    index++;
                }

                int x = startX;
                for (int gi = rowStart; gi < index; gi++)
                {
                    Control[] g = groups[gi];
                    for (int k = 0; k < g.Length; k++)
                    {
                        Control c = g[k];
                        Size sz = GetControlLayoutSize(c);
                        int cy = curY + (rowMaxH - sz.Height) / 2;
                        c.Location = new Point(x, cy);
                        x += sz.Width;
                        if (k < g.Length - 1)
                        {
                            x += (g[k + 1] is RadioButton && c is RadioButton) ? S(12) : S(6);
                        }
                    }
                    x += groupGap;
                }

                curY += rowMaxH + rowGap;
            }

            return curY;
        }

        private void LayoutParamCard()
        {
            if (_cardParams == null || _cardParams.ClientSize.Width < 120)
            {
                return;
            }

            _cmbMemberCount.Width = S(78);
            _dtpPaymentDate.Width = S(126);
            _txtExchangeRate.Width = S(82);
            _txtActualTotalCny.Width = S(96);
            _txtLeaderSubsidy.Width = S(72);

            int inputH = Math.Max(S(24), _txtExchangeRate.PreferredHeight);
            _btnFetchRate.Size = new Size(
                UiDpi.MeasureButtonWidth(_btnFetchRate.Text, _fontBtnSmall, 26, _dpiScale),
                Math.Max(S(28), inputH + S(4)));

            int padX = S(16);
            int availW = Math.Max(S(300), _cardParams.ClientSize.Width - padX * 2);

            _lblParamTitle.Location = new Point(padX, S(10));
            int titleH = _lblParamTitle.GetPreferredSize(Size.Empty).Height;
            int cy = S(10) + titleH + S(8);

            Control[][] line1Groups = new Control[][]
            {
                new Control[] { _lblTier, _rbPro, _rbUltra5x, _rbUltra20x },
                new Control[] { _lblCount, _cmbMemberCount },
                new Control[] { _lblDate, _dtpPaymentDate, _btnFetchRate },
                new Control[] { _lblRate, _txtExchangeRate }
            };
            cy = LayoutControlGroups(line1Groups, padX, cy, availW, S(18), S(8));

            Control[][] line2Groups = new Control[][]
            {
                new Control[] { _chkActualTotalCny, _txtActualTotalCny },
                new Control[] { _chkWaiveLeaderFee },
                new Control[] { _chkLeaderSubsidy, _txtLeaderSubsidy }
            };
            cy = LayoutControlGroups(line2Groups, padX, cy, availW, S(18), S(8));

            int statusH = Math.Max(S(20), _fontSmall.Height + S(4));
            _lblRateStatus.SetBounds(padX, cy, availW, statusH);

            int targetH = _lblRateStatus.Bottom + S(10);
            if (_cardParams.Height != targetH)
            {
                _cardParams.Height = targetH;
            }
        }

        private void LayoutMemberCard()
        {
            if (_cardMembers == null || _cardMembers.ClientSize.Width < 120 || _memberRows == null)
            {
                return;
            }

            int padX = S(16);
            int colGap = S(24);
            int availW = Math.Max(S(400), _cardMembers.ClientSize.Width - padX * 2);
            int colW = Math.Max(S(240), (availW - colGap) / 2);

            _lblMembersTitle.Location = new Point(padX, S(10));
            int titleH = _lblMembersTitle.GetPreferredSize(Size.Empty).Height;
            int scanBtnH = Math.Max(S(26), _fontBtnSmall.Height + S(8));
            int scanBtnW = UiDpi.MeasureButtonWidth(_btnScanUsage.Text, _fontBtnSmall, 24, _dpiScale);
            int headerRowH = Math.Max(titleH, scanBtnH);
            _lblMembersTitle.Location = new Point(padX, S(10) + (headerRowH - titleH) / 2);
            _btnScanUsage.SetBounds(
                Math.Max(padX + S(120), _cardMembers.ClientSize.Width - padX - scanBtnW),
                S(10) + (headerRowH - scanBtnH) / 2,
                scanBtnW,
                scanBtnH);

            int inputH = Math.Max(S(24), _memberNameBoxes[0].PreferredHeight);
            int roleW = Math.Max(S(68), TextRenderer.MeasureText("6·成员", _fontRoleLeader).Width + S(16));
            int roleH = Math.Max(inputH, Math.Max(S(24), _fontRoleLeader.Height + S(8)));
            int costLabelW = TextRenderer.MeasureText("agy Cost ($):", _fontRegular).Width + S(2);
            int costLabelH = Math.Max(inputH, _fontRegular.Height + S(4));
            int costW = Math.Max(S(96), Math.Min(S(150), (int)(colW * 0.28f)));
            int rowH = Math.Max(S(32), Math.Max(inputH, roleH) + S(6));
            int rowGap = S(6);
            int startY = S(10) + headerRowH + S(8);

            for (int i = 0; i < 6; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int rx = col == 0 ? padX : padX + colW + colGap;
                int ry = startY + row * (rowH + rowGap);

                _memberRows[i].SetBounds(rx, ry, colW, rowH);

                int nameX = roleW + S(8);
                int costBoxX = colW - costW;
                int costLblX = costBoxX - S(6) - costLabelW;
                int nameW = Math.Max(S(70), costLblX - S(10) - nameX);

                _memberRoleLabels[i].SetBounds(0, (rowH - roleH) / 2, roleW, roleH);
                _memberNameBoxes[i].SetBounds(nameX, (rowH - inputH) / 2, nameW, inputH);
                _memberCostLabels[i].SetBounds(costLblX, (rowH - costLabelH) / 2, costLabelW, costLabelH);
                _memberCostBoxes[i].SetBounds(costBoxX, (rowH - inputH) / 2, costW, inputH);
            }

            int targetH = startY + 3 * rowH + 2 * rowGap + S(10);
            if (_cardMembers.Height != targetH)
            {
                _cardMembers.Height = targetH;
            }
        }

        private void LayoutKpiCards()
        {
            if (_pnlKpiRow == null || _kpiTotalCard == null)
            {
                return;
            }

            int hTitle = _fontKpiTitle.Height + S(2);
            int hVal = _fontKpiVal.Height + S(2);
            int hSub = _fontKpiSub.Height + S(2);
            int padTop = S(10);
            int g1 = S(2);
            int g2 = S(4);
            int padBottom = S(10);
            int cardH = padTop + hTitle + g1 + hVal + g2 + hSub + padBottom;

            if (_pnlKpiRow.Height != cardH)
            {
                _pnlKpiRow.Height = cardH;
            }

            int w = _pnlKpiRow.ClientSize.Width;
            if (w <= 60)
            {
                return;
            }

            int gap = S(12);
            int cardW = (w - gap * 2) / 3;

            RoundedPanel[] cards = new RoundedPanel[] { _kpiTotalCard, _kpiFixedCard, _kpiFloatCard };
            Label[] titles = new Label[] { _lblKpiTotalTitle, _lblKpiFixedTitle, _lblKpiFloatTitle };
            Label[] vals = new Label[] { _lblKpiTotalVal, _lblKpiFixedVal, _lblKpiFloatVal };
            Label[] subs = new Label[] { _lblKpiTotalSub, _lblKpiFixedSub, _lblKpiFloatSub };

            for (int i = 0; i < 3; i++)
            {
                int cx = i * (cardW + gap);
                int cw = (i == 2) ? (w - cx) : cardW;
                cards[i].SetBounds(cx, 0, cw, cardH);

                int innerX = S(16);
                int innerW = Math.Max(40, cw - S(28));
                int y1 = padTop;
                int y2 = y1 + hTitle + g1;
                int y3 = y2 + hVal + g2;

                titles[i].SetBounds(innerX, y1, innerW, hTitle);
                vals[i].SetBounds(innerX, y2, innerW, hVal);
                subs[i].SetBounds(innerX, y3, innerW, hSub);
            }
        }

        private void LayoutPageCalc()
        {
            if (_isLayingOutPageCalc || _pageCalc == null || _pnlCalcScroll == null || _pnlActions == null)
            {
                return;
            }
            if (_pageCalc.ClientSize.Width < 120 || _pageCalc.ClientSize.Height < 120)
            {
                return;
            }

            _isLayingOutPageCalc = true;
            _pageCalc.SuspendLayout();
            try
            {
                Padding pad = _pageCalc.Padding;
                int innerW = Math.Max(S(240), _pageCalc.ClientSize.Width - pad.Horizontal);
                int innerH = Math.Max(S(160), _pageCalc.ClientSize.Height - pad.Vertical);

                _pnlActions.Width = innerW;
                LayoutActionBar();
                int actionsH = _pnlActions.Height;
                int scrollH = Math.Max(S(100), innerH - actionsH);

                _pnlCalcScroll.SetBounds(pad.Left, pad.Top, innerW, scrollH);
                _pnlActions.SetBounds(pad.Left, pad.Top + scrollH, innerW, actionsH);
                LayoutCalcScrollContent();
            }
            finally
            {
                _pageCalc.ResumeLayout(true);
                _isLayingOutPageCalc = false;
            }
        }

        private void LayoutNoticeAndTable()
        {
            if (_pageCalc != null)
            {
                _pageCalc.Padding = UiDpi.Pad(16, 12, 16, 10, _dpiScale);
            }
            if (_pageDocs != null)
            {
                _pageDocs.Padding = UiDpi.Pad(16, 12, 16, 12, _dpiScale);
            }

            if (_pnlNotice != null)
            {
                _pnlNotice.Height = Math.Max(S(36), _fontNotice.Height + S(14));
            }
            if (_lblNoticeText != null)
            {
                _lblNoticeText.Padding = UiDpi.Pad(12, 0, 12, 0, _dpiScale);
            }
            if (_cardTable != null)
            {
                _cardTable.Padding = UiDpi.Pad(10, 8, 10, 8, _dpiScale);
            }
            if (_dgvResults != null)
            {
                _dgvResults.ColumnHeadersHeight = Math.Max(S(36), _fontGridHeader.Height + S(14));
                int rowH = Math.Max(S(32), _fontRegular.Height + S(12));
                _dgvResults.RowTemplate.Height = rowH;
                for (int i = 0; i < _dgvResults.Rows.Count; i++)
                {
                    _dgvResults.Rows[i].Height = rowH;
                }
            }
        }

        private void LayoutCalcScrollContent()
        {
            if (_isLayingOutCalcScroll || _pnlCalcScroll == null || _pnlCalcScroll.Width < 120)
            {
                return;
            }

            _isLayingOutCalcScroll = true;
            _pnlCalcScroll.SuspendLayout();
            try
            {
                int hostW = _pnlCalcScroll.Width;
                int hostH = _pnlCalcScroll.Height;
                int gap = S(8);
                int minTableH = _dgvResults.ColumnHeadersHeight + _dgvResults.RowTemplate.Height * 7 + _cardTable.Padding.Vertical + S(8);

                int availW = Math.Max(S(360), hostW);
                bool needVScroll = false;
                int totalContentH = 0;

                for (int pass = 0; pass < 2; pass++)
                {
                    int y = 0;
                    _cardParams.Width = availW;
                    LayoutParamCard();
                    y += _cardParams.Height + gap;

                    _cardMembers.Width = availW;
                    LayoutMemberCard();
                    y += _cardMembers.Height + gap;

                    _pnlKpiRow.Width = availW;
                    LayoutKpiCards();
                    y += _pnlKpiRow.Height + gap;

                    if (_pnlNotice.Visible)
                    {
                        y += _pnlNotice.Height + gap;
                    }

                    int remainingH = hostH - y;
                    int tableH = Math.Max(minTableH, remainingH);
                    totalContentH = y + tableH;

                    if (pass == 0 && totalContentH > hostH)
                    {
                        needVScroll = true;
                        availW = Math.Max(S(360), hostW - SystemInformation.VerticalScrollBarWidth - S(4));
                        continue;
                    }

                    int originY = 0;
                    if (needVScroll)
                    {
                        Point curScroll = _pnlCalcScroll.AutoScrollPosition;
                        int minOffset = Math.Min(0, hostH - (totalContentH + S(4)));
                        originY = Math.Max(minOffset, Math.Min(0, curScroll.Y));
                    }

                    int curY = originY;
                    _cardParams.Location = new Point(0, curY);
                    curY += _cardParams.Height + gap;

                    _cardMembers.Location = new Point(0, curY);
                    curY += _cardMembers.Height + gap;

                    _pnlKpiRow.Location = new Point(0, curY);
                    curY += _pnlKpiRow.Height + gap;

                    if (_pnlNotice.Visible)
                    {
                        _pnlNotice.SetBounds(0, curY, availW, _pnlNotice.Height);
                        curY += _pnlNotice.Height + gap;
                    }

                    _cardTable.SetBounds(0, curY, availW, tableH);
                    break;
                }

                _pnlCalcScroll.AutoScrollMinSize = needVScroll
                    ? new Size(0, totalContentH + S(4))
                    : Size.Empty;
            }
            finally
            {
                _pnlCalcScroll.ResumeLayout(true);
                _isLayingOutCalcScroll = false;
            }
        }

        private void LayoutActionBar()
        {
            if (_pnlActions == null || _btnCopyBill == null || _pnlActions.ClientSize.Width < 120)
            {
                return;
            }

            RoundedButton[] btns = new RoundedButton[]
            {
                _btnCopyBill, _btnCopyPng, _btnExportPng, _btnExportCsv, _btnClearCosts, _btnResetConfig
            };

            int availW = _pnlActions.ClientSize.Width;
            int btnH = Math.Max(S(36), _fontBtn.Height + S(14));
            int gap = S(10);
            int groupGap = S(22);
            int vGap = S(8);
            int topPad = S(10);
            int bottomPad = S(6);

            int[] widths = new int[btns.Length];
            for (int i = 0; i < btns.Length; i++)
            {
                widths[i] = UiDpi.MeasureButtonWidth(btns[i].Text, _fontBtn, 28, _dpiScale);
            }

            int x = 0;
            int y = topPad;
            int rows = 1;

            for (int i = 0; i < btns.Length; i++)
            {
                int w = widths[i];
                int spaceBefore = (i == 0) ? 0 : (i == 4 ? groupGap : gap);
                if (x > 0 && x + spaceBefore + w > availW)
                {
                    x = 0;
                    y += btnH + vGap;
                    rows++;
                }
                else
                {
                    x += spaceBefore;
                }

                btns[i].SetBounds(x, y, w, btnH);
                x += w;
            }

            int targetH = topPad + rows * btnH + (rows - 1) * vGap + bottomPad;
            if (_pnlActions.Height != targetH)
            {
                _pnlActions.Height = targetH;
            }
        }

        private void LayoutDocsHeader()
        {
            if (_pnlDocsTop == null || _btnOpenOfficialDoc == null || _btnCopyGuide == null || _lblDocsTip == null)
            {
                return;
            }

            int availW = Math.Max(S(400), _pnlDocsTop.ClientSize.Width);
            int btnH = Math.Max(S(34), _fontBtnSmall.Height + S(14));
            int wOpen = UiDpi.MeasureButtonWidth(_btnOpenOfficialDoc.Text, _fontBtnSmall, 28, _dpiScale);
            int wCopy = UiDpi.MeasureButtonWidth(_btnCopyGuide.Text, _fontBtnSmall, 28, _dpiScale);
            int gap = S(10);

            int copyX = Math.Max(S(10), availW - wCopy);
            int openX = Math.Max(S(10), copyX - gap - wOpen);
            int tipW = Math.Max(S(180), openX - S(16));

            Size tipSize = TextRenderer.MeasureText(
                _lblDocsTip.Text,
                _fontRegular,
                new Size(tipW, 0),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
            int tipH = Math.Max(btnH, tipSize.Height + S(6));
            int rowH = Math.Max(btnH, tipH) + S(12);

            _lblDocsTip.SetBounds(S(2), (rowH - tipSize.Height) / 2, tipW, tipSize.Height + S(4));
            _btnOpenOfficialDoc.SetBounds(openX, (rowH - btnH) / 2, wOpen, btnH);
            _btnCopyGuide.SetBounds(copyX, (rowH - btnH) / 2, wCopy, btnH);

            if (_pnlDocsTop.Height != rowH)
            {
                _pnlDocsTop.Height = rowH;
            }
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
            Color normalBg,
            Color hoverBg,
            Color foreColor,
            Color borderColor)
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

        private void BuildDocsPage()
        {
            _pnlDocsTop = new Panel();
            _pnlDocsTop.Dock = DockStyle.Top;
            _pnlDocsTop.Height = S(48);
            _pnlDocsTop.BackColor = Color.FromArgb(241, 245, 249);
            _pnlDocsTop.SizeChanged += delegate { if (!_isApplyingLayout) LayoutDocsHeader(); };

            _lblDocsTip = new Label();
            _lblDocsTip.Text = "以下分账规则严格依据 Google 官方限额文档制定，建议上车前发送给全员确认：";
            _lblDocsTip.AutoSize = false;
            _lblDocsTip.ForeColor = Color.FromArgb(71, 85, 105);

            _btnOpenOfficialDoc = new RoundedButton();
            _btnOpenOfficialDoc.Text = "打开 Google 官方文档 ↗";
            _btnOpenOfficialDoc.CornerRadius = 7;
            _btnOpenOfficialDoc.NormalBackColor = Color.White;
            _btnOpenOfficialDoc.HoverBackColor = Color.FromArgb(239, 246, 255);
            _btnOpenOfficialDoc.PressedBackColor = Color.FromArgb(219, 234, 254);
            _btnOpenOfficialDoc.ForeColor = Color.FromArgb(37, 99, 235);
            _btnOpenOfficialDoc.BorderColor = Color.FromArgb(147, 197, 253);
            _btnOpenOfficialDoc.Font = _fontBtnSmall;
            _btnOpenOfficialDoc.Click += delegate { OpenOfficialUrl(); };

            _btnCopyGuide = new RoundedButton();
            _btnCopyGuide.Text = "复制完整群规与公约文本";
            _btnCopyGuide.CornerRadius = 7;
            _btnCopyGuide.NormalBackColor = Color.FromArgb(37, 99, 235);
            _btnCopyGuide.HoverBackColor = Color.FromArgb(29, 78, 216);
            _btnCopyGuide.PressedBackColor = Color.FromArgb(30, 64, 175);
            _btnCopyGuide.ForeColor = Color.White;
            _btnCopyGuide.Font = _fontBtnSmall;
            _btnCopyGuide.Click += delegate
            {
                TryCopyTextToClipboard(
                    DocsContent.BuildPlainTextFullGuide(),
                    "完整群规与安全公约已复制到剪贴板，可直接粘贴到群公告。");
            };

            _pnlDocsTop.Controls.Add(_lblDocsTip);
            _pnlDocsTop.Controls.Add(_btnOpenOfficialDoc);
            _pnlDocsTop.Controls.Add(_btnCopyGuide);

            _pnlDocsScroll = new FlowLayoutPanel();
            _pnlDocsScroll.Dock = DockStyle.Fill;
            _pnlDocsScroll.FlowDirection = FlowDirection.TopDown;
            _pnlDocsScroll.WrapContents = false;
            _pnlDocsScroll.AutoScroll = true;
            _pnlDocsScroll.AutoScrollMargin = UiDpi.Sz(0, 16, _dpiScale);
            _pnlDocsScroll.Padding = UiDpi.Pad(0, 4, 0, 8, _dpiScale);
            _pnlDocsScroll.BackColor = Color.FromArgb(241, 245, 249);
            _pnlDocsScroll.SizeChanged += delegate { LayoutDocsCards(); };

            BuildDocsCards();

            _pageDocs.Controls.Add(_pnlDocsScroll);
            _pageDocs.Controls.Add(_pnlDocsTop);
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
                card.Margin = UiDpi.Pad(0, 0, 0, 12, _dpiScale);

                Label lblTitle = new Label();
                lblTitle.Text = sections[i].Title;
                lblTitle.ForeColor = isDanger ? Color.FromArgb(185, 28, 28) : Color.FromArgb(30, 41, 59);
                lblTitle.Font = _fontDocTitle;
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
                    hlLbl.Text = "官方锚定结论：Pro ($19.99) 以 Plus ($4.99) 锚定固定底费，溢价 $15.00 按 agy 用量分摊；Ultra 5x ($99.99) / 20x ($199.99) 以 Pro ($19.99) 锚定固定底费，溢价 $80 / $180 按 agy 用量分摊。";
                    hlLbl.ForeColor = Color.FromArgb(30, 64, 175);
                    hlLbl.Font = _fontDocHighlight;
                    hl.Controls.Add(hlLbl);
                    card.Controls.Add(hl);

                    LinkLabel lnk = new LinkLabel();
                    lnk.Text = "查看 Google 官方文档：" + DocsContent.OfficialHelpUrl;
                    lnk.LinkColor = Color.FromArgb(37, 99, 235);
                    lnk.Font = _fontDocLink;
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
                    hlLbl.Text = "核心公式：个人本月应付 = (基准底费 ÷ N) + agy 算力溢价池 × (个人 agy Cost ÷ 全车 agy 总 Cost)  |  Pro: $4.99 + $15  |  Ultra: $19.99 + $80/$180";
                    hlLbl.ForeColor = Color.FromArgb(15, 23, 42);
                    hlLbl.Font = _fontDocFormula;
                    hl.Controls.Add(hlLbl);
                    card.Controls.Add(hl);

                    info.HighlightBox = hl;
                    info.HighlightLabel = hlLbl;
                }

                Label lblBody = new Label();
                lblBody.Text = sections[i].Body;
                lblBody.ForeColor = isDanger ? Color.FromArgb(127, 29, 29) : Color.FromArgb(51, 65, 85);
                lblBody.Font = _fontDocBody;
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
            if (_isLayingOutDocs || _pnlDocsScroll == null || _docCards.Count == 0 || _pnlDocsScroll.ClientSize.Width < S(260))
            {
                return;
            }

            _isLayingOutDocs = true;
            _pnlDocsScroll.AutoScrollPosition = new Point(0, 0);
            _pnlDocsScroll.AutoScrollMargin = UiDpi.Sz(0, 16, _dpiScale);
            _pnlDocsScroll.Padding = UiDpi.Pad(0, 4, 0, 8, _dpiScale);
            _pnlDocsScroll.SuspendLayout();
            try
            {
                int sbWidth = SystemInformation.VerticalScrollBarWidth;
                int availW = Math.Min(_pnlDocsScroll.Width - sbWidth - S(18), _pnlDocsScroll.ClientSize.Width - S(18));
                if (availW < S(360))
                {
                    availW = S(360);
                }

                int innerPadX = S(20);
                int contentW = availW - innerPadX * 2;
                TextFormatFlags flags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

                for (int i = 0; i < _docCards.Count; i++)
                {
                    DocCardLayoutInfo info = _docCards[i];
                    info.Card.Margin = UiDpi.Pad(0, 0, 0, 12, _dpiScale);
                    int cy = S(14);

                    Size titleSize = TextRenderer.MeasureText(
                        info.TitleLabel.Text,
                        info.TitleLabel.Font,
                        new Size(contentW, 0),
                        flags);
                    info.TitleLabel.SetBounds(innerPadX, cy, contentW, Math.Max(S(22), titleSize.Height + S(4)));
                    cy += info.TitleLabel.Height + S(8);

                    if (info.HighlightBox != null && info.HighlightLabel != null)
                    {
                        int hlPadX = S(12);
                        int hlPadY = S(8);
                        int hlInnerW = contentW - hlPadX * 2;
                        Size hlSize = TextRenderer.MeasureText(
                            info.HighlightLabel.Text,
                            info.HighlightLabel.Font,
                            new Size(hlInnerW, 0),
                            flags);
                        int hlH = hlSize.Height + hlPadY * 2 + S(2);
                        info.HighlightLabel.SetBounds(hlPadX, hlPadY, hlInnerW, hlSize.Height + S(4));
                        info.HighlightBox.SetBounds(innerPadX, cy, contentW, hlH);
                        cy += hlH + S(10);
                    }

                    Size bodySize = TextRenderer.MeasureText(
                        info.BodyLabel.Text,
                        info.BodyLabel.Font,
                        new Size(contentW, 0),
                        flags);
                    info.BodyLabel.SetBounds(innerPadX, cy, contentW, bodySize.Height + S(10));
                    cy += info.BodyLabel.Height + S(6);

                    if (info.ExtraLink != null)
                    {
                        info.ExtraLink.Location = new Point(innerPadX, cy);
                        cy += Math.Max(S(24), info.ExtraLink.PreferredHeight + S(6));
                    }

                    int cardH = cy + S(12);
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
            _rbPro.Checked = (cfg.Tier == "Pro");
            _rbUltra5x.Checked = (cfg.Tier != "Pro" && cfg.Tier != "Ultra20x");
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
            _agyBrainDir = cfg.AgyBrainDir ?? "";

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
            cfg.Tier = _rbPro.Checked ? "Pro" : (_rbUltra20x.Checked ? "Ultra20x" : "Ultra5x");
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
            cfg.AgyBrainDir = _agyBrainDir ?? "";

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

        private void OnTierChanged(object sender, EventArgs e)
        {
            RadioButton rb = sender as RadioButton;
            if (rb != null && !rb.Checked)
            {
                return;
            }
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

        private bool TryBuildRequest(bool showValidationAlert, out CalculationRequest req, out string validationError)
        {
            validationError = null;
            req = new CalculationRequest();
            req.Tier = _rbPro.Checked ? PlanTier.Pro : (_rbUltra20x.Checked ? PlanTier.Ultra20x : PlanTier.Ultra5x);
            req.PaymentDate = _dtpPaymentDate.Value.Date;
            req.RateSourceNote = _rateSourceNote;
            req.UseActualTotalCny = _chkActualTotalCny.Checked;
            req.WaiveLeaderFixedFee = _chkWaiveLeaderFee.Checked;
            req.EnableLeaderSubsidy = _chkLeaderSubsidy.Checked;

            decimal rate;
            if (!TryParseNonNegativeDecimal(_txtExchangeRate.Text, out rate) || rate <= 0m)
            {
                validationError = "请输入大于 0 的有效汇率。";
                if (showValidationAlert)
                {
                    MessageBox.Show(validationError, "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                return false;
            }
            req.ExchangeRate = rate;

            if (req.UseActualTotalCny)
            {
                decimal actualCny;
                if (!TryParseNonNegativeDecimal(_txtActualTotalCny.Text, out actualCny) || actualCny <= 0m)
                {
                    validationError = "请输入大于 0 的实付人民币总价。";
                    if (showValidationAlert)
                    {
                        MessageBox.Show(validationError, "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                    validationError = "请输入有效的车头管理补贴金额（>= 0）。";
                    if (showValidationAlert)
                    {
                        MessageBox.Show(validationError, "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                    validationError = string.Format("第 {0} 位成员的 agy 成本格式无效，请输入大于等于 0 的数字。", i + 1);
                    if (showValidationAlert)
                    {
                        MessageBox.Show(validationError, "输入校验", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            string validationError;
            if (!TryBuildRequest(showValidationAlert, out req, out validationError))
            {
                _lastResult = null;
                bool wasVisible = _pnlNotice.Visible;
                _pnlNotice.Visible = true;
                _pnlNotice.FillColor = Color.FromArgb(254, 242, 242);
                _pnlNotice.BorderColor = Color.FromArgb(252, 165, 165);
                _lblNoticeText.ForeColor = Color.FromArgb(185, 28, 28);
                _lblNoticeText.Text = string.IsNullOrEmpty(validationError)
                    ? "输入数值暂不完整或格式有误，请检查汇率、实付金额与各成员 agy 成本。"
                    : validationError;
                if (!wasVisible)
                {
                    LayoutCalcScrollContent();
                }
                return false;
            }

            CalculationResult res = Calculator.Calculate(req);
            _lastResult = res;

            // 更新 3 张实时 KPI 卡片
            _lblKpiTotalVal.Text = string.Format("¥{0:F2}", res.EffectiveTotalCny);
            _lblKpiTotalSub.Text = res.Request.UseActualTotalCny
                ? string.Format("官方基准 ${0:F2} · 等效汇率 {1:F4}", res.OfficialTotalUsd, res.ImpliedExchangeRate)
                : string.Format("官方基准 ${0:F2} · 汇率 {1:F4}", res.OfficialTotalUsd, res.Request.ExchangeRate);

            _lblKpiFixedTitle.Text = "固定底费池（网页端 + 网盘）";
            _lblKpiFixedVal.Text = string.Format("¥{0:F2}", res.EffectiveFixedPoolCny);
            _lblKpiFixedSub.Text = string.Format("锚定 {0} ${1:F2} ({2} 人均摊)", res.FixedAnchorLabel, res.OfficialFixedPoolUsd, res.Items.Count);

            _lblKpiFloatTitle.Text = "agy 算力浮动池（CC Switch）";
            _lblKpiFloatVal.Text = string.Format("¥{0:F2}", res.EffectiveFloatPoolCny);
            _lblKpiFloatSub.Text = string.Format("溢价池 ${0:F2} · 全车 agy 总耗 ${1:F2}", res.OfficialFloatPoolUsd, res.TotalAgyCostUsd);

            // 更新条件提示条
            bool prevNoticeVisible = _pnlNotice.Visible;
            if (res.IsZeroAgyFallback)
            {
                _pnlNotice.Visible = true;
                _pnlNotice.FillColor = Color.FromArgb(255, 251, 235);
                _pnlNotice.BorderColor = Color.FromArgb(252, 211, 77);
                _lblNoticeText.ForeColor = Color.FromArgb(146, 64, 14);
                _lblNoticeText.Text = res.NoticeMessage;
            }
            else
            {
                _pnlNotice.Visible = false;
            }
            if (prevNoticeVisible != _pnlNotice.Visible)
            {
                LayoutCalcScrollContent();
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
                row.Height = _dgvResults.RowTemplate.Height;
                row.Cells["colTotalCny"].Style.Font = _fontGridCellBold;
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
            sumRow.Height = _dgvResults.RowTemplate.Height;
            sumRow.DefaultCellStyle.BackColor = Color.FromArgb(239, 246, 255);
            sumRow.DefaultCellStyle.Font = _fontGridSum;
            sumRow.Cells["colTotalCny"].Style.ForeColor = Color.FromArgb(29, 78, 216);
            _dgvResults.ClearSelection();
            return true;
        }

        private bool EnsureLatestValidResult()
        {
            return PerformCalculation(true) && _lastResult != null;
        }

        private bool TryCopyTextToClipboard(string text, string successMessage)
        {
            Exception lastErr = null;
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    Clipboard.SetText(text);
                    MessageBox.Show(this, successMessage, "复制成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return true;
                }
                catch (Exception ex)
                {
                    lastErr = ex;
                    System.Threading.Thread.Sleep(50);
                }
            }
            MessageBox.Show(this, "复制失败，剪贴板可能被其他程序占用：" + (lastErr != null ? lastErr.Message : "未知错误"), "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private bool TryCopyImageToClipboard(Bitmap bmp, string successMessage)
        {
            Exception lastErr = null;
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    Clipboard.SetImage(bmp);
                    MessageBox.Show(this, successMessage, "复制成功", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return true;
                }
                catch (Exception ex)
                {
                    lastErr = ex;
                    System.Threading.Thread.Sleep(50);
                }
            }
            MessageBox.Show(this, "复制图片失败，剪贴板可能被其他程序占用：" + (lastErr != null ? lastErr.Message : "未知错误"), "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void BtnScanUsage_Click(object sender, EventArgs e)
        {
            int count = _cmbMemberCount.SelectedIndex + 1;
            if (count < 1 || count > 6)
            {
                count = 6;
            }
            List<string> names = new List<string>();
            for (int i = 0; i < count; i++)
            {
                string raw = _memberNameBoxes[i].Text.Trim();
                names.Add(string.IsNullOrEmpty(raw) ? (i == 0 ? "车头" : "成员" + (i + 1)) : raw);
            }

            DateTime today = DateTime.Today;
            DateTime monthStart = new DateTime(today.Year, today.Month, 1);

            using (UsageScanDialog dlg = new UsageScanDialog(_agyBrainDir, monthStart, today, names, 0))
            {
                if (this.Icon != null)
                {
                    dlg.Icon = this.Icon;
                }
                DialogResult dr = dlg.ShowDialog(this);
                if (!string.IsNullOrWhiteSpace(dlg.SelectedBrainDir))
                {
                    _agyBrainDir = dlg.SelectedBrainDir;
                }
                if (dr == DialogResult.OK && dlg.ShouldApplyToMember)
                {
                    int idx = dlg.SelectedMemberIndex;
                    if (idx >= 0 && idx < 6)
                    {
                        _memberCostBoxes[idx].Text = dlg.SelectedTotalCostUsd.ToString("F2", CultureInfo.InvariantCulture);
                        PerformCalculation(false);
                    }
                }
            }
        }

        private void BtnCopyBill_Click(object sender, EventArgs e)
        {
            if (!EnsureLatestValidResult())
            {
                return;
            }
            string text = ExportService.BuildGroupChatText(_lastResult);
            TryCopyTextToClipboard(text, "群发账单已复制到剪贴板，可直接粘贴发送到微信或 QQ 群。");
        }

        private void BtnCopyPng_Click(object sender, EventArgs e)
        {
            if (!EnsureLatestValidResult())
            {
                return;
            }
            try
            {
                using (Bitmap bmp = ExportService.RenderBillBitmap(_lastResult))
                {
                    TryCopyImageToClipboard(bmp, "PNG 账单长图已复制到剪贴板，可直接按 Ctrl+V 粘贴发送到微信或 QQ 群。");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "渲染账单图片失败：" + ex.Message, "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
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
