using System.Globalization;
using System.Text.RegularExpressions;

/// <summary>
/// Parses a water-level elevation from the source page's localized text.
/// </summary>
namespace LakeLevel.App.Adapters.Acquisition;

/// <summary>Extracts a water-level elevation from a source page.</summary>
class WaterParser
{
    /// <summary>Parses a matching reading from a page of at most 20,000 characters.</summary>
    public bool Parse(string page, out float level)
    {
        level = default;

        if (page.Length > 20000)
        {
            Console.WriteLine($"page too large: {page.Length}");
            return false;
        }
        
        // Uhr: <b>403,65</b> m NN
        Match match = Regex.Match(page, @"Uhr:\s*<b>\s*(\d+,\d+)\s*</b>\s*m\s*NN");
        bool convert_success;

        if (match.Success)
        {
            // index 1 matched ()
            string substring = match.Groups[1].Value;
            convert_success = float.TryParse(substring,
                NumberStyles.Float,
                CultureInfo.GetCultureInfo("de-DE"),
                out level);

            return convert_success;
        }

        return false;
    }
}
