using GoodBad.Web.Models;

namespace GoodBad.Web.Services;

/// <summary>
/// The "bæredygtighed" parameter: how long a product lasts and whether it can be
/// repaired or get new parts. The signals come from the aspects the community
/// picks in reviews, grouped into three themes: holdbarhed, reparerbarhed and miljø.
///
/// The score starts at the Bayesian quality score (0-100) and adds a fixed bonus
/// for each positive sustainability signal and subtracts a larger amount for each
/// negative signal. The same weights are used in SQL sorting, see
/// ProductsController.ApplySort.
/// </summary>
public static class SustainabilityScoring
{
    /// <summary>Bonus in points for each positive signal (holder længe, kan repareres ...).</summary>
    public const double PraiseWeight = 6.0;

    /// <summary>Deduction in points for each negative signal (går i stykker, ingen reservedele ...).</summary>
    public const double ProblemWeight = 8.0;

    // Curated from Data/TaxonomySeed.cs. Unknown aspects do not affect the score,
    // and an administrator can set the theme on each aspect in /Admin/Aspekter.
    private static readonly HashSet<string> DurabilityPraises = Set(
        "Holder i mange år", "Solidt materiale", "Holder i årevis", "Holder i over 10 år",
        "Holder skarpt i årevis", "Tåler opvaskemaskine", "Solidt træ/metal", "Tåler daglig brug",
        "Klassisk design der holder", "Professionel kvalitet", "Holder til daglig brug i årevis",
        "Præcis og pålidelig", "Tåler vinter og vejr", "Holder i mange sæsoner", "Holder formen i årevis",
        "Sømme og materiale er solidt", "Falmer ikke", "Tåler mange vask", "Pålidelig og præcis",
        "Sikker og solid", "Kan bruges til flere børn", "Holder til generationer", "Solidt træ/plastik",
        "Tåler hård leg", "Holder mange år", "Solidt bundet", "Holder længe", "Høj kvalitet", "Ægte materialer");

    private static readonly HashSet<string> RepairPraises = Set(
        "Nem at reparere", "Lang producentgaranti", "Nem at vedligeholde", "Reservedele let tilgængelige",
        "Lang garanti", "Nem at få reservedele til", "Let at vedligeholde", "Kan repareres");

    private static readonly HashSet<string> EnvironmentPraises = Set(
        "Bæredygtig produktion", "Energibesparende", "Miljøvenlig emballage", "God genbrugsværdi");

    private static readonly HashSet<string> DurabilityProblems = Set(
        "Batteriet holder ikke", "Opladeren holder op med at virke", "Overopheder",
        "Softwaren bliver ikke opdateret", "Knapper/skærme fejler", "Ruster i stikket",
        "Plastik af lav kvalitet", "Utæt ved pakningerne", "Ruster", "Knapper/håndtag går i stykker",
        "Fejl efter kort tid", "Elektronikken fejler", "Belægningen slipper",
        "Skæret bliver sløvt med det samme", "Håndtaget knækker", "Tåler ikke opvaskemaskine", "Utæt",
        "Går op i sømmene", "Falder fra hinanden", "Vakler/ustabil", "Falmer", "Krymper i vask",
        "Overfladen skaller af", "Motor brænder sammen", "Batteri/akku holder ikke",
        "Knækker ved belastning", "Ruster hurtigt", "Borepatronen slipper", "Ruster efter én sæson",
        "Motoren starter ikke", "Knækker ved frost", "Falmer i solen", "Lækker", "Utæt sprinkler",
        "Farven falmer", "Lynlåsen går i stykker", "Huller efter kort tid", "Materiel føles tynd/billig",
        "Sålen går løs", "Holder op med at virke", "Går hurtigt i stykker", "Mekanisme går i stykker",
        "Knækker ved første leg", "Billigt plastik", "Punkterer let", "Mekanisme fejler",
        "Holder ikke spændingen", "Dårlig kvalitet i materialet", "Fejler efter kort tid",
        "Limningen slipper", "Knækker/fejler", "Går i stykker", "Tørrer ud", "Dårlig byggekvalitet",
        "Sider falder ud", "Knækker/skaller", "Kort levetid");

    private static readonly HashSet<string> RepairProblems = Set(
        "Svær eller umulig at reparere", "Dyr at reparere", "Dårlig reservedelsadgang", "Dårlig garanti");

    private static readonly HashSet<string> EnvironmentProblems = Set(
        "Skadelige stoffer", "Giftige/skadelige materialer");

    private static HashSet<string> Set(params string[] values)
        => new(values, StringComparer.OrdinalIgnoreCase);

    /// <summary>Works out which sustainability theme an aspect text belongs to.</summary>
    public static AspectDimension Classify(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return AspectDimension.None;
        }

        var trimmed = text.Trim();
        if (RepairPraises.Contains(trimmed) || RepairProblems.Contains(trimmed)) return AspectDimension.Repair;
        if (EnvironmentPraises.Contains(trimmed) || EnvironmentProblems.Contains(trimmed)) return AspectDimension.Environment;
        if (DurabilityPraises.Contains(trimmed) || DurabilityProblems.Contains(trimmed)) return AspectDimension.Durability;
        return AspectDimension.None;
    }

    /// <summary>Bæredygtighedsscore 0-100. Null when the product has no reviews yet.</summary>
    public static double? Apply(double qualityScore, bool hasReviews, int praiseCount, int problemCount)
        => hasReviews
            ? Math.Clamp(Math.Round(qualityScore + PraiseWeight * praiseCount - ProblemWeight * problemCount, 1), 0, 100)
            : null;

    public static string Label(double? score) => score switch
    {
        null => "Ikke vurderet",
        >= 60 => "Bæredygtig",
        >= 40 => "Kan holde",
        _ => "Skrøbelig"
    };

    public static string CssClass(double? score) => score switch
    {
        null => "score-none",
        >= 60 => "sustain-great",
        >= 40 => "sustain-ok",
        >= 20 => "sustain-poor",
        _ => "sustain-bad"
    };
}
