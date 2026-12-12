// The turn loop of one battle, as a small state machine. Pure C# (no Unity): BattleView only shows
// what it says and passes the player's clicks to it; every rule is in Battle.
//
//   Choosing --Choose() for the last living player monster--> Ready
//   Ready    --Resolve()--> Choosing   (nobody has won yet)
//                       --> Finished   (a team is out, or the round limit)
//   Choosing / Ready --Surrender()--> Finished (the enemy wins)
//   Finished: nothing more is allowed (InvalidActionException).
//
// One round is: Validate (Choose checks every player action as it is picked; Battle.Validate checks
// the whole round again) -> Apply (Resolve: enemies pick with their AI, all actions run in turn order)
// -> Resolve (Battle.Winner: is a team out, or is the round limit reached?).
using System;
using System.Collections.Generic;
using System.Linq;

public enum TurnPhase { Choosing, Ready, Finished }

public class TurnManager
{
    readonly List<BattleAction> chosen = new List<BattleAction>();
    readonly IReadOnlyList<BattleAction> chosenView;

    public Battle Battle { get; }
    public TurnPhase Phase { get; private set; }
    public bool Surrendered { get; private set; }

    // The real turn order of the last resolved round (for the turn bar).
    public IReadOnlyList<BattleAction> Order { get; private set; } = new List<BattleAction>().AsReadOnly();

    public TurnManager(Battle battle)
    {
        Battle = battle ?? throw new ArgumentNullException(nameof(battle));
        chosenView = chosen.AsReadOnly();
        Phase = battle.Winner >= 0 ? TurnPhase.Finished : TurnPhase.Choosing;
    }

    // -1 = still fighting, 0 = player wins, 1 = enemy wins (giving up counts as an enemy win).
    public int Winner => Surrendered ? 1 : Battle.Winner;

    public IReadOnlyList<BattleAction> Chosen => chosenView;

    // The player's monster whose action is picked next (living ones, in team order); null when
    // every one has its action or the round is not being picked.
    public Monster CurrentActor =>
        Phase == TurnPhase.Choosing ? Battle.Alive(0).FirstOrDefault(m => chosen.All(a => a.Actor != m)) : null;

    // Validate: the current monster uses one of its own skills; single-target skills need a target
    // that Battle.ValidTargets allows (taunt included). Area and self skills ignore the target.
    public void Choose(SkillDef skill, Monster target = null)
    {
        Require(TurnPhase.Choosing, "choose an action");
        var actor = CurrentActor;
        bool pact = skill != null && skill == actor.PactSkill;
        if (skill == null || !(actor.Skills.Contains(skill) || skill == Monster.Rest || pact))
            throw new InvalidActionException($"{actor.Name} does not know that skill.");
        if (pact && !CanPactNow)
            throw new InvalidActionException("The Pact is not ready, or another monster already uses it this round.");
        if (!actor.CanUse(skill))
            throw new InvalidActionException($"{actor.Name} needs {skill.Cost} energy for {skill.Name} (has {actor.Energy}).");
        if (skill.NeedsTarget)
        {
            if (target == null || !Battle.ValidTargets(actor, skill).Contains(target))
                throw new InvalidActionException($"{skill.Name} can't target {target?.Name ?? "nobody"}.");
        }
        else target = null;

        chosen.Add(new BattleAction { Actor = actor, Skill = skill, Target = target });
        if (CurrentActor == null) Phase = TurnPhase.Ready;
    }

    // The player's pact gauge is full, unused, and no monster has picked it yet this round.
    public bool CanPactNow => Battle.CanPact(0) && !chosen.Any(Battle.IsPact);

    // Apply + Resolve one round: the enemies choose (AI), every action runs in turn order, then the
    // winner is checked. Returns what happened, in order.
    public List<ActionResult> Resolve()
    {
        Require(TurnPhase.Ready, "resolve the round");
        var actions = new List<BattleAction>(chosen);
        // the enemy spends a full pact gauge right away, with its first monster that can act
        var pactUser = Battle.CanPact(1)
            ? Battle.Alive(1).FirstOrDefault(m => m.PactSkill != null && !m.Has(StatusType.Stun))
            : null;
        foreach (var enemy in Battle.Alive(1))
            actions.Add(enemy == pactUser
                ? new BattleAction { Actor = enemy, Skill = enemy.PactSkill }
                : Battle.ChooseAI(enemy));
        chosen.Clear();
        Phase = TurnPhase.Choosing;   // if the round is refused below, it is picked again

        var order = Battle.GetTurnOrder(actions);
        Order = order.AsReadOnly();
        var results = Battle.ResolveRound(order);
        if (Battle.Winner >= 0) Phase = TurnPhase.Finished;
        return results;
    }

    public void Surrender()
    {
        if (Phase == TurnPhase.Finished) throw new InvalidActionException("The battle is already over.");
        Surrendered = true;
        chosen.Clear();
        Phase = TurnPhase.Finished;
    }

    void Require(TurnPhase phase, string what)
    {
        if (Phase != phase) throw new InvalidActionException($"Can't {what} now (phase: {Phase}).");
    }
}
