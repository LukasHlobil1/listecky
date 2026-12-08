using System.Globalization;

namespace Listecky.Core;

/// <summary>Lidsky čitelný údaj „kdy“ – česky a krátce.</summary>
public static class RelativeTime
{
    private static readonly CultureInfo Czech = CultureInfo.GetCultureInfo("cs-CZ");

    public static string Format(DateTimeOffset when, DateTimeOffset now)
    {
        var diff = now - when;

        if (diff < TimeSpan.FromMinutes(1))
        {
            return "právě teď";
        }

        if (diff < TimeSpan.FromHours(1))
        {
            return $"před {(int)diff.TotalMinutes} min";
        }

        var localWhen = when.ToOffset(now.Offset);
        if (localWhen.Date == now.Date)
        {
            return localWhen.ToString("H:mm", Czech);
        }

        if (localWhen.Date == now.Date.AddDays(-1))
        {
            return "včera";
        }

        return localWhen.Year == now.Year
            ? localWhen.ToString("d. M.", Czech)
            : localWhen.ToString("d. M. yyyy", Czech);
    }
}
