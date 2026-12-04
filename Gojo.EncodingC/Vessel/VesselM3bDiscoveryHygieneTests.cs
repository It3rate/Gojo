using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite L (Core V4): BodyKey alpha-renaming &amp; joint binding transport (L1),
/// reverse discipline discovery on K=1 and K=2 held-out bodies via sole-judge <see cref="VesselCertify.Path"/> (L2),
/// and Core V4 assembly isolation / zero-shadow-namespace verification (L3).</summary>
public sealed class VesselM3bDiscoveryHygieneTests
{
    [Fact]
    public void L1_VesselBodyKey_AlphaRenaming_Order_Discipline_GoalTransport_And_CapHit()
    {
        var a = VesselParser.Parse("T 2\nM #2\nC 4 F [10#0,20#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var b = VesselParser.Parse("T 2\nM #2\nC 4 F [7#0,3#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var ka = VesselBodyKey.Compute(a);
        var kb = VesselBodyKey.Compute(b);
        Assert.False(ka.Unique);
        Assert.Equal(ka.Structure, kb.Structure);
        Assert.Equal(ka.State, kb.State);

        var anon = VesselParser.Parse("T 2\nM #2\nC 4 F [0#0,20#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var kAnon = VesselBodyKey.Compute(anon);
        Assert.Equal(ka.Structure, kAnon.Structure);
        Assert.NotEqual(ka.State, kAnon.State);

        var lifo = VesselParser.Parse("T 2\nM #2\nC 4 L [10#0,20#1]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var bag = VesselParser.Parse("T 2\nM #2\nC 4 1,1\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var kLifo = VesselBodyKey.Compute(lifo);
        var kBag = VesselBodyKey.Compute(bag);
        Assert.NotEqual(ka.Structure, kLifo.Structure);
        Assert.NotEqual(ka.Structure, kBag.Structure);
        Assert.NotEqual(kLifo.Structure, kBag.Structure);

        var reversed = VesselParser.Parse("T 2\nM #2\nC 4 F [20#1,10#0]\nC 4 F []\nP 0-1 1 #0\n").Machines[0];
        var kRev = VesselBodyKey.Compute(reversed);
        Assert.Equal(ka.Structure, kRev.Structure);
        Assert.NotEqual(ka.State, kRev.State);

        var bindA = VesselBodyKey.ComputeWithBindings(a, [10]);
        var bindBMatch = VesselBodyKey.ComputeWithBindings(b, [7]);
        var bindBMismatch = VesselBodyKey.ComputeWithBindings(b, [3]);
        Assert.Equal(bindA.Key.State, bindBMatch.Key.State);
        Assert.Equal([1], bindA.CanonicalGoalParcelIds);
        Assert.Equal([1], bindBMatch.CanonicalGoalParcelIds);
        Assert.Equal([2], bindBMismatch.CanonicalGoalParcelIds);
        Assert.NotEqual(bindA.Key.State, bindBMismatch.Key.State);

        var bigSym = VesselParser.Parse("""
            T 2
            M
            C 4 F []
            C 4 F []
            C 4 F []
            C 4 F []
            C 4 F []
            """).Machines[0];
        var u1 = VesselBodyKey.Compute(bigSym, maxPermutations: 10);
        var u2 = VesselBodyKey.Compute(bigSym, maxPermutations: 10);
        Assert.True(u1.Unique);
        Assert.StartsWith("U:", u1.Structure);
        Assert.StartsWith("U:", u1.State);
        Assert.NotEqual(u1.Structure, u2.Structure);
        Assert.NotEqual(u1.State, u2.State);
    }

    [Fact]
    public void L2_VesselRoleInduction_InducesDisciplinesOnK1AndK2_HeldOutBodies()
    {
        var k1Fifo1 = VesselParser.Parse("T 4\nM\nC 4 F []\nO c0\n").Machines[0];
        var k1Fifo2 = VesselParser.Parse("T 4\nM\nC 4 F []\nC 4 F []\nP 0-1 1\nO c0 c1\n").Machines[0];
        var k1Lifo1 = VesselParser.Parse("T 4\nM\nC 4 L []\nO c0\n").Machines[0];
        var k1Lifo2 = VesselParser.Parse("T 4\nM\nC 4 F []\nC 4 L []\nP 0-1 1\nO c0 c1\n").Machines[0];
        var k1Bag1 = VesselParser.Parse("T 4\nM\nC 4 0\nO c0\n").Machines[0];
        var k1Bag2 = VesselParser.Parse("T 4\nM\nC 4 F []\nC 4 0\nP 0-1 1\nO c0 c1\n").Machines[0];

        var fifoContract = VesselRoleInduction.InduceDiscipline(
        [
            new VesselAtomTrial(k1Fifo1, [0], Positive: true),
            new VesselAtomTrial(k1Lifo1, [0], Positive: false),
            new VesselAtomTrial(k1Bag1, [0], Positive: false)
        ]);
        Assert.True(fifoContract.Consistent);
        Assert.Contains(new OrderPreservingAtom(0, 0), fifoContract.Required);
        Assert.Contains(new OrderReversingAtom(0, 0), fifoContract.Forbidden);
        Assert.Contains(new IdentityErasingAtom(0, 0), fifoContract.Forbidden);

        var lifo2Contract = VesselRoleInduction.InduceDiscipline(
        [
            new VesselAtomTrial(k1Lifo2, [0, 1], Positive: true),
            new VesselAtomTrial(k1Fifo2, [0, 1], Positive: false),
            new VesselAtomTrial(k1Bag2, [0, 1], Positive: false)
        ]);
        Assert.True(lifo2Contract.Consistent);
        Assert.Contains(new OrderReversingAtom(0, 1), lifo2Contract.Required);

        var heldOutFifo = VesselParser.Parse("T 4\nM\nC 4 F []\nC 4 F []\nC 4 F []\nP 0-1 1\nP 1-2 1\nO c0 c2\n").Machines[0];
        var heldOutLifo = VesselParser.Parse("T 4\nM\nC 4 F []\nC 4 F []\nC 4 L []\nP 0-1 1\nP 1-2 1\nO c0 c2\n").Machines[0];
        var heldOutBag = VesselParser.Parse("T 4\nM\nC 4 F []\nC 4 0\nC 4 F []\nP 0-1 1\nP 1-2 1\nO c0 c2\n").Machines[0];

        Assert.True(lifo2Contract.Matches(VesselRoleInduction.ExtractDisciplineAtoms(heldOutLifo, [0, 1])));
        Assert.False(lifo2Contract.Matches(VesselRoleInduction.ExtractDisciplineAtoms(heldOutFifo, [0, 1])));
        Assert.False(lifo2Contract.Matches(VesselRoleInduction.ExtractDisciplineAtoms(heldOutBag, [0, 1])));
        Assert.Contains(new IdentityErasingAtom(0, 1), VesselRoleInduction.ExtractDisciplineAtoms(heldOutBag, [0, 1]));

        var k2OrderedSelective = VesselParser.Parse("""
            T 6
            M #2
            C 4 F []
            C 4 F []
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];

        var k2BagSelective = VesselParser.Parse("""
            T 6
            M #2
            C 4 0,0
            C 4 F []
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];

        var hbContract = VesselRoleInduction.InduceDiscipline(
        [
            new VesselAtomTrial(k2OrderedSelective, [0, 1], Positive: true),
            new VesselAtomTrial(k2BagSelective, [0, 1], Positive: false)
        ]);
        Assert.True(hbContract.Consistent);
        Assert.Contains(new HeadBlockingAtom(0, 1, PassKind: 0, BlockKind: 1), hbContract.Required);
        Assert.Contains(new OrderPreservingAtom(0, 1), hbContract.Required);
        Assert.Contains(new IdentityErasingAtom(0, 1), hbContract.Forbidden);

        var k2LifoSelective = VesselParser.Parse("""
            T 6
            M #2
            C 4 L []
            C 4 L []
            P 0-1 1 #0
            O c0 c1
            """).Machines[0];
        var lifoAtoms = VesselRoleInduction.ExtractDisciplineAtoms(k2LifoSelective, [0, 1]);
        Assert.Contains(new HeadBlockingAtom(0, 1, PassKind: 0, BlockKind: 1), lifoAtoms);
        Assert.Contains(new OrderReversingAtom(0, 1), lifoAtoms);
        Assert.False(hbContract.Matches(lifoAtoms));
    }

    [Fact]
    public void L3_CoreV4IsSelfContained_AndZeroShadowNamespacesRemain()
    {
        var coreAsm = typeof(VesselWorld).Assembly;
        var encCAsm = typeof(VesselCertify).Assembly;

        // Core (Gojo.Encoding) must never reference Gojo.EncodingC
        Assert.DoesNotContain(coreAsm.GetReferencedAssemblies(), a => a.Name == "Gojo.EncodingC");

        // Zero types remain in retired shadow namespaces Gojo.EncodingC.Vessel.Typed or Gojo.EncodingC.Vessel.Identity
        var shadowTypes = encCAsm.GetTypes()
            .Where(t => t.Namespace is "Gojo.EncodingC.Vessel.Typed" or "Gojo.EncodingC.Vessel.Identity")
            .ToList();
        Assert.Empty(shadowTypes);
    }
}
