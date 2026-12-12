// What a skill does to one target: the Strategy pattern (GoF, behavioural).
//
//   Context            Battle.ResolveRound: picks the targets, then calls skill.Effect.Apply(...) for each
//   Strategy           ISkillEffect
//   ConcreteStrategy   DamageEffect, HealEffect, GuardEffect, TauntEffect, StatChangeEffect
//
// Before, ResolveRound had a switch on SkillKind: every new kind of skill meant editing the battle
// rules. Now a new kind is a new class: give it to a skill (SkillDef.Effect) or register it in
// SkillEffects, and Battle stays as it is (open for extension, closed for modification).
//
// SkillEffects.For is a simple factory (a lookup table, not a GoF pattern). The effects keep no
// state, so one object of each is shared by every skill of that kind.
using System;
using System.Collections.Generic;

// The contract every effect keeps, so that any effect can stand in for any other (LSP):
//   - Apply is only called by the battle, for a living actor and a target that Battle.ValidTargets
//     allowed for this skill;
//   - it changes monsters only through their own methods (TakeDamage, Heal, ChangeStage...), so
//     their invariants always hold;
//   - it never throws for such a call, and returns what to show (a Hit), or null when there is
//     nothing to show.
public interface ISkillEffect
{
    Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target);
}

// Damage from the battle's formula (ATK vs DEF, or MAG vs RES; guard halves it).
public sealed class DamageEffect : ISkillEffect
{
    public Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target)
    {
        int damage = target.TakeDamage(battle.PreviewDamage(actor, skill, target));   // after the shield
        return new Hit { Target = target, Amount = damage, HpAfter = target.Hp, Fainted = !target.Alive,
                         Factor = Elements.Factor(skill.Element, target.Element) };
    }
}

// Gives back Power HP (never above max HP, never to a fainted monster).
public sealed class HealEffect : ISkillEffect
{
    public Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target)
    {
        int healed = target.Heal(skill.Power);
        return new Hit { Target = target, Amount = healed, Heal = true, HpAfter = target.Hp };
    }
}

// Halves the damage the target takes until the next round starts.
public sealed class GuardEffect : ISkillEffect
{
    public Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target)
    {
        target.StartGuard();
        return null;
    }
}

// Enemy single-target skills must aim at the target for Monster.TauntRounds rounds.
public sealed class TauntEffect : ISkillEffect
{
    public Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target)
    {
        target.StartTaunt();
        return null;
    }
}

// Raises or lowers one stat by Stages (kept in -3..+3 by the monster).
public sealed class StatChangeEffect : ISkillEffect
{
    public Hit Apply(Battle battle, Monster actor, SkillDef skill, Monster target)
    {
        int applied = target.ChangeStage(skill.Stat, skill.Stages);
        return new Hit { Target = target, IsStat = true, Stat = skill.Stat, Stages = applied, HpAfter = target.Hp };
    }
}

// The effect of each SkillKind.
public static class SkillEffects
{
    static readonly Dictionary<SkillKind, ISkillEffect> byKind = new Dictionary<SkillKind, ISkillEffect>
    {
        { SkillKind.Damage, new DamageEffect() },
        { SkillKind.Heal, new HealEffect() },
        { SkillKind.Guard, new GuardEffect() },
        { SkillKind.Taunt, new TauntEffect() },
        { SkillKind.Stat, new StatChangeEffect() },
    };

    public static bool Has(SkillKind kind) => byKind.ContainsKey(kind);

    public static ISkillEffect For(SkillKind kind) =>
        byKind.TryGetValue(kind, out var effect)
            ? effect
            : throw new ArgumentOutOfRangeException(nameof(kind), $"No effect for skill kind {kind}.");
}
