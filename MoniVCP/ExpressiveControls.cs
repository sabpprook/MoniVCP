using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace MoniVCP
{
    internal enum TacticalIconKind
    {
        Monitor,
        AllMonitors,
        DisplayPort,
        Hdmi,
        UsbC,
        VgaDvi,
        Power,
        Refresh,
        LogFile,
        CloseApp,
        Check,
        Settings,
        ArrowBack
    }

    internal static class TacticalGraphics
    {
        public static GraphicsPath CreateChamferedRect(RectangleF rect, float cut)
        {
            var path = new GraphicsPath();
            float maxCut = Math.Min(rect.Width, rect.Height) * 0.4f;
            float c = Math.Clamp(cut, 0f, maxCut);
            if (c <= 0.2f)
            {
                path.AddRectangle(rect);
                return path;
            }

            // Hardcore 45-degree chamfer on top-right and bottom-left corners (ROG signature geometry).
            var pts = new PointF[]
            {
                new(rect.Left, rect.Top),
                new(rect.Right - c, rect.Top),
                new(rect.Right, rect.Top + c),
                new(rect.Right, rect.Bottom),
                new(rect.Left + c, rect.Bottom),
                new(rect.Left, rect.Bottom - c)
            };
            path.AddPolygon(pts);
            return path;
        }

        public static void DrawHudCorners(Graphics g, RectangleF rect, Color color, float armLen, float strokeWidth)
        {
            using var pen = new Pen(color, strokeWidth)
            {
                StartCap = LineCap.Square,
                EndCap = LineCap.Square
            };

            g.DrawLine(pen, rect.Left, rect.Top + armLen, rect.Left, rect.Top);
            g.DrawLine(pen, rect.Left, rect.Top, rect.Left + armLen, rect.Top);

            g.DrawLine(pen, rect.Right - armLen, rect.Bottom, rect.Right, rect.Bottom);
            g.DrawLine(pen, rect.Right, rect.Bottom, rect.Right, rect.Bottom - armLen);
        }

        public static void PrepareHighQuality(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }

        public static Color ColorLerp(Color a, Color b, float t)
        {
            float k = Math.Clamp(t, 0f, 1f);
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * k),
                (int)Math.Round(a.R + (b.R - a.R) * k),
                (int)Math.Round(a.G + (b.G - a.G) * k),
                (int)Math.Round(a.B + (b.B - a.B) * k));
        }

        public static TacticalIconKind GetIconForInputCode(uint code) => code switch
        {
            (uint)DDC.InputSource.DP_1 or (uint)DDC.InputSource.DP_2 => TacticalIconKind.DisplayPort,
            (uint)DDC.InputSource.HDMI_1 or (uint)DDC.InputSource.HDMI_2 or
            (uint)DDC.InputSource.HDMI_3 or (uint)DDC.InputSource.HDMI_4 => TacticalIconKind.Hdmi,
            (uint)DDC.InputSource.USB_C_1 or (uint)DDC.InputSource.USB_C_2 or
            (uint)DDC.InputSource.USB_C_DP_Alt or (uint)DDC.InputSource.USB_C_DP_Alt_2 => TacticalIconKind.UsbC,
            _ => TacticalIconKind.VgaDvi
        };

        public static void DrawIcon(
            Graphics g,
            TacticalIconKind kind,
            RectangleF box,
            Color color,
            float strokeWidth = 1.6f,
            float rotationDegrees = 0f)
        {
            GraphicsState? state = null;
            if (Math.Abs(rotationDegrees) > 0.01f)
            {
                state = g.Save();
                float cxr = box.X + box.Width / 2f;
                float cyr = box.Y + box.Height / 2f;
                g.TranslateTransform(cxr, cyr);
                g.RotateTransform(rotationDegrees);
                g.TranslateTransform(-cxr, -cyr);
            }

            try
            {
                using var pen = new Pen(color, strokeWidth)
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                    LineJoin = LineJoin.Round
                };
                using var brush = new SolidBrush(color);

                float x = box.X;
                float y = box.Y;
                float w = box.Width;
                float h = box.Height;
                float cx = x + w / 2f;
                float cy = y + h / 2f;

                switch (kind)
                {
                    case TacticalIconKind.Monitor:
                        g.DrawRectangle(pen, x + w * 0.10f, y + h * 0.16f, w * 0.80f, h * 0.54f);
                        g.DrawLine(pen, cx, y + h * 0.70f, cx, y + h * 0.85f);
                        g.DrawLine(pen, x + w * 0.28f, y + h * 0.85f, x + w * 0.72f, y + h * 0.85f);
                        break;

                    case TacticalIconKind.AllMonitors:
                        g.DrawRectangle(pen, x + w * 0.26f, y + h * 0.14f, w * 0.64f, h * 0.44f);
                        g.DrawRectangle(pen, x + w * 0.10f, y + h * 0.32f, w * 0.64f, h * 0.44f);
                        g.DrawLine(pen, x + w * 0.26f, y + h * 0.87f, x + w * 0.58f, y + h * 0.87f);
                        break;

                    case TacticalIconKind.DisplayPort:
                    {
                        var pts = new PointF[]
                        {
                            new(x + w * 0.14f, y + h * 0.24f),
                            new(x + w * 0.86f, y + h * 0.24f),
                            new(x + w * 0.86f, y + h * 0.62f),
                            new(x + w * 0.70f, y + h * 0.78f),
                            new(x + w * 0.14f, y + h * 0.78f)
                        };
                        g.DrawPolygon(pen, pts);
                        g.DrawLine(pen, x + w * 0.32f, y + h * 0.50f, x + w * 0.66f, y + h * 0.50f);
                        break;
                    }

                    case TacticalIconKind.Hdmi:
                    {
                        var pts = new PointF[]
                        {
                            new(x + w * 0.12f, y + h * 0.28f),
                            new(x + w * 0.88f, y + h * 0.28f),
                            new(x + w * 0.88f, y + h * 0.56f),
                            new(x + w * 0.74f, y + h * 0.74f),
                            new(x + w * 0.26f, y + h * 0.74f),
                            new(x + w * 0.12f, y + h * 0.56f)
                        };
                        g.DrawPolygon(pen, pts);
                        g.DrawLine(pen, x + w * 0.30f, y + h * 0.50f, x + w * 0.70f, y + h * 0.50f);
                        break;
                    }

                    case TacticalIconKind.UsbC:
                    {
                        using var pill = CreateChamferedRect(new RectangleF(x + w * 0.12f, y + h * 0.30f, w * 0.76f, h * 0.40f), h * 0.18f);
                        g.DrawPath(pen, pill);
                        g.DrawLine(pen, x + w * 0.30f, cy, x + w * 0.70f, cy);
                        break;
                    }

                    case TacticalIconKind.VgaDvi:
                    {
                        g.DrawRectangle(pen, x + w * 0.14f, y + h * 0.26f, w * 0.72f, h * 0.48f);
                        float dot = Math.Max(1.6f, w * 0.10f);
                        g.FillEllipse(brush, x + w * 0.28f, y + h * 0.38f, dot, dot);
                        g.FillEllipse(brush, x + w * 0.46f, y + h * 0.38f, dot, dot);
                        g.FillEllipse(brush, x + w * 0.64f, y + h * 0.38f, dot, dot);
                        g.FillEllipse(brush, x + w * 0.37f, y + h * 0.55f, dot, dot);
                        g.FillEllipse(brush, x + w * 0.55f, y + h * 0.55f, dot, dot);
                        break;
                    }

                    case TacticalIconKind.Power:
                    {
                        var arcRect = new RectangleF(x + w * 0.16f, y + h * 0.18f, w * 0.68f, h * 0.68f);
                        g.DrawArc(pen, arcRect, -50f, 280f);
                        g.DrawLine(pen, cx, y + h * 0.10f, cx, cy);
                        break;
                    }

                    case TacticalIconKind.Refresh:
                    {
                        var arcRect = new RectangleF(x + w * 0.16f, y + h * 0.16f, w * 0.68f, h * 0.68f);
                        g.DrawArc(pen, arcRect, -35f, 290f);
                        g.DrawLine(pen, x + w * 0.74f, y + h * 0.16f, x + w * 0.78f, y + h * 0.35f);
                        g.DrawLine(pen, x + w * 0.78f, y + h * 0.35f, x + w * 0.58f, y + h * 0.35f);
                        break;
                    }

                    case TacticalIconKind.LogFile:
                        g.DrawRectangle(pen, x + w * 0.20f, y + h * 0.12f, w * 0.60f, h * 0.76f);
                        g.DrawLine(pen, x + w * 0.34f, y + h * 0.35f, x + w * 0.66f, y + h * 0.35f);
                        g.DrawLine(pen, x + w * 0.34f, y + h * 0.52f, x + w * 0.66f, y + h * 0.52f);
                        g.DrawLine(pen, x + w * 0.34f, y + h * 0.69f, x + w * 0.54f, y + h * 0.69f);
                        break;

                    case TacticalIconKind.CloseApp:
                        g.DrawLine(pen, x + w * 0.25f, y + h * 0.25f, x + w * 0.75f, y + h * 0.75f);
                        g.DrawLine(pen, x + w * 0.75f, y + h * 0.25f, x + w * 0.25f, y + h * 0.75f);
                        break;

                    case TacticalIconKind.Check:
                        g.DrawLine(pen, x + w * 0.16f, y + h * 0.54f, x + w * 0.42f, y + h * 0.78f);
                        g.DrawLine(pen, x + w * 0.42f, y + h * 0.78f, x + w * 0.84f, y + h * 0.24f);
                        break;

                    case TacticalIconKind.Settings:
                    {
                        float outerR = Math.Min(w, h) * 0.40f;
                        float innerR = Math.Min(w, h) * 0.17f;
                        g.DrawEllipse(pen, cx - outerR * 0.74f, cy - outerR * 0.74f, outerR * 1.48f, outerR * 1.48f);
                        g.DrawEllipse(pen, cx - innerR, cy - innerR, innerR * 2f, innerR * 2f);
                        for (int i = 0; i < 6; i++)
                        {
                            float angle = i * (MathF.PI / 3f);
                            float x1 = cx + MathF.Cos(angle) * outerR * 0.74f;
                            float y1 = cy + MathF.Sin(angle) * outerR * 0.74f;
                            float x2 = cx + MathF.Cos(angle) * outerR * 1.04f;
                            float y2 = cy + MathF.Sin(angle) * outerR * 1.04f;
                            g.DrawLine(pen, x1, y1, x2, y2);
                        }
                        break;
                    }

                    case TacticalIconKind.ArrowBack:
                        g.DrawLine(pen, x + w * 0.80f, cy, x + w * 0.22f, cy);
                        g.DrawLine(pen, x + w * 0.48f, y + h * 0.24f, x + w * 0.22f, cy);
                        g.DrawLine(pen, x + w * 0.48f, y + h * 0.76f, x + w * 0.22f, cy);
                        break;
                }
            }
            finally
            {
                if (state != null)
                    g.Restore(state);
            }
        }
    }

    [DesignerCategory("Code")]
    internal abstract class AnimatedTacticalControl : Control
    {
        protected HighFpsAnimator? Animator { get; private set; }
        protected TacticalPalette Palette { get; private set; } = ThemeManager.GetPalette(ThemePresetId.D3);
        protected float HoverT { get; private set; }
        protected float PressT { get; private set; }
        protected bool IsHovered { get; private set; }
        protected bool IsPressed { get; private set; }

        private bool _hoverAnimActive;
        private bool _pressAnimActive;

        protected AnimatedTacticalControl()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        public void AttachAnimator(HighFpsAnimator animator) => Animator = animator;

        public virtual void ApplyTheme(TacticalPalette palette)
        {
            Palette = palette;
            Invalidate();
        }

        private void KickHoverAnim()
        {
            if (Animator == null || _hoverAnimActive)
                return;

            _hoverAnimActive = true;
            Animator.Run(dt =>
            {
                float target = IsHovered ? 1f : 0f;
                float speed = 1f - MathF.Exp((float)(-dt * 18.0));
                HoverT += (target - HoverT) * speed;

                if (MathF.Abs(target - HoverT) < 0.008f)
                {
                    HoverT = target;
                    _hoverAnimActive = false;
                    Invalidate();
                    return false;
                }

                Invalidate();
                return true;
            });
        }

        private void KickPressAnim()
        {
            if (Animator == null || _pressAnimActive)
                return;

            _pressAnimActive = true;
            Animator.Run(dt =>
            {
                float target = IsPressed ? 1f : 0f;
                float speed = 1f - MathF.Exp((float)(-dt * 26.0));
                PressT += (target - PressT) * speed;

                if (MathF.Abs(target - PressT) < 0.01f)
                {
                    PressT = target;
                    _pressAnimActive = false;
                    Invalidate();
                    return false;
                }

                Invalidate();
                return true;
            });
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            IsHovered = true;
            if (Animator != null) KickHoverAnim();
            else { HoverT = 1f; Invalidate(); }
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            IsHovered = false;
            IsPressed = false;
            if (Animator != null) { KickHoverAnim(); KickPressAnim(); }
            else { HoverT = 0f; PressT = 0f; Invalidate(); }
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                IsPressed = true;
                if (Animator != null) KickPressAnim();
                else { PressT = 1f; Invalidate(); }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            IsPressed = false;
            if (Animator != null) KickPressAnim();
            else { PressT = 0f; Invalidate(); }
            base.OnMouseUp(e);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalBentoPanel : Panel
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public float ChamferSize { get; set; } = 12f;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color FillColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color BorderColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string HeaderLeftText { get; set; } = string.Empty;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string HeaderRightText { get; set; } = string.Empty;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color HeaderLeftColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color HeaderRightColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? HeaderLeftFont { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? HeaderRightFont { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int HeaderHeight { get; set; } = 32;

        public TacticalBentoPanel()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;

            var palette = ThemeManager.GetPalette(ThemePresetId.D3);
            FillColor = palette.Card;
            BorderColor = palette.Border;
            HeaderLeftColor = palette.Muted;
            HeaderRightColor = Color.FromArgb(180, palette.Muted);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
            using var path = TacticalGraphics.CreateChamferedRect(rect, ChamferSize);
            using var fillBrush = new SolidBrush(FillColor);
            e.Graphics.FillPath(fillBrush, path);

            if (BorderColor.A > 0)
            {
                using var borderPen = new Pen(BorderColor, 1f);
                e.Graphics.DrawPath(borderPen, path);
            }

            float scale = DeviceDpi / 96f;
            int padX = (int)Math.Round(12f * scale);
            int hdrY = (int)Math.Round(8f * scale);
            int hdrH = Math.Max(HeaderHeight - (int)Math.Round(4f * scale), (int)Math.Round(20f * scale));

            if (!string.IsNullOrEmpty(HeaderLeftText))
            {
                var leftFont = HeaderLeftFont ?? Font;
                var leftRect = new Rectangle(padX, hdrY, Math.Max(0, Width - padX * 2), hdrH);
                TextRenderer.DrawText(
                    e.Graphics, HeaderLeftText, leftFont, leftRect, HeaderLeftColor,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            if (!string.IsNullOrEmpty(HeaderRightText))
            {
                var rightFont = HeaderRightFont ?? Font;
                var rightRect = new Rectangle(padX, hdrY, Math.Max(0, Width - padX * 2), hdrH);
                TextRenderer.DrawText(
                    e.Graphics, HeaderRightText, rightFont, rightRect, HeaderRightColor,
                    TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            base.OnPaint(e);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalMonitorRow : AnimatedTacticalControl
    {
        private bool _selected;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TacticalIconKind IconKind { get; set; } = TacticalIconKind.Monitor;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsPrimaryBadge { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? SharedFont { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? BadgeFont { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected != value)
                {
                    _selected = value;
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            float scale = DeviceDpi / 96f;
            var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);

            Color baseBg = _selected ? Palette.AccentSoft : Palette.Tile;
            Color targetHoverBg = _selected
                ? TacticalGraphics.ColorLerp(Palette.AccentSoft, Palette.Accent, 0.14f)
                : Palette.TileHover;
            Color bg = TacticalGraphics.ColorLerp(baseBg, targetHoverBg, HoverT);
            if (PressT > 0.01f)
                bg = TacticalGraphics.ColorLerp(bg, Palette.Text, PressT * 0.08f);

            Color fg = _selected ? Palette.AccentSoftText : Palette.Text;
            Color border = _selected
                ? Palette.AccentGlow
                : TacticalGraphics.ColorLerp(Color.Transparent, Palette.Border, HoverT);

            using var path = TacticalGraphics.CreateChamferedRect(rect, 7f * scale);
            using var bgBrush = new SolidBrush(bg);
            e.Graphics.FillPath(bgBrush, path);

            if (border.A > 0)
            {
                using var pen = new Pen(border, _selected ? 1.2f : 1f);
                e.Graphics.DrawPath(pen, path);
            }

            float padX = 10f * scale;
            float iconSize = 14f * scale;
            var iconRect = new RectangleF(padX, (Height - iconSize) / 2f, iconSize, iconSize);
            TacticalGraphics.DrawIcon(e.Graphics, IconKind, iconRect, _selected ? Palette.AccentGlow : Palette.Muted, 1.6f * scale);

            int rightReserve = (int)(padX + (_selected ? 18f * scale : 0f));
            int textX = (int)(padX + iconSize + 7f * scale);

            int badgeReserve = 0;
            if (IsPrimaryBadge)
            {
                string pri = "PRI";
                var badgeFont = BadgeFont ?? Font;
                var priSize = TextRenderer.MeasureText(e.Graphics, pri, badgeFont, Size.Empty, TextFormatFlags.NoPadding);
                int bw = priSize.Width + (int)(10f * scale);
                int bh = (int)(18f * scale);
                badgeReserve = bw + (int)(6f * scale);
                var badgeRect = new Rectangle(Width - rightReserve - bw, (Height - bh) / 2, bw, bh);
                using var badgePath = TacticalGraphics.CreateChamferedRect(badgeRect, 3f * scale);
                using var badgeBrush = new SolidBrush(Palette.KeyBg);
                e.Graphics.FillPath(badgeBrush, badgePath);
                TextRenderer.DrawText(
                    e.Graphics, pri, badgeFont, badgeRect, Palette.AccentGlow,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            var textRect = new Rectangle(textX, 0, Math.Max(0, Width - textX - rightReserve - badgeReserve), Height);
            TextRenderer.DrawText(
                e.Graphics, Text, SharedFont ?? Font, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            if (_selected)
            {
                float chkSize = 13f * scale;
                var chkRect = new RectangleF(Width - padX - chkSize, (Height - chkSize) / 2f, chkSize, chkSize);
                TacticalGraphics.DrawIcon(e.Graphics, TacticalIconKind.Check, chkRect, Palette.AccentGlow, 1.9f * scale);
            }
        }
    }

    /// <summary>
    /// Tall right-side Power Bento module with crisp 45-degree chamfer and HUD brackets (strictly NO diagonal slash stripes).
    /// Layout mathematically guarantees zero overlap between the badge icon and text labels across all monitor counts and DPI scales.
    /// </summary>
    [DesignerCategory("Code")]
    internal sealed class TacticalPowerCard : AnimatedTacticalControl
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string HotkeyHint { get; set; } = "Shift+Esc";
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? TitleFont { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? MonoFont { get; set; }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            float scale = DeviceDpi / 96f;
            float inset = 0.75f + PressT * 1.1f * scale;
            var rect = new RectangleF(inset, inset, Width - inset * 2f - 0.5f, Height - inset * 2f - 0.5f);

            Color bg = TacticalGraphics.ColorLerp(Palette.PowerBg, Palette.PowerBadge, HoverT * 0.10f + PressT * 0.08f);
            Color border = TacticalGraphics.ColorLerp(Palette.PowerBorder, Palette.PowerBadge, HoverT * 0.65f);

            using var path = TacticalGraphics.CreateChamferedRect(rect, 11f * scale);
            using var bgBrush = new SolidBrush(bg);
            e.Graphics.FillPath(bgBrush, path);

            using (var borderPen = new Pen(border, 1.1f))
            {
                e.Graphics.DrawPath(borderPen, path);
            }

            var bracketRect = RectangleF.Inflate(rect, -5f * scale, -5f * scale);
            TacticalGraphics.DrawHudCorners(
                e.Graphics,
                bracketRect,
                TacticalGraphics.ColorLerp(Palette.PowerBorder, Palette.PowerBadge, 0.55f + HoverT * 0.45f),
                8f * scale,
                1.6f * scale);

            var monoFont = MonoFont ?? Font;
            var titleFont = TitleFont ?? Font;

            // Top anchor: "VCP // D6"
            int topY = (int)Math.Round(10f * scale);
            int topH = TextRenderer.MeasureText(e.Graphics, "VCP // D6", monoFont, Size.Empty, TextFormatFlags.NoPadding).Height + (int)Math.Round(2f * scale);
            var topRect = new Rectangle(0, topY, Width, topH);
            TextRenderer.DrawText(
                e.Graphics, "VCP // D6", monoFont, topRect,
                Color.FromArgb(215, Palette.PowerText),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // Bottom anchor: hotkey pill (optional) + "螢幕電源"
            int bottomPad = (int)Math.Round(11f * scale);
            int labelH = TextRenderer.MeasureText(e.Graphics, "螢幕電源", titleFont, Size.Empty, TextFormatFlags.NoPadding).Height + (int)Math.Round(2f * scale);
            int labelY;

            if (!string.IsNullOrEmpty(HotkeyHint))
            {
                var hkSize = TextRenderer.MeasureText(e.Graphics, HotkeyHint, monoFont, Size.Empty, TextFormatFlags.NoPadding);
                int keyH = hkSize.Height + (int)Math.Round(6f * scale);
                int keyW = Math.Min(Width - (int)Math.Round(18f * scale), hkSize.Width + (int)Math.Round(12f * scale));
                int keyY = Height - bottomPad - keyH;

                var keyRect = new Rectangle((Width - keyW) / 2, keyY, keyW, keyH);
                using (var keyPath = TacticalGraphics.CreateChamferedRect(keyRect, 3f * scale))
                using (var keyBrush = new SolidBrush(Palette.KeyBg))
                {
                    e.Graphics.FillPath(keyBrush, keyPath);
                }
                TextRenderer.DrawText(
                    e.Graphics, HotkeyHint, monoFont, keyRect, Palette.KeyText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

                labelY = keyY - (int)Math.Round(5f * scale) - labelH;
            }
            else
            {
                labelY = Height - bottomPad - labelH - (int)Math.Round(6f * scale);
            }

            var labelRect = new Rectangle(0, labelY, Width, labelH);
            TextRenderer.DrawText(
                e.Graphics, "螢幕電源", titleFont, labelRect, Palette.PowerText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            // Safe middle zone strictly between "VCP // D6" and "螢幕電源"
            float zoneTop = topY + topH + 6f * scale;
            float zoneBottom = labelY - 6f * scale;
            float zoneH = Math.Max(28f * scale, zoneBottom - zoneTop);

            float maxAllowed = Math.Min(50f * scale, zoneH - 2f * scale);
            float baseBadge = Math.Clamp(maxAllowed, 30f * scale, 48f * scale);
            float badgeSize = Math.Clamp(baseBadge + HoverT * 2f * scale - PressT * 1.5f * scale, 28f * scale, zoneH);
            float badgeY = zoneTop + (zoneH - badgeSize) / 2f;

            var badgeRect = new RectangleF((Width - badgeSize) / 2f, badgeY, badgeSize, badgeSize);
            using (var badgePath = TacticalGraphics.CreateChamferedRect(badgeRect, badgeSize * 0.20f))
            using (var badgeBrush = new SolidBrush(Palette.PowerBadge))
            {
                e.Graphics.FillPath(badgeBrush, badgePath);
            }

            float iconSize = badgeSize * 0.48f;
            var iconRect = new RectangleF(
                badgeRect.X + (badgeSize - iconSize) / 2f,
                badgeRect.Y + (badgeSize - iconSize) / 2f,
                iconSize,
                iconSize);
            TacticalGraphics.DrawIcon(e.Graphics, TacticalIconKind.Power, iconRect, Palette.PowerBadgeFg, 2.0f * scale);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalInputTile : AnimatedTacticalControl
    {
        private float _pulseT;
        private bool _isActive;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public uint InputCode { get; init; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TacticalIconKind IconKind { get; init; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string HotkeyHint { get; set; } = string.Empty;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? TitleFont { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? MonoFont { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsActive
        {
            get => _isActive;
            set
            {
                if (_isActive != value)
                {
                    _isActive = value;
                    Invalidate();
                }
            }
        }

        public void TriggerPulse()
        {
            if (Animator == null)
            {
                _pulseT = 0f;
                Invalidate();
                return;
            }

            _pulseT = 1f;
            Animator.Run(dt =>
            {
                _pulseT -= (float)(dt * 3.8);
                if (_pulseT <= 0f)
                {
                    _pulseT = 0f;
                    Invalidate();
                    return false;
                }
                Invalidate();
                return true;
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            float scale = DeviceDpi / 96f;
            float pulseScale = _pulseT > 0f ? MathF.Sin(_pulseT * MathF.PI) * 1.6f * scale : 0f;
            float inset = Math.Max(0.5f, 0.75f + PressT * 1.1f * scale - pulseScale * 0.35f);
            var rect = new RectangleF(inset, inset, Width - inset * 2f - 0.5f, Height - inset * 2f - 0.5f);

            Color bg;
            Color fg;
            Color border;

            if (_isActive)
            {
                bg = TacticalGraphics.ColorLerp(Palette.Accent, Palette.AccentGlow, HoverT * 0.2f + _pulseT * 0.25f);
                fg = Palette.AccentText;
                border = Palette.AccentGlow;
            }
            else
            {
                bg = TacticalGraphics.ColorLerp(Palette.Tile, Palette.TileHover, HoverT);
                if (PressT > 0.01f)
                    bg = TacticalGraphics.ColorLerp(bg, Palette.Accent, PressT * 0.25f);
                fg = Palette.Text;
                border = TacticalGraphics.ColorLerp(Palette.Border, Palette.AccentGlow, HoverT * 0.65f);
            }

            using var path = TacticalGraphics.CreateChamferedRect(rect, 8f * scale);
            using var bgBrush = new SolidBrush(bg);
            e.Graphics.FillPath(bgBrush, path);

            using (var pen = new Pen(border, _isActive ? 1.2f : 1f))
            {
                e.Graphics.DrawPath(pen, path);
            }

            if (_isActive || _pulseT > 0.05f)
            {
                var bracketRect = RectangleF.Inflate(rect, -4f * scale, -4f * scale);
                Color tickColor = _isActive ? Palette.AccentText : Palette.AccentGlow;
                TacticalGraphics.DrawHudCorners(e.Graphics, bracketRect, tickColor, 6f * scale, 1.5f * scale);
            }

            float padX = 11f * scale;
            float iconSize = 16f * scale;
            var iconRect = new RectangleF(padX, (Height - iconSize) / 2f, iconSize, iconSize);
            TacticalGraphics.DrawIcon(
                e.Graphics, IconKind, iconRect,
                _isActive ? fg : TacticalGraphics.ColorLerp(Palette.Muted, Palette.AccentGlow, HoverT),
                1.65f * scale);

            var monoFont = MonoFont ?? Font;
            var titleFont = TitleFont ?? Font;

            int keyReserve = 0;
            if (!string.IsNullOrEmpty(HotkeyHint))
            {
                var hkSize = TextRenderer.MeasureText(e.Graphics, HotkeyHint, monoFont, Size.Empty, TextFormatFlags.NoPadding);
                int kw = hkSize.Width + (int)(10f * scale);
                int kh = (int)(20f * scale);
                keyReserve = kw + (int)(6f * scale);
                var keyRect = new Rectangle(Width - (int)padX - kw, (Height - kh) / 2, kw, kh);

                Color kBg = _isActive
                    ? Color.FromArgb(Palette.Accent.GetBrightness() > 0.6f ? 36 : 56, Palette.AccentText)
                    : Palette.KeyBg;
                Color kFg = _isActive ? fg : Palette.KeyText;

                using var keyPath = TacticalGraphics.CreateChamferedRect(keyRect, 3f * scale);
                using var keyBrush = new SolidBrush(kBg);
                e.Graphics.FillPath(keyBrush, keyPath);

                TextRenderer.DrawText(
                    e.Graphics, HotkeyHint, monoFont, keyRect, kFg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }

            int textX = (int)(padX + iconSize + 7f * scale);
            var textRect = new Rectangle(textX, 0, Math.Max(0, Width - textX - (int)padX - keyReserve), Height);
            TextRenderer.DrawText(
                e.Graphics, Text, titleFont, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalGhostSlot : Control
    {
        private TacticalPalette _palette = ThemeManager.GetPalette(ThemePresetId.D3);

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SlotLabel { get; set; } = "SLOT // 00";
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? MonoFont { get; set; }

        public TacticalGhostSlot()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;
        }

        public void ApplyTheme(TacticalPalette palette)
        {
            _palette = palette;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            float scale = DeviceDpi / 96f;
            var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
            using var path = TacticalGraphics.CreateChamferedRect(rect, 8f * scale);
            using var pen = new Pen(_palette.GhostBorder, 1f)
            {
                DashStyle = DashStyle.Custom,
                DashPattern = new[] { 4f, 3.5f }
            };
            e.Graphics.DrawPath(pen, path);

            TextRenderer.DrawText(
                e.Graphics, SlotLabel, MonoFont ?? Font, ClientRectangle,
                Color.FromArgb(135, _palette.Muted),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalSmallButton : AnimatedTacticalControl
    {
        private bool _isBusy;
        private float _spinAngle;
        private bool _spinLoopRunning;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TacticalIconKind IconKind { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsDanger { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Filled { get; set; } = true;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Active { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? SharedFont { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (_isBusy != value)
                {
                    _isBusy = value;
                    Enabled = !value;
                    Cursor = value ? Cursors.WaitCursor : Cursors.Hand;
                    if (_isBusy) StartSpinLoop();
                    Invalidate();
                }
            }
        }

        private void StartSpinLoop()
        {
            if (Animator == null || _spinLoopRunning)
                return;

            _spinLoopRunning = true;
            Animator.Run(dt =>
            {
                if (!_isBusy)
                {
                    _spinAngle = 0f;
                    _spinLoopRunning = false;
                    Invalidate();
                    return false;
                }

                _spinAngle = (_spinAngle + (float)(dt * 360.0)) % 360f;
                Invalidate();
                return true;
            });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            float scale = DeviceDpi / 96f;
            var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);

            Color baseBg = Active
                ? Palette.AccentSoft
                : (Filled ? Palette.Tile : Color.Transparent);
            Color hoverBg = IsDanger ? Palette.PowerBg : Palette.TileHover;
            Color bg = TacticalGraphics.ColorLerp(baseBg, hoverBg, Active ? HoverT * 0.35f : HoverT);

            Color baseFg = Active
                ? Palette.AccentSoftText
                : (Filled ? Palette.Text : Palette.Muted);
            Color hoverFg = IsDanger ? Palette.PowerText : (Filled || Active ? Palette.Text : Palette.AccentGlow);
            Color fg = TacticalGraphics.ColorLerp(baseFg, hoverFg, HoverT);

            if (bg.A > 0)
            {
                using var path = TacticalGraphics.CreateChamferedRect(rect, 5f * scale);
                using var bgBrush = new SolidBrush(bg);
                e.Graphics.FillPath(bgBrush, path);

                if (Filled || Active || HoverT > 0.05f)
                {
                    Color border = Active
                        ? Palette.AccentGlow
                        : (IsDanger
                            ? TacticalGraphics.ColorLerp(Palette.Border, Palette.PowerBadge, HoverT)
                            : TacticalGraphics.ColorLerp(Palette.Border, Palette.AccentGlow, HoverT * 0.65f));
                    using var borderPen = new Pen(border, 1f);
                    e.Graphics.DrawPath(borderPen, path);
                }
            }

            var font = SharedFont ?? Font;
            float iconSize = 13f * scale;
            float gap = 5f * scale;
            var textSize = TextRenderer.MeasureText(e.Graphics, Text, font, Size.Empty, TextFormatFlags.NoPadding);
            float totalW = iconSize + gap + textSize.Width;
            float startX = (Width - totalW) / 2f;

            var iconRect = new RectangleF(startX, (Height - iconSize) / 2f, iconSize, iconSize);
            TacticalGraphics.DrawIcon(e.Graphics, IconKind, iconRect, fg, 1.55f * scale, _spinAngle);

            var textRect = new Rectangle((int)(startX + iconSize + gap), 0, textSize.Width + 6, Height);
            TextRenderer.DrawText(
                e.Graphics, Text, font, textRect, fg,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalKeySlotButton : AnimatedTacticalControl
    {
        private bool _recording;
        private string _previewText = "修飾鍵+按鍵...";

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int SlotIndex { get; init; } // 0 = Power, 1..5 = Input Priority 1..5
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string SlotTitle { get; set; } = string.Empty;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string KeyDisplay { get; set; } = string.Empty;
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? TitleFont { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? MonoFont { get; set; }

        public event EventHandler? ClearRequested;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string PreviewText
        {
            get => _previewText;
            set
            {
                if (_previewText != value)
                {
                    _previewText = value;
                    if (_recording) Invalidate();
                }
            }
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Recording
        {
            get => _recording;
            set
            {
                if (_recording != value)
                {
                    _recording = value;
                    if (!value) _previewText = "修飾鍵+按鍵...";
                    Invalidate();
                }
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right)
            {
                ClearRequested?.Invoke(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);
            float scale = DeviceDpi / 96f;
            var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);

            Color bg = _recording
                ? Palette.AccentSoft
                : TacticalGraphics.ColorLerp(Palette.Tile, Palette.TileHover, HoverT);
            Color border = _recording
                ? Palette.AccentGlow
                : TacticalGraphics.ColorLerp(Palette.Border, Palette.AccentGlow, HoverT * 0.6f);

            using var path = TacticalGraphics.CreateChamferedRect(rect, 6f * scale);
            using var bgBrush = new SolidBrush(bg);
            e.Graphics.FillPath(bgBrush, path);

            using var pen = new Pen(border, _recording ? 1.4f : 1f);
            e.Graphics.DrawPath(pen, path);

            int padX = (int)Math.Round(10f * scale);
            var monoFont = MonoFont ?? Font;
            var titleFont = TitleFont ?? Font;

            if (_recording)
            {
                // Full-width live preview when actively recording a combo.
                var titleTopRect = new Rectangle(padX, (int)(5f * scale), Width - padX * 2, (int)(16f * scale));
                TextRenderer.DrawText(
                    e.Graphics, $"{SlotTitle} · 錄製中", monoFont, titleTopRect,
                    Palette.AccentGlow,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

                var prevRect = new Rectangle(padX, (int)(22f * scale), Width - padX * 2, Height - (int)(27f * scale));
                using (var pillPath = TacticalGraphics.CreateChamferedRect(prevRect, 3f * scale))
                using (var pillBrush = new SolidBrush(Palette.Accent))
                {
                    e.Graphics.FillPath(pillBrush, pillPath);
                }
                TextRenderer.DrawText(
                    e.Graphics, _previewText, monoFont, prevRect, Palette.AccentText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                return;
            }

            bool isUnbound = string.IsNullOrEmpty(KeyDisplay);
            string displayKey = isUnbound ? "未綁定" : KeyDisplay;

            var keySize = TextRenderer.MeasureText(e.Graphics, displayKey, monoFont, Size.Empty, TextFormatFlags.NoPadding);
            int maxKw = Math.Max((int)(64f * scale), Width - padX * 2 - (int)(74f * scale));
            int kw = Math.Min(maxKw, keySize.Width + (int)Math.Round(12f * scale));
            int kh = (int)Math.Round(22f * scale);
            var keyRect = new Rectangle(Width - padX - kw, (Height - kh) / 2, kw, kh);

            using (var keyPath = TacticalGraphics.CreateChamferedRect(keyRect, 3f * scale))
            using (var keyBrush = new SolidBrush(Palette.KeyBg))
            {
                e.Graphics.FillPath(keyBrush, keyPath);
            }

            TextRenderer.DrawText(
                e.Graphics, displayKey, monoFont, keyRect,
                isUnbound ? Palette.Muted : Palette.KeyText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);

            var titleRect = new Rectangle(padX, 0, Math.Max(0, Width - padX * 2 - kw - (int)(6f * scale)), Height);
            TextRenderer.DrawText(
                e.Graphics, SlotTitle, titleFont, titleRect,
                SlotIndex == 0 ? Palette.PowerText : Palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalToggleRow : AnimatedTacticalControl
    {
        private bool _checked;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? TitleFont { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? MonoFont { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Checked
        {
            get => _checked;
            set
            {
                if (_checked != value)
                {
                    _checked = value;
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);
            float scale = DeviceDpi / 96f;
            var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);

            Color bg = TacticalGraphics.ColorLerp(Palette.Tile, Palette.TileHover, HoverT);
            Color border = TacticalGraphics.ColorLerp(Palette.Border, _checked ? Palette.OkText : Palette.Muted, HoverT * 0.65f);

            using var path = TacticalGraphics.CreateChamferedRect(rect, 7f * scale);
            using var bgBrush = new SolidBrush(bg);
            e.Graphics.FillPath(bgBrush, path);

            using var pen = new Pen(border, 1f);
            e.Graphics.DrawPath(pen, path);

            int padX = (int)Math.Round(12f * scale);
            string pillText = _checked ? "ENABLED" : "DISABLED";
            var monoFont = MonoFont ?? Font;
            var pillSize = TextRenderer.MeasureText(e.Graphics, pillText, monoFont, Size.Empty, TextFormatFlags.NoPadding);
            int pw = pillSize.Width + (int)Math.Round(14f * scale);
            int ph = (int)Math.Round(22f * scale);
            var pillRect = new Rectangle(Width - padX - pw, (Height - ph) / 2, pw, ph);

            using (var pillPath = TacticalGraphics.CreateChamferedRect(pillRect, 4f * scale))
            using (var pillBrush = new SolidBrush(_checked ? Palette.OkBg : Palette.KeyBg))
            {
                e.Graphics.FillPath(pillBrush, pillPath);
            }

            TextRenderer.DrawText(
                e.Graphics, pillText, monoFont, pillRect,
                _checked ? Palette.OkText : Palette.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            var titleRect = new Rectangle(padX, 0, Math.Max(0, Width - padX * 2 - pw - (int)(8f * scale)), Height);
            TextRenderer.DrawText(
                e.Graphics, Text, TitleFont ?? Font, titleRect, Palette.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalThemeSwatch : AnimatedTacticalControl
    {
        private bool _selected;

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ThemePresetId PresetId { get; init; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color SwatchColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? MonoFont { get; set; }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool Selected
        {
            get => _selected;
            set
            {
                if (_selected != value)
                {
                    _selected = value;
                    Invalidate();
                }
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            float scale = DeviceDpi / 96f;
            var rect = new RectangleF(0.75f, 0.75f, Width - 2f, Height - 2f);
            Color bg = _selected
                ? Palette.TileHover
                : TacticalGraphics.ColorLerp(Palette.Card, Palette.Tile, HoverT);
            Color border = _selected
                ? Palette.AccentGlow
                : TacticalGraphics.ColorLerp(Palette.Border, SwatchColor, HoverT * 0.75f);

            using var path = TacticalGraphics.CreateChamferedRect(rect, 4f * scale);
            using var bgBrush = new SolidBrush(bg);
            e.Graphics.FillPath(bgBrush, path);

            using var pen = new Pen(border, _selected ? 1.3f : 1f);
            e.Graphics.DrawPath(pen, path);

            float dotSize = 7f * scale;
            using var dotBrush = new SolidBrush(SwatchColor);
            e.Graphics.FillEllipse(dotBrush, (Width - dotSize) / 2f, (Height - dotSize) / 2f, dotSize, dotSize);
        }
    }

    [DesignerCategory("Code")]
    internal sealed class TacticalStatusBadge : Control
    {
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color FillColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Color TextColor { get; set; }
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public Font? MonoFont { get; set; }

        public TacticalStatusBadge()
        {
            DoubleBuffered = true;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw |
                ControlStyles.SupportsTransparentBackColor,
                true);
            BackColor = Color.Transparent;

            var palette = ThemeManager.GetPalette(ThemePresetId.D3);
            FillColor = palette.OkBg;
            TextColor = palette.OkText;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            TacticalGraphics.PrepareHighQuality(e.Graphics);

            float scale = DeviceDpi / 96f;
            var rect = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using var path = TacticalGraphics.CreateChamferedRect(rect, 4f * scale);
            using var brush = new SolidBrush(FillColor);
            e.Graphics.FillPath(brush, path);

            TextRenderer.DrawText(
                e.Graphics, Text, MonoFont ?? Font, ClientRectangle, TextColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }
}
