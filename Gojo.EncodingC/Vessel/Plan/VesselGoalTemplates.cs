using Gojo.Encoding.Core.Vessel;

namespace Gojo.EncodingC.Vessel.Plan;

/// <summary>Reusable, domain-independent, English-free goal templates parameterized solely by
/// integer machine/cell/lane handles and tick windows (Rules R1–R4).</summary>
public static class VesselGoalTemplates
{
    private static readonly int Plus = VesselWords.Bit(VesselWords.After);
    private static readonly int Minus = VesselWords.Bit(VesselWords.Before);
    private static readonly int Zero = VesselWords.Bit(VesselWords.AtFromBefore) | VesselWords.Bit(VesselWords.AtFromAfter);

    /// <summary>Delivery template: recipient machine receives material originating from supplier
    /// (carried by supplier or any permitted pipe owner), optionally preserving additional clauses
    /// such as payment receipt and passive observer conformance/passivity.</summary>
    public static VesselPhysicalGoal Delivery(
        int ticks,
        int recipientMachine,
        int? recipientCell,
        int supplierMachine,
        IReadOnlyList<int>? pipeOwners = null,
        IReadOnlyList<VesselGoalClause>? extraClauses = null)
    {
        var clauses = new List<VesselGoalClause>
        {
            new VesselFlowTerm(
                recipientMachine, recipientCell, Plus,
                CounterpartOwners: [supplierMachine],
                PipeOwners: pipeOwners ?? [],
                new VesselTickWindow(1, ticks),
                MinAccepted: 1)
        };
        if (extraClauses is not null)
            clauses.AddRange(extraClauses);
        return new VesselPhysicalGoal(ticks, [new VesselGoalCase([], [], clauses)]);
    }

    /// <summary>Permanent custody template (e.g. Giving): recipient cell receives stock from supplier
    /// and retains it through the hold window.</summary>
    public static VesselPhysicalGoal PermanentCustody(
        int ticks,
        int supplierMachine,
        int recipientMachine,
        int recipientCell,
        int holdFrom)
    {
        return new VesselPhysicalGoal(ticks, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(recipientMachine, new VesselRef(VesselRefKind.Cell, recipientCell)), new VesselTickWindow(holdFrom, ticks), Min: 1),
                new VesselFlowTerm(recipientMachine, recipientCell, Plus, CounterpartOwners: [supplierMachine], PipeOwners: [], new VesselTickWindow(1, ticks), MinAccepted: 1)
            ])
        ]);
    }

    /// <summary>Temporary custody with return template (e.g. Lending): recipient holds >=1 within
    /// <paramref name="acquireBy"/>, relinquishes to 0 during <c>[returnedFrom..ticks]</c>, and
    /// returns accepted material back into <c>(supplierMachine, supplierCell)</c>.</summary>
    public static VesselPhysicalGoal TemporaryCustodyWithReturn(
        int ticks,
        int supplierMachine,
        int supplierCell,
        int recipientMachine,
        int recipientCell,
        int acquireBy,
        int returnedFrom)
    {
        return new VesselPhysicalGoal(ticks, [
            new VesselGoalCase([], [], [
                new VesselCountClause(new VesselLaneRef(recipientMachine, new VesselRef(VesselRefKind.Cell, recipientCell)), new VesselTickWindow(1, acquireBy), Min: 1, Quantifier: VesselWindowQuantifier.Exists),
                new VesselCountClause(new VesselLaneRef(recipientMachine, new VesselRef(VesselRefKind.Cell, recipientCell)), new VesselTickWindow(returnedFrom, ticks), Max: 0),
                new VesselFlowTerm(supplierMachine, supplierCell, Plus, CounterpartOwners: [recipientMachine], PipeOwners: [], new VesselTickWindow(1, ticks), MinAccepted: 1)
            ])
        ]);
    }

    /// <summary>Giver-originated transfer template: recipient retains stock sourced from giver,
    /// giver's own pipe initiates outflow from giver's stock cell, and recipient never pulls
    /// directly from giver's stock cell. Optional inert-receiver case cross-checks behavioral agency.</summary>
    public static VesselPhysicalGoal GiverOriginatedTransfer(
        int ticks,
        int giverMachine,
        int giverStockCell,
        int giverInitialStock,
        int recipientMachine,
        int recipientCell,
        int holdFrom,
        bool includeInertCheck = true)
    {
        var cases = new List<VesselGoalCase>
        {
            new([], [], [
                new VesselCountClause(new VesselLaneRef(recipientMachine, new VesselRef(VesselRefKind.Cell, recipientCell)), new VesselTickWindow(holdFrom, ticks), Min: 1),
                new VesselFlowTerm(recipientMachine, recipientCell, Plus, CounterpartOwners: [giverMachine], PipeOwners: [], new VesselTickWindow(1, ticks), MinAccepted: 1),
                new VesselFlowTerm(giverMachine, giverStockCell, Minus, CounterpartOwners: [], PipeOwners: [giverMachine], new VesselTickWindow(1, ticks), MinAccepted: 1),
                new VesselFlowTerm(giverMachine, giverStockCell, Minus, CounterpartOwners: [], PipeOwners: [recipientMachine], new VesselTickWindow(1, ticks), MinAccepted: 0, MaxAccepted: 0)
            ])
        };

        if (includeInertCheck)
        {
            cases.Add(new VesselGoalCase([], InertMachines: [recipientMachine], [
                new VesselCountClause(
                    new VesselLaneRef(giverMachine, new VesselRef(VesselRefKind.Cell, giverStockCell)),
                    new VesselTickWindow(1, ticks),
                    Max: giverInitialStock - 1,
                    Quantifier: VesselWindowQuantifier.Exists)
            ]));
        }

        return new VesselPhysicalGoal(ticks, cases);
    }

    /// <summary>Causal trigger template: effect lane activates in baseline after cause passage,
    /// stays quiescent when cause pipe is withheld, and stays quiescent until activation when cause
    /// pipe is delayed to <paramref name="delayedRecruitTick"/>.</summary>
    public static VesselPhysicalGoal CausalTrigger(
        int ticks,
        int causeMachine,
        int causePipe,
        VesselLaneRef causeOdometer,
        VesselLaneRef effectLane,
        int delayedRecruitTick,
        IReadOnlyList<VesselGoalClause>? extraBaselineClauses = null)
    {
        var baseline = new List<VesselGoalClause>
        {
            new VesselWordClause(causeOdometer, new VesselTickWindow(1, ticks), Plus, Quantifier: VesselWindowQuantifier.Exists),
            new VesselWordClause(effectLane, new VesselTickWindow(1, ticks), Plus, Quantifier: VesselWindowQuantifier.Exists)
        };
        if (extraBaselineClauses is not null)
            baseline.AddRange(extraBaselineClauses);

        var withheld = new VesselGoalCase(
            [new VesselTimedEdit(causeMachine, 0, $"cut {causePipe}")],
            [],
            [new VesselWordClause(effectLane, new VesselTickWindow(0, ticks), Zero)]);

        var delayed = new VesselGoalCase(
            [new VesselTimedEdit(causeMachine, 0, $"cut {causePipe}"), new VesselTimedEdit(causeMachine, delayedRecruitTick, $"recruit {causePipe}")],
            [],
            [
                new VesselWordClause(effectLane, new VesselTickWindow(0, delayedRecruitTick), Zero),
                new VesselWordClause(effectLane, new VesselTickWindow(delayedRecruitTick + 1, ticks), Plus, Quantifier: VesselWindowQuantifier.Exists)
            ]);

        return new VesselPhysicalGoal(ticks, [new VesselGoalCase([], [], baseline), withheld, delayed]);
    }
}
