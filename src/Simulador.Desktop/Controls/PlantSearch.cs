using System.Globalization;

namespace Simulador.Desktop.Controls;

internal static class PlantSearch
{
    internal static string[] Terms(string query) => query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    internal static bool Matches(string text, string query) => CultureInfo.CurrentCulture.CompareInfo.IndexOf(
        text, query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
