namespace Listecky.Core;

public static class TextStats
{
    /// <summary>Počet slov – počítají se jen úseky obsahující písmeno nebo číslici.</summary>
    public static int CountWords(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return 0;
        }

        var count = 0;
        var inWord = false;
        foreach (var ch in text)
        {
            if (char.IsWhiteSpace(ch))
            {
                inWord = false;
            }
            else if (!inWord && char.IsLetterOrDigit(ch))
            {
                inWord = true;
                count++;
            }
        }

        return count;
    }
}
