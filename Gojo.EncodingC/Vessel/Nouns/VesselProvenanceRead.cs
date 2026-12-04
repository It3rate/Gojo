using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Plan;

namespace Gojo.EncodingC.Vessel.Nouns;

/// <summary>Result of purely structural single-machine provenance verification.</summary>
public sealed record VesselProvenanceReport(
    VesselProvenanceStatus Status,
    int? RefusedOrdinal);

/// <summary>Evaluation of one normative clause on a noun's live body via <see cref="VesselCertify.Path"/>.</summary>
public sealed record VesselNormativeEval(
    int ClauseIndex,
    VesselExpectationVerdict Verdict,
    VesselExpectationCause Cause,
    int? FirstDeviationTick,
    VesselPassivityVerdict? Passivity,
    bool MeterExhausted);

/// <summary>Normative health and diff-attribution report, strictly decoupled from structural provenance.
/// <paramref name="Owed"/> is true ONLY when the noun's own template normative expectation deviates on the live body.</summary>
public sealed record VesselDamageReport(
    VesselProvenanceReport Provenance,
    IReadOnlyList<VesselNormativeEval> NormativeResults,
    bool Owed,
    bool SuffixCausesDeviation,
    IReadOnlyList<int> BlamedDiffSteps,
    bool MeterExhausted);

/// <summary>Single-machine provenance verifier, normative evaluator, and selective diff-step attributor.
/// All execution runs strictly through <see cref="VesselCertify.Path"/> with optional <see cref="IVesselReplayMeter"/>.</summary>
public static class VesselProvenanceRead
{
    /// <summary>Checks whether <c>Origin.Template.Build ++ Origin.Diff</c> reproduces the live single-machine structure.
    /// Missing provenance or multi-machine nouns ALWAYS return <see cref="VesselProvenanceStatus.Unknown"/>.</summary>
    public static VesselProvenanceReport CheckProvenance(
        IReadOnlyList<VesselMachine> sceneMachines,
        VesselNoun noun)
    {
        if (noun.Origin is null || noun.Body.MachineCount != 1
            || noun.Body.FirstMachine < 0 || noun.Body.FirstMachine >= sceneMachines.Count)
        {
            return new VesselProvenanceReport(VesselProvenanceStatus.Unknown, null);
        }

        var machine = sceneMachines[noun.Body.FirstMachine];
        var build = noun.Origin.Template.Build;
        var steps = new List<string>(build.Steps.Count + noun.Origin.Diff.Count);
        steps.AddRange(build.Steps);
        steps.AddRange(noun.Origin.Diff);

        var combined = new VesselDerivation("", steps, build.Orient);
        var ev = VesselExpectation.Provenance(machine, combined);
        return ev.Verdict switch
        {
            VesselProvenanceVerdict.Reproduces => new VesselProvenanceReport(VesselProvenanceStatus.Reproduces, null),
            VesselProvenanceVerdict.Differs => new VesselProvenanceReport(VesselProvenanceStatus.Differs, null),
            _ => new VesselProvenanceReport(VesselProvenanceStatus.Refused, ev.RefusedStep)
        };
    }

    /// <summary>Evaluates every normative clause on <paramref name="noun"/>'s template via <see cref="VesselCertify.Path"/>,
    /// and when a clause deviates under consistent provenance, replays <c>Build</c> without <c>Diff</c> to attribute damage.</summary>
    public static VesselDamageReport Inspect(
        IReadOnlyList<VesselMachine> sceneMachines,
        VesselNoun noun,
        VesselAssembly? assembly = null,
        IVesselReplayMeter? meter = null)
    {
        var prov = CheckProvenance(sceneMachines, noun);
        if (noun.Origin is null || noun.Body.MachineCount != 1
            || noun.Body.FirstMachine < 0 || noun.Body.FirstMachine >= sceneMachines.Count)
        {
            return new VesselDamageReport(prov, [], Owed: false, SuffixCausesDeviation: false, [], MeterExhausted: false);
        }

        var liveMachine = sceneMachines[noun.Body.FirstMachine];
        var expectations = noun.Origin.Template.Expectations;
        var evals = new List<VesselNormativeEval>(expectations.Count);
        var anyExhausted = false;
        var deviatingIndices = new List<int>();

        for (var i = 0; i < expectations.Count; i++)
        {
            var res = EvaluateNormativeClause(liveMachine, expectations[i], i, assembly, meter);
            evals.Add(res);
            if (res.MeterExhausted)
            {
                anyExhausted = true;
                break;
            }
            // A non-passive (Taking/Read/Perturbing/Unresolved) observer cannot blame the body!
            var passivityOk = res.Passivity is null or VesselPassivityVerdict.Passive;
            if (passivityOk && res.Verdict == VesselExpectationVerdict.Deviating)
                deviatingIndices.Add(i);
        }

        var owed = !anyExhausted && prov.Status == VesselProvenanceStatus.Reproduces && deviatingIndices.Count > 0;
        var suffixCauses = false;
        var blamed = new List<int>();

        VesselAssembly? ReplaceMachineInAssembly(VesselMachine replacement)
        {
            if (assembly is null)
                return null;
            var cloned = assembly.Machines.Select(m => m.Clone()).ToList();
            cloned[noun.Body.FirstMachine] = replacement.Clone();
            return new VesselAssembly(cloned, assembly.Witness);
        }

        if (owed && noun.Origin.Diff.Count > 0)
        {
            // Replay Build without Diff to test whether the intact template conforms.
            var baseline = ReplaySingleMachine(noun.Origin.Template.Build.Orient, noun.Origin.Template.Build.Steps);
            if (baseline is not null)
            {
                var baseAsm = ReplaceMachineInAssembly(baseline);
                var allBaselineConforming = true;
                foreach (var idx in deviatingIndices)
                {
                    var baseEval = EvaluateNormativeClause(baseline, expectations[idx], idx, baseAsm, meter);
                    if (baseEval.MeterExhausted)
                    {
                        anyExhausted = true;
                        allBaselineConforming = false;
                        break;
                    }
                    if (baseEval.Verdict != VesselExpectationVerdict.Conforming
                        || baseEval.Passivity is not (null or VesselPassivityVerdict.Passive))
                    {
                        allBaselineConforming = false;
                        break;
                    }
                }

                if (allBaselineConforming)
                {
                    suffixCauses = true;

                    // Selective step attribution: only blame step k if removing step k yields an ADMISSIBLE
                    // replay without shifting later numeric indices (guarding creator edits followed by later steps).
                    for (var k = 0; k < noun.Origin.Diff.Count && !anyExhausted; k++)
                    {
                        if (k < noun.Origin.Diff.Count - 1 && IsIndexShiftingCreator(noun.Origin.Diff[k]))
                            continue;

                        var reducedSteps = new List<string>(noun.Origin.Template.Build.Steps.Count + noun.Origin.Diff.Count - 1);
                        reducedSteps.AddRange(noun.Origin.Template.Build.Steps);
                        for (var j = 0; j < noun.Origin.Diff.Count; j++)
                        {
                            if (j != k)
                                reducedSteps.Add(noun.Origin.Diff[j]);
                        }
                        var selectiveMachine = ReplaySingleMachine(noun.Origin.Template.Build.Orient, reducedSteps);
                        if (selectiveMachine is null)
                            continue;

                        var selAsm = ReplaceMachineInAssembly(selectiveMachine);
                        var fixedAll = true;
                        foreach (var idx in deviatingIndices)
                        {
                            var selEval = EvaluateNormativeClause(selectiveMachine, expectations[idx], idx, selAsm, meter);
                            if (selEval.MeterExhausted)
                            {
                                anyExhausted = true;
                                fixedAll = false;
                                break;
                            }
                            if (selEval.Verdict != VesselExpectationVerdict.Conforming
                                || selEval.Passivity is not (null or VesselPassivityVerdict.Passive))
                            {
                                fixedAll = false;
                                break;
                            }
                        }
                        if (fixedAll)
                            blamed.Add(k);
                    }
                }
            }
        }

        return new VesselDamageReport(prov, evals, owed, suffixCauses, blamed, anyExhausted);
    }

    public static VesselNormativeEval EvaluateNormativeClause(
        VesselMachine machine,
        VesselNormativeClause clause,
        int clauseIndex,
        VesselAssembly? assembly = null,
        IVesselReplayMeter? meter = null)
    {
        var clauses = new List<VesselGoalClause>
        {
            new VesselExpectationGoalClause(clause.Lanes, clause.Contract)
        };
        if (clause.ObserverPartPath is not null)
            clauses.Add(new VesselPassivityGoalClause(clause.ObserverPartPath));

        var goal = new VesselPhysicalGoal(clause.Ticks, [
            new VesselGoalCase(clause.Probe ?? [], [], clauses)
        ]);

        var machines = assembly is not null ? assembly.Machines : [machine];
        var cert = VesselCertify.Path(machines, VesselPath.Empty, goal, assembly, meter);
        if (cert.MeterExhausted)
        {
            return new VesselNormativeEval(
                clauseIndex, VesselExpectationVerdict.Unresolved, VesselExpectationCause.Horizon,
                null, null, MeterExhausted: true);
        }

        var expTerm = cert.Goal.Terms.FirstOrDefault(t => t.ClauseIndex == 0);
        var expEv = expTerm?.ExpectationEvidence;
        VesselPassivityVerdict? passVerdict = null;
        if (clause.ObserverPartPath is not null)
        {
            var passTerm = cert.Goal.Terms.FirstOrDefault(t => t.ClauseIndex == 1);
            passVerdict = passTerm?.PassivityEvidence?.Verdict;
        }

        if (expEv is null)
        {
            return new VesselNormativeEval(
                clauseIndex, VesselExpectationVerdict.Unresolved, VesselExpectationCause.Refusal,
                null, passVerdict, MeterExhausted: false);
        }

        return new VesselNormativeEval(
            clauseIndex, expEv.Verdict, expEv.Cause, expEv.FirstDeviationTick, passVerdict, MeterExhausted: false);
    }

    private static bool IsIndexShiftingCreator(string edit)
    {
        var tokens = edit.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return tokens.Length > 0 && tokens[0] is "cell" or "add" or "spare" or "landmark" or "socket" or "goal" or "join";
    }

    /// <summary>Replays a single-machine edit list from an empty machine with the declared orientation.
    /// Returns null if any edit refuses.</summary>
    public static VesselMachine? ReplaySingleMachine(int orient, IReadOnlyList<string> steps)
    {
        if (orient is not (0 or 1))
            return null;
        var m = new VesselMachine(orient);
        foreach (var step in steps)
        {
            if (!VesselEdits.TryApply(m, step, out _))
                return null;
        }
        return m;
    }
}
