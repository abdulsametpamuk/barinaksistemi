using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BarinakApp.Helpers;

/// <summary>
/// Türkçe karakterlerde büyük/küçük harf duyarsız arama.
/// </summary>
public static class Arama
{
    private static readonly CultureInfo Tr = new("tr-TR");
    private const string ITumu = "[iİıI]"; // i, İ, ı, I birbirinin yerine yazılabilsin

    public static string Desen(string aranan)
    {
        var sb = new StringBuilder();
        foreach (var c in aranan.Trim())
        {
            if (c is 'i' or 'İ' or 'ı' or 'I')
            {
                sb.Append(ITumu);
            }
            else if (char.IsLetter(c))
            {
                var harfler = new HashSet<char>
                {
                    c,
                    char.ToLower(c, Tr), char.ToUpper(c, Tr),
                    char.ToLowerInvariant(c), char.ToUpperInvariant(c)
                };
                sb.Append('[').Append(string.Concat(harfler)).Append(']');
            }
            else
            {
                sb.Append(Regex.Escape(c.ToString()));
            }
        }
        return sb.ToString();
    }
}
