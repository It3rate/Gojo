# Meaning Without Labels: Composing Small Machines Into Objects, Expectations, and Events

*A conceptual review of the `VESSEL-3` Layer-2 Milestone (Stages 0–3) — what we built, what we tested, how blind trials kept us honest, and what we concluded.*

---

## 1. The Big Idea: Why Build Concepts Out of Small Machines?

Most software represents everyday concepts with **labels and lookup tables**. A bucket is a record tagged `type: "bucket"`. A broken bucket gets a boolean flag `isBroken: true`. Sitting on a box either fails a type check (`Box is not a Chair`) or forces someone to invent a bloated class hierarchy of "sittable containers." A delivery is a status string that flips from `"in_transit"` to `"delivered"`.

That works fine for databases, until you try to reason about the real world—where:
- **The exact same physical leak** makes a bucket *broken* and a colander *working properly*;
- **Sitting on a cardboard box** does not turn the box into a chair—and whether the box survives or collapses depends on how sturdy it is, not on what word you call it;
- **A parcel sitting on a doorstep** is not the same thing as a parcel that was *delivered* (someone could have left it there before the courier ever arrived, or someone else could have picked it up after delivery);
- **Two completely different hidden mechanisms** (a last straw pushing a shelf past its breaking point, a spark opening a latch, or a fuse burning down) can produce the exact same visible collapse—until you poke them with the right test.

This project explores a different hypothesis: **what if concepts are not tags at all, but tiny connected physical-style machines whose structure *is* their meaning?**

A central insight that drove this entire milestone came from looking closely at nouns and verbs together:

> **An object is a quiet machine with exposed handles; an event is that same machine waking up.**

A box sitting quietly on the floor is not defined merely by being rectangular or cardboard (a cardboard block is not a box; a plastic crate *is* a box). A box is defined by its **intended potential flows**—putting things inside, holding them, carrying them, taking them out—together with physical expectations like how much weight its walls can support. When nothing is entering or leaving, the box is simply *quiescent*. The moment you drop an item in, or sit on the lid, the same structure wakes up and reacts.

To test whether this idea actually holds water—rather than just sounding nice in prose—we ran a four-stage engineering and experimental milestone over a small formal encoding called **`VESSEL-3`**, using three independent AI systems (**Codex**, **Claude**, and **Antigravity**) in an adversarial build, cross-review, and **blind-test** loop.

---

## 2. How the Underlying Encoding Works (Conceptual Picture)

You do not need to read code or syntax to understand how `VESSEL-3` works. Think of it like a miniature plumbing-and-gauge workbench made of just five ingredients:

1. **Cells (holders of whole counts):** Imagine jars or bins that hold a whole number of units (`0, 1, 2, 3, ...`) up to a fixed capacity—or an open "outside world" reservoir that never fills up. There are **no floating-point decimals** and no math libraries anywhere in the engine; everything is discrete whole counts.
2. **Pipes (directed pathways with valves and spares):** A pipe connects two cells and tries to move units each clock tick.
   - A pipe can be **gated** by a condition (*"only open while signal X is positive"*).
   - A pipe can be a **dormant spare** (*"stays closed until condition Y triggers it, then latches open permanently"*—useful for modeling a wall rupturing, a relief valve popping, or switching to a backup route).
   - If a pipe pushes against a cell that is already full, nothing silently disappears: the pipe records **backpressure** (a visible refused offer).
3. **Gauges and Goals (qualitative readings):** Instead of staring at raw numbers, gauges compare a cell or pipe against a mark and report a tiny qualitative direction:
   - *below the mark*, *at the mark (approaching from below or above)*, or *above the mark*—plus an explicit *unknown* when a reading cannot be determined.
   - A **passive goal** watches a gauge and reports whether it is *met*, *too low (must rise)*, or *too high (must fall)*—without ever reaching in to push or take material itself.
4. **Ports and Seams (thin connections between machines):** Two separate machines cannot reach into each other's insides. They can only connect across explicit exposed **ports**, in two strictly different ways:
   - **Material seam (a shared cell):** Conserved stuff moves across it. One hard physical law applies: **only one outside machine may take from a given exported cell.** If two machines try to take from the same cell at once, the connection is refused (or flagged as a contested clash)—just as two people cannot both walk away with the same single parcel.
   - **Word seam (a read-only signal):** Pure information crosses it. Any number of listeners can read a published gauge without consuming anything.
5. **Zero English Labels Inside the Engine:** Every machine runs purely on positions, connections, counts, and qualitative signs. Words like `"bucket"`, `"colander"`, `"delivery"`, or `"fragile"` **never exist inside the runtime**. To guarantee we never cheated by smuggling meaning into text labels, every stage of this project was tested with a **Name-Stripping Test**: replace every human-readable label with random gibberish tokens and verify that every single machine verdict, timestamp, and trace stays **byte-for-byte identical**.

---

## 3. How We Tested It: Four Stages + Four Blind Challenges

To keep ourselves honest, we did not just write code and check our own examples. Across all four stages (Stage 0 through Stage 3), we ran a strict three-part discipline:

1. **Three independent implementations:** Codex, Claude, and Antigravity each built the stage independently in isolated workspaces.
2. **Adversarial code cross-inspection:** All three models read each other's code, hunted for subtle edge-case bugs, voted on the cleanest backbone, and cherry-picked the best ideas from the other two.
3. **Blind challenges (zero hints, zero comments):** At the end of every stage, each model invented brand-new, label-free `VESSEL-3` puzzles—with deliberately engineered traps—and handed only the raw unlabeled encodings to the other two models to diagnose cold. If a blind test exposed a flaw we did not understand, our rule was to **stop and rethink the architecture**.

Below is what each stage tested, told through the concrete real-world cases we built and verified.

---

## 4. Stage 0: Making "Delivery" Honest (Occurrence vs. Custody)

Before building big multi-object scenes, we picked one everyday action—**delivering a parcel**—and tried to break every naive way of recognizing it.

### The Real-World Traps We Tested
1. **Left on the doorstep vs. Accepted by the recipient:** Imagine a courier puts a parcel on the porch, but nobody opens the door to take it in. Looking only at the porch shows "parcel arrived," yet the delivery was never accepted. Our model separates **arrival** from **accepted handoff**: withholding the acceptance signal produces an identical arrival trace while clearly diverging on the acceptance witness.
2. **Already sitting there vs. Actually delivered:** Suppose the recipient already had a box in their hallway before the courier ever left the depot. A naive rule that checks *"does the recipient currently hold 1 parcel?"* gets fooled immediately. By anchoring every action on **two separate lanes**—an **occurrence odometer** (did a parcel actually cross the handoff threshold?) and a **custody gauge** (does the recipient currently hold it?)—a prefilled recipient is flagged as a forbidden *"custody without delivery"* state rather than a completed delivery.
3. **Delivered, then taken away:** Suppose the courier genuinely hands over the parcel at 2:00 PM, and at 3:00 PM the recipient puts it in a closet. Did the delivery *un-happen*? Of course not. In our two-lane check, **custody drops back to zero at 3:00 PM while historical occurrence remains true forever**.
4. **Local vs. Multi-Step (Seamed) Delivery:** A single-person handoff and a courier-to-recipient seam handoff look identical if you ignore clock ticks (*"the parcel went from sender to recipient"*), yet cleanly diverge the moment you ask about **timing** (the extra handoff takes an extra beat).
5. **Two takers grabbing the same parcel:** If a second machine tries to claim the same parcel slot, the system refuses the connection *as structured evidence* without crashing or corrupting either side.
6. **Four distinct kinds of "I don't know":** We enforced a strict rule that four different kinds of missing information never get blurred into one vague error: (i) an *unmentioned* detail, (ii) an *open formal slot* waiting to be plugged in, (iii) a *refused* illegal move, and (iv) a *runtime unknown* (such as a gauge reading an unconnected line).

### Stage 0 Blind Challenge Result
Each model invented 3 fresh, label-free delivery variants (9 puzzles, 18 cold peer diagnoses):
- **Score: 17 / 18 exact cold hits, 18 / 18 (100%) physically faithful.** Every decoy—prefilled shelves, withheld permissions, post-delivery removals, and contested takers—was caught without a single English hint.

---

## 5. Stage 1: Stitching Machines Together (And When Guarantees Break)

Once a single delivery worked cleanly, we tested **composition**: plugging a completed `DELIVER` machine into a downstream `STORE` machine (*"receive a parcel, then put it into storage"*), inspecting one scene from multiple viewpoints, and attaching observers.

### Real-World Questions We Tested
1. **Changing your viewpoint shouldn't change the world:** Looking at a delivery from the sender's perspective vs. the recipient's perspective (`VIEW`) is purely an observational window over one unchanged run—it never rewires or alters the underlying machine.
2. **Happened-after vs. Caused-by (`Descriptive` vs. `Prescribed` chaining):** Suppose the mail truck arrives at 2:00 PM, and your automatic porch light turns on at 2:01 PM because it's on a daily wall timer. Chronologically, the light turned on right after the truck arrived—even at the exact same minute a motion-sensor light would! How do you tell a **coincidence** apart from a **causal chain**?
   - We built both operators explicitly and proved a clean experimental separator: suppress *only* the delivery's completion signal while letting the parcel still arrive. A genuine causally chained storage unit waits forever; a timer-driven unit still fires right on schedule.
3. **Does adding a harmless "read-only messenger" preserve timing guarantees? (Answer: NO!)**
   - It is tempting to assume that putting a strictly read-only messenger ("relay") between two machines is always safe because it doesn't touch or steal any material.
   - We tested this empirically—and **falsified it**. A messenger adds one beat of delay. For a leisurely `deliver → store` handoff, one extra beat does no harm. For a **narrow-window consumer** (like catching a train door that is only open for one second), a 1-tick read-only relay makes you miss the train completely!
   - Even better, in the Stage 1 Blind Challenge, Claude invented the mirror twist: a consumer whose door opens *one beat later* actually **needs** the 1-tick relay to arrive on time, and bypassing the relay makes it miss!
   - **Conclusion:** Guarantees belong to the **whole assembled composite**, never blindly inherited from isolated parts. Every newly composed assembly must be re-checked.
4. **Honest disassembly (`Reopen`):** If you take apart a running assembly back into its sub-parts, you cannot pretend nothing was lost if stock had already moved across a seam or a live peer disappeared. Our `Reopen` operation explicitly reports every structural and live-state loss and quarantines severed connections so they can never accidentally point at the wrong local cell.

### Stage 1 Blind Challenge Result & Key Discovery
6 brand-new multi-machine puzzles (12 cold peer diagnoses):
- **Score: 12 / 12 exact cold hits (100%).**
- **Crucial architectural discovery:** One blind puzzle (`B1`) featured an "observer" that had **zero pipes** touching the parcel cell—so it passed the *"does not steal material"* check—yet it published a *"parcel is present!"* signal that secretly drove the downstream storage machine!
- That taught us a vital law for Stage 2: **not stealing material is NOT the same thing as being a passive observer.** A truly passive observer must be *both* materially non-taking **and** causally unread by the rest of the scene.

---

## 6. Stage 2: Nouns, Defaults, Broken Objects, and Creative Reuse

Stage 2 tackled the heart of the conceptual question: **how can the same physical machinery represent what an object is *for*, recognize when it is *broken*, and allow *contextual reuse* without throwing away what the object originally is?**

### The Key Idea: Passive Expectation Machines
Instead of adding a hard-coded ontology (`enum ArtifactType { Bucket, Colander, Chair }`), we represented **intended utility** as **ordinary, strictly passive `VESSEL-3` observer machines** attached beside a live body.
- Because an expectation is attached with **two-part passivity** (zero pipes touching the body's material + zero signals read back by the body), attaching or removing an expectation is guaranteed to leave the physical world tick-for-tick **identical**.
- What an expectation judges lives completely inside `VESSEL-3` physics: a retention watcher checks that water stays in; a drainage-course watcher checks that water empties by a deadline and stays empty; a support watcher compares applied weight directly against the body's own strength cell.

### The Flagship Real-World Tests

#### 1. Intact Bucket vs. Broken Bucket vs. Colander (Same Leak, Opposite Meaning)
Imagine a metal vessel with a hole in the bottom, losing water steadily until it is empty.
- **Intact Bucket:** Solid body + *retention expectation* → **Conforming**.
- **Broken Bucket:** Leaky body + *retention expectation* + build history (*"built as an intact bucket, then acquired a hole"*) → **Deviating** at tick 1. It is still a bucket—just a defective one failing its intended job.
- **Colander:** **The exact same byte-for-byte leaky body** + *drainage-course expectation* + colander build history → **Conforming** (emptied cleanly by the deadline!).
- **The Clogged-Drain Symmetry Test:** Plugging the hole flips *both* verdicts symmetrically: the broken bucket now conforms (repaired!), while the clogged colander now **deviates** at the deadline because it failed to drain.
- **Build History (`Provenance`) Without Labels:** Replaying the build steps shows that the broken bucket passed through a complete intact-bucket state before gaining its hole, whereas the colander did not—yet **no runtime verdict ever reads the English words `"bucket"` or `"colander"`**.

#### 2. Sitting on a Cardboard Box (Contextual Reuse Without Reclassification)
Suppose you have two closed cardboard boxes on the floor: one **sturdy** (heavy corrugated walls) and one **flimsy** (thin cardboard).
- **While nobody is sitting on them (dormant):** Both boxes look completely identical from the outside, and both carry the same *box containment expectation* (holding their contents).
- **Now someone sits on each box (`SIT-ON` load probe):**
  - **Sturdy Box:** The applied load stays within the box's structural strength. Sitting succeeds (**Conforming**), the walls do not collapse, and the box's original containment expectation stays intact. You are using a box as a seat—and it is **still a box**.
  - **Flimsy Box:** The applied load exceeds the box's structural strength. Support **deviates**, a permanent rupture spare fires (collapsing the box), and the box's own attached retention watcher reports that its contents were lost. Crucially, the box was never reclassified into a `"broken_chair"`—its original box expectation stayed attached and passive the entire time.

#### 3. Two Stretch Tests: Box of Fragile Eggs & Seasonal Leaf
- **Box of Fragile Eggs (Cross-Facet Fragility):** Sitting on a sturdy box containing fragile eggs leaves the *outer box* completely conforming (walls intact, outer support within strength), while a distinct *interior fragility threshold* ruptures the eggs inside. Passing an outer check does not guarantee inner safety!
- **Seasonal Leaf (Natural Expectations Without Human "Utility"):** Leaves on a tree don't exist *for* humans to use, yet we still have natural expectations about them. Watching a leaf coupled to a seasonal cycle: dropping during the winter window reads **Conforming** (on course), while being torn off prematurely in summer reads **Deviating**.

#### 4. Behavioral Subtyping (`REFINE`)
We also implemented `REFINE`: checking whether a candidate replacement (say, a reinforced bucket or a relayed courier) still satisfies a parent's contract across a declared test suite—returning the **exact first failing test and tick** when a leak or withheld handoff breaks the promise, and returning **Unresolved** (never falsely passing!) whenever a test is refused or missing a role.

### Stage 2 Blind Challenge Result
6 brand-new expectation puzzles (12 cold peer diagnoses), loaded with nasty real-world traps:
- A vessel that empties briefly, then **refills itself** (testing *"reached empty and stayed empty"* vs. a naive *"was empty once"* latch, and a vessel that refills and drains again by the final tick to fool end-state-only checks);
- A **self-fulfilling "expectation"** that secretly acts as a thermostat—pumping water out of a hidden backup tank whenever the main tank dips, masking the leak while silently draining the reserve;
- A **two-hop delayed feedback controller** disguised as a passive observer (causing a 1-tick overshoot!);
- A sneaky refiller pouring water *into* a draining vessel to make a drainage expectation relapse;
- A fragile-egg box where a supposedly passive interior sensor secretly triggers a seat-dump valve (too late to save the eggs!).
- **Score: 12 / 12 exact cold hits (100%).** Every single relapse, hidden reserve cost, sneaky refiller, and direct or two-hop feedback controller was caught cold.

---

## 7. Stage 3: Poking Lookalikes Apart & Knowing When to Zoom In

In the real world, you rarely get to X-ray every object immediately. Often, two very different mechanisms look **identical** until something goes wrong or you poke them with a targeted experiment. And conversely, when a multi-step process goes smoothly, you want to summarize it cleanly (*"the parcel was stored"*) without drowning in low-level ticks—while immediately zooming into the exact broken seam when something stalls.

Stage 3 built and tested two bounded, honest tools for this:

### 1. Bounded Structural Probe Generator (Cheapest Test First, Honest Limits)
Given two or more rival explanations that produce the same baseline outcome, our probe generator tries a **fixed vocabulary of 16 physical pokes** (emptying a store, setting stock to 1 or just over threshold, cutting a pipe at the start or mid-run, narrowing a pipe, shifting a mark by ±1, waking a spare, unplugging/delaying a signal, **withdrawing a driver mid-run**, or **attaching a second foreign taker** to test ownership)—under **strict hard budgets** (at most **12 cases** and **24 ticks**).

Crucially, it ranks separating tests **cheapest causal test first**:
1. Fewest interventions (0-poke observation beats 1-poke experiment),
2. Fewest lanes you have to watch together (watching 1 gauge beats coordinating 2 gauges simultaneously),
3. Earliest step where the split appears,
4. Untimed order before fine clock-tick timing.

And if a human adds a custom hand-written test, it is **always counted separately** so hand-crafted probes never masquerade as automatic discoveries.

#### Real-World Test A: The Release Triad (*Last Straw* vs. *Spark* vs. *Fuse*)
Three classic ways a full shelf or tank suddenly dumps its entire load:
- **Last Straw:** Adding 1 tiny extra unit pushes the load past its structural limit and collapses the shelf.
- **Spark:** Adding 1 tiny unit to a separate latch opens a valve, dumping the load *without* adding any weight to the shelf itself.
- **Fuse:** A slow burning countdown runs out and opens the valve all by itself—no external trigger needed.

At baseline, all three look **completely identical** on the exterior (*"full store dumps to empty"*—in fact, Last Straw and Spark even dump on the exact same clock tick!). Running the bounded probe generator with **zero hand-crafted probes** automatically separated **all three pairs**:
- *Last Straw vs. Spark* cannot be told apart by watching the clock; the generator found the cheapest 1-intervention test—**relieving the store load (`FillZero` / `FillOne`)**, which prevents the Last Straw collapse while Spark's latch still fires!
- *Spark vs. Fuse* and *Last Straw vs. Fuse* split cheaply on timing with zero interventions, and also have 1-intervention untimed splits (blocking the external trigger stops Spark/Last Straw while the Fuse still burns down).

#### Real-World Test B: Goal Pursuit — Obstacle, Revision, Blocked Failure, and Abandonment
Suppose an agent is trying to deliver supplies along a main road, with an emergency bypass route available:
- **Clean run:** Arrives smoothly; the unused bypass stays eclipsed out of the summary.
- **Obstacle + Revision:** We cut the main road mid-journey. Backpressure builds, waking the bypass route; the supplies arrive late, and the mid-episode disruption automatically **reopens the obstacle sub-episode** in the explanation.
- **Blocked Failure vs. Abandonment:** Both fail to reach the destination! How do you tell *"tried and got stuck behind a wall"* apart from *"stopped trying and walked away"*?
  - In **blocked failure** (both roads cut), the driver keeps pushing against the wall, leaving **persistent backpressure** (`b > 0`).
  - In **abandonment** (driver withdrawn mid-run), backpressure is **zero**. Both miss the goal, yet the physical witness separates them cleanly.

### 2. Selective Segmentation: Summarizing Clean Runs & Surfacing Unexplained Residuals
When a composed `deliver → store` scene completes cleanly and you only ask *"did it finish?"*, our segmenter **eclipses** the internal transit steps—returning one clean outer summary with zero clutter.

The moment any of **six honest zoom triggers** fires, it automatically **reopens the exact seam** where the issue lives:
1. An undecided coarse reading (missing/open/unknown signal),
2. A **marginal fit** (a tiny nudge flips the verdict, or a deadline was barely met on the final tick),
3. **Contention or refusal** (two takers fighting over one cell, or a backpressured block),
4. A **mid-episode perturbation** (something intervened before completion),
5. A **timing or quantity question** (you specifically asked *when* or *how much*, or asked about an inner lane),
6. **Competing bindings disagreeing** (two rival interpretations of the same run contradict each other).

And critically: **nothing active gets swept under the rug.** If a completely unrelated side machine is running in the background while your `deliver → store` completes cleanly, the segmenter emits an explicit **Unexplained Residual** naming the exact uncovered cells/pipes and the exact ticks they changed on!

### 3. Honest "Unresolved" Degenerate Pairs
What if two machines genuinely differ on the inside, yet no exterior test within budget can tell them apart? We deliberately included unsplit pairs (e.g., an unreachable dormant spare or a causally disconnected internal loop) and verified that the engine **honestly reports `"not split within budget"`** rather than hallucinating a difference.

### Stage 3 Blind Paired Trials — And How They Caught Two Real Bugs!
In our final blind trial, the three models authored **6 coarse-degenerate pairs** (3 genuinely separable, 3 deliberately unresolved on exterior tests — without telling peers which was which!):
- **Score: 12 / 12 exact cold hits (100%), zero fabricated splits on the 3 unresolved pairs.**
- **Best of all, the blind trials caught two real subtle precision flaws in our own merged `VesselSegment` code:**
  1. In Claude's `Q2` pair, a completely disconnected oscillating loop sat *inside the same machine* as a clean drain. Because our segmenter was crediting the *whole machine* whenever a cover watched two of its lanes, it accidentally swallowed the hidden intra-machine oscillator! **Fix:** Lane-only covers now credit *only* the cells and pipes they actually observe, immediately surfacing the hidden oscillator as an unexplained residual.
  2. In Claude's `Q1` pair (blocked barrier with backpressure vs. empty absent driver with zero pressure), a missed deadline on an expectation cover was triggering `ContentionOrRefusal` even when backpressure was zero. **Fix:** `DeadlineMissed` now fires `ContentionOrRefusal` *only* when physical backpressure or a contested seam is actually present.

Both bugs were fixed immediately and locked down with regression tests—demonstrating the exact value of adversarial blind testing.

---

## 8. Overall Empirical Scorecard (Stages 0–3)

| Metric | Result |
|---|---|
| Automated test suite (`Gojo.slnx`) | **475 / 475** passing in `Gojo.EncodingC`, **0 failures** across the whole solution |
| Compiler & numerical discipline | **0 warnings** in `Vessel/`, **0 floating-point numbers**, **0 `System.Math`** |
| Grammar stability | **0 changes** to `VESSEL-3` language syntax or execution engine |
| Name-Stripping invariance | **100% byte-identical** JSON outputs across randomized labels at every stage |
| Cross-AI Blind Challenges (4 rounds) | **53 / 54 exact cold hits (98.1%)**, **54 / 54 (100%) physically faithful**, **0 false splits** on unresolved pairs |

---

## 9. What We Concluded (Key Decisions & What We Said "No" To)

After completing all four stages and cross-checking all three AI models' assessments, every single exit criterion passed—and the evidence pointed to four remarkably clear, disciplined conclusions:

### 1. Do We Need a Brand-New `VESSEL-4` Nested Text Language? — **NO (Unanimous 3–0)**
Every multi-level composition, passive expectation, reuse scenario, and segmented scene compiled cleanly into **flat `VESSEL-3`** paired with a lightweight structural witness tracking which sub-part lives where. Adding nested text grammar now would add parser complexity with zero demonstrated gain in expressibility. If hand-authoring big scenes gets tedious later, a thin optional builder convenience is enough—no new runtime language needed.

### 2. Should We "Crystallize" Composites and Forget How They Were Built? — **NO for Automatic Forgetting**
Across Stages 1–3, guarantees repeatedly proved to be properties of the **whole connected scene**, not isolated parts:
- A harmless read-only messenger breaks a narrow timing window (Stage 1);
- A zero-pipe "observer" turns into a controller the moment anything reads it back (Stage 2);
- A dormant relief valve looks identical to a passive sensor until overload or a rival taker challenges it (Stage 3).

Throwing away construction witnesses to freeze a "black-box unit" too early would blind us to all of those catches. Keep construction witnesses intact and re-verify composites explicitly.

### 3. Do We Need Heavy Substrate Extensions (3D Geometry, Typed Stock, Mobile Containers) Yet? — **NO as a Package (Unanimous 3–0)**
Simple whole counts, pipes, spares, body-relative comparisons, and one-taker seams handled every single scenario in this milestone cleanly—without hitting an expressibility wall. We are completely honest about what is *not* modeled yet (carrying a bucket *along with* the water inside it, mixing heterogeneous items inside one capacity, true 3D contact/gravity, persistent individual parcel IDs, and social concepts like promises or theft). Rather than guessing and over-building a giant physics engine up front, we defer substrate extensions until a specific blind test fails *because* of a missing physical capability (with **mobile containment**—moving a holder together with its contents—as the first natural candidate when needed).

### 4. What Is Ready to Graduate Into Shared Core? — **Staged, Conformance-Tested Promotion (Unanimous 3–0)**
- **Ready to graduate into `Gojo.Encoding/Core`:** The hardened `VESSEL-3` engine plus the domain-independent Stage 0–2 composition, projection, phase, passive expectation, provenance, and refinement core—accompanied by standalone conformance tests and clear provenance documentation.
- **Stay in the experimental sandbox (`Gojo.EncodingC/Vessel`) for now:** The heuristic probe generator (`VesselProbeGen`), the selective segmenter (`VesselSegment`), and all example scenes/fixtures (buckets, colanders, boxes, eggs, leaves, release triads) plus the blind-trial harnesses.

---

## 10. Bottom Line for Reviewers

We set out to test whether higher-level concepts—**deliveries, nouns with intended uses, broken vs. functional artifacts, contextual reuse, hidden causes, and selective zooming**—could be expressed cleanly as **connected small machines with zero English tags inside the engine**.

The answer from four stages and 54 blind cross-model diagnoses is a resounding **yes**—and just as importantly, the experiments showed us *exactly where the boundaries are*:
- Structure alone (without labels) cleanly separates *arrival* from *delivery*, *coincidence* from *causation*, *broken bucket* from *colander*, *sturdy* from *flimsy* box under sitting, *blocked failure* from *abandonment*, and *passive expectation* from *hidden feedback controller*.
- Equally important, the framework stays **epistemically honest**: when two different interiors are indistinguishable from the outside within budget, it says *"not split within budget"* instead of guessing—and when unexpected background motion occurs outside what a summary explains, it hands back an explicit residual instead of pretending everything was accounted for.
