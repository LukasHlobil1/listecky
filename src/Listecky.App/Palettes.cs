using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Listecky.Core;

namespace Listecky;

/// <summary>Barevné schéma jednoho lístečku.</summary>
internal sealed class NotePalette
{
    public NotePalette(string name, string background, string header, string accent, string foreground)
    {
        Name = name;

        var bg = Parse(background);
        var head = Parse(header);
        AccentColor = Parse(accent);

        Background = Brush(bg);
        Header = Brush(head);
        Accent = Brush(AccentColor);
        Foreground = Brush(Parse(foreground));
        Highlight = Brush(Color.FromArgb(0x5C, AccentColor.R, AccentColor.G, AccentColor.B));

        // Jemný přechod shora dolů – lísteček pak nepůsobí jako plochý obdélník.
        Surface = new LinearGradientBrush(bg, Blend(bg, head, 0.55), new Point(0, 0), new Point(0.35, 1));
        Surface.Freeze();
    }

    public string Name { get; }
    public SolidColorBrush Background { get; }
    public SolidColorBrush Header { get; }
    public SolidColorBrush Accent { get; }
    public Color AccentColor { get; }
    public SolidColorBrush Foreground { get; }

    /// <summary>Barva zvýrazňovače textu.</summary>
    public SolidColorBrush Highlight { get; }

    /// <summary>Pozadí lístečku (přechod).</summary>
    public LinearGradientBrush Surface { get; }

    private static SolidColorBrush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Color Parse(string hex)
    {
        var value = uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }

    private static Color Blend(Color a, Color b, double amount) => Color.FromRgb(
        (byte)(a.R + ((b.R - a.R) * amount)),
        (byte)(a.G + ((b.G - a.G) * amount)),
        (byte)(a.B + ((b.B - a.B) * amount)));
}

internal static class Palettes
{
    private const string Ink = "1F1F1F";

    private static readonly Dictionary<NoteColor, NotePalette> Map = new()
    {
        [NoteColor.Yellow] = new("Žlutá", "FFF8D6", "FFEDA3", "F2C230", Ink),
        [NoteColor.Green] = new("Zelená", "E8F7E5", "CBECC4", "5DB866", Ink),
        [NoteColor.Pink] = new("Růžová", "FFE8F3", "FFCDE5", "EC5F9F", Ink),
        [NoteColor.Purple] = new("Fialová", "F2EBFF", "DED0FF", "9466EE", Ink),
        [NoteColor.Blue] = new("Modrá", "E5F1FF", "C8E1FF", "3F8FEA", Ink),
        [NoteColor.Gray] = new("Šedá", "F5F4F3", "E2E0DE", "9C9997", Ink),
        [NoteColor.Charcoal] = new("Uhel", "2E2E31", "1F1F22", "7C7C83", "F0F0F0"),
    };

    public static IReadOnlyList<NoteColor> All { get; } = Enum.GetValues<NoteColor>();

    public static NotePalette For(NoteColor color) =>
        Map.TryGetValue(color, out var palette) ? palette : Map[NoteColor.Yellow];
}
