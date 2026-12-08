namespace Listecky.Core;

/// <summary>Drobnosti české gramatiky pro texty v aplikaci.</summary>
public static class Czech
{
    /// <summary>Vybere tvar podle počtu: 1 → <paramref name="one"/>, 2–4 → <paramref name="few"/>, jinak <paramref name="many"/>.</summary>
    public static string Plural(int count, string one, string few, string many)
    {
        var word = Math.Abs(count) switch
        {
            1 => one,
            2 or 3 or 4 => few,
            _ => many,
        };
        return $"{count} {word}";
    }

    public static string Notes(int count) => Plural(count, "lísteček", "lístečky", "lístečků");

    public static string Words(int count) => Plural(count, "slovo", "slova", "slov");

    /// <summary>Pozdrav podle denní doby.</summary>
    public static string Greeting(TimeOnly time) => time.Hour switch
    {
        >= 5 and < 9 => "Dobré ráno",
        >= 9 and < 12 => "Dobré dopoledne",
        >= 12 and < 18 => "Dobré odpoledne",
        >= 18 and < 22 => "Dobrý večer",
        _ => "Dobrou noc",
    };
}
