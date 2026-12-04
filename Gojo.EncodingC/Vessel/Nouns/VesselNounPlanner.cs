using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Result of two-stage affordance-guided retrieval over M1 <see cref="VesselPlanner"/>.
/// Explicitly separates unqualified minimality (<paramref name="MinimalityUnproved"/>) from evidence-conditional
/// minimality (<paramref name="MinimalityConditionalOnEvidence"/>) and attaches collateral warnings for any
/// unprotected <see cref="VesselAffordance.Breaks"/> candidate without mutating the caller's goal.</summary>
public sealed record VesselNounPlanResult(
    VesselPlanResult Inner,
    VesselNounReport Report,
    bool MinimalityUnproved,
    bool MinimalityConditionalOnEvidence,
    IReadOnlyList<(VesselPathCertificate Cert, IReadOnlyList<VesselCollateral> Warnings)> Annotated);

/// <summary>Two-stage affordance-guided planner wrapper around M1 <see cref="VesselPlanner.Plan"/>.
/// Enforces the intersection of <c>budget.MaxRecordings</c>, <c>policy.MaxRecordings</c>, and any caller-supplied
/// <see cref="IVesselReplayMeter"/>, shares fork/tick budgets across Stage 1 and Stage 2, preserves Stage-1 winners
/// if Stage 2 exhausts the meter, and matches warning annotations strictly by bound path targets.</summary>
public static class VesselNounPlanner
{
    private sealed class CappedReplayMeter(int cap, IVesselReplayMeter? inner) : IVesselReplayMeter
    {
        private int _localRec;
        private int _localTicks;
        private bool _localExhausted;

        public int RecordingsReserved => inner is not null ? inner.RecordingsReserved : _localRec;
        public int TicksReserved => inner is not null ? inner.TicksReserved : _localTicks;
        public bool Exhausted => _localExhausted || (inner?.Exhausted ?? false);

        public bool TryReserve(int recordings, int ticks)
        {
            if (recordings < 0 || ticks < 0)
            {
                _localExhausted = true;
                return false;
            }
            var nextRec = (long)_localRec + recordings;
            var nextTicks = (long)_localTicks + (long)recordings * (ticks > 0 ? ticks : 1);
            if (nextRec > cap || nextRec > int.MaxValue || nextTicks > int.MaxValue)
            {
                _localExhausted = true;
                return false;
            }
            if (inner is not null && !inner.TryReserve(recordings, ticks))
            {
                _localExhausted = true;
                return false;
            }
            _localRec = (int)nextRec;
            _localTicks = (int)nextTicks;
            return true;
        }
    }

    public static VesselNounPlanResult Plan(
        VesselNounScene scene,
        VesselPhysicalGoal goal,
        VesselRegime regime,
        VesselPlanBudget budget,
        VesselProfileStore store,
        IVesselSliceOracle slices,
        VesselNounPolicy? policy = null,
        IVesselReplayMeter? meter = null)
    {
        var pol = policy ?? new VesselNounPolicy();
        var effectiveRecCap = budget.MaxRecordings is int bCap && bCap < pol.MaxRecordings
            ? bCap
            : pol.MaxRecordings;
        IVesselReplayMeter sharedMeter = new CappedReplayMeter(effectiveRecCap, meter);

        var allPruned = new List<VesselPruneRecord>();
        var allWrittenBack = new List<(VesselProfileKey Key, VesselAffordanceWitness Witness)>();
        var allSurprises = new List<VesselProfileKey>();
        var mergedWarnings = new Dictionary<VesselLaneRef, IReadOnlyList<VesselCollateral>>();
        var mergedPathTargets = new Dictionary<string, HashSet<VesselLaneRef>>(StringComparer.Ordinal);
        var harnessProbes = 0;

        void MergeTracking(VesselNounBindingSource src)
        {
            foreach (var (t, cols) in src.UnprotectedBreakWarnings)
                mergedWarnings[t] = cols;
            foreach (var (pk, targets) in src.PathTargets)
            {
                if (!mergedPathTargets.TryGetValue(pk, out var set))
                {
                    set = [];
                    mergedPathTargets[pk] = set;
                }
                set.UnionWith(targets);
            }
        }

        // Stage 1: Fast affordance-guided planning with exploration ration
        var staticSource1 = new VesselStaticBindingSource(sharedMeter);
        var nounSource1 = new VesselNounBindingSource(staticSource1, scene, goal, store, slices, pol);
        var stage1Res = VesselPlanner.Plan(
            scene.Machines, goal, regime, budget,
            bindingSource: nounSource1,
            assembly: scene.Assembly,
            observer: nounSource1,
            meter: sharedMeter);

        allPruned.AddRange(nounSource1.Pruned);
        allWrittenBack.AddRange(nounSource1.WrittenBack);
        allSurprises.AddRange(nounSource1.Surprises);
        MergeTracking(nounSource1);

        var finalRes = stage1Res;
        var finalWithheld = nounSource1.UntestedWithheldCount;
        var stage2Exhausted = false;

        // Stage 2: Deep zoom when Stage 1 is Unresolved or hit a Surprise, and withheld Untested candidates exist!
        var shouldRunStage2 = !sharedMeter.Exhausted
            && (stage1Res.Outcome == VesselPlanOutcome.Unresolved || nounSource1.Surprises.Count > 0)
            && nounSource1.WithheldCandidates.Count > 0
            && pol.MaxHarnessProbes > 0;

        if (shouldRunStage2)
        {
            var probed = 0;
            foreach (var cand in nounSource1.WithheldCandidates)
            {
                if (probed >= pol.MaxHarnessProbes || sharedMeter.Exhausted)
                    break;
                probed++;
                harnessProbes++;

                var binding = new VesselFacetBinding(
                    cand.Noun.Body,
                    [cand.PortLane],
                    [cand.LocalMachine]);
                var hRun = VesselHarness.Evaluate(
                    cand.ForkMachines, cand.Noun, cand.Slice, binding,
                    useMode: VesselSliceUse.OnInstance,
                    scope: VesselWitnessScope.Harness,
                    meter: sharedMeter);

                if (hRun.Classification.Witness is { } hw)
                {
                    store.Record(cand.Key, hw);
                    allWrittenBack.Add((cand.Key, hw));
                }
            }

            if (sharedMeter.Exhausted)
            {
                stage2Exhausted = true;
            }
            else
            {
                // Share remaining fork/tick budget cleanly across Stage 1 + Stage 2 (never 2x budget!)
                var remForks = budget.MaxForks - stage1Res.ForksUsed;
                var remTicks = budget.MaxExecutedTicks - stage1Res.TicksExecuted;
                if (remForks < 1 || remTicks < 1)
                {
                    stage2Exhausted = true;
                }
                else
                {
                    var stage2Budget = budget with { MaxForks = remForks, MaxExecutedTicks = remTicks };
                    var staticSource2 = new VesselStaticBindingSource(sharedMeter);
                    var nounSource2 = new VesselNounBindingSource(staticSource2, scene, goal, store, slices, pol);
                    var stage2Res = VesselPlanner.Plan(
                        scene.Machines, goal, regime, stage2Budget,
                        bindingSource: nounSource2,
                        assembly: scene.Assembly,
                        observer: nounSource2,
                        meter: sharedMeter);

                    allPruned.AddRange(nounSource2.Pruned);
                    allWrittenBack.AddRange(nounSource2.WrittenBack);
                    allSurprises.AddRange(nounSource2.Surprises);
                    MergeTracking(nounSource2);

                    // Never discard a Stage-1 Certified winner if Stage 2 failed or exhausted budget!
                    if (stage1Res.Outcome == VesselPlanOutcome.Certified && stage2Res.Outcome != VesselPlanOutcome.Certified)
                    {
                        stage2Exhausted = true;
                    }
                    else
                    {
                        finalRes = stage2Res with
                        {
                            ForksUsed = stage1Res.ForksUsed + stage2Res.ForksUsed,
                            TicksExecuted = stage1Res.TicksExecuted + stage2Res.TicksExecuted,
                            RecordingsUsed = sharedMeter.RecordingsReserved
                        };
                        finalWithheld = nounSource2.UntestedWithheldCount;
                    }
                }
            }
        }

        // If Stage 2 aborted on budget/meter exhaustion while Stage 1 was Unresolved, report BudgetExhausted honestly!
        if (stage2Exhausted && finalRes.Outcome == VesselPlanOutcome.Unresolved)
        {
            finalRes = finalRes with
            {
                Cause = VesselPlanCause.BudgetExhausted,
                MinimalityUnproved = true,
                RecordingsUsed = sharedMeter.RecordingsReserved
            };
        }

        // Annotate any certified winner strictly by its observed bound target(s) (works for Material AND Signal bindings!)
        var annotated = new List<(VesselPathCertificate Cert, IReadOnlyList<VesselCollateral> Warnings)>();
        foreach (var cert in finalRes.MinimalClass)
        {
            var pk = VesselPlanner.CanonicalPathKey(cert.Path);
            if (!mergedPathTargets.TryGetValue(pk, out var boundTargets))
                continue;
            var warnings = new List<VesselCollateral>();
            foreach (var target in boundTargets)
            {
                if (mergedWarnings.TryGetValue(target, out var cols))
                    warnings.AddRange(cols);
            }
            if (warnings.Count > 0)
                annotated.Add((cert, warnings));
        }

        var report = new VesselNounReport(
            allPruned, finalWithheld, allWrittenBack, allSurprises, harnessProbes, sharedMeter.RecordingsReserved);

        var minUnproved = finalRes.MinimalityUnproved || finalWithheld > 0 || stage2Exhausted;
        var minConditional = allPruned.Count > 0;

        return new VesselNounPlanResult(finalRes, report, minUnproved, minConditional, annotated);
    }
}
