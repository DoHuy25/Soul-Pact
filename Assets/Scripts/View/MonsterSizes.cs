using System.Collections.Generic;

// How tall each monster stands in the summoning hall, by size class. Marked by hand
// (Tools/unit_pack size marker); any monster not listed is normal-sized.
// Reference: the doorway behind the magic circle is about 600 px tall in the 1920 x 1080 hall.
public static class MonsterSizes
{
    public enum Size { Small, Normal, Big }

    public const float SmallHeight = 300f, NormalHeight = 510f, BigHeight = 600f;

    static readonly HashSet<string> Big = new HashSet<string>
    {
        "neutral_alterrexx", "neutral_arrowwhistler", "neutral_astralprime", "neutral_bloodletter",
        "neutral_blueconjurer", "neutral_boulderbreach", "neutral_calculator", "neutral_chaoselemental",
        "neutral_contentiousbrute", "neutral_cryptographer", "neutral_daywatcher",
        "neutral_diamondgolem", "neutral_dustwailer", "neutral_eclipse", "neutral_emp", "neutral_envybaer",
        "neutral_exun", "neutral_feralu", "neutral_firestarter", "neutral_ghostlynx", "neutral_gnasher",
        "neutral_goldenjusticar", "neutral_hydrax", "neutral_incindy", "neutral_inquisitorkron", "neutral_ironclad",
        "neutral_khymera", "neutral_mechaz0rsuper", "neutral_meltdown", "neutral_moltengolem",
        "neutral_monsterwhistlingblade", "neutral_mystery", "neutral_nightwatcher", "neutral_paddo",
        "neutral_pennyarcade02",
        "neutral_prophetwhitepalm", "neutral_purgatos", "neutral_quahog", "neutral_silverbeak",
        "neutral_skywing", "neutral_sunsteeldefender", "neutral_swordofakrane", "neutral_taura",
        "neutral_thunderhorn", "neutral_veteranflamewing", "neutral_zurael",
    };

    static readonly HashSet<string> Small = new HashSet<string>
    {
        "neutral_beastdarkharbinger",
        "neutral_xho", "neutral_xyle02", "neutral_yun",
    };

    public static Size Of(string id)
    {
        if (string.IsNullOrEmpty(id)) return Size.Normal;
        if (Big.Contains(id)) return Size.Big;
        if (Small.Contains(id)) return Size.Small;
        return Size.Normal;
    }

    public static float BodyHeight(string id)
    {
        switch (Of(id))
        {
            case Size.Small: return SmallHeight;
            case Size.Big: return BigHeight;
            default: return NormalHeight;
        }
    }
}
