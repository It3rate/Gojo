using Gojo.Encoding.Core.Vessel;
using Gojo.EncodingC.Vessel.Nouns;
using Gojo.EncodingC.Vessel.Plan;
using Xunit;

namespace Gojo.EncodingC.Vessel;

/// <summary>Suite E (M3a-0): Dual-stitching conformance over untouched Core VESSEL-3.
/// Verifies Buyer &lt;-&gt; Seller perspective swap (both same-root raw WorldRevision and M2 harness role swap),
/// Farmer -&gt; Grocer -&gt; Customer 3-party chain, asymmetric failure controls, Orient non-duality, and CallerUntouched.</summary>
public sealed class VesselM3aDualStitchTests
{
    private static readonly int BitAfter = VesselWords.Bit(VesselWords.After);
    private static readonly int BitBefore = VesselWords.Bit(VesselWords.Before);

    private static VesselLaneRef CellLane(int machine, int cell) =>
        new(machine, new VesselRef(VesselRefKind.Cell, cell));

    private static VesselMachine MakeBuyer(int fundsCap = 3, int fundsInit = 1, int goodsCap = 2, int orient = 1)
    {
        var header = orient < 0 ? "M -" : "M";
        return VesselParser.Parse($"""
            T 2
            {header}
            C {fundsCap} {fundsInit}
            C {goodsCap} 0
            C ?
            P 0-2 1
            O c1
            """).Machines[0];
    }

    private static VesselMachine MakeSeller(int goodsCap = 3, int goodsInit = 1, int tillCap = 2, int orient = 1)
    {
        var header = orient < 0 ? "M -" : "M";
        return VesselParser.Parse($"""
            T 2
            {header}
            C {goodsCap} {goodsInit}
            C {tillCap} 0
            C ?
            P 0-2 1
            O c1
            """).Machines[0];
    }

    // E1: Same-root Buyer <-> Seller focus swap via VesselCertify.Path yields identical raw WorldRevision,
    // identical ordered crossings at t1 (zero at t0/t2), and dual protected/response constraints.
    [Fact]
    public void E1_SameRootBuyerSellerFocusSwap_PreservesRawWorldRevisionAndCrossings()
    {
        var buyer = MakeBuyer();
        var seller = MakeSeller();
        var stitched = VesselStitch.Stitch(
            [buyer, seller],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 2, 1, 0),
                new VesselBinding(1, VesselSlotKind.Proxy, 2, 0, 0)
            ]);
        Assert.True(stitched.Ok);

        var buyerGoal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 1, BitAfter, [1], [1], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                new VesselFlowTerm(0, 0, BitBefore, [1], [0], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                new VesselCountClause(CellLane(0, 1), new VesselTickWindow(2, 2), Min: 1, Max: 1),
                new VesselCountClause(CellLane(0, 0), new VesselTickWindow(2, 2), Min: 0, Max: 0)
            ])
        ]);

        var sellerGoal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 1, BitAfter, [0], [0], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                new VesselFlowTerm(1, 0, BitBefore, [0], [1], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                new VesselCountClause(CellLane(1, 1), new VesselTickWindow(2, 2), Min: 1, Max: 1),
                new VesselCountClause(CellLane(1, 0), new VesselTickWindow(2, 2), Min: 0, Max: 0)
            ])
        ]);

        var report = VesselDualCheck.CheckSameRoot(stitched.Machines, VesselPath.Empty, buyerGoal, sellerGoal);
        Assert.True(report.Dual);
        Assert.True(report.RawRevisionEqual);
        Assert.True(report.TransfersEqual);
        Assert.True(report.CallerUntouched);
        Assert.Equal(2, report.ViewACrossings.Count);
        Assert.All(report.ViewACrossings, c => Assert.Equal(1, c.Tick));
        Assert.Contains(report.ViewACrossings, c => c.SrcOwnerMachine == 0 && c.SrcOwnerCell == 0 && c.DstOwnerMachine == 1 && c.DstOwnerCell == 1 && c.Amount == 1);
        Assert.Contains(report.ViewACrossings, c => c.SrcOwnerMachine == 1 && c.SrcOwnerCell == 0 && c.DstOwnerMachine == 0 && c.DstOwnerCell == 1 && c.Amount == 1);
    }

    // E2: M2 harness role swap (Body=Buyer/Driver=Seller vs Body=Seller/Driver=Buyer) via VesselDualCheck:
    // driven transfers equal, remapped CanonicalRevision equal, and each protected clause on Body equals the dual response clause.
    [Fact]
    public void E2_HarnessBuyerSellerRoleSwap_CertifiesDualClausesAndCanonicalRevision()
    {
        var buyer = MakeBuyer(fundsCap: 3, fundsInit: 1, goodsCap: 2);
        var seller = MakeSeller(goodsCap: 4, goodsInit: 1, tillCap: 5);

        var sliceOnBuyer = new VesselFacetSlice(
            Ports: [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)
            ],
            Drivers: [seller.Clone()],
            PortSlots: [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: true)
            ],
            Response: new VesselPhysicalGoal(2, [
                new VesselGoalCase([], [], [
                    new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                    new VesselCountClause(CellLane(0, 1), new VesselTickWindow(2, 2), Min: 1, Max: 1)
                ])
            ]));

        IReadOnlyList<VesselGoalClause> protectedOnBuyer = [
            new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
            new VesselCountClause(CellLane(0, 1), new VesselTickWindow(2, 2), Min: 1, Max: 1)
        ];

        var sliceOnSeller = new VesselFacetSlice(
            Ports: [
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In),
                new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)
            ],
            Drivers: [buyer.Clone()],
            PortSlots: [
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, DriverPublishes: false),
                new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, DriverPublishes: true)
            ],
            Response: new VesselPhysicalGoal(2, [
                new VesselGoalCase([], [], [
                    new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                    new VesselCountClause(CellLane(0, 1), new VesselTickWindow(2, 2), Min: 1, Max: 1)
                ])
            ]));

        IReadOnlyList<VesselGoalClause> protectedOnSeller = [
            new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
            new VesselCountClause(CellLane(0, 1), new VesselTickWindow(2, 2), Min: 1, Max: 1)
        ];

        var nounBuyer = new VesselNoun(new VesselNounRef(0, 1));
        var nounSeller = new VesselNoun(new VesselNounRef(0, 1));
        var bindBuyer = new VesselFacetBinding(nounBuyer.Body, [0, 2]);
        var bindSeller = new VesselFacetBinding(nounSeller.Body, [0, 2]);

        var report = VesselDualCheck.CheckHarnessDual(
            [buyer], nounBuyer, sliceOnBuyer, bindBuyer, protectedOnBuyer,
            [seller], nounSeller, sliceOnSeller, bindSeller, protectedOnSeller,
            mapAToB: [1, 0]);

        Assert.True(report.Dual);
        Assert.True(report.DrivenTransfersEqual);
        Assert.True(report.CanonicalRevisionEqual);
        Assert.Empty(report.UnmatchedProtected);
        Assert.Empty(report.UnmatchedResponse);
    }

    // E3: Farmer -> Grocer -> Customer 3-party nested chain (t1 Farmer->Grocer, t2 Grocer->Customer;
    // zero second-taker conflicts; exact Reopen witness restoration; canonical revision invariant under reorder).
    [Fact]
    public void E3_ThreePartyFarmerGrocerCustomerChain_PropagatesTwoHopsAndReopensCleanly()
    {
        var farmer = VesselParser.Parse("""
            T 3
            M
            C 2 1
            C ?
            P 0-1 1
            """).Machines[0];

        var grocer = VesselParser.Parse("""
            T 3
            M
            C 2 0
            C ?
            P 0-1 1
            O c0
            """).Machines[0];

        var customer = VesselParser.Parse("""
            T 3
            M
            C 2 0
            O c0
            """).Machines[0];

        var fg = VesselAssemble.Combine(
            [VesselAssembly.Of([farmer]), VesselAssembly.Of([grocer])],
            [new VesselPartBinding(0, 0, VesselSlotKind.Proxy, 1, 1, 0, 0)]);
        Assert.NotNull(fg.Assembly);

        var chain = VesselAssemble.Combine(
            [fg.Assembly, VesselAssembly.Of([customer])],
            [new VesselPartBinding(0, 1, VesselSlotKind.Proxy, 1, 1, 0, 0)]);
        Assert.NotNull(chain.Assembly);

        var goal = new VesselPhysicalGoal(3, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 0, BitAfter, [0], [0], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                new VesselCountClause(CellLane(1, 0), new VesselTickWindow(1, 1), Min: 1, Max: 1),
                new VesselFlowTerm(2, 0, BitAfter, [1], [1], new VesselTickWindow(2, 2), MinAccepted: 1, MaxAccepted: 1),
                new VesselCountClause(CellLane(2, 0), new VesselTickWindow(2, 2), Min: 1, Max: 1),
                new VesselCountClause(CellLane(1, 0), new VesselTickWindow(2, 2), Min: 0, Max: 0)
            ])
        ]);

        var cert = VesselCertify.Path(chain.Assembly.Machines, VesselPath.Empty, goal, chain.Assembly);
        Assert.Equal(VesselGoalVerdict.Reached, cert.Verdict);
        Assert.True(cert.CallerUntouched);

        var revChain = VesselDualCheck.CanonicalRevision(chain.Assembly.Machines, 3);
        var flatReversed = VesselStitch.Stitch(
            [customer, grocer, farmer],
            [
                new VesselBinding(2, VesselSlotKind.Proxy, 1, 1, 0),
                new VesselBinding(1, VesselSlotKind.Proxy, 1, 0, 0)
            ]);
        Assert.True(flatReversed.Ok);
        Assert.Equal(revChain, VesselDualCheck.CanonicalRevision(flatReversed.Machines, 3));

        var reopened = VesselAssemble.Reopen(chain.Assembly);
        Assert.Equal(2, reopened.Parts.Count);
        Assert.Empty(reopened.Losses);
    }

    // E4: Asymmetric controls MUST fail duality honestly:
    // (a) goods receipt capacity 0 => payment settles, goods leg emits B=1, neither view certifies 2-leg agreement;
    // (b) gift with no return leg => VesselDualCheck reports Dual=false with exact unmatched clause indices;
    // (c) contested second taker refused atomically.
    [Fact]
    public void E4_AsymmetricControlsAndContestedStitch_FailDualityHonestly()
    {
        var buyerNoRoom = MakeBuyer(fundsCap: 3, fundsInit: 1, goodsCap: 0);
        var seller = MakeSeller();
        var stitched = VesselStitch.Stitch(
            [buyerNoRoom, seller],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 2, 1, 0),
                new VesselBinding(1, VesselSlotKind.Proxy, 2, 0, 0)
            ]);
        Assert.True(stitched.Ok);

        var twoLegBuyer = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 1, BitAfter, [1], [1], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                new VesselFlowTerm(0, 0, BitBefore, [1], [0], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1)
            ])
        ]);
        var twoLegSeller = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(1, 1, BitAfter, [0], [0], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1),
                new VesselFlowTerm(1, 0, BitBefore, [0], [1], new VesselTickWindow(1, 1), MinAccepted: 1, MaxAccepted: 1)
            ])
        ]);

        var sameRoot = VesselDualCheck.CheckSameRoot(stitched.Machines, VesselPath.Empty, twoLegBuyer, twoLegSeller);
        Assert.False(sameRoot.Dual);
        Assert.False(sameRoot.ViewAReached);
        Assert.False(sameRoot.ViewBReached);
        Assert.True(sameRoot.RawRevisionEqual);
        Assert.True(sameRoot.TransfersEqual);
        Assert.Single(sameRoot.ViewACrossings);
        Assert.Equal(0, sameRoot.ViewACrossings[0].SrcOwnerMachine);
        Assert.Equal(1, sameRoot.ViewACrossings[0].DstOwnerMachine);

        var buyer = MakeBuyer(fundsInit: 1);
        var emptySeller = MakeSeller(goodsInit: 0);
        var sliceOnBuyer = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In), new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)],
            [emptySeller.Clone()],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, false), new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, true)],
            new VesselPhysicalGoal(2, [new VesselGoalCase([], [], [new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), 1, 1)])]));
        var sliceOnSeller = new VesselFacetSlice(
            [new VesselSlicePort(VesselPortKind.Material, VesselPortDir.In), new VesselSlicePort(VesselPortKind.Material, VesselPortDir.Out)],
            [buyer.Clone()],
            [new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 2, false), new VesselSliceDriverEndpoint(0, VesselSlotKind.Proxy, 0, true)],
            new VesselPhysicalGoal(2, [new VesselGoalCase([], [], [new VesselFlowTerm(0, 1, BitAfter, [], [], new VesselTickWindow(1, 1), 1, 1)])]));

        IReadOnlyList<VesselGoalClause> mismatchedProtectedOnBuyer = [
            new VesselCountClause(CellLane(0, 0), new VesselTickWindow(2, 2), Min: 1, Max: 1)
        ];
        var nounB = new VesselNoun(new VesselNounRef(0, 1));
        var nounS = new VesselNoun(new VesselNounRef(0, 1));
        var harnessReport = VesselDualCheck.CheckHarnessDual(
            [buyer], nounB, sliceOnBuyer, new VesselFacetBinding(nounB.Body, [0, 2]), mismatchedProtectedOnBuyer,
            [emptySeller], nounS, sliceOnSeller, new VesselFacetBinding(nounS.Body, [0, 2]), [],
            mapAToB: [1, 0]);
        Assert.False(harnessReport.Dual);
        Assert.Equal([0], harnessReport.UnmatchedProtected);
        Assert.Equal([0], harnessReport.UnmatchedResponse);

        var buyer2 = MakeBuyer();
        var contested = VesselStitch.Stitch(
            [buyer, seller, buyer2],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 2, 1, 0),
                new VesselBinding(2, VesselSlotKind.Proxy, 2, 1, 0)
            ]);
        Assert.False(contested.Ok);
        Assert.NotEmpty(contested.Refusals);
    }

    // E5: Flipping Orient alone mirrors socket word polarity and does NOT flip material transfer direction or ownership.
    [Fact]
    public void E5_OrientFlipMirrorsSocketWord_DoesNotSwapMaterialDirection()
    {
        var senderPlus = VesselParser.Parse("""
            T 2
            M
            C 2 1
            C ?
            P 0-1 1
            L n0 0
            O L0
            """).Machines[0];
        var receiverPlus = VesselParser.Parse("""
            T 2
            M
            C 2 0
            K ?
            O c0
            """).Machines[0];
        var receiverMinus = VesselParser.Parse("""
            T 2
            M -
            C 2 0
            K ?
            O c0
            """).Machines[0];

        var sSame = VesselStitch.Stitch(
            [senderPlus, receiverPlus],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0),
                new VesselBinding(1, VesselSlotKind.Socket, 0, 0, 0)
            ]);
        var sOpposed = VesselStitch.Stitch(
            [senderPlus, receiverMinus],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 1, 1, 0),
                new VesselBinding(1, VesselSlotKind.Socket, 0, 0, 0)
            ]);
        Assert.True(sSame.Ok && sOpposed.Ok);

        var tSame = VesselPressureRead.Record(sSame.Machines, 2);
        var tOpp = VesselPressureRead.Record(sOpposed.Machines, 2);

        Assert.Single(tSame.Transfers);
        Assert.Single(tOpp.Transfers);
        Assert.Equal(tSame.Transfers[0].SrcOwnerMachine, tOpp.Transfers[0].SrcOwnerMachine);
        Assert.Equal(tSame.Transfers[0].DstOwnerMachine, tOpp.Transfers[0].DstOwnerMachine);
        Assert.Equal(tSame.Transfers[0].Amount, tOpp.Transfers[0].Amount);

        var wSame = new VesselWorld(sSame.Machines.Select(m => m.Clone()).ToList());
        wSame.Init();
        var wOpp = new VesselWorld(sOpposed.Machines.Select(m => m.Clone()).ToList());
        wOpp.Init();
        Assert.Equal(VesselWords.Bit(VesselWords.After), wSame.Machines[1].State!.K[0]);
        Assert.Equal(VesselWords.Bit(VesselWords.Before), wOpp.Machines[1].State!.K[0]);
    }

    // E6: Caller machines remain untouched after both same-root and harness dual checks.
    [Fact]
    public void E6_CallerMachinesRemainUntouchedAcrossDualChecks()
    {
        var buyer = MakeBuyer();
        var seller = MakeSeller();
        var beforeBuyer = VesselText.WriteMachine(buyer);
        var beforeSeller = VesselText.WriteMachine(seller);

        var stitched = VesselStitch.Stitch(
            [buyer, seller],
            [
                new VesselBinding(0, VesselSlotKind.Proxy, 2, 1, 0),
                new VesselBinding(1, VesselSlotKind.Proxy, 2, 0, 0)
            ]);
        Assert.True(stitched.Ok);
        var beforeStitched = VesselText.Write(stitched.Machines, 2);

        var goal = new VesselPhysicalGoal(2, [
            new VesselGoalCase([], [], [
                new VesselFlowTerm(0, 1, BitAfter, [1], [1], new VesselTickWindow(1, 1), 1, 1)
            ])
        ]);
        var rep = VesselDualCheck.CheckSameRoot(stitched.Machines, VesselPath.Empty, goal, goal);
        Assert.True(rep.CallerUntouched);
        Assert.Equal(beforeBuyer, VesselText.WriteMachine(buyer));
        Assert.Equal(beforeSeller, VesselText.WriteMachine(seller));
        Assert.Equal(beforeStitched, VesselText.Write(stitched.Machines, 2));
        Assert.Null(buyer.State);
        Assert.Null(seller.State);
    }
}
