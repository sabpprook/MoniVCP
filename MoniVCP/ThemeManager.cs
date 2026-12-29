using Microsoft.Win32;

namespace MoniVCP
{
    internal sealed record TacticalPalette(
        bool IsDark,
        Color Surface,
        Color Card,
        Color Tile,
        Color TileHover,
        Color Border,
        Color Text,
        Color Muted,
        Color Accent,
        Color AccentGlow,
        Color AccentText,
        Color AccentSoft,
        Color AccentSoftText,
        Color PowerBg,
        Color PowerBorder,
        Color PowerBadge,
        Color PowerBadgeFg,
        Color PowerText,
        Color OkBg,
        Color OkText,
        Color KeyBg,
        Color KeyText,
        Color GhostBorder,
        Color SlashStripe)
    {
        public static TacticalPalette Lerp(TacticalPalette a, TacticalPalette b, float t)
        {
            float k = Math.Clamp(t, 0f, 1f);
            return new TacticalPalette(
                IsDark: k >= 0.5f ? b.IsDark : a.IsDark,
                Surface: TacticalGraphics.ColorLerp(a.Surface, b.Surface, k),
                Card: TacticalGraphics.ColorLerp(a.Card, b.Card, k),
                Tile: TacticalGraphics.ColorLerp(a.Tile, b.Tile, k),
                TileHover: TacticalGraphics.ColorLerp(a.TileHover, b.TileHover, k),
                Border: TacticalGraphics.ColorLerp(a.Border, b.Border, k),
                Text: TacticalGraphics.ColorLerp(a.Text, b.Text, k),
                Muted: TacticalGraphics.ColorLerp(a.Muted, b.Muted, k),
                Accent: TacticalGraphics.ColorLerp(a.Accent, b.Accent, k),
                AccentGlow: TacticalGraphics.ColorLerp(a.AccentGlow, b.AccentGlow, k),
                AccentText: TacticalGraphics.ColorLerp(a.AccentText, b.AccentText, k),
                AccentSoft: TacticalGraphics.ColorLerp(a.AccentSoft, b.AccentSoft, k),
                AccentSoftText: TacticalGraphics.ColorLerp(a.AccentSoftText, b.AccentSoftText, k),
                PowerBg: TacticalGraphics.ColorLerp(a.PowerBg, b.PowerBg, k),
                PowerBorder: TacticalGraphics.ColorLerp(a.PowerBorder, b.PowerBorder, k),
                PowerBadge: TacticalGraphics.ColorLerp(a.PowerBadge, b.PowerBadge, k),
                PowerBadgeFg: TacticalGraphics.ColorLerp(a.PowerBadgeFg, b.PowerBadgeFg, k),
                PowerText: TacticalGraphics.ColorLerp(a.PowerText, b.PowerText, k),
                OkBg: TacticalGraphics.ColorLerp(a.OkBg, b.OkBg, k),
                OkText: TacticalGraphics.ColorLerp(a.OkText, b.OkText, k),
                KeyBg: TacticalGraphics.ColorLerp(a.KeyBg, b.KeyBg, k),
                KeyText: TacticalGraphics.ColorLerp(a.KeyText, b.KeyText, k),
                GhostBorder: TacticalGraphics.ColorLerp(a.GhostBorder, b.GhostBorder, k),
                SlashStripe: TacticalGraphics.ColorLerp(a.SlashStripe, b.SlashStripe, k));
        }
    }

    internal sealed record ThemePreset(
        ThemePresetId Id,
        string ShortCode,
        string DisplayName,
        TacticalPalette Dark,
        TacticalPalette Light);

    internal static class ThemeManager
    {
        private const string PersonalizeKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

        public static readonly IReadOnlyList<ThemePreset> Presets = new[]
        {
            new ThemePreset(
                ThemePresetId.D1,
                "D1",
                "D1 · 經典鈦灰藍",
                Dark: new TacticalPalette(
                    IsDark: true,
                    Surface: Color.FromArgb(28, 28, 30),
                    Card: Color.FromArgb(40, 40, 44),
                    Tile: Color.FromArgb(52, 52, 58),
                    TileHover: Color.FromArgb(62, 62, 70),
                    Border: Color.FromArgb(56, 56, 62),
                    Text: Color.FromArgb(245, 245, 247),
                    Muted: Color.FromArgb(161, 161, 166),
                    Accent: Color.FromArgb(10, 132, 255),
                    AccentGlow: Color.FromArgb(64, 156, 255),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(22, 53, 86),
                    AccentSoftText: Color.FromArgb(201, 228, 255),
                    PowerBg: Color.FromArgb(55, 43, 25),
                    PowerBorder: Color.FromArgb(87, 66, 35),
                    PowerBadge: Color.FromArgb(245, 158, 11),
                    PowerBadgeFg: Color.FromArgb(28, 21, 7),
                    PowerText: Color.FromArgb(252, 211, 77),
                    OkBg: Color.FromArgb(22, 56, 38),
                    OkText: Color.FromArgb(110, 231, 183),
                    KeyBg: Color.FromArgb(35, 35, 39),
                    KeyText: Color.FromArgb(212, 212, 216),
                    GhostBorder: Color.FromArgb(72, 161, 161, 166),
                    SlashStripe: Color.FromArgb(36, 64, 156, 255)),
                Light: new TacticalPalette(
                    IsDark: false,
                    Surface: Color.FromArgb(242, 243, 247),
                    Card: Color.White,
                    Tile: Color.FromArgb(239, 239, 245),
                    TileHover: Color.FromArgb(229, 230, 238),
                    Border: Color.FromArgb(220, 221, 229),
                    Text: Color.FromArgb(24, 24, 27),
                    Muted: Color.FromArgb(102, 102, 112),
                    Accent: Color.FromArgb(0, 122, 255),
                    AccentGlow: Color.FromArgb(0, 102, 220),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(230, 241, 255),
                    AccentSoftText: Color.FromArgb(0, 86, 179),
                    PowerBg: Color.FromArgb(255, 245, 230),
                    PowerBorder: Color.FromArgb(253, 224, 181),
                    PowerBadge: Color.FromArgb(234, 88, 12),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(180, 83, 9),
                    OkBg: Color.FromArgb(220, 252, 231),
                    OkText: Color.FromArgb(21, 128, 61),
                    KeyBg: Color.White,
                    KeyText: Color.FromArgb(82, 82, 91),
                    GhostBorder: Color.FromArgb(82, 102, 102, 112),
                    SlashStripe: Color.FromArgb(26, 0, 122, 255))),

            new ThemePreset(
                ThemePresetId.D2,
                "D2",
                "D2 · 北歐冷岩靛",
                Dark: new TacticalPalette(
                    IsDark: true,
                    Surface: Color.FromArgb(19, 22, 31),
                    Card: Color.FromArgb(28, 32, 43),
                    Tile: Color.FromArgb(37, 43, 57),
                    TileHover: Color.FromArgb(46, 54, 71),
                    Border: Color.FromArgb(46, 53, 70),
                    Text: Color.FromArgb(241, 245, 249),
                    Muted: Color.FromArgb(148, 163, 184),
                    Accent: Color.FromArgb(99, 102, 241),
                    AccentGlow: Color.FromArgb(129, 140, 248),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(36, 41, 82),
                    AccentSoftText: Color.FromArgb(199, 210, 254),
                    PowerBg: Color.FromArgb(50, 29, 39),
                    PowerBorder: Color.FromArgb(80, 40, 59),
                    PowerBadge: Color.FromArgb(244, 63, 94),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(253, 164, 175),
                    OkBg: Color.FromArgb(18, 54, 44),
                    OkText: Color.FromArgb(94, 234, 212),
                    KeyBg: Color.FromArgb(24, 28, 38),
                    KeyText: Color.FromArgb(203, 213, 225),
                    GhostBorder: Color.FromArgb(72, 148, 163, 184),
                    SlashStripe: Color.FromArgb(38, 129, 140, 248)),
                Light: new TacticalPalette(
                    IsDark: false,
                    Surface: Color.FromArgb(241, 245, 249),
                    Card: Color.White,
                    Tile: Color.FromArgb(238, 242, 247),
                    TileHover: Color.FromArgb(226, 232, 240),
                    Border: Color.FromArgb(215, 224, 234),
                    Text: Color.FromArgb(15, 23, 42),
                    Muted: Color.FromArgb(100, 116, 139),
                    Accent: Color.FromArgb(79, 70, 229),
                    AccentGlow: Color.FromArgb(99, 102, 241),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(238, 242, 255),
                    AccentSoftText: Color.FromArgb(55, 48, 163),
                    PowerBg: Color.FromArgb(255, 241, 242),
                    PowerBorder: Color.FromArgb(254, 205, 211),
                    PowerBadge: Color.FromArgb(225, 29, 72),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(190, 18, 60),
                    OkBg: Color.FromArgb(204, 251, 241),
                    OkText: Color.FromArgb(15, 118, 110),
                    KeyBg: Color.White,
                    KeyText: Color.FromArgb(71, 85, 105),
                    GhostBorder: Color.FromArgb(82, 100, 116, 139),
                    SlashStripe: Color.FromArgb(26, 79, 70, 229))),

            new ThemePreset(
                ThemePresetId.D3,
                "D3",
                "D3 · 黑曜電競青",
                Dark: new TacticalPalette(
                    IsDark: true,
                    Surface: Color.FromArgb(15, 18, 22),
                    Card: Color.FromArgb(23, 27, 33),
                    Tile: Color.FromArgb(32, 38, 47),
                    TileHover: Color.FromArgb(40, 48, 59),
                    Border: Color.FromArgb(42, 50, 62),
                    Text: Color.FromArgb(230, 237, 243),
                    Muted: Color.FromArgb(139, 151, 166),
                    Accent: Color.FromArgb(8, 145, 178),
                    AccentGlow: Color.FromArgb(34, 211, 238),
                    AccentText: Color.FromArgb(236, 254, 255),
                    AccentSoft: Color.FromArgb(14, 49, 59),
                    AccentSoftText: Color.FromArgb(165, 243, 252),
                    PowerBg: Color.FromArgb(46, 26, 34),
                    PowerBorder: Color.FromArgb(75, 38, 53),
                    PowerBadge: Color.FromArgb(251, 113, 133),
                    PowerBadgeFg: Color.FromArgb(40, 7, 15),
                    PowerText: Color.FromArgb(253, 164, 175),
                    OkBg: Color.FromArgb(13, 51, 43),
                    OkText: Color.FromArgb(94, 234, 212),
                    KeyBg: Color.FromArgb(18, 22, 28),
                    KeyText: Color.FromArgb(182, 195, 210),
                    GhostBorder: Color.FromArgb(72, 139, 151, 166),
                    SlashStripe: Color.FromArgb(38, 34, 211, 238)),
                Light: new TacticalPalette(
                    IsDark: false,
                    Surface: Color.FromArgb(243, 246, 249),
                    Card: Color.White,
                    Tile: Color.FromArgb(235, 241, 245),
                    TileHover: Color.FromArgb(223, 232, 238),
                    Border: Color.FromArgb(212, 222, 230),
                    Text: Color.FromArgb(14, 23, 38),
                    Muted: Color.FromArgb(91, 107, 124),
                    Accent: Color.FromArgb(8, 145, 178),
                    AccentGlow: Color.FromArgb(6, 182, 212),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(236, 254, 255),
                    AccentSoftText: Color.FromArgb(14, 116, 144),
                    PowerBg: Color.FromArgb(255, 241, 242),
                    PowerBorder: Color.FromArgb(254, 205, 211),
                    PowerBadge: Color.FromArgb(225, 29, 72),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(190, 18, 60),
                    OkBg: Color.FromArgb(204, 251, 241),
                    OkText: Color.FromArgb(15, 118, 110),
                    KeyBg: Color.White,
                    KeyText: Color.FromArgb(51, 65, 85),
                    GhostBorder: Color.FromArgb(82, 91, 107, 124),
                    SlashStripe: Color.FromArgb(26, 8, 145, 178))),

            new ThemePreset(
                ThemePresetId.D4,
                "D4",
                "D4 · 靜謐松石綠",
                Dark: new TacticalPalette(
                    IsDark: true,
                    Surface: Color.FromArgb(19, 23, 22),
                    Card: Color.FromArgb(27, 33, 31),
                    Tile: Color.FromArgb(36, 44, 41),
                    TileHover: Color.FromArgb(45, 55, 51),
                    Border: Color.FromArgb(46, 56, 52),
                    Text: Color.FromArgb(230, 236, 233),
                    Muted: Color.FromArgb(147, 163, 155),
                    Accent: Color.FromArgb(5, 150, 105),
                    AccentGlow: Color.FromArgb(52, 211, 153),
                    AccentText: Color.FromArgb(236, 253, 245),
                    AccentSoft: Color.FromArgb(21, 56, 44),
                    AccentSoftText: Color.FromArgb(167, 243, 208),
                    PowerBg: Color.FromArgb(50, 41, 24),
                    PowerBorder: Color.FromArgb(78, 63, 34),
                    PowerBadge: Color.FromArgb(245, 158, 11),
                    PowerBadgeFg: Color.FromArgb(29, 21, 5),
                    PowerText: Color.FromArgb(252, 211, 77),
                    OkBg: Color.FromArgb(20, 58, 44),
                    OkText: Color.FromArgb(110, 231, 183),
                    KeyBg: Color.FromArgb(22, 27, 25),
                    KeyText: Color.FromArgb(189, 208, 198),
                    GhostBorder: Color.FromArgb(72, 147, 163, 155),
                    SlashStripe: Color.FromArgb(36, 52, 211, 153)),
                Light: new TacticalPalette(
                    IsDark: false,
                    Surface: Color.FromArgb(242, 246, 244),
                    Card: Color.White,
                    Tile: Color.FromArgb(233, 240, 236),
                    TileHover: Color.FromArgb(221, 231, 225),
                    Border: Color.FromArgb(210, 223, 216),
                    Text: Color.FromArgb(20, 34, 27),
                    Muted: Color.FromArgb(82, 99, 91),
                    Accent: Color.FromArgb(5, 150, 105),
                    AccentGlow: Color.FromArgb(16, 185, 129),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(209, 250, 229),
                    AccentSoftText: Color.FromArgb(6, 95, 70),
                    PowerBg: Color.FromArgb(254, 243, 199),
                    PowerBorder: Color.FromArgb(253, 230, 138),
                    PowerBadge: Color.FromArgb(217, 119, 6),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(146, 64, 14),
                    OkBg: Color.FromArgb(209, 250, 229),
                    OkText: Color.FromArgb(6, 95, 70),
                    KeyBg: Color.White,
                    KeyText: Color.FromArgb(63, 79, 71),
                    GhostBorder: Color.FromArgb(82, 82, 99, 91),
                    SlashStripe: Color.FromArgb(26, 5, 150, 105))),

            new ThemePreset(
                ThemePresetId.D5,
                "D5",
                "D5 · 暖曜琥珀銅",
                Dark: new TacticalPalette(
                    IsDark: true,
                    Surface: Color.FromArgb(23, 21, 20),
                    Card: Color.FromArgb(33, 30, 28),
                    Tile: Color.FromArgb(44, 40, 37),
                    TileHover: Color.FromArgb(54, 49, 45),
                    Border: Color.FromArgb(58, 52, 47),
                    Text: Color.FromArgb(243, 239, 234),
                    Muted: Color.FromArgb(168, 159, 149),
                    Accent: Color.FromArgb(217, 119, 6),
                    AccentGlow: Color.FromArgb(245, 158, 11),
                    AccentText: Color.FromArgb(255, 251, 235),
                    AccentSoft: Color.FromArgb(60, 40, 18),
                    AccentSoftText: Color.FromArgb(253, 230, 138),
                    PowerBg: Color.FromArgb(51, 29, 26),
                    PowerBorder: Color.FromArgb(82, 44, 38),
                    PowerBadge: Color.FromArgb(239, 68, 68),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(252, 165, 165),
                    OkBg: Color.FromArgb(28, 54, 37),
                    OkText: Color.FromArgb(134, 239, 172),
                    KeyBg: Color.FromArgb(27, 24, 23),
                    KeyText: Color.FromArgb(214, 207, 199),
                    GhostBorder: Color.FromArgb(72, 168, 159, 149),
                    SlashStripe: Color.FromArgb(38, 245, 158, 11)),
                Light: new TacticalPalette(
                    IsDark: false,
                    Surface: Color.FromArgb(246, 243, 239),
                    Card: Color.White,
                    Tile: Color.FromArgb(239, 234, 227),
                    TileHover: Color.FromArgb(229, 221, 211),
                    Border: Color.FromArgb(221, 212, 201),
                    Text: Color.FromArgb(35, 29, 24),
                    Muted: Color.FromArgb(111, 99, 88),
                    Accent: Color.FromArgb(194, 65, 12),
                    AccentGlow: Color.FromArgb(234, 88, 12),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(255, 237, 213),
                    AccentSoftText: Color.FromArgb(154, 52, 18),
                    PowerBg: Color.FromArgb(254, 226, 226),
                    PowerBorder: Color.FromArgb(254, 202, 202),
                    PowerBadge: Color.FromArgb(220, 38, 38),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(153, 27, 27),
                    OkBg: Color.FromArgb(220, 252, 231),
                    OkText: Color.FromArgb(21, 128, 61),
                    KeyBg: Color.White,
                    KeyText: Color.FromArgb(87, 76, 66),
                    GhostBorder: Color.FromArgb(82, 111, 99, 88),
                    SlashStripe: Color.FromArgb(24, 194, 65, 12))),

            new ThemePreset(
                ThemePresetId.D6,
                "D6",
                "D6 · 極致黑白灰",
                Dark: new TacticalPalette(
                    IsDark: true,
                    Surface: Color.FromArgb(18, 18, 20),
                    Card: Color.FromArgb(27, 27, 31),
                    Tile: Color.FromArgb(37, 37, 43),
                    TileHover: Color.FromArgb(47, 47, 55),
                    Border: Color.FromArgb(50, 50, 58),
                    Text: Color.FromArgb(244, 244, 245),
                    Muted: Color.FromArgb(154, 154, 163),
                    Accent: Color.FromArgb(244, 244, 245),
                    AccentGlow: Color.FromArgb(255, 255, 255),
                    AccentText: Color.FromArgb(18, 18, 20),
                    AccentSoft: Color.FromArgb(46, 46, 53),
                    AccentSoftText: Color.White,
                    PowerBg: Color.FromArgb(44, 23, 25),
                    PowerBorder: Color.FromArgb(76, 35, 39),
                    PowerBadge: Color.FromArgb(239, 68, 68),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(252, 165, 165),
                    OkBg: Color.FromArgb(25, 53, 36),
                    OkText: Color.FromArgb(134, 239, 172),
                    KeyBg: Color.FromArgb(23, 23, 27),
                    KeyText: Color.FromArgb(212, 212, 216),
                    GhostBorder: Color.FromArgb(72, 154, 154, 163),
                    SlashStripe: Color.FromArgb(28, 244, 244, 245)),
                Light: new TacticalPalette(
                    IsDark: false,
                    Surface: Color.FromArgb(244, 244, 245),
                    Card: Color.White,
                    Tile: Color.FromArgb(239, 239, 241),
                    TileHover: Color.FromArgb(228, 228, 231),
                    Border: Color.FromArgb(220, 220, 224),
                    Text: Color.FromArgb(24, 24, 27),
                    Muted: Color.FromArgb(99, 99, 107),
                    Accent: Color.FromArgb(24, 24, 27),
                    AccentGlow: Color.FromArgb(39, 39, 42),
                    AccentText: Color.White,
                    AccentSoft: Color.FromArgb(228, 228, 231),
                    AccentSoftText: Color.FromArgb(24, 24, 27),
                    PowerBg: Color.FromArgb(254, 226, 226),
                    PowerBorder: Color.FromArgb(254, 202, 202),
                    PowerBadge: Color.FromArgb(220, 38, 38),
                    PowerBadgeFg: Color.White,
                    PowerText: Color.FromArgb(153, 27, 27),
                    OkBg: Color.FromArgb(220, 252, 231),
                    OkText: Color.FromArgb(22, 101, 52),
                    KeyBg: Color.White,
                    KeyText: Color.FromArgb(63, 63, 70),
                    GhostBorder: Color.FromArgb(82, 99, 99, 107),
                    SlashStripe: Color.FromArgb(20, 24, 24, 27))),
        };

        public static bool IsSystemDarkTheme()
        {
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKeyPath);
                if (key?.GetValue("AppsUseLightTheme") is int value)
                {
                    return value == 0;
                }
            }
            catch
            {
                // Default to dark theme if registry cannot be read.
            }

            return true;
        }

        public static ThemePreset GetPreset(ThemePresetId id)
        {
            foreach (var p in Presets)
            {
                if (p.Id == id)
                    return p;
            }
            return Presets[2]; // D3 default
        }

        public static TacticalPalette GetPalette(ThemePresetId id)
        {
            var preset = GetPreset(id);
            return IsSystemDarkTheme() ? preset.Dark : preset.Light;
        }

        public static void ApplyWindowChrome(IntPtr handle, TacticalPalette palette)
        {
            if (handle == IntPtr.Zero)
                return;

            try
            {
                int useDark = palette.IsDark ? 1 : 0;
                _ = DDCNative.DwmSetWindowAttribute(
                    handle,
                    DDCNative.DWMWA_USE_IMMERSIVE_DARK_MODE,
                    ref useDark,
                    sizeof(int));

                // Small rounded corner keeps crisp tactical silhouette with native DWM drop shadow.
                int cornerPref = DDCNative.DWMWCP_SMALLROUND;
                _ = DDCNative.DwmSetWindowAttribute(
                    handle,
                    DDCNative.DWMWA_WINDOW_CORNER_PREFERENCE,
                    ref cornerPref,
                    sizeof(int));

                int borderColorRef = palette.Border.R
                    | (palette.Border.G << 8)
                    | (palette.Border.B << 16);
                _ = DDCNative.DwmSetWindowAttribute(
                    handle,
                    DDCNative.DWMWA_BORDER_COLOR,
                    ref borderColorRef,
                    sizeof(int));
            }
            catch
            {
                // Ignore DWM attribute failures on older Windows builds.
            }
        }
    }
}
