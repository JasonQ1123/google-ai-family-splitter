$ErrorActionPreference = "Stop"

$RootDir = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
$AssetsDir = Join-Path $RootDir "assets"
New-Item -ItemType Directory -Force -Path $AssetsDir | Out-Null
$IcoPath = Join-Path $AssetsDir "app.ico"

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;

public static class IconBuilderV3
{
    public static void Build(string icoPath)
    {
        int[] sizes = new int[] { 16, 32, 48, 64, 256 };
        List<byte[]> entryDatas = new List<byte[]>();

        for (int i = 0; i < sizes.Length; i++)
        {
            int sz = sizes[i];
            using (Bitmap bmp = DrawIconBitmap(sz))
            {
                if (sz >= 256)
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        bmp.Save(ms, ImageFormat.Png);
                        entryDatas.Add(ms.ToArray());
                    }
                }
                else
                {
                    entryDatas.Add(EncodeBmpInIco(bmp));
                }
            }
        }

        using (FileStream fs = new FileStream(icoPath, FileMode.Create, FileAccess.Write))
        using (BinaryWriter bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0);
            bw.Write((ushort)1);
            bw.Write((ushort)sizes.Length);

            uint offset = (uint)(6 + 16 * sizes.Length);
            for (int i = 0; i < sizes.Length; i++)
            {
                int sz = sizes[i];
                byte[] data = entryDatas[i];
                byte dim = sz >= 256 ? (byte)0 : (byte)sz;

                bw.Write(dim);
                bw.Write(dim);
                bw.Write((byte)0);
                bw.Write((byte)0);
                bw.Write((ushort)1);
                bw.Write((ushort)32);
                bw.Write((uint)data.Length);
                bw.Write(offset);

                offset += (uint)data.Length;
            }

            for (int i = 0; i < entryDatas.Count; i++)
            {
                bw.Write(entryDatas[i]);
            }
        }
    }

    private static byte[] EncodeBmpInIco(Bitmap bmp)
    {
        int w = bmp.Width;
        int h = bmp.Height;
        BitmapData bd = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] pixels = new byte[Math.Abs(bd.Stride) * h];
        Marshal.Copy(bd.Scan0, pixels, 0, pixels.Length);
        int stride = Math.Abs(bd.Stride);
        bmp.UnlockBits(bd);

        int andRowBytes = ((w + 31) / 32) * 4;
        int andMaskSize = andRowBytes * h;
        int xorSize = w * h * 4;

        using (MemoryStream ms = new MemoryStream())
        using (BinaryWriter bw = new BinaryWriter(ms))
        {
            bw.Write((uint)40);
            bw.Write((int)w);
            bw.Write((int)(h * 2));
            bw.Write((ushort)1);
            bw.Write((ushort)32);
            bw.Write((uint)0);
            bw.Write((uint)(xorSize + andMaskSize));
            bw.Write((int)0);
            bw.Write((int)0);
            bw.Write((uint)0);
            bw.Write((uint)0);

            for (int y = h - 1; y >= 0; y--)
            {
                int rowStart = y * stride;
                bw.Write(pixels, rowStart, w * 4);
            }

            byte[] andRow = new byte[andRowBytes];
            for (int y = h - 1; y >= 0; y--)
            {
                Array.Clear(andRow, 0, andRow.Length);
                int rowStart = y * stride;
                for (int x = 0; x < w; x++)
                {
                    byte alpha = pixels[rowStart + x * 4 + 3];
                    if (alpha == 0)
                    {
                        andRow[x / 8] |= (byte)(0x80 >> (x % 8));
                    }
                }
                bw.Write(andRow);
            }

            return ms.ToArray();
        }
    }

    public static Bitmap DrawIconBitmap(int size)
    {
        Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Transparent);

            float pad = Math.Max(1.0f, size * 0.045f);
            float rectSize = size - pad * 2.0f;
            float radius = Math.Max(3.0f, size * 0.22f);
            float d = radius * 2.0f;

            // 1. 干净的圆角白底 + 柔和微渐变 + 浅灰描边
            using (GraphicsPath bgPath = new GraphicsPath())
            {
                bgPath.AddArc(pad, pad, d, d, 180, 90);
                bgPath.AddArc(pad + rectSize - d, pad, d, d, 270, 90);
                bgPath.AddArc(pad + rectSize - d, pad + rectSize - d, d, d, 0, 90);
                bgPath.AddArc(pad, pad + rectSize - d, d, d, 90, 90);
                bgPath.CloseFigure();

                RectangleF bgRect = new RectangleF(pad, pad, rectSize, rectSize);
                using (LinearGradientBrush bgBrush = new LinearGradientBrush(
                    bgRect,
                    Color.FromArgb(255, 255, 255),
                    Color.FromArgb(241, 245, 249),
                    90.0f))
                {
                    g.FillPath(bgBrush, bgPath);
                }

                using (Pen borderPen = new Pen(Color.FromArgb(214, 222, 235), Math.Max(1.0f, size * 0.022f)))
                {
                    g.DrawPath(borderPen, bgPath);
                }
            }

            // 2. 正居中（0.50, 0.50）绘制 Google Gemini 标志性四芒星（流畅曲线内凹四象限 + 蓝青紫渐变）
            float cx = size * 0.50f;
            float cy = size * 0.50f;
            float outer = size * 0.36f;

            using (GraphicsPath starPath = new GraphicsPath())
            {
                PointF pTop = new PointF(cx, cy - outer);
                PointF pRight = new PointF(cx + outer, cy);
                PointF pBottom = new PointF(cx, cy + outer);
                PointF pLeft = new PointF(cx - outer, cy);

                // Gemini 标志性平滑内凹曲率（控制点位于轴向约 0.50 处拐入中心）
                float c1 = outer * 0.46f;
                float c2 = outer * 0.04f;

                starPath.AddBezier(pTop, new PointF(cx + c2, cy - c1), new PointF(cx + c1, cy - c2), pRight);
                starPath.AddBezier(pRight, new PointF(cx + c1, cy + c2), new PointF(cx + c2, cy + c1), pBottom);
                starPath.AddBezier(pBottom, new PointF(cx - c2, cy + c1), new PointF(cx - c1, cy + c2), pLeft);
                starPath.AddBezier(pLeft, new PointF(cx - c1, cy - c2), new PointF(cx - c2, cy - c1), pTop);
                starPath.CloseFigure();

                RectangleF starRect = new RectangleF(cx - outer, cy - outer, outer * 2.0f, outer * 2.0f);
                using (LinearGradientBrush gemGrad = new LinearGradientBrush(
                    starRect,
                    Color.FromArgb(29, 78, 216),
                    Color.FromArgb(168, 85, 247),
                    35.0f))
                {
                    ColorBlend blend = new ColorBlend();
                    blend.Colors = new Color[]
                    {
                        Color.FromArgb(14, 165, 233),  // 亮青蓝（左上高光）
                        Color.FromArgb(37, 99, 235),   // Gemini 皇家蓝
                        Color.FromArgb(124, 58, 237),  // 紫罗兰
                        Color.FromArgb(217, 70, 239)   // 亮品紫
                    };
                    blend.Positions = new float[] { 0.0f, 0.35f, 0.72f, 1.0f };
                    gemGrad.InterpolationColors = blend;
                    g.FillPath(gemGrad, starPath);
                }
            }

            // 3. 右下角精致钱币徽章（暖金色/琥珀金渐变圆形 + 白色描边 + 白色 ¥ 符号）
            float badgeDia = size * 0.39f;
            float bx = size - pad - badgeDia - size * 0.01f;
            float by = size - pad - badgeDia - size * 0.01f;

            using (SolidBrush shadow = new SolidBrush(Color.FromArgb(50, 15, 23, 42)))
            {
                g.FillEllipse(shadow, bx + size * 0.012f, by + size * 0.018f, badgeDia, badgeDia);
            }

            RectangleF badgeRect = new RectangleF(bx, by, badgeDia, badgeDia);
            using (LinearGradientBrush coinBrush = new LinearGradientBrush(
                badgeRect,
                Color.FromArgb(251, 191, 36),
                Color.FromArgb(217, 119, 6),
                45.0f))
            {
                g.FillEllipse(coinBrush, badgeRect);
            }

            using (Pen badgeBorder = new Pen(Color.White, Math.Max(1.2f, size * 0.032f)))
            {
                g.DrawEllipse(badgeBorder, badgeRect);
            }

            float fontSize = Math.Max(7.0f, badgeDia * 0.58f);
            using (Font yenFont = new Font("Microsoft YaHei", fontSize, FontStyle.Bold, GraphicsUnit.Pixel))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                RectangleF textRect = new RectangleF(bx, by + size * 0.012f, badgeDia, badgeDia);
                g.DrawString("¥", yenFont, Brushes.White, textRect, sf);
            }
        }
        return bmp;
    }
}
"@

[IconBuilderV3]::Build($IcoPath)
Write-Host ("图标生成成功: {0} ({1:N1} KB)" -f $IcoPath, ((Get-Item $IcoPath).Length / 1KB))
