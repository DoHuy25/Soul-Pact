using System.Collections.Generic;

// Monsters whose attack animation is a ranged one (shooting, casting): in battle they attack
// from where they stand instead of running up to the target. Marked by hand
// (Tools/unit_pack attack-style marker); any monster not listed is melee.
public static class MonsterAttackStyle
{
    static readonly HashSet<string> Ranged = new HashSet<string>
    {
        "boss_skyfalltyrant", "neutral_abjudicator", "neutral_aethermaster",
        "neutral_arrowwhistler", "neutral_artificer", "neutral_astralprime",
        "neutral_bloodstonealchemist", "neutral_blueconjurer", "neutral_buildminion",
        "neutral_calculator", "neutral_captainhankheart", "neutral_celebrant", "neutral_chakkram",
        "neutral_chaoselemental", "neutral_crimsonmystic", "neutral_cryptographer", "neutral_darknemesis",
        "neutral_daywatcher", "neutral_deathblighter", "neutral_dustwailer",
        "neutral_eclipse", "neutral_emp", "neutral_exun", "neutral_firestarter",
        "neutral_gambler", "neutral_grimes",
        "neutral_hsuku", "neutral_hydrax", "neutral_incindy",
        "neutral_letigress", "neutral_loreweaver", "neutral_luxignis", "neutral_mageswarm",
        "neutral_mechaz0rcannon", "neutral_mechaz0rsuper", "neutral_mechaz0rwing", "neutral_meltdown",
        "neutral_mercarcanelimiter", "neutral_mercarchonspellbinder", "neutral_mercflamebloodwarlock",
        "neutral_mercgrenadier",
        "neutral_mercsightlessfarseer", "neutral_mercswornavanger", "neutral_merctwilightmage",
        "neutral_monsterartifacthunter",
        "neutral_monsterdragonhawk", "neutral_monsterexplodingdemon",
        "neutral_mystery", "neutral_owlshadescholar", "neutral_pandora", "neutral_prismaticillusionist",
        "neutral_replicator", "neutral_sapphireseer", "neutral_sarlacmk2",
        "neutral_shadowcaster", "neutral_shadowranged", "neutral_shuffler", "neutral_silverbeak",
        "neutral_skywing", "neutral_sol", "neutral_spelljammer", "neutral_spellsammermk2",
        "neutral_thunderhorn", "neutral_timekeeper",
        "neutral_trinitywing", "neutral_voidhunter", "neutral_wingsofparadise", "neutral_xho",
        "neutral_zenrui", "neutral_zurael",
    };

    public static bool IsRanged(string id) => !string.IsNullOrEmpty(id) && Ranged.Contains(id);
}
