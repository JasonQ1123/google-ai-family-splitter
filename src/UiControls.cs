using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace GoogleAiSplitter
{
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

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 2f, this.Height - 2f);
            if (rect.Width <= 2f || rect.Height <= 2f)
            {
                return;
            }

            using (GraphicsPath path = CreateRoundedRectPath(rect, _cornerRadius))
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
                        g.FillRectangle(accentBrush, 0f, 0f, 5.5f, this.Height);
                    }
                    g.Restore(state);
                }

                if (_borderColor != Color.Transparent && _borderColor.A > 0)
                {
                    using (Pen borderPen = new Pen(_borderColor, 1f))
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

            RectangleF rect = new RectangleF(0.5f, 0.5f, this.Width - 2f, this.Height - 2f);
            using (GraphicsPath path = RoundedPanel.CreateRoundedRectPath(rect, _cornerRadius))
            {
                using (SolidBrush bgBrush = new SolidBrush(bgColor))
                {
                    g.FillPath(bgBrush, path);
                }

                if (useBorder != Color.Transparent && useBorder.A > 0)
                {
                    using (Pen pen = new Pen(useBorder, 1f))
                    {
                        g.DrawPath(pen, path);
                    }
                }
            }

            using (SolidBrush textBrush = new SolidBrush(textColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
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

        public HeaderBannerPanel()
        {
            _title = "Google AI Ultra 家庭组拼车分账计算器";
            _subtitle = "官方锚定 Pro $19.99  ·  付款日实时汇率  ·  CC Switch 按量分账";
            this.SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true);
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

            // 左侧 38x38 徽标（与 app.ico 一致：圆角白底 + 居中 Gemini 蓝青紫四芒星 + 右下角暖金 ¥ 币）
            float badgeX = 20f;
            float badgeY = 13f;
            float badgeSize = 38f;
            RectangleF badgeRect = new RectangleF(badgeX, badgeY, badgeSize, badgeSize);
            using (GraphicsPath badgeBg = RoundedPanel.CreateRoundedRectPath(badgeRect, 9f))
            using (SolidBrush badgeFill = new SolidBrush(Color.White))
            using (Pen badgeBorder = new Pen(Color.FromArgb(203, 213, 225), 1f))
            {
                g.FillPath(badgeFill, badgeBg);
                g.DrawPath(badgeBorder, badgeBg);
            }

            float cx = badgeX + badgeSize / 2f;
            float cy = badgeY + badgeSize / 2f;
            float outer = 13.5f;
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
            float coinDia = 15f;
            float coinX = badgeX + badgeSize - coinDia - 1f;
            float coinY = badgeY + badgeSize - coinDia - 1f;
            RectangleF coinRect = new RectangleF(coinX, coinY, coinDia, coinDia);
            using (SolidBrush coinBrush = new SolidBrush(Color.FromArgb(245, 158, 11)))
            using (Pen coinBorder = new Pen(Color.White, 1.4f))
            using (Font yenFont = new Font("Microsoft YaHei", 8.5f, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                g.FillEllipse(coinBrush, coinRect);
                g.DrawEllipse(coinBorder, coinRect);
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString("¥", yenFont, Brushes.White, new RectangleF(coinX, coinY + 0.5f, coinDia, coinDia), sf);
            }

            using (Font fTitle = new Font("Microsoft YaHei", 13.5f, FontStyle.Bold))
            using (Font fSub = new Font("Microsoft YaHei", 8.8f, FontStyle.Regular))
            using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(219, 234, 254)))
            {
                g.DrawString(_title, fTitle, Brushes.White, 70f, 11f);
                g.DrawString(_subtitle, fSub, subBrush, 71f, 38f);
            }
        }
    }
}
