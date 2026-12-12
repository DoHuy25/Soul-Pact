// Enemy AI: how a computer-controlled monster picks its action for the round.
// Three behaviours (Strategy pattern): the battle holds an IBattleAI and asks it for every enemy.
//   random     - any skill, aimed at the weakest target (early ranks, normal dungeon fights)
//   aggressive - always the attack that does the most damage, a knock-out first
//   tactical   - heals, guards, taunts and buffs when it matters, otherwise attacks like aggressive
// Pure C# (no Unity), so every rule is unit-tested.
using System;
using System.Collections.Generic;
using System.Linq;

public interface IBattleAI
{
    BattleAction Choose(Battle battle, Monster actor);
}

// Picks a behaviour by the id used in the balance data ("random", "aggressive", "tactical").
public static class BattleAIs
{
    public const string RandomId = "random", AggressiveId = "aggressive", TacticalId = "tactical";

    static readonly Dictionary<string, Func<IBattleAI>> makers = new Dictionary<string, Func<IBattleAI>>
    {
        { RandomId, () => new RandomAI() },
        { AggressiveId, () => new AggressiveAI() },
        { TacticalId, () => new TacticalAI() },
    };

    public static bool Exists(string id) => id != null && makers.ContainsKey(id.ToLowerInvariant());

    // Unknown or empty ids give the random AI, so an old save or a typo never breaks a fight.
    public static IBattleAI Create(string id) =>
        id != null && makers.TryGetValue(id.ToLowerInvariant(), out var make) ? make() : new RandomAI();
}

// Any skill; single-target skills aim at the valid target with the least HP.
public class RandomAI : IBattleAI
{
    public BattleAction Choose(Battle battle, Monster actor)
    {
        var usable = actor.Usable;
        var skill = usable[battle.Roll(usable.Count)];
        Monster target = null;
        if (skill.NeedsTarget)
            target = battle.ValidTargets(actor, skill).OrderBy(m => m.Hp).FirstOrDefault();
        return new BattleAction { Actor = actor, Skill = skill, Target = target };
    }
}

// Looks at every damage skill and every target and takes the best one. Attacks are compared on
// (knock-outs, HP really taken), in that order: any attack that knocks out more monsters wins,
// whatever the HP; between equal knock-outs, the one taking more HP wins (damage is capped at each
// target's HP, so overkill counts for nothing). On a tie the first one found stays.
public class AggressiveAI : IBattleAI
{
    public BattleAction Choose(Battle battle, Monster actor) =>
        BestAttack(battle, actor) ?? new RandomAI().Choose(battle, actor);

    // Null when the monster has no damage skill with a valid target.
    public static BattleAction BestAttack(Battle battle, Monster actor)
    {
        BattleAction best = null;
        var bestScore = (knockOuts: -1, landed: -1L);
        foreach (var skill in actor.Usable.Where(s => s.Kind == SkillKind.Damage))
        {
            var targets = battle.ValidTargets(actor, skill);
            if (targets.Count == 0) continue;
            if (skill.NeedsTarget)
            {
                foreach (var t in targets)
                    Consider(Score(battle, actor, skill, new[] { t }), new BattleAction { Actor = actor, Skill = skill, Target = t });
            }
            else
            {
                Consider(Score(battle, actor, skill, targets), new BattleAction { Actor = actor, Skill = skill });
            }
        }
        return best;

        void Consider((int knockOuts, long landed) score, BattleAction action)
        {
            if (score.CompareTo(bestScore) > 0) { bestScore = score; best = action; }
        }
    }

    // The value of using 'skill' on these targets right now: how many it knocks out, and the HP it
    // really takes (long: the sum of several targets' HP can't overflow).
    public static (int knockOuts, long landed) Score(Battle battle, Monster actor, SkillDef skill, IEnumerable<Monster> targets)
    {
        int knockOuts = 0;
        long landed = 0;
        foreach (var t in targets)
        {
            int damage = battle.PreviewDamage(actor, skill, t);
            if (damage >= t.Hp) knockOuts++;
            landed += Math.Min(damage, t.Hp);
        }
        return (knockOuts, landed);
    }
}

// Support first when it is needed, otherwise the aggressive attack. Rules, in order:
//   1. heal:  an ally is under HealBelow% HP (several hurt allies -> a heal-all skill if it has one)
//   2. guard: itself under GuardBelow% HP and not guarding yet
//   3. taunt: an ally is under HealBelow% HP while itself has at least TauntAbove% and is not taunting
//   4. buff:  at least BuffAbove% HP and the stat it raises is not raised yet
//   5. debuff: an enemy whose stat it lowers is not lowered yet
//   6. otherwise the best attack (AggressiveAI)
public class TacticalAI : IBattleAI
{
    public const double HealBelow = 0.5, GuardBelow = 0.3, TauntAbove = 0.6, BuffAbove = 0.7;

    static double HpRatio(Monster m) => m.MaxHp > 0 ? (double)m.Hp / m.MaxHp : 0.0;

    public BattleAction Choose(Battle battle, Monster actor) =>
        Heal(battle, actor)
        ?? Guard(actor)
        ?? Taunt(battle, actor)
        ?? Buff(battle, actor)
        ?? Debuff(battle, actor)
        ?? AggressiveAI.BestAttack(battle, actor)
        ?? new RandomAI().Choose(battle, actor);

    static BattleAction Act(Monster actor, SkillDef skill, Monster target = null) =>
        new BattleAction { Actor = actor, Skill = skill, Target = target };

    static BattleAction Heal(Battle battle, Monster actor)
    {
        var hurt = battle.Alive(actor.Team).Where(m => HpRatio(m) < HealBelow).OrderBy(HpRatio).ToList();
        if (hurt.Count == 0) return null;
        var heals = actor.Usable.Where(s => s.Kind == SkillKind.Heal).ToList();
        var all = heals.FirstOrDefault(s => s.Target == TargetType.AllAllies);
        if (all != null && hurt.Count >= 2) return Act(actor, all);
        var one = heals.FirstOrDefault(s => s.Target == TargetType.OneAlly);
        if (one != null) return Act(actor, one, hurt[0]);
        var self = heals.FirstOrDefault(s => s.Target == TargetType.Self);
        if (self != null && hurt.Contains(actor)) return Act(actor, self);
        return all != null ? Act(actor, all) : null;
    }

    static BattleAction Guard(Monster actor)
    {
        if (actor.Guarding || HpRatio(actor) >= GuardBelow) return null;
        var guard = actor.Usable.FirstOrDefault(s => s.Kind == SkillKind.Guard);
        return guard != null ? Act(actor, guard) : null;
    }

    static BattleAction Taunt(Battle battle, Monster actor)
    {
        if (actor.Taunt > 0 || HpRatio(actor) < TauntAbove) return null;
        bool allyInDanger = battle.Alive(actor.Team).Any(m => m != actor && HpRatio(m) < HealBelow);
        var taunt = actor.Usable.FirstOrDefault(s => s.Kind == SkillKind.Taunt);
        return allyInDanger && taunt != null ? Act(actor, taunt) : null;
    }

    static bool RaisesOwnSide(SkillDef s) => s.Kind == SkillKind.Stat && s.Stages > 0 &&
        (s.Target == TargetType.Self || s.Target == TargetType.OneAlly || s.Target == TargetType.AllAllies);

    static bool LowersEnemies(SkillDef s) => s.Kind == SkillKind.Stat && s.Stages < 0 &&
        (s.Target == TargetType.OneEnemy || s.Target == TargetType.AllEnemies);

    static BattleAction Buff(Battle battle, Monster actor)
    {
        if (HpRatio(actor) < BuffAbove) return null;
        foreach (var skill in actor.Usable.Where(RaisesOwnSide))
        {
            var targets = battle.ValidTargets(actor, skill).Where(m => m.Stage(skill.Stat) <= 0).ToList();
            if (targets.Count == 0) continue;
            // single-ally buffs go to the ally with the highest attacking stat
            var target = skill.NeedsTarget
                ? targets.OrderByDescending(m => Math.Max(m.Atk, m.Mag)).First()
                : null;
            return Act(actor, skill, target);
        }
        return null;
    }

    static BattleAction Debuff(Battle battle, Monster actor)
    {
        foreach (var skill in actor.Usable.Where(LowersEnemies))
        {
            var targets = battle.ValidTargets(actor, skill).Where(m => m.Stage(skill.Stat) >= 0).ToList();
            if (targets.Count == 0) continue;
            // single-target debuffs go to the strongest enemy
            var target = skill.NeedsTarget
                ? targets.OrderByDescending(m => Math.Max(m.Atk, m.Mag)).First()
                : null;
            return Act(actor, skill, target);
        }
        return null;
    }
}
