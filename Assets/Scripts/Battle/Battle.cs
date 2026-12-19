// Pure C# battle logic (no MonoBehaviour), following the project plan:
// everyone picks an action, then the round resolves by skill priority -> speed -> random.
using System;
using System.Collections.Generic;
using System.Linq;

public enum TargetType { OneEnemy, AllEnemies, Self, OneAlly, AllAllies }
public enum SkillKind { Damage, Heal, Guard, Taunt, Stat }
public enum StatType { Atk, Def, Mag, Res, Spd }
// Timed states a skill can leave on its targets. Cleanse is not a state: it removes Burn, Poison and Stun.
// Saved in assets as numbers: only add new values at the end.
public enum StatusType { None, Burn, Poison, Stun, Shield, Regen, Cleanse }
// Elements of species and skills. None = neutral: no strength, no weakness. Saved as numbers: add at the end.
public enum Element { None, Fire, Water, Wood, Lightning, Light, Dark }

// Element matchups: Fire > Wood > Lightning > Water > Fire, and Light and Dark beat each other.
// A hit on an element it beats deals x1.5 and leaves a light extra effect; the reverse deals x0.75.
public static class Elements
{
    public const double Strong = 1.5, Weak = 0.75;

    public static Element Beats(Element e) =>
        e == Element.Fire ? Element.Wood
        : e == Element.Wood ? Element.Lightning
        : e == Element.Lightning ? Element.Water
        : e == Element.Water ? Element.Fire
        : e == Element.Light ? Element.Dark
        : e == Element.Dark ? Element.Light
        : Element.None;

    public static double Factor(Element attack, Element defend)
    {
        if (attack == Element.None || defend == Element.None) return 1.0;
        if (Beats(attack) == defend) return Strong;
        if (Beats(defend) == attack) return Weak;
        return 1.0;
    }

    // The extra effect of a strong hit, by the attack's element.
    public static void React(Element attack, Monster target)
    {
        switch (attack)
        {
            case Element.Fire: target.AddStatus(StatusType.Burn, 2); break;
            case Element.Wood: target.AddStatus(StatusType.Poison, 2); break;
            case Element.Water: target.ChangeStage(StatType.Spd, -1); break;
            case Element.Lightning: target.ChangeStage(StatType.Def, -1); break;
            case Element.Light: target.ChangeStage(StatType.Atk, -1); break;
            case Element.Dark: target.ChangeStage(StatType.Mag, -1); break;
        }
    }
}

// What a skill does. A value object: made once from the game data (SkillData) and not changed
// after that. Every setter checks its value, so a skill can't hold a kind, target or stat that
// does not exist, a negative power, or a priority/stage outside -3..+3.
public class SkillDef
{
    public const int MaxPriority = 3;

    string name = "";
    SkillKind kind = SkillKind.Damage;
    TargetType target = TargetType.OneEnemy;
    StatType stat = StatType.Atk;
    int power, priority, stages, cost, turns;
    StatusType status;
    Element element;
    ISkillEffect effect;

    public string Name { get => name; set => name = value ?? ""; }
    public SkillKind Kind { get => kind; set => kind = Defined(value, nameof(Kind)); }
    public TargetType Target { get => target; set => target = Defined(value, nameof(Target)); }
    public int Power { get => power; set => power = Between(value, 0, int.MaxValue, nameof(Power)); }   // damage or healing
    public bool Magic { get; set; }                                                                    // true: MAG vs RES, false: ATK vs DEF
    public int Priority { get => priority; set => priority = Between(value, -MaxPriority, MaxPriority, nameof(Priority)); }   // higher acts first
    public StatType Stat { get => stat; set => stat = Defined(value, nameof(Stat)); }                  // Stat skills: which stat changes
    public int Stages { get => stages; set => stages = Between(value, -Monster.MaxStage, Monster.MaxStage, nameof(Stages)); }   // Stat skills: +raise / -lower
    public int Cost { get => cost; set => cost = Between(value, 0, Monster.MaxEnergy, nameof(Cost)); }   // soul energy spent to use it
    public string Anim { get; set; } = "attack";

    public Element Element { get => element; set => element = Defined(value, nameof(Element)); }   // damage skills: matchup

    // A state left on every target it reaches, for Turns rounds (Stun: Turns actions skipped).
    public StatusType Status { get => status; set => status = Defined(value, nameof(Status)); }
    public int Turns { get => turns; set => turns = Between(value, 0, Monster.MaxStatusTurns, nameof(Turns)); }

    // What the skill does to each target (Strategy, see SkillEffects.cs): the shared effect of its
    // Kind, unless another one is given here - a new kind of effect needs no change to Battle.
    // Setting null goes back to the effect of the Kind.
    public ISkillEffect Effect { get => effect ?? SkillEffects.For(kind); set => effect = value; }

    // A plain weapon hit can't reach past the front row; magic can.
    public bool Ranged { get; set; }   // a ranged skill (arrow, bolt...): reaches the back row

    // Single-target skills need the player (or the AI) to pick a target; the others hit a whole side or the user.
    public bool NeedsTarget => Target == TargetType.OneEnemy || Target == TargetType.OneAlly;

    // Aimed at the other team (attacks and debuffs) rather than at the user's own side.
    public bool AimsAtEnemies => Target == TargetType.OneEnemy || Target == TargetType.AllEnemies;

    static T Defined<T>(T value, string what) where T : struct, Enum =>
        Enum.IsDefined(typeof(T), value) ? value : throw new ArgumentOutOfRangeException(what, $"{value} is not a {typeof(T).Name}.");

    static int Between(int value, int min, int max, string what) =>
        value >= min && value <= max ? value : throw new ArgumentOutOfRangeException(what, $"{what} must be in {min}..{max}.");
}

// A monster in one battle (an entity: the same object from the first round to the last).
// Invariants it keeps itself:
//   1 <= MaxHp and 0 <= Hp <= MaxHp (lowering MaxHp lowers Hp with it);
//   every stat >= 1, Level >= 1;
//   every stat stage in -3..+3, Taunt >= 0;
//   guard and taunt only change through its own methods, Team only through the Battle;
//   the skill list is only read from outside (Skills is a read-only view of a private list).
public class Monster
{
    public const int MaxStage = 3;
    public const int TauntRounds = 2;   // the round it is used and the next one

    // Soul energy: strong skills cost some, so they can't be used every round. Every monster starts a
    // fight with StartEnergy, gets EnergyPerRound at the end of each round it is standing (+GuardEnergy
    // if it guarded that round), and never holds more than MaxEnergy.
    public const int MaxEnergy = 5, StartEnergy = 1, EnergyPerRound = 1, GuardEnergy = 1;

    // Timed states: Burn and Poison take a part of max HP at the end of every round, Regen gives one
    // back, Shield soaks up damage until it breaks or runs out. All in percent of max HP.
    public const int MaxStatusTurns = 5, BurnPercent = 8, PoisonPercent = 5, RegenPercent = 8, ShieldPercent = 25;

    // What a monster does when it can pay for none of its skills: guard (no cost), which also brings
    // the extra GuardEnergy back. One shared object; it keeps no state.
    public static readonly SkillDef Rest = new SkillDef
    {
        Name = "Thủ thế", Kind = SkillKind.Guard, Target = TargetType.Self, Priority = 2, Anim = "cast",
    };

    readonly List<SkillDef> skills = new List<SkillDef>();
    readonly IReadOnlyList<SkillDef> skillsView;
    int level = 1, maxHp = 1, hp, atk = 1, def = 1, mag = 1, res = 1, spd = 1;

    public Monster() { skillsView = skills.AsReadOnly(); }

    public string Name { get; set; } = "";
    public int Level { get => level; set => level = AtLeastOne(value, nameof(Level)); }
    public int Team { get; internal set; }   // 0 = player, 1 = enemy; set by the Battle
    public bool BackRow { get; internal set; }
    public bool Ranged { get; set; }    // a ranged attacker: all its skills reach the back row
    Element element;
    public Element Element   // what the species is made of (None = neutral)
    {
        get => element;
        set => element = Enum.IsDefined(typeof(Element), value) ? value : throw new ArgumentOutOfRangeException(nameof(Element));
    }   // the 3rd monster of a team stands behind the other two

    public int MaxHp
    {
        get => maxHp;
        set
        {
            maxHp = AtLeastOne(value, nameof(MaxHp));
            hp = Math.Min(hp, maxHp);
        }
    }
    public int Atk { get => atk; set => atk = AtLeastOne(value, nameof(Atk)); }
    public int Def { get => def; set => def = AtLeastOne(value, nameof(Def)); }
    public int Mag { get => mag; set => mag = AtLeastOne(value, nameof(Mag)); }
    public int Res { get => res; set => res = AtLeastOne(value, nameof(Res)); }
    public int Spd { get => spd; set => spd = AtLeastOne(value, nameof(Spd)); }

    // Read-only from outside. Assigning copies the list (a later change to the list given has no
    // effect here); a null list or a null skill is refused.
    public IReadOnlyList<SkillDef> Skills
    {
        get => skillsView;
        set
        {
            if (value == null) throw new ArgumentNullException(nameof(Skills));
            var copy = value.ToList();
            if (copy.Any(s => s == null)) throw new ArgumentException("A skill can't be null.", nameof(Skills));
            skills.Clear();
            skills.AddRange(copy);
        }
    }

    // Always kept in 0..MaxHp, whatever is assigned.
    public int Hp
    {
        get => hp;
        set => hp = Math.Max(0, Math.Min(MaxHp, value));
    }

    public int Energy { get; private set; }

    public bool CanUse(SkillDef skill) => skill != null && skill.Cost <= Energy;

    // The skills it can pay for right now; only Rest when it can pay for none.
    public IReadOnlyList<SkillDef> Usable
    {
        get
        {
            var list = skills.Where(CanUse).ToList();
            return list.Count > 0 ? list : new List<SkillDef> { Rest };
        }
    }

    internal void ResetEnergy() => Energy = StartEnergy;

    public void SpendEnergy(int amount)
    {
        if (amount < 0 || amount > Energy)
            throw new ArgumentOutOfRangeException(nameof(amount), $"Can't spend {amount} energy with {Energy}.");
        Energy -= amount;
    }

    public bool Guarding { get; private set; }   // halves damage taken until the round ends
    public int Taunt { get; private set; }       // rounds left; while > 0, enemy single-target attacks must hit this monster
    public bool Alive => Hp > 0;

    static int AtLeastOne(int value, string what) =>
        value >= 1 ? value : throw new ArgumentOutOfRangeException(what, $"{what} must be at least 1.");

    // Loses HP (never below 0), after the shield soaks up what it can; returns how much HP was lost.
    public int TakeDamage(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Damage can't be negative.");
        int soaked = Math.Min(Shield, amount);
        Shield -= soaked;
        amount -= soaked;
        if (Shield == 0) statuses.Remove(StatusType.Shield);
        int before = Hp;
        Hp -= amount;
        return before - Hp;
    }

    // Gets HP back (never above MaxHp, never for a fainted monster); returns how much was healed.
    public int Heal(int amount)
    {
        if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Healing can't be negative.");
        if (!Alive) return 0;
        int before = Hp;
        Hp += amount;
        return Hp - before;
    }

    readonly Dictionary<StatusType, int> statuses = new Dictionary<StatusType, int>();

    public int Shield { get; private set; }   // damage the shield can still soak up
    public IReadOnlyDictionary<StatusType, int> Statuses => statuses;   // state -> rounds left (Stun: actions to skip)
    public bool Has(StatusType s) => statuses.ContainsKey(s);

    // Adding a state it already has keeps the longer duration (no stacking).
    public void AddStatus(StatusType s, int turns)
    {
        if (s == StatusType.None || !Enum.IsDefined(typeof(StatusType), s)) throw new ArgumentOutOfRangeException(nameof(s));
        if (turns < 1 || turns > MaxStatusTurns) throw new ArgumentOutOfRangeException(nameof(turns));
        if (!Alive) return;
        if (s == StatusType.Cleanse)
        {
            statuses.Remove(StatusType.Burn);
            statuses.Remove(StatusType.Poison);
            statuses.Remove(StatusType.Stun);
            return;
        }
        statuses[s] = Math.Max(turns, statuses.TryGetValue(s, out var left) ? left : 0);
        if (s == StatusType.Shield) Shield = Math.Max(Shield, Percent(ShieldPercent));
    }

    // Stunned: loses its next action (called by the Battle instead of acting).
    internal bool SkipIfStunned()
    {
        if (!statuses.TryGetValue(StatusType.Stun, out var left)) return false;
        if (left <= 1) statuses.Remove(StatusType.Stun); else statuses[StatusType.Stun] = left - 1;
        return true;
    }

    // End of round: Burn/Poison/Regen act once, then every state but Stun loses a round.
    internal List<Hit> TickStatuses()
    {
        var hits = new List<Hit>();
        if (!Alive) { ClearStatuses(); return hits; }
        foreach (var s in new[] { StatusType.Burn, StatusType.Poison, StatusType.Regen })
        {
            if (!Alive || !Has(s)) continue;
            bool heal = s == StatusType.Regen;
            int pct = s == StatusType.Burn ? BurnPercent : s == StatusType.Poison ? PoisonPercent : RegenPercent;
            int amount = heal ? Heal(Percent(pct)) : TakeDamage(Percent(pct));
            hits.Add(new Hit { Target = this, Amount = amount, Heal = heal, HpAfter = Hp, Fainted = !Alive, Status = s });
        }
        foreach (var s in statuses.Keys.Where(k => k != StatusType.Stun).ToList())
            if (--statuses[s] <= 0) statuses.Remove(s);
        if (!Has(StatusType.Shield)) Shield = 0;
        return hits;
    }

    internal void ClearStatuses() { statuses.Clear(); Shield = 0; }

    int Percent(int pct) => Math.Max(1, MaxHp * pct / 100);

    public void StartGuard() => Guarding = true;
    public void StartTaunt() => Taunt = TauntRounds;

    // Round boundaries (called by the Battle): a guard lasts until the next round starts, a taunt
    // counts down at the end of every round.
    public void BeginRound() => Guarding = false;
    public void EndRound()
    {
        if (Taunt > 0) Taunt--;
        if (Alive) Energy = Math.Min(MaxEnergy, Energy + EnergyPerRound + (Guarding ? GuardEnergy : 0));
    }

    // HP as a part of max HP (0..1): how the dungeon carries HP from one fight to the next.
    public double HpFraction => (double)Hp / MaxHp;

    // Sets HP from a part of max HP. Anything above 0 keeps at least 1 HP, so a monster that was
    // still standing never starts the next fight fainted. The tiny epsilon stops rounding noise from
    // adding 1 HP (7/25 * 25 is 7.000000000000001 in floating point, and Ceiling would give 8).
    public void SetHpFraction(double fraction)
    {
        const double Epsilon = 1e-9;
        Hp = fraction <= 0.0 ? 0 : Math.Max(1, Math.Min(MaxHp, (int)Math.Ceiling(fraction * MaxHp - Epsilon)));
    }

    // ---------- Save / load in the middle of a fight ----------

    internal SavedFighter ToSnapshot() => new SavedFighter
    {
        name = Name, maxHp = MaxHp, hp = Hp, energy = Energy, taunt = Taunt, shield = Shield, stages = (int[])stages.Clone(),
        statuses = statuses.Select(s => new SavedStatus { type = (int)s.Key, turns = s.Value }).ToList(),
    };

    internal bool Matches(SavedFighter s) => s != null && s.name == Name && s.maxHp == MaxHp;

    // Puts a saved state back; every value is clamped to its rule, since a save file can be edited.
    internal void Restore(SavedFighter s)
    {
        Hp = s.hp;
        Energy = Math.Max(0, Math.Min(MaxEnergy, s.energy));
        Taunt = Math.Max(0, Math.Min(TauntRounds, s.taunt));
        for (int i = 0; i < stages.Length; i++)
            stages[i] = s.stages != null && i < s.stages.Length ? Math.Max(-MaxStage, Math.Min(MaxStage, s.stages[i])) : 0;
        ClearStatuses();
        if (s.statuses != null)
            foreach (var saved in s.statuses)
                if (saved != null && saved.turns >= 1 && Enum.IsDefined(typeof(StatusType), saved.type)
                    && saved.type != (int)StatusType.None && saved.type != (int)StatusType.Cleanse)
                    AddStatus((StatusType)saved.type, Math.Min(MaxStatusTurns, saved.turns));
        if (Has(StatusType.Shield)) Shield = Math.Max(1, Math.Min(Shield, s.shield));   // AddStatus gave a full one
    }

    readonly int[] stages = new int[5];

    public int Stage(StatType stat) => stages[(int)stat];

    // Changes a stat stage, clamped to -3..+3. Returns the change actually applied.
    public int ChangeStage(StatType stat, int delta)
    {
        int before = stages[(int)stat];
        stages[(int)stat] = Math.Max(-MaxStage, Math.Min(MaxStage, before + delta));
        return stages[(int)stat] - before;
    }

    // Stat after stages: +1 = x1.5, +2 = x2, +3 = x2.5, -1 = x0.67, -2 = x0.5, -3 = x0.4.
    public int Effective(StatType stat)
    {
        int value;
        switch (stat)
        {
            case StatType.Atk: value = Atk; break;
            case StatType.Def: value = Def; break;
            case StatType.Mag: value = Mag; break;
            case StatType.Res: value = Res; break;
            default: value = Spd; break;
        }
        int s = stages[(int)stat];
        double factor = s >= 0 ? (2.0 + s) / 2.0 : 2.0 / (2.0 - s);
        return Math.Max(1, (int)Math.Round(value * factor));
    }
}

public class BattleAction
{
    public Monster Actor;
    public SkillDef Skill;
    public Monster Target;      // only for OneEnemy / OneAlly
}

public class Hit
{
    public Monster Target;
    public int Amount;
    public bool Heal;
    public int HpAfter;
    public bool Fainted;
    public bool IsStat;         // a stat change rather than damage or healing
    public StatType Stat;
    public int Stages;          // change actually applied (0 = already at the limit)
    public StatusType Status;   // set on end-of-round Burn/Poison/Regen ticks
    public double Factor = 1.0; // element matchup of a damage hit (Elements.Strong / Weak / 1)
}

public class ActionResult
{
    public Monster Actor;
    public SkillDef Skill;
    public List<Hit> Hits = new List<Hit>();
    public bool Stunned;        // lost this action to Stun: nothing happened
}

// One fight (aggregate root): owns the turn rules. The two teams are copied in when the battle
// starts and can only be read from outside, so no monster can join or leave in the middle.
public class Battle
{
    readonly List<Monster>[] teams;
    readonly IRandom rng;
    IBattleAI enemyAI = new RandomAI();

    // Teams[0] = the player's monsters, Teams[1] = the enemies (read-only views).
    public IReadOnlyList<IReadOnlyList<Monster>> Teams { get; }

    // Throws ArgumentException for a missing team, a null monster, or a monster listed twice.
    public Battle(IEnumerable<Monster> players, IEnumerable<Monster> enemies, int? seed = null)
        : this(players, enemies, seed.HasValue ? new SystemRandom(seed.Value) : new SystemRandom()) { }

    // The same, with the dice handed in (a test can fix every roll).
    public Battle(IEnumerable<Monster> players, IEnumerable<Monster> enemies, IRandom rng)
    {
        this.rng = rng ?? throw new ArgumentNullException(nameof(rng));
        if (players == null) throw new ArgumentNullException(nameof(players));
        if (enemies == null) throw new ArgumentNullException(nameof(enemies));
        teams = new[] { players.ToList(), enemies.ToList() };
        var everyone = teams[0].Concat(teams[1]).ToList();
        if (everyone.Any(m => m == null)) throw new ArgumentException("A team can't hold a null monster.");
        if (everyone.Distinct().Count() != everyone.Count) throw new ArgumentException("A monster can't be in a battle twice.");

        Teams = Array.AsReadOnly(new IReadOnlyList<Monster>[] { teams[0].AsReadOnly(), teams[1].AsReadOnly() });
        for (int t = 0; t < 2; t++)
            for (int i = 0; i < teams[t].Count; i++)
            {
                var m = teams[t][i];
                m.Team = t; m.BackRow = i >= FrontRowSize; m.Hp = m.MaxHp; m.ResetEnergy(); m.ClearStatuses();
            }
    }

    public List<Monster> Alive(int team) => teams[team].Where(m => m.Alive).ToList();

    // A battle can't go on forever (e.g. two teams that only heal and guard): after MaxRounds the
    // side with more HP left, in percent of its max HP, wins; a tie goes to the enemy.
    public const int MaxRounds = 50;

    // A single-target skill on the enemy reaches past their front row only if the attacker or the
    // skill is ranged; otherwise it must hit the front row while anyone stands there.
    public static bool ReachesBackRow(Monster actor, SkillDef s) =>
        s.Target != TargetType.OneEnemy || actor.Ranged || s.Ranged;

    // Formation: the first FrontRowSize monsters of a team stand in front, the rest behind.
    public const int FrontRowSize = 2;
    public int Round { get; private set; }   // rounds resolved so far

    // Burn/Poison/Regen of the last round, applied after all its actions (for the screen to show).
    public List<Hit> StatusTicks { get; private set; } = new List<Hit>();

    // The fight between two rounds, for the save file.
    public BattleSnapshot ToSnapshot() => new BattleSnapshot
    {
        active = true, round = Round,
        players = teams[0].Select(m => m.ToSnapshot()).ToList(),
        enemies = teams[1].Select(m => m.ToSnapshot()).ToList(),
    };

    // Goes on from a saved fight. Only for a new battle of the same monsters: false (and nothing
    // changed) when there is no saved fight or the teams are not the ones in it.
    public bool Restore(BattleSnapshot s)
    {
        if (s == null || !s.active || s.players == null || s.enemies == null) return false;
        var saved = new[] { s.players, s.enemies };
        for (int t = 0; t < 2; t++)
            if (saved[t].Count != teams[t].Count || !teams[t].Zip(saved[t], (m, f) => m.Matches(f)).All(same => same)) return false;
        for (int t = 0; t < 2; t++)
            for (int i = 0; i < teams[t].Count; i++) teams[t][i].Restore(saved[t][i]);
        Round = Math.Max(0, Math.Min(MaxRounds - 1, s.round));
        return true;
    }

    // -1 = still fighting, 0 = player wins, 1 = enemy wins
    public int Winner
    {
        get
        {
            if (Alive(1).Count == 0) return 0;
            if (Alive(0).Count == 0) return 1;
            if (Round >= MaxRounds) return HpShare(0) > HpShare(1) ? 0 : 1;
            return -1;
        }
    }

    // True when the battle ended on the round limit rather than a knock-out.
    public bool TimedOut => Round >= MaxRounds && Alive(0).Count > 0 && Alive(1).Count > 0;

    double HpShare(int team)
    {
        int max = teams[team].Sum(m => m.MaxHp);
        return max > 0 ? (double)teams[team].Sum(m => m.Hp) / max : 0.0;
    }

    bool InBattle(Monster m) => m != null && (teams[0].Contains(m) || teams[1].Contains(m));

    // Turn loop step 1 (Validate): throws InvalidActionException for an action the rules never
    // allow - no actor or skill, a monster that is not in this battle, or a single-target skill
    // aimed at the wrong side. (A target that faints before the action is fine: it retargets.)
    public void Validate(BattleAction a)
    {
        if (a == null || a.Actor == null || a.Skill == null)
            throw new InvalidActionException("An action needs an actor and a skill.");
        if (!InBattle(a.Actor))
            throw new InvalidActionException($"{a.Actor.Name} is not in this battle.");
        if (!a.Actor.CanUse(a.Skill))
            throw new InvalidActionException($"{a.Actor.Name} needs {a.Skill.Cost} energy for {a.Skill.Name} (has {a.Actor.Energy}).");
        if (a.Target == null) return;
        if (!InBattle(a.Target))
            throw new InvalidActionException($"{a.Target.Name} is not in this battle.");
        if (a.Skill.Target == TargetType.OneEnemy && a.Target.Team == a.Actor.Team)
            throw new InvalidActionException($"{a.Skill.Name} must target an enemy.");
        if (a.Skill.Target == TargetType.OneAlly && a.Target.Team != a.Actor.Team)
            throw new InvalidActionException($"{a.Skill.Name} must target an ally.");
    }

    public List<Monster> ValidTargets(Monster actor, SkillDef s)
    {
        switch (s.Target)
        {
            case TargetType.OneEnemy:
            {
                // Weapon hits reach the back row only once the front row is down; then a taunting
                // enemy among those it can reach must be the target.
                var foes = Alive(1 - actor.Team);
                if (!ReachesBackRow(actor, s) && foes.Any(m => !m.BackRow)) foes = foes.Where(m => !m.BackRow).ToList();
                var taunters = foes.Where(m => m.Taunt > 0).ToList();
                return taunters.Count > 0 ? taunters : foes;
            }
            case TargetType.AllEnemies: return Alive(1 - actor.Team);
            case TargetType.OneAlly:
            case TargetType.AllAllies: return Alive(actor.Team);
            default: return new List<Monster> { actor };
        }
    }

    // How the enemy team picks its actions (Strategy, see BattleAI.cs). Random unless the fight
    // sets another; can't be null.
    public IBattleAI EnemyAI
    {
        get => enemyAI;
        set => enemyAI = value ?? throw new ArgumentNullException(nameof(EnemyAI));
    }

    public BattleAction ChooseAI(Monster actor) => EnemyAI.Choose(this, actor);

    // A random number 0..max-1 from the battle's generator (seeded in tests).
    public int Roll(int max) => rng.Next(max);

    // Damage a skill would deal to a target right now (stat stages and guard included).
    public int PreviewDamage(Monster actor, SkillDef skill, Monster target)
    {
        int atk = actor.Effective(skill.Magic ? StatType.Mag : StatType.Atk);
        int def = target.Effective(skill.Magic ? StatType.Res : StatType.Def);
        int dmg = Math.Max(1, (int)(skill.Power * atk / (atk + def) * Elements.Factor(skill.Element, target.Element)));
        return target.Guarding ? Math.Max(1, dmg / 2) : dmg;
    }

    // Order for this round: skill priority, then speed (after stat stages), then random.
    // Call it once per round and give the same list to the UI and to ResolveRound,
    // so the turn order shown always matches what actually happens.
    public List<BattleAction> GetTurnOrder(List<BattleAction> actions) =>
        actions
            .OrderByDescending(a => a.Skill.Priority)
            .ThenByDescending(a => a.Actor.Effective(StatType.Spd))
            .ThenBy(_ => rng.Next())
            .ToList();

    // Preview while actions are still being picked: living monsters, fastest first.
    public List<Monster> SpeedOrder() =>
        teams.SelectMany(t => t).Where(m => m.Alive).OrderByDescending(m => m.Effective(StatType.Spd)).ToList();

    // Runs the actions in the given order (normally the result of GetTurnOrder).
    // Turn loop: Validate every action, then Apply them one by one (Resolve: stop at a winner).
    public List<ActionResult> ResolveRound(List<BattleAction> order)
    {
        if (order == null) throw new InvalidActionException("No actions for the round.");
        if (Winner >= 0) throw new InvalidActionException("The battle is already over.");
        foreach (var a in order) Validate(a);

        foreach (var team in teams)
            foreach (var m in team) m.BeginRound();

        var results = new List<ActionResult>();
        foreach (var a in order)
        {
            if (Winner >= 0) break;
            if (!a.Actor.Alive) continue;           // fainted before its turn

            var valid = ValidTargets(a.Actor, a.Skill);
            List<Monster> targets;
            if (a.Skill.NeedsTarget)
            {
                // Target fainted, or someone taunted since it was picked: retarget to a valid one.
                var t = a.Target != null && valid.Contains(a.Target) ? a.Target : valid.FirstOrDefault();
                if (t == null) continue;
                targets = new List<Monster> { t };
            }
            else targets = valid;

            if (a.Actor.SkipIfStunned())
            {
                results.Add(new ActionResult { Actor = a.Actor, Skill = a.Skill, Stunned = true });
                continue;
            }

            // Apply: the skill's effect (Strategy) on each target, in order. Dynamic binding picks
            // DamageEffect, HealEffect... - the battle does not know which one it is.
            a.Actor.SpendEnergy(a.Skill.Cost);
            var r = new ActionResult { Actor = a.Actor, Skill = a.Skill };
            var effect = a.Skill.Effect;
            foreach (var t in targets)
            {
                var hit = effect.Apply(this, a.Actor, a.Skill, t);
                if (hit != null) r.Hits.Add(hit);
                if (hit != null && hit.Factor > 1.0 && t.Alive) Elements.React(a.Skill.Element, t);
                if (a.Skill.Status != StatusType.None && a.Skill.Turns > 0 && t.Alive) t.AddStatus(a.Skill.Status, a.Skill.Turns);
            }
            results.Add(r);
        }

        StatusTicks = new List<Hit>();
        foreach (var team in teams)
            foreach (var m in team)
                if (Winner < 0) StatusTicks.AddRange(m.TickStatuses());

        foreach (var team in teams)
            foreach (var m in team) m.EndRound();
        Round++;
        return results;
    }
}
