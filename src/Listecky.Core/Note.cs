using System.Text.Json.Serialization;

namespace Listecky.Core;

/// <summary>Jeden lísteček včetně obsahu a polohy jeho okna.</summary>
public sealed class Note
{
    public const double DefaultWidth = 300;
    public const double DefaultHeight = 320;
    public const string EmptyTitle = "Prázdný lísteček";
    public const double MinFontScale = 0.7;
    public const double MaxFontScale = 2.0;
    private const int PreviewMaxLength = 140;

    public Guid Id { get; init; } = Guid.NewGuid();

    /// <summary>Formátovaný obsah (WPF FlowDocument ve formátu XAML).</summary>
    public string Content { get; set; } = string.Empty;

    /// <summary>Čistý text obsahu – pro hledání a náhled.</summary>
    public string PlainText { get; set; } = string.Empty;

    public NoteColor Color { get; set; } = NoteColor.Yellow;

    /// <summary>Zda bylo okno lístečku otevřené při posledním ukončení.</summary>
    public bool IsOpen { get; set; } = true;

    /// <summary>Lísteček je připnutý nad ostatními okny.</summary>
    public bool IsPinned { get; set; }

    public double? Left { get; set; }
    public double? Top { get; set; }
    public double Width { get; set; } = DefaultWidth;
    public double Height { get; set; } = DefaultHeight;

    /// <summary>Přiblížení písma (1 = výchozí velikost).</summary>
    public double FontScale { get; set; } = 1.0;

    /// <summary>Kdy byl lísteček přesunut do koše; <c>null</c> = není v koši.</summary>
    public DateTimeOffset? DeletedAt { get; set; }

    public DateTimeOffset CreatedAt { get; init; } = DateTimeOffset.Now;
    public DateTimeOffset ModifiedAt { get; set; } = DateTimeOffset.Now;

    [JsonIgnore]
    public bool IsEmpty => string.IsNullOrWhiteSpace(PlainText);

    [JsonIgnore]
    public bool IsDeleted => DeletedAt is not null;

    [JsonIgnore]
    public int WordCount => TextStats.CountWords(PlainText);

    [JsonIgnore]
    public ChecklistProgress Checklist => ChecklistProgress.Of(PlainText);

    /// <summary>První neprázdný řádek textu.</summary>
    [JsonIgnore]
    public string Title => Lines().FirstOrDefault() ?? EmptyTitle;

    /// <summary>Zbytek textu za titulkem, spojený do jednoho řádku a zkrácený.</summary>
    [JsonIgnore]
    public string Preview
    {
        get
        {
            var rest = string.Join(" ", Lines().Skip(1));
            return rest.Length <= PreviewMaxLength ? rest : string.Concat(rest.AsSpan(0, PreviewMaxLength).TrimEnd(), "…");
        }
    }

    public void Touch(DateTimeOffset? now = null) => ModifiedAt = now ?? DateTimeOffset.Now;

    /// <summary>Nastaví přiblížení písma v povoleném rozsahu.</summary>
    public void SetFontScale(double scale) =>
        FontScale = Math.Round(Math.Clamp(scale, MinFontScale, MaxFontScale), 2);

    private IEnumerable<string> Lines() =>
        PlainText.Split('\n')
            .Select(l => l.Trim())
            .Where(l => l.Length > 0);
}
