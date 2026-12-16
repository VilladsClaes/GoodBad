using System.Text;

namespace GoodBad.Web.Services;

/// <summary>
/// The sharing-economy parameter ("delbarhed"): how sensible is it to own this
/// product yourself, or should you borrow it from a friend, neighbour or
/// colleague? High score = rarely used and expensive enough that owning it is
/// wasteful; low score = used often, personal, or too cheap to be worth sharing.
///
/// The score is made of three transparent parts:
///   1. A base from the product category (how often products like this are
///      typically used). Seeded from the taxonomy and editable in admin.
///   2. A price bonus: the more it costs, the more money you save by borrowing.
///   3. The usage frequency people report in reviews (rarely = up, daily = down).
/// </summary>
public static class SharingScoring
{
    public const int BorrowThreshold = 65;
    public const int ShareThreshold = 40;
    public const int DefaultCategoryBase = 35;

    // Category name -> base shareability (0-100). Children not listed inherit
    // their top-level category's base. See Data/TaxonomySeed.cs for the names.
    private static readonly Dictionary<string, int> CategoryBase = new(StringComparer.OrdinalIgnoreCase)
    {
        // Top-level categories
        ["Elektronik & computere"] = 28,
        ["Hvidevarer"] = 25,
        ["Køkken & madlavning"] = 40,
        ["Møbler & boligindretning"] = 28,
        ["Værktøj & gør-det-selv"] = 68,
        ["Have & udendørs"] = 62,
        ["Tøj, sko & accessories"] = 12,
        ["Skønhed & personlig pleje"] = 10,
        ["Sundhed & velvære"] = 30,
        ["Baby & børn"] = 42,
        ["Legetøj, spil & hobby"] = 55,
        ["Sport, fitness & outdoor"] = 55,
        ["Bil, motorcykel & mobility"] = 58,
        ["Bøger, musik & medier"] = 40,
        ["Kontor, skole & papirvarer"] = 35,
        ["Mad, drikkevarer & husholdning"] = 10,
        ["Kæledyr"] = 22,
        ["Kunst, håndværk & gaver"] = 45,

        // Elektronik & computere
        ["Computere & tablets"] = 20,
        ["Skærme & projektorer"] = 45,
        ["Mobiltelefoner & tilbehør"] = 12,
        ["Lyd & høretelefoner"] = 22,
        ["TV & hjemmebiograf"] = 25,
        ["Foto & video"] = 50,
        ["Netværk & routere"] = 25,
        ["Kabler, opladere & batterier"] = 12,
        ["Smart home & sikkerhed"] = 22,
        ["Wearables & smartwatches"] = 15,
        ["Spilkonsoller & gaming-tilbehør"] = 40,
        ["Printere & scannere"] = 45,

        // Hvidevarer
        ["Vaskemaskiner & tørretumblere"] = 20,
        ["Opvaskemaskiner"] = 18,
        ["Køleskabe & frysere"] = 18,
        ["Komfurer & ovne"] = 20,
        ["Emhætter"] = 15,
        ["Støvsugere & gulvpleje"] = 30,
        ["Kaffemaskiner & kedler"] = 30,
        ["Blendere & køkkenmaskiner"] = 45,
        ["Airfryers & mikrobølgeovne"] = 35,
        ["Luftrensere & ventilatorer"] = 35,

        // Køkken & madlavning
        ["Gryder & pander"] = 20,
        ["Knive & skærebrætter"] = 22,
        ["Køkkenredskaber & utensilier"] = 40,
        ["Service & glas"] = 30,
        ["Opbevaring & madkasser"] = 20,
        ["Bageudstyr"] = 65,
        ["Termo & drikkeflasker"] = 25,
        ["Vandfiltre & tilbehør"] = 25,

        // Møbler & boligindretning
        ["Sofaer & stole"] = 20,
        ["Borde & skabe"] = 30,
        ["Senge & madrasser"] = 10,
        ["Opbevaring & reoler"] = 25,
        ["Belysning"] = 30,
        ["Tæpper & gardiner"] = 22,
        ["Spejle & dekoration"] = 30,
        ["Sengetøj & håndklæder"] = 12,
        ["Badeværelsesmøbler & udstyr"] = 20,

        // Værktøj & gør-det-selv
        ["Elværktøj"] = 72,
        ["Håndværktøj"] = 58,
        ["Værktøjssæt & tasker"] = 55,
        ["Måleværktøj & laser"] = 75,
        ["Skruer, bolte & beslag"] = 30,
        ["Låse & sikkerhed"] = 45,
        ["Maling & malerudstyr"] = 62,
        ["VVS & el-tilbehør"] = 60,
        ["Værkstedsmaskiner & bukke"] = 80,

        // Have & udendørs
        ["Havemaskiner & plæneklippere"] = 75,
        ["Haveredskaber"] = 65,
        ["Vanding & sprinklere"] = 55,
        ["Udendørsmøbler & grill"] = 55,
        ["Planter, frø & jord"] = 18,
        ["Drivhus & skure"] = 55,
        ["Hegn & terrasse"] = 42,
        ["Udendørs belysning"] = 38,

        // Tøj, sko & accessories
        ["Tasker & rygsække"] = 25,
        ["Arbejdstøj & beskyttelse"] = 28,
        ["Ure & smykker"] = 15,

        // Skønhed & personlig pleje
        ["Hårstyling-værktøj"] = 25,

        // Sundhed & velvære
        ["Mobilitetshjælpemidler"] = 55,
        ["Massage & varme"] = 55,
        ["Kosttilskud & vitaminer"] = 10,

        // Baby & børn
        ["Barnevogne & klapvogne"] = 55,
        ["Autostole & bæreseler"] = 45,
        ["Bleprodukter & pusleudstyr"] = 12,
        ["Flasker & barnemad-udstyr"] = 20,
        ["Børneværelsesmøbler"] = 35,
        ["Babymonitorer"] = 35,
        ["Børnetøj & sko"] = 10,
        ["Sikkerhedsudstyr"] = 35,

        // Legetøj, spil & hobby
        ["Byggeklodser & konstruktion"] = 40,
        ["Dukker & figurer"] = 28,
        ["Puslespil & brætspil"] = 68,
        ["Kreative sæt & hobby"] = 58,
        ["Udelegetøj"] = 45,
        ["Modelbyggeri & samlerobjekter"] = 55,
        ["Spil til voksne"] = 68,

        // Sport, fitness & outdoor
        ["Fitnessudstyr & vægte"] = 42,
        ["Cykler & cykeltilbehør"] = 35,
        ["Camping & vandring"] = 78,
        ["Fiskeri & jagt"] = 72,
        ["Vandsport"] = 62,
        ["Vintersport"] = 72,
        ["Boldspil & racketsport"] = 45,
        ["Beskyttelsesudstyr"] = 28,

        // Bil, motorcykel & mobility
        ["Bildæk & hjul"] = 55,
        ["Batterier & ladeudstyr"] = 40,
        ["Bilpleje & tilbehør"] = 45,
        ["Værktøj & reservedele"] = 62,
        ["Motorcykel & scooter"] = 20,
        ["Elcykel & løbehjul"] = 20,
        ["Autostole & interiør"] = 35,
        ["Elbil-ladere"] = 45,

        // Bøger, musik & medier
        ["Bøger & e-bøger"] = 22,
        ["Musikinstrumenter"] = 68,
        ["Lydudstyr & tilbehør"] = 45,
        ["Plader, CD & DVD"] = 18,
        ["Noter & undervisningsmateriale"] = 28,

        // Kontor, skole & papirvarer
        ["Papir & notesbøger"] = 12,
        ["Skriveredskaber"] = 12,
        ["Kontormaskiner"] = 62,
        ["Opbevaring & arkivering"] = 25,
        ["Skoleudstyr & tasker"] = 18,
        ["Kreativt materiale"] = 48,

        // Mad, drikkevarer & husholdning
        ["Rengøring & vask"] = 15,
        ["Papir & husholdning"] = 8,
        ["Dyrefoder & -pleje-varer"] = 8,

        // Kæledyr
        ["Foder & godbidder"] = 5,
        ["Senge & transport"] = 35,
        ["Legetøj"] = 25,
        ["Halsbånd & seler"] = 12,
        ["Pleje & hygiejne"] = 10,
        ["Bur & akvarier"] = 48,
        ["Træning & tilbehør"] = 32,

        // Kunst, håndværk & gaver
        ["Hobby & kreative materialer"] = 45,
        ["Malergrej & lærreder"] = 48,
        ["Gavepapir & kort"] = 8,
        ["Fest & dekoration"] = 65,
        ["Samlerobjekter & kunst"] = 20
    };

    /// <summary>Base score for a category; a child inherits its parent's base when not listed.</summary>
    public static int BaseForCategory(string? name, string? parentName = null)
    {
        if (!string.IsNullOrWhiteSpace(name) && CategoryBase.TryGetValue(name.Trim(), out var exact))
        {
            return exact;
        }

        if (!string.IsNullOrWhiteSpace(parentName) && CategoryBase.TryGetValue(parentName.Trim(), out var parent))
        {
            return parent;
        }

        return DefaultCategoryBase;
    }

    /// <summary>More expensive products save more money when borrowed instead of bought.</summary>
    public static int PriceBonus(decimal? price) => price switch
    {
        >= 1500m => 30,
        >= 700m => 22,
        >= 300m => 14,
        >= 100m => 6,
        _ => 0
    };

    /// <summary>
    /// Reports from reviewers pull the score up when the product is rarely used
    /// and down when it is used every day.
    /// </summary>
    public static double UsageAdjustment(int rarely, int monthly, int weekly, int daily)
    {
        var total = rarely + monthly + weekly + daily;
        if (total == 0)
        {
            return 0;
        }

        return (18.0 * rarely + 8.0 * monthly - 6.0 * weekly - 12.0 * daily) / total;
    }

    public static double Score(int categoryBase, decimal? price, int rarely, int monthly, int weekly, int daily)
        => Math.Clamp(
            Math.Round(categoryBase + PriceBonus(price) + UsageAdjustment(rarely, monthly, weekly, daily), 1),
            0, 100);

    public static string Label(double score) => score switch
    {
        >= BorrowThreshold => "Lån den først",
        >= ShareThreshold => "Kan deles",
        _ => "Køb selv"
    };

    public static string CssClass(double score) => score switch
    {
        >= BorrowThreshold => "share-borrow",
        >= ShareThreshold => "share-maybe",
        _ => "share-own"
    };

    public static string Advice(double score) => score switch
    {
        >= BorrowThreshold =>
            "Det bruges sjældent og koster nok til, at det er dumt at eje selv. Hør en ven, nabo eller kollega, " +
            "om du kan låne det – eller lej det, når du har brug for det.",
        >= ShareThreshold =>
            "Det er en god kandidat til at dele med venner, familie eller naboer, hvis du ikke bruger det hver uge.",
        _ =>
            "Det bruges ofte, er personligt, eller koster for lidt til at gøre en deleordning besværet værd. Køb det selv."
    };
}
