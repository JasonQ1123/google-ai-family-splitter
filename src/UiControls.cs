using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GoogleAiSplitter
{
    /// <summary>
    /// 高 DPI 缩放与文本宽度测量辅助工具（兼容 PerMonitorV2 与传统系统）。
    /// </summary>
    public static class UiDpi
    {
        [DllImport("user32.dll")]
        private static extern uint GetDpiForWindow(IntPtr hwnd);

        public static float GetScaleForControl(Control c)
        {
            if (c != null && c.IsHandleCreated)
            {
                try
                {
                    uint dpi = GetDpiForWindow(c.Handle);
                    if (dpi >= 96)
                    {
                        return dpi / 96f;
                    }
                }
                catch
                {
                    // 忽略旧版 Windows 不支持 GetDpiForWindow
                }

                try
                {
                    using (Graphics g = c.CreateGraphics())
                    {
                        return Math.Max(1f, g.DpiX / 96f);
                    }
                }
                catch
                {
                    // 回退系统 DPI
                }
            }

            try
            {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                {
                    return Math.Max(1f, g.DpiX / 96f);
                }
            }
            catch
            {
                return 1f;
            }
        }

        public static int S(int px, float scale)
        {
            return (int)Math.Round(px * scale);
        }

        public static float Sf(float px, float scale)
        {
            return px * scale;
        }

        public static Size Sz(int w, int h, float scale)
        {
            return new Size(S(w, scale), S(h, scale));
        }

        public static Padding Pad(int l, int t, int r, int b, float scale)
        {
            return new Padding(S(l, scale), S(t, scale), S(r, scale), S(b, scale));
        }

        public static int MeasureButtonWidth(string text, Font font, int extraHorizontalPaddingPx, float scale)
        {
            if (string.IsNullOrEmpty(text) || font == null)
            {
                return S(Math.Max(40, extraHorizontalPaddingPx), scale);
            }

            Size measured = TextRenderer.MeasureText(
                text,
                font,
                new Size(int.MaxValue, int.MaxValue),
                TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
            return measured.Width + S(extraHorizontalPaddingPx, scale);
        }
    }

    /// <summary>
    /// 现代圆角卡片容器（支持可选左侧彩色强调竖条与抗锯齿描边）。
    /// </summary>
    public class RoundedPanel : Panel
    {
        private int _cornerRadius;
        private Color _fillColor;
        private Color _borderColor;
        private Color _leftAccentColor;

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; this.Invalidate(); }
        }

        public Color FillColor
        {
            get { return _fillColor; }
            set { _fillColor = value; this.Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; this.Invalidate(); }
        }

        public Color LeftAccentColor
        {
            get { return _leftAccentColor; }
            set { _leftAccentColor = value; this.Invalidate(); }
        }

        public RoundedPanel()
        {
            _cornerRadius = 10;
            _fillColor = Color.White;
            _borderColor = Color.FromArgb(220, 227, 238);
            _leftAccentColor = Color.Transparent;

            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            this.BackColor = Color.Transparent;
        }

        public static GraphicsPath CreateRoundedRectPath(RectangleF rect, float radius)
        {
            GraphicsPath path = new GraphicsPath();
            float r = Math.Max(0f, Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2f));
            if (r <= 0.5f)
            {
                path.AddRectangle(rect);
                return path;
            }

            float d = r * 2f;
            path.AddArc(rect.X, rect.Y, d, d, 180f, 90f);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270f, 90f);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0f, 90f);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90f, 90f);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (this.Parent != null)
            {
                Color parentBg = this.Parent.BackColor;
                if (parentBg == Color.Transparent)
                {
                    parentBg = Color.FromArgb(241, 245, 249);
                }
                using (SolidBrush parentBrush = new SolidBrush(parentBg))
                {
                    e.Graphics.FillRectangle(parentBrush, this.ClientRectangle);
                }
            }
            else
            {
                base.OnPaintBackground(e);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            float scale = UiDpi.GetScaleForControl(this);
            float borderWidth = scale >= 1.5f ? 1.5f : 1f;
            float inset = borderWidth * 0.5f;
            RectangleF rect = new RectangleF(inset, inset, this.Width - borderWidth - 1f, this.Height - borderWidth - 1f);
            if (rect.Width <= 2f || rect.Height <= 2f)
            {
                return;
            }

            float scaledRadius = _cornerRadius * scale;
            using (GraphicsPath path = CreateRoundedRectPath(rect, scaledRadius))
            {
                using (SolidBrush fillBrush = new SolidBrush(_fillColor))
                {
                    g.FillPath(fillBrush, path);
                }

                if (_leftAccentColor != Color.Transparent && _leftAccentColor.A > 0)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(path);
                    using (SolidBrush accentBrush = new SolidBrush(_leftAccentColor))
                    {
                        g.FillRectangle(accentBrush, 0f, 0f, 5.5f * scale, this.Height);
                    }
                    g.Restore(state);
                }

                if (_borderColor != Color.Transparent && _borderColor.A > 0)
                {
                    using (Pen borderPen = new Pen(_borderColor, borderWidth))
                    {
                        g.DrawPath(borderPen, path);
                    }
                }
            }
        }
    }

    /// <summary>
    /// 现代圆角交互按钮（直接继承自 Control，彻底绕过 Windows 原生 Button 黑色边框与主题背景）。
    /// </summary>
    public class RoundedButton : Control
    {
        private int _cornerRadius;
        private Color _normalBackColor;
        private Color _hoverBackColor;
        private Color _pressedBackColor;
        private Color _borderColor;
        private bool _isHovered;
        private bool _isPressed;

        public int CornerRadius
        {
            get { return _cornerRadius; }
            set { _cornerRadius = value; this.Invalidate(); }
        }

        public Color NormalBackColor
        {
            get { return _normalBackColor; }
            set { _normalBackColor = value; this.Invalidate(); }
        }

        public Color HoverBackColor
        {
            get { return _hoverBackColor; }
            set { _hoverBackColor = value; this.Invalidate(); }
        }

        public Color PressedBackColor
        {
            get { return _pressedBackColor; }
            set { _pressedBackColor = value; this.Invalidate(); }
        }

        public Color BorderColor
        {
            get { return _borderColor; }
            set { _borderColor = value; this.Invalidate(); }
        }

        public RoundedButton()
        {
            _cornerRadius = 7;
            _normalBackColor = Color.FromArgb(37, 99, 235);
            _hoverBackColor = Color.FromArgb(29, 78, 216);
            _pressedBackColor = Color.FromArgb(30, 64, 175);
            _borderColor = Color.Transparent;

            this.Cursor = Cursors.Hand;
            this.ForeColor = Color.White;
            this.TabStop = true;
            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.StandardClick,
                true);
        }

        protected override void OnTextChanged(EventArgs e)
        {
            this.Invalidate();
            base.OnTextChanged(e);
        }

        protected override void OnEnabledChanged(EventArgs e)
        {
            this.Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnFontChanged(EventArgs e)
        {
            this.Invalidate();
            base.OnFontChanged(e);
        }

        protected override void OnForeColorChanged(EventArgs e)
        {
            this.Invalidate();
            base.OnForeColorChanged(e);
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            _isHovered = true;
            this.Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _isHovered = false;
            _isPressed = false;
            this.Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs mevent)
        {
            if (mevent.Button == MouseButtons.Left)
            {
                _isPressed = true;
                this.Invalidate();
            }
            base.OnMouseDown(mevent);
        }

        protected override void OnMouseUp(MouseEventArgs mevent)
        {
            _isPressed = false;
            this.Invalidate();
            base.OnMouseUp(mevent);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                if (this.Enabled)
                {
                    this.OnClick(EventArgs.Empty);
                }
                e.Handled = true;
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaintBackground(PaintEventArgs pevent)
        {
            HeaderBannerPanel banner = this.Parent as HeaderBannerPanel;
            if (banner != null)
            {
                GraphicsState state = pevent.Graphics.Save();
                pevent.Graphics.TranslateTransform(-this.Left, -this.Top);
                banner.PaintGradient(pevent.Graphics);
                pevent.Graphics.Restore(state);
                return;
            }

            if (this.Parent != null)
            {
                Color parentBg = this.Parent.BackColor;
                RoundedPanel rp = this.Parent as RoundedPanel;
                if (rp != null)
                {
                    parentBg = rp.FillColor;
                }
                else if (parentBg == Color.Transparent)
                {
                    parentBg = Color.FromArgb(241, 245, 249);
                }
                using (SolidBrush bg = new SolidBrush(parentBg))
                {
                    pevent.Graphics.FillRectangle(bg, this.ClientRectangle);
                }
            }
            else
            {
                base.OnPaintBackground(pevent);
            }
        }

        protected override void OnPaint(PaintEventArgs pevent)
        {
            Graphics g = pevent.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            Color bgColor;
            Color textColor = this.ForeColor;
            Color useBorder = _borderColor;

            if (!this.Enabled)
            {
                bgColor = Color.FromArgb(226, 232, 240);
                textColor = Color.FromArgb(148, 163, 184);
                useBorder = Color.FromArgb(203, 213, 225);
            }
            else if (_isPressed)
            {
                bgColor = _pressedBackColor;
            }
            else if (_isHovered)
            {
                bgColor = _hoverBackColor;
            }
            else
            {
                bgColor = _normalBackColor;
            }

            float scale = UiDpi.GetScaleForControl(this);
            float borderWidth = scale >= 1.5f ? 1.5f : 1f;
            float inset = borderWidth * 0.5f;
            RectangleF rect = new RectangleF(inset, inset, this.Width - borderWidth - 1f, this.Height - borderWidth - 1f);
            if (rect.Width > 2f && rect.Height > 2f)
            {
                using (GraphicsPath path = RoundedPanel.CreateRoundedRectPath(rect, _cornerRadius * scale))
                {
                    using (SolidBrush bgBrush = new SolidBrush(bgColor))
                    {
                        g.FillPath(bgBrush, path);
                    }

                    if (useBorder != Color.Transparent && useBorder.A > 0)
                    {
                        using (Pen pen = new Pen(useBorder, borderWidth))
                        {
                            g.DrawPath(pen, path);
                        }
                    }
                }
            }

            using (SolidBrush textBrush = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                sf.Trimming = StringTrimming.None;
                g.DrawString(this.Text, this.Font, textBrush, new RectangleF(0f, 0f, this.Width, this.Height), sf);
            }
        }
    }

    /// <summary>
    /// 顶部渐变横幅（深靛蓝到皇家蓝），内置与 app.ico 一致的 Gemini 风格徽标及主副标题。
    /// </summary>
    public class HeaderBannerPanel : Panel
    {
        private string _title;
        private string _subtitle;
        private float _fontScale = 1.0f;
        private float _dpiScale = 0f;

        public string BannerTitle
        {
            get { return _title; }
            set { _title = value; this.Invalidate(); }
        }

        public string BannerSubtitle
        {
            get { return _subtitle; }
            set { _subtitle = value; this.Invalidate(); }
        }

        public float FontScale
        {
            get { return _fontScale; }
            set
            {
                _fontScale = value > 0.5f ? value : 1.0f;
                this.Invalidate();
            }
        }

        public float DpiScale
        {
            get { return _dpiScale; }
            set
            {
                _dpiScale = value;
                this.Invalidate();
            }
        }

        public HeaderBannerPanel()
        {
            _title = "Google AI 家庭组拼车分账计算器";
            _subtitle = "支持 Pro / Ultra 5x / Ultra 20x  ·  付款日实时汇率  ·  CC Switch 按量分账";
            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
        }

        private float GetEffectiveScale()
        {
            if (_dpiScale > 0f)
            {
                return _dpiScale;
            }
            return UiDpi.GetScaleForControl(this);
        }

        public int CalculatePreferredHeight(float scale)
        {
            float s = scale > 0f ? scale : GetEffectiveScale();
            using (Font fTitle = new Font("Microsoft YaHei", 13.5f * _fontScale, FontStyle.Bold))
            using (Font fSub = new Font("Microsoft YaHei", 8.8f * _fontScale, FontStyle.Regular))
            {
                float titleH = fTitle.GetHeight();
                float subH = fSub.GetHeight();
                return Math.Max(UiDpi.S(68, s), (int)Math.Ceiling(titleH + subH + UiDpi.Sf(20f, s)));
            }
        }

        public void PaintGradient(Graphics g)
        {
            Rectangle rect = new Rectangle(0, 0, Math.Max(1, this.Width), Math.Max(1, this.Height));
            using (LinearGradientBrush grad = new LinearGradientBrush(
                rect,
                Color.FromArgb(30, 58, 138),
                Color.FromArgb(37, 99, 235),
                LinearGradientMode.Horizontal))
            {
                g.FillRectangle(grad, rect);
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            PaintGradient(g);

            float s = GetEffectiveScale();

            // 左侧缩放徽标（与 app.ico 一致：圆角白底 + 居中 Gemini 蓝青紫四芒星 + 右下角暖金 ¥ 币）
            float badgeSize = 38f * s;
            float badgeX = 20f * s;
            float badgeY = (this.Height - badgeSize) / 2f;
            RectangleF badgeRect = new RectangleF(badgeX, badgeY, badgeSize, badgeSize);
            using (GraphicsPath badgeBg = RoundedPanel.CreateRoundedRectPath(badgeRect, 9f * s))
            using (SolidBrush badgeFill = new SolidBrush(Color.White))
            using (Pen badgeBorder = new Pen(Color.FromArgb(203, 213, 225), Math.Max(1f, 1f * s)))
            {
                g.FillPath(badgeFill, badgeBg);
                g.DrawPath(badgeBorder, badgeBg);
            }

            float cx = badgeX + badgeSize / 2f;
            float cy = badgeY + badgeSize / 2f;
            float outer = 13.5f * s;
            float c1 = outer * 0.46f;
            float c2 = outer * 0.04f;
            using (GraphicsPath star = new GraphicsPath())
            {
                PointF pTop = new PointF(cx, cy - outer);
                PointF pRight = new PointF(cx + outer, cy);
                PointF pBottom = new PointF(cx, cy + outer);
                PointF pLeft = new PointF(cx - outer, cy);

                star.AddBezier(pTop, new PointF(cx + c2, cy - c1), new PointF(cx + c1, cy - c2), pRight);
                star.AddBezier(pRight, new PointF(cx + c1, cy + c2), new PointF(cx + c2, cy + c1), pBottom);
                star.AddBezier(pBottom, new PointF(cx - c2, cy + c1), new PointF(cx - c1, cy + c2), pLeft);
                star.AddBezier(pLeft, new PointF(cx - c1, cy - c2), new PointF(cx - c2, cy - c1), pTop);
                star.CloseFigure();

                RectangleF starRect = new RectangleF(cx - outer, cy - outer, outer * 2f, outer * 2f);
                using (LinearGradientBrush gemGrad = new LinearGradientBrush(
                    starRect,
                    Color.FromArgb(14, 165, 233),
                    Color.FromArgb(168, 85, 247),
                    35f))
                {
                    g.FillPath(gemGrad, star);
                }
            }

            // 右下角暖金 ¥ 小徽章
            float coinDia = 15f * s;
            float coinX = badgeX + badgeSize - coinDia - 1f * s;
            float coinY = badgeY + badgeSize - coinDia - 1f * s;
            RectangleF coinRect = new RectangleF(coinX, coinY, coinDia, coinDia);
            using (SolidBrush coinBrush = new SolidBrush(Color.FromArgb(245, 158, 11)))
            using (Pen coinBorder = new Pen(Color.White, 1.4f * s))
            using (Font yenFont = new Font("Microsoft YaHei", 8.5f * s, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sfCoin = new StringFormat())
            {
                g.FillEllipse(coinBrush, coinRect);
                g.DrawEllipse(coinBorder, coinRect);
                sfCoin.Alignment = StringAlignment.Center;
                sfCoin.LineAlignment = StringAlignment.Center;
                g.DrawString("¥", yenFont, Brushes.White, new RectangleF(coinX, coinY + 0.5f * s, coinDia, coinDia), sfCoin);
            }

            int minRightChildLeft = this.Width;
            for (int i = 0; i < this.Controls.Count; i++)
            {
                Control child = this.Controls[i];
                if (child.Visible && child.Left < minRightChildLeft)
                {
                    minRightChildLeft = child.Left;
                }
            }

            float textX = badgeX + badgeSize + 14f * s;
            float maxTextW = Math.Max(40f, minRightChildLeft - textX - 12f * s);

            using (Font fTitle = new Font("Microsoft YaHei", 13.5f * _fontScale, FontStyle.Bold))
            using (Font fSub = new Font("Microsoft YaHei", 8.8f * _fontScale, FontStyle.Regular))
            using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(219, 234, 254)))
            using (StringFormat sfText = new StringFormat())
            {
                sfText.FormatFlags = StringFormatFlags.NoWrap;
                sfText.Trimming = StringTrimming.EllipsisCharacter;

                SizeF titleSize = g.MeasureString(_title, fTitle, 4096, sfText);
                SizeF subSize = g.MeasureString(_subtitle, fSub, 4096, sfText);
                float gap = 2f * s;
                float totalH = titleSize.Height + gap + subSize.Height;
                float titleY = (this.Height - totalH) / 2f;
                float subY = titleY + titleSize.Height + gap;

                g.DrawString(_title, fTitle, Brushes.White, new RectangleF(textX, titleY, maxTextW, titleSize.Height + 2f), sfText);
                g.DrawString(_subtitle, fSub, subBrush, new RectangleF(textX, subY, maxTextW, subSize.Height + 2f), sfText);
            }
        }
    }
}
