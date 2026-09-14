namespace SmartX.Interface.Theme;

using Color = System.Drawing.Color;
using Font = System.Drawing.Font;
using FontStyle = System.Drawing.FontStyle;

/// <summary>
/// central design/ theme class
/// </summary>
public static class Theme
{
    #region Properties

    // colours
    public static Color Background { get; } = Color.FromArgb(15, 23, 42);
    public static Color Surface { get; } = Color.FromArgb(24, 32, 47);
    public static Color SurfaceRaised { get; } = Color.FromArgb(30, 41, 59);
    public static Color Border { get; } = Color.FromArgb(51, 65, 85);
    public static Color TextPrimary { get; } = Color.FromArgb(241, 245, 249);
    public static Color TextSecondary { get; } = Color.FromArgb(203, 213, 225);
    public static Color TextMuted { get; } = Color.FromArgb(148, 163, 184);
    public static Color Accent { get; } = Color.FromArgb(37, 99, 235);
    public static Color AccentHover { get; } = Color.FromArgb(29, 78, 216);
    public static Color Success { get; } = Color.FromArgb(34, 197, 94);
    public static Color Warning { get; } = Color.FromArgb(245, 158, 11);
    public static Color Danger { get; } = Color.FromArgb(239, 68, 68);
    public static Color AnomalyMarker { get; } = Color.FromArgb(239, 68, 68);
    public static Color DisabledBackground { get; } = Color.FromArgb(51, 65, 85);
    public static Color DisabledText { get; } = Color.FromArgb(100, 116, 139);
    public static Color LightBackground { get; } = Color.FromArgb(240, 243, 248);

    // typography scale
    public static Font Heading1 { get; } = new Font("Segoe UI", 20F, FontStyle.Bold);
    public static Font Heading2 { get; } = new Font("Segoe UI", 15F, FontStyle.Bold);
    public static Font Heading3 { get; } = new Font("Segoe UI", 12F, FontStyle.Bold);
    public static Font Body { get; } = new Font("Segoe UI", 10F, FontStyle.Regular);
    public static Font BodyStrong { get; } = new Font("Segoe UI", 10F, FontStyle.Bold);
    public static Font Caption { get; } = new Font("Segoe UI", 8.5F, FontStyle.Regular);
    public static Font Monospace { get; } = new Font("Consolas", 9.5F, FontStyle.Regular);

    // spacing
    public const int SpacingXs = 4;
    public const int SpacingSm = 8;
    public const int SpacingMd = 16;
    public const int SpacingLg = 24;
    public const int SpacingXl = 32;

    #endregion
}
//------------------------------EOF------------------------------\\