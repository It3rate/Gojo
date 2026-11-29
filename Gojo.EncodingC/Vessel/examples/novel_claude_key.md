# Secret key: Novel 1–10 (withhold from other models)

Every trace and T+1 result below was produced by
`python3 vessel_verify.py novel_10_blind.md [--edit "N:M:EDIT"]`, and each is
pinned in `test_vessel.py` (class `Novel`). `--check` passes on all ten:
renumbering, reorientation, accounting and `Sides.Agree`. `Mk` is the k-th
machine of a specimen, cell i is its i-th `C` line, and `tN` is tick N.

## Novel 1: a Dutch (descending-price) auction

**(a) What it is.** M0 is the auctioneer: a price cell at 9 and a single lot.
M1 and M2 are bidders. Each reads the price through a proxy cell, a reference
read that never takes, and holds a private valuation as a landmark: 6 for M1,
4 for M2. Each bidder publishes its word on a port and exports a "won" cell.
The auctioneer takes into both won cells; it is their one taker.

**(b) Dynamic.**
1. The price drops one a tick while both bidder words are certainly `+`
   (still above their valuations).
2. At t3 the price reaches 6 *from above*, so M1 reads `+0`.
3. The auctioneer sees that word at t4, one tick across the socket. The
   price stops, and the lot moves into M1's won cell.
4. M2 never bids.

The approach edge matters: a price that *starts* at a bidder's value would
read `{-0,+0}` and not certainly `+0`.

**(c) Equivalents and T+1.** Equivalents: a clock auction, a flower auction,
a markdown sale, first-past-the-post on a falling scale.

| Edit | Result |
| --- | --- |
| `1:0:fill 1 5` (start below both valuations) | M1's word is `-` at once; M1 gets the lot at t1 |
| `1:2:mark 0 7` (M2 values it higher) | M2 wins at 7 |
| `1:0:cut 0` (the price never falls) | nobody buys; the lot stays with M0 |

## Novel 2: an escrow (atomic swap) with a timeout refund

**(a) What it is.** M0 is a buyer (5 money, an empty goods cell). M1 is a
seller (1 good, an empty money cell). M2 is the escrow agent. It is the one
taker of all four exported cells, and it holds a money vault and a goods
vault.

Its landmarks:
- `L0`: vault money against the price 3.
- `L1`: vault goods against 1.
- `L2`: the buyer's goods against 1.
- `L3`: the goal's run against 4.

The goal `G L2 0` is "the buyer has the good".

**(b) Dynamic.**
1. The buyer pays in one a tick until the vault holds exactly the price, and
   only while the good is undelivered and the deal has not timed out. The
   seller deposits the good.
2. At t4 both release pipes fire in the same tick, gated on the same
   start-of-tick words: 3 money to the seller and the good to the buyer.
   The swap is atomic. The buyer keeps 2.
3. If the goal stays unmet for more than 4 ticks, the refund pipe returns
   the vault money, and further deposits stop.

**(c) Equivalents and T+1.** Equivalents: a notary, a two-phase commit, a
letter of credit, cash on delivery.

| Edit | Result |
| --- | --- |
| `2:1:fill 0 0` (the seller never delivers) | 3 paid in, timeout at t4, refund at t5: the buyer is whole again |
| `2:0:fill 0 2` (the buyer is short) | the good sits in the vault, the buyer's 2 are refunded, the good is never returned: a flaw a second refund pipe would fix |

A fourth machine trying to take a seller cell would be **refused** by the
one-taker law (shown in `test_second_taker_is_refused_as_data`).

## Novel 3: a mutex (one token) shared by two job queues, with a fairness goal

**(a) What it is.**
- Cell 0 is the lock, holding one token.
- Cells 1 and 2 are the two critical sections.
- Cells 3–6 are A's queue and done tray and B's queue and done tray.

The token leaves the lock only toward a side with jobs (`L2`, `L3`) and comes
straight back. A job moves to done only while its side holds the token
(`L0`, `L1`). `L4 = o0 vs 1` is the lock's option point: two claimants means
`+`. `L5` compares the two done trays, and the goal `G L5 0` is fairness.

**(b) Dynamic.**
1. The lock's out-rotor alternates A, B, A, B. Both sections are never
   occupied at once, by conservation of one token.
2. Each pass completes one job. Fairness reads met, unmet, met …: B is
   always one pass behind.
3. All six jobs are done by t12, and the option point falls to `-`.

**(c) Equivalents and T+1.** Equivalents: a talking stick, a single-track
railway token, a bathroom key, a binary semaphore.

| Edit | Result |
| --- | --- |
| `3:0:cut 2` | B can never acquire: A finishes, B starves, fairness gap 3 |
| `3:0:fill 0 0` | no token: deadlock, nothing moves |
| `3:0:cap 0 2;fill 0 2` | a counting semaphore of 2: both sections occupied at t1, mutual exclusion lost |

## Novel 4: an epidemic (SIR with a three-day infectious period)

**(a) What it is.**
- Cell 0 holds the susceptibles (19 of 20).
- Cells 1–3 are a conveyor of infection days; everyone advances one day per
  tick.
- Cell 4 holds the recovered.

Each occupied infectious day infects one susceptible per tick. The goal wants
susceptibles to stay at or above the band 8–12, "keep half the population
safe".

**(b) Dynamic.**
1. Infections grow 1, 2, 3 per tick as the cohorts fill the days.
2. Susceptibles fall 19 → 13 → 7 → 0 by t8, entering and leaving the band
   (`+0` at t4, `-` at t5). The goal is unmet from t5.
3. By t11 everyone is recovered (20).

**(c) Equivalents and T+1.** Equivalents: a rumour, a forest fire, a
chain-reaction meme, a pyramid scheme.

| Edit | Result |
| --- | --- |
| `4:0:cut 1;cut 2` (quarantine: only day-1 cases transmit) | the outbreak slows to one a tick; 5 susceptibles remain at t14 |

## Novel 5: an odometer (abacus with decimal carries)

**(a) What it is.** The exterior feeds one unit a tick into a units wheel
(capacity 10). `10:1` packet pipes are the carries into the tens and the
hundreds. The landmarks read each wheel against 0. A wheel at 0 *from
above* (`+0`) has just rolled over; at 0 from below it has never turned.

**(b) Dynamic.**
1. The units count 1 … 10. At t11 the wheel carries: 10 units become 1 ten,
   and the units word reads `+0`.
2. The input refused during the carry tick shows as pressure `b = 1`: the
   gear's dead tick.
3. A second carry comes at t22.

**(c) Equivalents and T+1.** Equivalents: a gear train, a tally of tens,
place-value arithmetic, a clock's minute/hour hand.

| Edit | Result |
| --- | --- |
| `5:0:cost 1 5;cap 1 5` | a base-5 counter: tens reach 4 by t24 |
| `5:0:cut 1` | a jammed carry: units stick at 10 and pressure persists |

## Novel 6: a coin-operated turnstile

**(a) What it is.**
- Cell 0 is the queue (3 people).
- Cell 1 is "through".
- Cell 2 is the crowd's coins (only 2).
- Cell 3 is the coin slot (capacity 1).
- Cell 4 is the cashbox.

A coin drops into the slot while someone waits. While the slot is paid, one
person passes and the coin falls to the cashbox in the same tick, both gated
on one word. `L2 = o0 vs 0` is the queue's option point: "unlocked" reads `+`.

**(b) Dynamic.** Pay, pass, pay, pass. The third person has no coin: from
t4 the queue holds 1, the option point reads `+0` (locked), and nothing
moves.

**(c) Equivalents and T+1.** Equivalents: a vending machine, a parking
barrier, a token ride, a toll gate.

| Edit | Result |
| --- | --- |
| `6:0:fill 2 3` | everyone passes |
| `6:0:ungate 1` | a broken lock: people walk through without paying |

## Novel 7: weighing on a balance by adding weights

**(a) What it is.** Cell 0 is the object pan (5). Cell 1 is the weight pan,
and cell 2 the weight box (9). `L0` is the beam, the weight pan against the
object pan, with resolution 1 (the needle's dead zone). The goal wants the
beam level, and the only pipe steps on the goal's error word: the hand that
adds or removes weights two at a time.

**(b) Dynamic.** 0 → 2 → 4. At 4 the beam reads `-0`, "level from the light
side", within the dead zone. The goal is met and the hand stops.

**(c) Equivalents and T+1.** Equivalents: titration, tuning a string by ear,
seesaw balancing, a price negotiation converging.

| Edit | Result |
| --- | --- |
| `7:0:res 0 0` (no dead zone) | hunting: 4, 6, 4, 6 … the step is too coarse for the precision |
| `7:0:res 0 0;width 0 1` | settles exactly at 5 |

## Novel 8: transitive inference from two pairwise judges

**(a) What it is.** M0 has three racers fed by the exterior. A runs 1 a
tick. B runs 2 a tick but stops at 5. C runs 3 a tick. M1 is a judge
watching only A against B. M2 is a judge watching only C against B. Both
read through proxies. M3 never sees A or C. It holds two sockets and one
open word "A against C" (`L {}`), joined by `Sides.Agree` as
(A vs B, A vs C, C vs B). Its goal is "A certainly ahead of C".

**(b) Dynamic.**
1. From t2 the judges publish A behind B and C ahead of B, so the join
   **narrows** A against C to `-` (certain) and the goal is ruled out.
2. From t7 A has passed B and C is still ahead of B. A against C becomes
   `?`, and the goal is latent: neither held nor ruled out.

This is possible versus certain, done by local arc consistency.

**(c) Equivalents and T+1.** Equivalents: a pecking order, a league table
from partial results, a detective's alibi chain, "taller than" puzzles.

| Edit | Result |
| --- | --- |
| `8:3:plug 1 9.0` (one judge's feed goes missing) | that socket reads `?`, and the inference is never made |

## Novel 9: a bank run (liquidity crisis of a solvent bank)

**(a) What it is.** Cell 1 holds the reserves (4) and cell 2 the loans (9).
The loans are repaid into the reserves only 1 a tick. Depositors withdraw 2 a
tick. `L0` reads the withdrawal pipe's **debt** (unpaid draws) against 0. A
spare pipe, the panic, is recruited the first time a withdrawal goes
unpaid. The goal is "keep cash on hand".

**(b) Dynamic.**
1. The reserves fall to 1 by t3. At t4 a withdrawal goes unpaid (`d = 1`),
   and the panic pipe joins at t5.
2. Unpaid claims now reach 2–3 a tick while loans still exist. The bank is
   solvent but illiquid.
3. By t10 everything is paid out, the cash goal fails, and draws keep going
   unpaid.

**(c) Equivalents and T+1.** Equivalents: a crowd rushing an exit, a
supermarket panic-buy, a margin call cascade.

| Edit | Result |
| --- | --- |
| `9:0:add 0-1 3` (a lender of last resort) | the reserves hold at 10 and the panic is never recruited |
| `9:0:cut 2` (deposit insurance: no panic) | the bank still drains, but with fewer unpaid claims |

## Novel 10: a tug of war; one goal line, opposite aims

**(a) What it is.** M0 is the rope: a marker on five cells. All four rope
pipes step on one comparison word, team 2's strength against team 1's,
both read through proxies. So the marker moves toward the stronger side.
`L1 = L @2` publishes the marker's side of the centre.

M1 and M2 are the teams. Team 1 has 9 strength and tires 2 a tick; team 2
has 7 and tires 1 a tick. They are **identical in shape**, down to the same
goal line `G K0 -`, but M2 is declared `M -`. It reads the rope word
reoriented, so "on my side" is the same word for both teams and opposite
ends physically.

**(b) Dynamic.**
1. Team 1 pulls the marker to its end by t2.
2. At t2 the strengths are equal (5 against 5), so the rope stays.
3. Then team 2 is stronger, and the marker crosses to team 2's end by t7.
4. Team 1's goal is unmet at the end; team 2's is met.

**(c) Equivalents and T+1.** Equivalents: an arm-wrestle, a market price
between buyers and sellers, two thermostats fighting, a lawsuit.

| Edit | Result |
| --- | --- |
| `10:2:fill 0 9;width 0 2` (equal teams) | a stalemate in the centre |
| `10:1:width 0 1` (team 1 tires slowly) | team 1 wins |
