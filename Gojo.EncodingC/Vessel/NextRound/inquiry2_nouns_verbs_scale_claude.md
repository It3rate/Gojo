# Nouns, Verbs and Scale: A Response

The short version: defining a noun by its potential actions is mostly right, and it fits VESSEL-3 unusually well. Taken as the whole story it breaks in four places:

- natural kinds,
- broken or misused objects,
- event nouns,
- the claim that scale is only relative.

Each break points to something concrete that Gojo would need.

---

## 1. Where it clicks

### A noun is a quiet machine plus the runs it would make
Antigravity's phrase "frozen potential flow" describes what the verified bucket sketch from the last inquiry actually does. With no source on its inlet port, the block shows no activity at all. All the information is in what happens when something arrives at `c1`: it fills to the mark and then releases to `c2`.

Seen from outside, the quiet block and the noun "bucket" are the same thing: a set of ports with a promised response. This also matches the encapsulation rule (§4.7): from outside you only see the ports, so you can only know an object by what it would do at them.

### Form features are evidence, not definition
Cardboard and rectangular are what you see first because they are cheap to observe. They are correlated with "box" but do not decide it. The toy apple shows this cleanly: it passes every cheap visual probe and fails the one expensive probe that counts, which is eating it.

In Gojo terms, a concept is a stable read at some resolution (§8.3). The visual read and the functional read are two resolutions, and they can disagree.

### "Stream" is a steady state turned into a noun
A pipe that carries constant flow, with constant `f` and steadily rising `t`, gives a trace that does not change between snapshots, so it reads as stable. That is exactly the condition for a concept. The same applies to "fire", "current", "traffic" and "breath": each is a process that holds its own shape.

### Verbs need structure, and VESSEL enforces this in its syntax
A pipe cannot be written without endpoints (`P a-b`). When the speaker has none in mind, the generic "something" is `C *`, the boundless outside cell. "Move" on its own really is `P *-*`.

This fits §4.6, which says low-level exchange carries no meaning of its own. The meaning of "pour" or "fill" comes from what the pipe connects and from the gates around it. A unit moving along a pipe does not carry that meaning.

---

## 2. Pushback

### 2.1 Potential is designed potential, not actual potential
- A bucket with a hole in it cannot carry water, but it is still a bucket. We call it a broken bucket.
- A rotten apple cannot be eaten, but it is still an apple.
- A hat that someone fills with water is carrying water, but it is not a bucket.

So the definition is not "what this object can do now". It is "what this object was made or grown to do", in other words the role it is *for*. Linguists call this the telic role, and they keep it separate from the agentive role, which is how the thing came to exist.

**What this means for VESSEL:** the verifier computes actual potential, meaning the runs this exact block will produce. It cannot tell a broken bucket from a sieve.

A noun record therefore needs a reference design plus a deviation from it. "Broken bucket" would be the bucket design with one cell leaking. That is the same idea as the edit and compare tools that were just added to the runtime, but used inside a concept rather than across specimens.

### 2.2 Natural kinds are anchored in origin, not use
Being edible is a strong cue for "apple", but it is not what makes something an apple:

- A crab apple is barely edible and is still an apple.
- A wax apple fails because it did not grow on a tree, not only because you cannot eat it.

Artifacts are mostly defined by function. Natural kinds are mostly defined by where they came from, and their function follows from that. A full theory needs both axes.

VESSEL has no notion of where a block came from. Origin would have to be part of the noun record. It cannot be read from the machine itself.

### 2.3 Not every noun is a steady state
- "Explosion", "wedding" and "goal" (in a match) are bounded episodes, not steady flows.
- "Justice" and "number" are not quiet machines in any useful sense.

The general rule is not that a noun is a quiet verb. It is that a noun is any pattern read as one stable thing at some resolution. There are three ways to get there:

1. **A quiescent machine** (bucket): the pattern is stable because nothing is happening.
2. **A steady state** (stream): the pattern is stable because what happens is constant.
3. **A whole episode viewed from outside** (explosion): the pattern is stable because the whole time window collapses to a single read.

The third way is the one VESSEL lacks. It would need a read over an entire run, such as "this trace contained one rise and one collapse". It cannot be done with a per-tick landmark.

### 2.4 Quiet machines collapse together
Two different devices can be identical while dormant. P192 and P193 were built to emit identical port traces, and the verifier confirmed that.

If "frozen potential" were the definition, a dormant bucket and a dormant funnel-with-a-cork might be the same noun. What tells them apart is the set of probes you run against them, not the frozen block.

**Concrete proposal:** a noun record consists of a block, a probe suite and the expected responses. Recognition means running the probes:

| Object | Cheap probes (form) | "Eat" probe | "Carry" probe |
|---|---|---|---|
| Toy apple | pass | fail | — |
| Broken bucket | — | — | fail, but the design and origin probes pass |

This is testable today with the existing harness.

### 2.5 The list of potential actions has no natural end
A box can be sat on, stood on, burned or used as a drum. If every possible action counts, every noun means everything.

The definition has to give priority to the few typical or designed affordances, and membership has to be graded rather than yes-or-no. A cardboard box used as a chair is a marginal chair, not a non-chair. Gojo's reads should carry typicality weights, not just a yes or a no.

### 2.6 Affordances need an agent, and VESSEL has none
"Carry" and "swim in" are relations between an object and a body. An `O` port is only a place where flow can cross. Nothing in VESSEL says who is pushing that flow, or with what body.

Last time I listed external-agent affordance as a missing ingredient. This reflection makes it the central one. Without an agent cell, "potential action" really just means "potential flow".

---

## 3. Scale: relative, but anchored to the body

My view is that scale is held relative to the body. That makes it partly absolute, because each of us carries one fixed body around.

The bucket and the pool differ in which way containment runs:

- **Bucket:** the agent contains the container. You carry the bucket and the water goes with you.
- **Pool:** the container contains the agent. You go into it.
- **Room:** also contains the agent, but for staying rather than immersion.
- **Bathtub:** sits between pool and room. It holds the agent, but there is no room for swimming strokes.

So capacity matters only as a ratio to the agent's body, through two thresholds: "can I lift it?" and "can I fit inside and move?" That supports the user's intuition. The best evidence comes from stories:

- A giant's pool-sized bucket is still a bucket.
- A dollhouse room is still a room.

When the reference body changes, the noun stays the same.

**Pushback:** some cut-offs really are absolute. You cannot swim in a bucket at any ratio, because swimming has a fixed physical requirement: displacement, room for strokes and enough depth. Surface tension, heat loss and structural strength also change with absolute size.

So the full account has two parts:

- Nouns are body-relative ratios.
- Physics adds absolute floors and ceilings on top of those ratios.

**For VESSEL:** cell capacities are unitless integers, so `C 4` against `C 12` means nothing on its own. The fix would be:

1. Add an agent cell with its own size and carrying limit.
2. Define "bucket" as `cap < agent.carry` with a carry port.
3. Define "pool" as `cap > agent.volume` with an admit port.

Only the ratios would be stored. That makes the noun independent of scale, which is how the giant's bucket stays a bucket.

---

## 4. The one-line summary for Gojo

A noun should be stored as **(designed affordances, given as a probe suite with typicality weights) + (origin) + (scale as ratios to an agent body) + (form features as cheap evidence)**, with the quiet VESSEL block as only the carrier.

"Frozen potential flow" is the right slogan for the carrier, but on its own it is too weak a definition:

- it cannot recognize a broken bucket as a bucket,
- it cannot reject a hat used for water as a bucket,
- it cannot tell a rotten apple from a wax one.
