using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Windows.Forms;

namespace OpenBISLabelStudio
{
    /// <summary>
    /// Computed geometry for <see cref="PtouchPreviewBox"/>, separating millimeter ruler tracks,
    /// the light-gray workspace mat, and the proportionally scaled physical label bounds.
    /// </summary>
    public readonly record struct PtouchPreviewLayout(
        int RulerWidth,
        int RulerHeight,
        Rectangle WorkspaceBounds,
        Rectangle LabelBounds);

    /// <summary>
    /// P-touch Editor-style preview <see cref="PictureBox"/> that displays high-DPI rendered labels
    /// on a light-gray workspace mat with a crisp 1px physical tape border and edge-to-edge native-DPI
    /// top/left millimeter rulers. Automatically hides rulers when displaying standard 96-DPI status
    /// or loading cards so they fill the box seamlessly.
    /// </summary>
    public sealed class PtouchPreviewBox : PictureBox
    {
        private static readonly Color RulerInactiveBackColor = Color.FromArgb(229, 234, 242);
        private static readonly Color RulerActiveBackColor = Color.White;
        private static readonly Color RulerDividerColor = Color.FromArgb(176, 182, 192);
        private static readonly Color TickMajorColor = Color.FromArgb(90, 96, 108);
        private static readonly Color TickMinorColor = Color.FromArgb(150, 156, 166);
        private static readonly Color RulerTextColor = Color.FromArgb(74, 82, 94);
        private static readonly Color LabelOutlineColor = Color.FromArgb(98, 98, 98);

        private readonly ToolTip _sizeToolTip = new ToolTip();
        private Image? _lastTooltipImage;

        /// <summary>
        /// Initializes a double-buffered P-touch preview box.
        /// </summary>
        public PtouchPreviewBox()
        {
            SetStyle(
                ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.AllPaintingInWmPaint
                | ControlStyles.UserPaint
                | ControlStyles.ResizeRedraw,
                true);
            UpdateStyles();
        }

        /// <summary>
        /// Computes physical label dimensions in millimeters from a high-DPI preview image's
        /// embedded resolution metadata (e.g. 720 DPI from <c>LabelPreviewRenderer</c>).
        /// Returns <c>false</c> for standard 96-DPI status/loading cards or invalid images.
        /// </summary>
        public static bool TryComputePhysicalSizeMm(Image? image, out double widthMm, out double heightMm)
        {
            widthMm = 0;
            heightMm = 0;

            if (image == null)
            {
                return false;
            }

            try
            {
                if (image.Width <= 0 || image.Height <= 0)
                {
                    return false;
                }

                float dpiX = image.HorizontalResolution;
                float dpiY = image.VerticalResolution;
                if (dpiX < 300f || dpiY < 300f)
                {
                    return false;
                }

                widthMm = image.Width / (double)dpiX * 25.4;
                heightMm = image.Height / (double)dpiY * 25.4;
                return widthMm >= 5.0 && widthMm <= 300.0 && heightMm >= 5.0 && heightMm <= 300.0;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Computes ruler track dimensions, workspace mat bounds, and centered aspect-preserved
        /// label bounds for a preview viewport of <paramref name="clientSize"/>.
        /// </summary>
        public static PtouchPreviewLayout ComputeLayout(
            Size clientSize,
            Size imageSize,
            double dpiScale,
            bool showRulers)
        {
            int cw = Math.Max(1, clientSize.Width);
            int ch = Math.Max(1, clientSize.Height);
            int iw = Math.Max(1, imageSize.Width);
            int ih = Math.Max(1, imageSize.Height);
            double safeDpi = Math.Max(1.0, dpiScale);

            int rulerW = showRulers ? Math.Max(20, (int)Math.Round(22.0 * safeDpi)) : 0;
            int rulerH = showRulers ? Math.Max(16, (int)Math.Round(18.0 * safeDpi)) : 0;
            int pad = showRulers ? Math.Max(6, (int)Math.Round(8.0 * safeDpi)) : 0;

            var workspace = new Rectangle(
                rulerW,
                rulerH,
                Math.Max(1, cw - rulerW),
                Math.Max(1, ch - rulerH));

            int availW = Math.Max(1, workspace.Width - (2 * pad));
            int availH = Math.Max(1, workspace.Height - (2 * pad));

            double scale = Math.Min((double)availW / iw, (double)availH / ih);
            int drawW = Math.Max(1, (int)Math.Round(iw * scale));
            int drawH = Math.Max(1, (int)Math.Round(ih * scale));
            int drawX = workspace.Left + ((workspace.Width - drawW) / 2);
            int drawY = workspace.Top + ((workspace.Height - drawH) / 2);

            return new PtouchPreviewLayout(
                rulerW,
                rulerH,
                workspace,
                new Rectangle(drawX, drawY, drawW, drawH));
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            UpdateSizeTooltipIfNeeded();
        }

        protected override void OnPaint(PaintEventArgs pe)
        {
            Graphics g = pe.Graphics;
            g.Clear(BackColor);

            Image? img = Image;
            if (img == null || ClientSize.Width <= 2 || ClientSize.Height <= 2)
            {
                return;
            }

            Size imageSize;
            try
            {
                imageSize = img.Size;
            }
            catch
            {
                return;
            }

            if (imageSize.Width <= 0 || imageSize.Height <= 0)
            {
                return;
            }

            double dpiScale = Math.Max(96, DeviceDpi) / 96.0;
            double widthMm = 0;
            double heightMm = 0;
            bool showRulers = ClientSize.Width >= 70
                              && ClientSize.Height >= 50
                              && TryComputePhysicalSizeMm(img, out widthMm, out heightMm);

            if (!showRulers)
            {
                PtouchPreviewLayout statusLayout = ComputeLayout(ClientSize, imageSize, dpiScale, showRulers: false);
                DrawImageHighQuality(g, img, statusLayout.LabelBounds, imageSize);
                return;
            }

            PtouchPreviewLayout layout = ComputeLayout(ClientSize, imageSize, dpiScale, showRulers: true);

            // 1. Draw the physical label centered in the workspace mat
            DrawImageHighQuality(g, img, layout.LabelBounds, imageSize);

            // 2. Crisp 1px physical tape outline around the exact label bounds
            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Default;
            using (var borderPen = new Pen(LabelOutlineColor, 1f))
            {
                g.DrawRectangle(
                    borderPen,
                    layout.LabelBounds.Left - 1,
                    layout.LabelBounds.Top - 1,
                    layout.LabelBounds.Width + 1,
                    layout.LabelBounds.Height + 1);
            }

            // 3. Edge-to-edge P-touch Editor top & left millimeter rulers
            DrawMillimeterRulers(g, layout, widthMm, heightMm, dpiScale);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _sizeToolTip.Dispose();
            }

            base.Dispose(disposing);
        }

        private void UpdateSizeTooltipIfNeeded()
        {
            Image? current = Image;
            if (ReferenceEquals(current, _lastTooltipImage))
            {
                return;
            }

            _lastTooltipImage = current;
            if (TryComputePhysicalSizeMm(current, out double widthMm, out double heightMm))
            {
                string wText = FormatMillimeters(widthMm);
                string hText = FormatMillimeters(heightMm);
                _sizeToolTip.SetToolTip(this, $"Label size: {wText} \u00d7 {hText} mm");
            }
            else
            {
                _sizeToolTip.SetToolTip(this, "");
            }
        }

        private static string FormatMillimeters(double mm)
        {
            double rounded = Math.Round(mm, 1, MidpointRounding.AwayFromZero);
            return rounded.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static void DrawImageHighQuality(Graphics g, Image image, Rectangle destRect, Size sourceSize)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.SmoothingMode = SmoothingMode.HighQuality;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;

            using var attrs = new ImageAttributes();
            attrs.SetWrapMode(WrapMode.TileFlipXY);
            g.DrawImage(
                image,
                destRect,
                0,
                0,
                sourceSize.Width,
                sourceSize.Height,
                GraphicsUnit.Pixel,
                attrs);
        }

        private void DrawMillimeterRulers(
            Graphics g,
            PtouchPreviewLayout layout,
            double widthMm,
            double heightMm,
            double dpiScale)
        {
            int cw = ClientSize.Width;
            int ch = ClientSize.Height;
            int rw = layout.RulerWidth;
            int rh = layout.RulerHeight;
            Rectangle label = layout.LabelBounds;

            using var inactiveBrush = new SolidBrush(RulerInactiveBackColor);
            using var activeBrush = new SolidBrush(RulerActiveBackColor);
            using var dividerPen = new Pen(RulerDividerColor, 1f);
            using var majorTickPen = new Pen(TickMajorColor, 1f);
            using var minorTickPen = new Pen(TickMinorColor, 1f);
            using var textBrush = new SolidBrush(RulerTextColor);
            using var rulerFont = new Font("Segoe UI", 6.75f, FontStyle.Regular, GraphicsUnit.Point);
            using var unitFont = new Font("Segoe UI", 6.5f, FontStyle.Regular, GraphicsUnit.Point);

            g.SmoothingMode = SmoothingMode.None;
            g.PixelOffsetMode = PixelOffsetMode.Default;

            // Inactive ruler tracks across full top and left edges
            g.FillRectangle(inactiveBrush, 0, 0, cw, rh);
            g.FillRectangle(inactiveBrush, 0, 0, rw, ch);

            // White active highlight aligned with exact physical label span
            g.FillRectangle(activeBrush, label.Left, 0, label.Width, rh);
            g.FillRectangle(activeBrush, 0, label.Top, rw, label.Height);

            // Divider lines separating rulers from workspace mat and marking exact label end
            g.DrawLine(dividerPen, 0, rh, cw - 1, rh);
            g.DrawLine(dividerPen, rw, 0, rw, ch - 1);
            g.DrawLine(dividerPen, label.Right, 0, label.Right, rh);
            g.DrawLine(dividerPen, 0, label.Bottom, rw, label.Bottom);

            int majorTickH = Math.Max(5, (int)Math.Round(7.0 * dpiScale));
            int medTickH = Math.Max(4, (int)Math.Round(5.0 * dpiScale));
            int minorTickH = Math.Max(2, (int)Math.Round(3.0 * dpiScale));
            int majorTickW = Math.Max(5, (int)Math.Round(6.0 * dpiScale));
            int medTickW = Math.Max(3, (int)Math.Round(4.0 * dpiScale));
            int minorTickW = Math.Max(2, (int)Math.Round(2.0 * dpiScale));
            int textOffset = Math.Max(1, (int)Math.Round(2.0 * dpiScale));
            double minPxPerMmForOnes = 3.0 * dpiScale;

            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // Corner "mm" unit indicator
            g.DrawString("mm", unitFont, textBrush, textOffset, Math.Max(1, (int)Math.Round(2.5 * dpiScale)), StringFormat.GenericTypographic);

            // Horizontal millimeter ticks (0 aligned to label.Left)
            double pxPerMmX = label.Width / widthMm;
            if (pxPerMmX > 0.25)
            {
                int maxMmX = (int)Math.Ceiling((cw - label.Left) / pxPerMmX);
                int maxLabelNumX = (int)Math.Ceiling(widthMm);
                int numMarginRight = Math.Max(12, (int)Math.Round(13.0 * dpiScale));

                for (int mm = 0; mm <= maxMmX; mm++)
                {
                    int tx = label.Left + (int)Math.Round(mm * pxPerMmX);
                    if (tx < rw || tx >= cw)
                    {
                        continue;
                    }

                    if (mm % 10 == 0)
                    {
                        g.DrawLine(majorTickPen, tx, rh - majorTickH, tx, rh);
                        if (mm <= maxLabelNumX && tx + numMarginRight < cw)
                        {
                            g.DrawString(
                                mm.ToString(CultureInfo.InvariantCulture),
                                rulerFont,
                                textBrush,
                                tx + textOffset,
                                Math.Max(1, (int)Math.Round(1.0 * dpiScale)),
                                StringFormat.GenericTypographic);
                        }
                    }
                    else if (mm % 5 == 0)
                    {
                        g.DrawLine(majorTickPen, tx, rh - medTickH, tx, rh);
                    }
                    else if (pxPerMmX >= minPxPerMmForOnes)
                    {
                        g.DrawLine(minorTickPen, tx, rh - minorTickH, tx, rh);
                    }
                }
            }

            // Vertical millimeter ticks (0 aligned to label.Top)
            double pxPerMmY = label.Height / heightMm;
            if (pxPerMmY > 0.25)
            {
                int maxMmY = (int)Math.Ceiling((ch - label.Top) / pxPerMmY);
                int maxLabelNumY = (int)Math.Ceiling(heightMm);
                int numMarginBottom = Math.Max(9, (int)Math.Round(10.0 * dpiScale));

                for (int mm = 0; mm <= maxMmY; mm++)
                {
                    int ty = label.Top + (int)Math.Round(mm * pxPerMmY);
                    if (ty < rh || ty >= ch)
                    {
                        continue;
                    }

                    if (mm % 10 == 0)
                    {
                        g.DrawLine(majorTickPen, rw - majorTickW, ty, rw, ty);
                        if (mm <= maxLabelNumY && ty + numMarginBottom < ch)
                        {
                            g.DrawString(
                                mm.ToString(CultureInfo.InvariantCulture),
                                rulerFont,
                                textBrush,
                                textOffset,
                                ty + Math.Max(1, (int)Math.Round(1.0 * dpiScale)),
                                StringFormat.GenericTypographic);
                        }
                    }
                    else if (mm % 5 == 0)
                    {
                        g.DrawLine(majorTickPen, rw - medTickW, ty, rw, ty);
                    }
                    else if (pxPerMmY >= minPxPerMmForOnes)
                    {
                        g.DrawLine(minorTickPen, rw - minorTickW, ty, rw, ty);
                    }
                }
            }
        }
    }
}
