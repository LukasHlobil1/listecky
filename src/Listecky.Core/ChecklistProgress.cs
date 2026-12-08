namespace Listecky.Core;

/// <summary>
/// Zaškrtávací seznam v lístečku: řádek začínající <see cref="Unchecked"/> je úkol,
/// řádek začínající <see cref="Checked"/> je hotový úkol.
/// </summary>
public readonly record struct ChecklistProgress(int Done, int Total)
{
    public const char Unchecked = '☐';
    public const char Checked = '☑';

    public bool HasItems => Total > 0;

    public bool IsComplete => Total > 0 && Done == Total;

    public double Ratio => Total == 0 ? 0 : (double)Done / Total;

    public override string ToString() => $"{Done}/{Total}";

    public static bool IsItem(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        var trimmed = line.TrimStart();
        return trimmed.Length > 0 && trimmed[0] is Unchecked or Checked;
    }

    public static ChecklistProgress Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        int done = 0, total = 0;
        foreach (var raw in text.Split('\n'))
        {
            var line = raw.TrimStart();
            if (line.Length == 0)
            {
                continue;
            }

            if (line[0] == Checked)
            {
                done++;
                total++;
            }
            else if (line[0] == Unchecked)
            {
                total++;
            }
        }

        return new ChecklistProgress(done, total);
    }
}
