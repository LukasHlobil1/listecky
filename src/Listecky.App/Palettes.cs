using System.Globalization;
using System.Windows.Media;
using Listecky.Core;

namespace Listecky;

/// <summary>Barevné schéma jednoho lístečku.</summary>
internal sealed class NotePalette
{
    public NotePalette(string name, string background, string header, string accent, string foreground)
    {
        Name = name;
        Background = Brush(background);
        Header = Brush(header);
        AccentColor = Parse(accent);
        Accent = Brush(accent);
        Foreground = Brush(foreground);
    }

    public string Name { get; }
    public SolidColorBrush Background { get; }
    public SolidColorBrush Header { get; }
    public SolidColorBrush Accent { get; }
    public Color AccentColor { get; }
    public SolidColorBrush Foreground { get; }

    private static SolidColorBrush Brush(string hex)
    {
        var brush = new SolidColorBrush(Parse(hex));
        brush.Freeze();
        return brush;
    }

    private static Color Parse(string hex)
    {
        var value = uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return Color.FromRgb((byte)(value >> 16), (byte)(value >> 8), (byte)value);
    }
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
        [NoteColor.Charcoal] = new("Uhel", "2E2E31", "242427", "7C7C83", "F0F0F0"),
    };

    public static IReadOnlyList<NoteColor> All { get; } = Enum.GetValues<NoteColor>();

    public static NotePalette For(NoteColor color) =>
        Map.TryGetValue(color, out var palette) ? palette : Map[NoteColor.Yellow];
}
