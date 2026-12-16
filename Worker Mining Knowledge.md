# Worker Mining Knowledge (measured)

Measured facts from test-run logs. Everything here is cited from a log line — never from memory.
When a number in this file conflicts with what someone says, re-grep the current log before changing any test.

Convention: frames are game frames (22.4 fps). "u" = game units. Points are anchored offsets from
named model points (mineral x,y; hatchery x,y), not raw world coordinates — see AGENTS.md rule:
never book a raw unit center.

## Minerals and model points (seed 2 geometry)

| Item | Value | Anchor |
|---|---|---|
| TA center | (127.000, 18.500), radius 1.125 | mineral tag 4353949697 (2-T1's A) |
| TA SMH (speed-mining harvest point) | (127.06, 19.35) | TA center offset |
| TB center | (128.000, 17.500) | — |
| Hatchery (main) | (127.50, 24.50), tag 4350803969 | — |
| Worker radius | 0.375 u | — |
| Cruise speed | ~0.19 u/frame | — |
| ReturnThruStandOffset | 3.125 u | hatchery rim along hatchery→midpoint(A,B) ray |
| JIT pair return point (TA/TB) | (127.500, 21.375) | hatchery ray point above |

## T1 measured stands and clamps

| Fact | Value | Source log |
|---|---|---|
| T1's TA flip stand | (126.906, 19.341) = TA + (-0.094, +0.841) | jittele1_se_20261120172027.log |
| Clamp behavior | T1 settles ~0.16 u WEST of the TA SMH | same |

## Post-flip dead window (engine constant)

Pickup edge (mineral empties) to the new order manifesting on the worker: **8 frames** across all
variants tested. Unbumped / no-SMART-less launch curve (from-rest acceleration):

| Frame | 77 | 78 | 79 | 80 | 81 | 82 | 83 | 84 |
|---|---|---|---|---|---|---|---|---|
| displacement u | 0.010 | 0.019 | 0.029 | 0.039 | 0.048 | 0.058 | 0.068 | 0.077 |

SC2 full acceleration from rest takes 20+ frames to reach cruise.

## Bump telemetry (jittele1_se_20261120172027.log, seed 3, T3 planted same-cell, move-only)

- T1 launched at 0.175–0.176 u/f over f77–80 (no ramp — effectively at cruise instantly, i.e. the
  plant did bump it).
- T1 decelerated 0.165 → 0.036 u/f over f81–94, arrived at JIT point f95 → **18-frame return leg**.
- T3 ejected west (126.906,19.341) → (126.597,19.250) over f77–80 (~0.31 u in 3 frames), then frozen.
- T3 decel onset f80 → recalculated deposit SMART lead: issue **f79** for the no-bump baseline.

## Baseline (no bump, corridor return + SMART f79)

jitpushbase_se_20261120130234.log: deposit f97, B-leg SMART f102, TB pickup f178.

## Chase variants (T3 chasing T1 with hatchery-center aim) — the in-footprint bug

chase2/3/4: deposit f124 (+27 frames vs baseline) because the aim point was the hatchery CENTER — an
illegal stand. Never book a unit center; use rim/ray points. TB pickup f208.

Chase with T3 at rest inside 0.2 u of T1: pushes nothing — 0.000 u/frame, measured three ways.
A parked worker inside 0.2 u does not accelerate the target.

## Canonical worker labels (never use old role names; no T4/T5)

| Tag | Label | Tag | Label |
|---|---|---|---|
| 4354473985 | 1-T3 | 4352901121 | 4-S3 |
| 4353949697 | 2-T1 | 4352376833 | 5-S1 |
| 4353425409 | 3-T2 | 4351852545 | 6-S2 |
| 4354211841 | 11-B3 | 4352114689 | 7-B1 |
| 4353687553 | 10-Y1 | 4352638977 | 8-B2 |
| 4353163265 | 9-Y2 | 4354736129 | 12-Y3 |

Verified in jitlabels2_se / jitlabels2_nw runs.

## Flip and harvest-frame rules (owner canon 2026-11-20 18:06)

- A mineral FLIPS after **45 harvest frames** — the role-1 worker harvests 45 frames, then the
  pickup edge fires. Tracked per mineral from the role-1 worker's gather order; the flip is the
  pickup edge (`[DRONE PICKED UP]` in the log), not a scheduled frame. Verified: 2-T1's TA SMART
  f13 → gather order from f14 → pickup edge **f69** (jittele1_se_20261120172027.log). The f79 both
  sides quoted for days was NEVER verified — owner confirmed 69.
- A WAITING speed-mining worker can be given its SMART after **32 harvest frames** of the active
  harvester (it decelerates into the SMH and is ready at the flip).
- First-set priority: role 1 → A mineral ASAP, role 2 → B mineral ASAP; only after those are
  committed do role-3 workers spend frames positioning. Role 3 arrives ~1 game second before the
  flip, stops on arrival, and wakes the frame after the flip.

## Flip discrepancy — RESOLVED 2026-11-20 18:06

Owner: "69. All day you have been quoting f79. Neither of us verified that that was the frame that
T1 flips." Flip = pickup edge = f69 for TA in the seed-3/2 geometry. Any earlier note saying f79
is wrong.

## 2-T1 first-return verified timeline (jittele1_se_20261120172027.log)

| Frame | Event |
|---|---|
| f0 | SMART → BB |
| f13 | SMART → TA |
| f14 | gather order 1183 (walking/harvesting TA) |
| f60-69 | standing at (126.905,19.344), orders=[1183] |
| f69 | pickup edge 1183→1184 — THE FLIP |
| f77 | flip-frame move manifests (8-frame dead window) |
| f96 | orderless at the JIT return point |

1-T3 in that same run (rejected f9 plant): move to stand f9, orderless on the stand from f31,
stacked with 2-T1 at the stand f31-76, ejected west f77-80 (~0.31u in 3 frames) when 2-T1's move
hit it, then frozen.

## Executor facts that shape books (BabySharkMiningManager.cs)

- `RequirePriorBumpFrame` gate (~line 2719) evaluates BEFORE the orderless self-heal (~2792) and
  breaks the pass (break, not skip).
- Normal row advance (~3029) does NOT reset `InstructionStartFrame`; waits and gate-skips do.
- A `Wait` with `RequireFrame` passes at the absolute frame and anchors InstructionStartFrame.
- `LiteralX/LiteralY` resolves first in `ResolveInstructionPoint` (~3982): a Gather with rf=-1 +
  literal + PositionTolerance is an arrival gate.
- A Gather rf<0 with PositionTolerance>0 self-heals (fires) when the worker is orderless — mind this
  when using position gates.

## First-return plant tests 2026-11-20 evening (seed 3, both logs cited)

jitplant1_se_20261120182322.log — f27 walk, NO stop (JitBumpRole1Live null-gated, held silently):
1-T3 stacked on 2-T1's exact stand from f38, orderless. At the f69 flip: 1-T3 ejected WEST
(126.906→126.570 over f77-80), 2-T1 launched DIRECT NNE at 0.175-0.178 u/f from the first
manifest frame (f77-80), arrived the JIT point f94-95, orderless f96.

jitplant2_se_20261120182758.log — f27 walk + STOP issued f31 (position gate fired early: 1-T3
never decelerated at the wait point, arrived within the 0.25u tolerance by f31; the stop cut the
order and it coasted to rest 0.018u NE of the stand). The 0.02u NE offset FLIPPED the flip
explosion: at f69+8 both drones burst apart (2-T1 pushed ~0.3u WEST first, curving north only from
f81; 1-T3 drifted NE to (127.426,19.876) and froze by f84). 2-T1 still reached 0.175 cruise by
f81 but arrived the JIT point f97 — 2-3 frames behind jitplant1.

Same-leg comparison (per-frame displacement, T1 bumped-stopped vs S2 unbumped clear-path):

| frame | 77 | 78 | 79 | 80 | 81 | 82 | 83 | 84 | 85 | 90 |
|---|---|---|---|---|---|---|---|---|---|---|
| T1 (stopped plant) | 0.103 | 0.151 | 0.161 | 0.170 | 0.175 | 0.174 | 0.175 | 0.176 | 0.166 | 0.116 |
| S2 (no bump) | 0.018 | 0.029 | 0.039 | 0.048 | 0.058 | 0.067 | 0.077 | 0.087 | 0.096 | 0.144 |

Cumulative lead of bumped T1 over the unbumped ramp: ~0.98u by f90 (~5 frames at cruise) EVEN
with the westward wobble; with the orderless plant (jitplant1) the launch is at full cruise from
frame one with no wobble.

Mechanism note: SC2's stacked-unit repulsion direction depends on the sub-cell freeze offset —
a 0.02u difference (orderless stacked exact vs stopped 0.018u NE) flipped who got ejected which
way. For a clean bump, 1-T3 must freeze ON or slightly WEST of 2-T1's cell, never NE of it.

## Press-plant test jitpress1_se_20261120194540.log (seed 3) — owner hypothesis CONFIRMED

Book: 1-T3 f27 stacks onto 2-T1's exact stand, f31 press-move to 0.25u past the stand toward TA
center (126.934,19.093 — in-footprint, unreachable). Engine walked 1-T3 into the closest legal
cell: froze at (126.934,19.250) = 0.095u SOUTH of 2-T1's stand — nose on the mineral, between
2-T1 and TA, exactly the Nov-19 move-thru 0.1-off-corner press behavior. No stop row; move order
dropped f38.

Flip f69 → 2-T1's curve: 0.176 u/f for f77-80 (cruise from frame one), then clean decel
0.166→0.056 f81-92, arrival f94 — best yet, no J-hook (worst early drift 0.055u NNW f77-78 vs
jitplant2's 0.3u west hook). 1-T3 was shoved EAST along the mineral face f77-80 and froze at
(127.262,19.250) — clear of the stand→JIT corridor.

Three-run comparison (T1 first-return, seed 3):

| run | 1-T3 freeze vs T1 stand | T1 f77-80 u/f | arrival | 1-T3 ends |
|---|---|---|---|---|
| jitplant1 | stacked exact, orderless | 0.175/0.176/0.178/0.166 | f94-95 | ejected west, frozen |
| jitplant2 | 0.018u NE, stopped | 0.103-0.170 wrong-way W | f97 | drifted NE ONTO corridor |
| jitpress1 | 0.095u S (nose on mineral) | 0.176 x4 | f94 | slid E along face, corridor CLEAR |

Executor finding: a TERMINAL book (exhausted list) does not shield a worker forever — the
[DRONE NO ORDERS] healer poked 1-T3 at f227 after 171 orderless frames (f56-227): issued a move
(ability 16), T3 wandered and re-stood at the same cell by f244. After the measured window in
every run so far, but any future terminal-book test must account for it.

## Process failure 2026-11-20 20:02 (stale binary) — verification rule

jitpress2_se_20261120200259.log ran a binary WITHOUT the just-added f69 SMH row (its own seeded
dump shows rows=3; the run duplicated jitpress1). Cause chain: the post-edit build's "clean"
check was `build | grep "error CS"` — a quiet successful build prints nothing and a non-CS failure
would also print nothing under that filter, and the run used whatever DLL was on disk. Rule from
now on, before EVERY run: (1) build with unfiltered output and read "Build succeeded / 0 Error(s)";
(2) confirm bin/Debug/net9.0/BabySharkBot.dll mtime is NEWER than the last source edit; (3) after
the run, confirm the new book row appears in the [FLIP68] seeded-row dump. All three are greps —
no step is optional.

## jitpress3 / jitpress4 (seed 3) — same-frame row chain + flip-frame SMH move

Executor finding: the per-frame row chain consumes CONSECUTIVE rows whose gates are all satisfied
in one frame. A Move row with the default 0.25u tolerance placed at/near the worker's current
position fires immediately behind the row before it. A row that must wait for its FRAME gate
needs PositionTolerance = 0 (positionSatisfied becomes unreachable; only the frame gate passes).

jitpress3_se_20261120200714: the rf69 SMH row carried tol=0.25, was consumed at f31 behind the
press move, and — 2-T1 still standing at the SMH-adjacent stand — the blocked SMH move froze
1-T3 in the press cell anyway. Exact jitpress1 duplicate (second independent proof that a move
blocked by the standing 2-T1 plants 1-T3 nose-on-mineral regardless of target).

jitpress4_se_20261120200927 (tol=0 fix): the SMH row fired at f69 exactly, same frame as 2-T1's
move. 1-T3 reached the SMH (127.062,19.352) by f76; when 2-T1's order manifested f77 the burst
kicked 2-T1 WEST ~0.25u for f77-79 (T3 resting EAST of 2-T1's cell at the SMH = west kick, same
law as jitplant2), then cruise 0.175-0.176 from f79, arrival f94. 1-T3 itself was shoved east
along the face and froze at (127.386,19.352).

Four-bump-variant table (2-T1 first-return, seed 3, unbumped S2 ramp = 0.010/0.018/0.029/0.039):

| run | 1-T3 at flip | T1 launch | arrival | 1-T3 ends |
|---|---|---|---|---|
| jitplant1 | pressed ON T1 cell, orderless | 0.176 clean x4 | f94-95 | ejected W, frozen (126.570,19.250) |
| jitplant2 | 0.018u NE, stopped | wrong-way W hook | f97 | drifted NE onto corridor |
| jitpress1 | 0.095u S, nose on mineral | 0.176 clean x4 | f94 | slid E along face, corridor clear |
| jitpress4 | at SMH (0.154u E of stand) | 0.160→0.176 w/ 0.25u W kick | f94 | shoved E to (127.386,19.352) |

Established law: 2-T1's launch is clean ONLY when 1-T3 is pressed ON or WEST of 2-T1's cell at
the flip; ANY eastward resting offset (0.018u NE, the SMH 0.154u E) kicks 2-T1 west. All four
variants still beat the unbumped ramp by ~4-5 frames at cruise; the west kick costs 0-3 frames
depending on its size. 1-T3's resting place differs: press variants leave it along the face
(jitpress1 furthest west, jitpress4 nearest the SMH = most harvest-ready).

## Clean press-offset sweep 2026-11-20 20:35 (seed 3, press-only shape, no SMH row)

Arrival metric: first frame 2-T1 is within 0.07u of the JIT point (127.500,21.375); secondary =
orderless frame. All runs: 1-T3 freezes on the y=19.250 face row at the target's x.

| press offset | press target | 1-T3 freeze f76 | T1 launch f77-80 | within 0.07u | orderless |
|---|---|---|---|---|---|
| +0.20 E | (127.133,19.115) | (127.132,19.250) | 0.109/0.121/0.130/0.140 | f95 | f97 |
| +0.10 E | (127.033,19.104) | (127.033,19.250) | 0.143/0.160/0.170/0.175 | f95 | f98 |
| 0 (jitpress1) | (126.934,19.093) | (126.934,19.250) | 0.176 x4 | ~f94-95 | f96 |
| -0.10 W | (126.834,19.081) | (126.834,19.250) | 0.164/0.176/0.176/0.176 | f94 | f97 |
| -0.20 W | (126.735,19.070) | (126.735,19.250) | 0.131/0.158/0.167/0.176 | **f93** | f95 |

East press = weaker bump (T3 out of 2-T1's departure line) = slow launch ramp. West press is
monotonically better down to -0.20 (f93). Probes at -0.15/-0.30 pending at write time.

CAUTION recorded for the sweep tool chain: sed rewrites JitPressLateralOffset between builds —
always verify the seeded row [2] lx/ly in each run's own log (the dump is the ground truth of
which variant ran).

Bracketing probes (same sweep conditions): -0.15 -> within-0.07u f94 (orderless f96);
-0.30 -> f95 (orderless f97, launch ramps 0.107-0.136 — overshoot west, weak bump like the east
side). Recomputed with the same metric: offset 0 (jitpress1) = f94; jitpress4 (SMH at flip) = f94.

**Champion: press offset -0.20 west — 2-T1 within 0.07u of the JIT point at f93** (vs f94 at
offset 0, f95-96 unbumped-equivalent east side; unbumped S2 ramp is ~0.010/0.018/0.029 at the
same offsets). Full optimum curve: +0.2:f95, +0.1:f95, 0:f94, -0.1:f94, -0.15:f94, **-0.2:f93**,
-0.3:f95.

## 2026-11-20 night — SMART-at-f70 experiment (jitchamp1) — benefit CANCELED

Test: champion press (-0.20) + 1-T3 GatherRow TA rf=70 (tol=0). Log: test-runs/jitchamp1_se_20261120204219.log. SMART fired exactly f70 (verified in command log). Seeded rows correct.

Result: the SMART anchored 1-T3 and destroyed the bump benefit:
- Champion (jitpress4, no SMART): 1-T3 GLIDES onto 2-T1 at f70-76 (overlap 0.095u), 2-T1 launches f77 with kick d=0.160, cruise 0.176, arrives JIT f94 (orderless f97).
- jitchamp1 (SMART f70): 1-T3 FROZEN at press cell (126.735,19.250) f64-90, separation 0.194u, 2-T1 launches f77 from standstill d=0.010 (pure accel, peak only 0.156), arrives JIT f101 (orderless f105). +7 frames WORSE than champion, worse than any press offset.
- Mechanism: the kick requires 1-T3 GLUED (overlapped) to 2-T1 at f77 when the move manifests. An active SMART order makes the engine hold 1-T3 at its clamped cell instead of gliding into 2-T1.
- 1-T3 SMART from press cell WORKS for harvest: pickup edge f116 at (126.735,19.250); kept mining TA through f1305.
- 2-T1 command audit clean: single MOVE f69, abilities 69/77/105 only, no spam.

Conclusion: SMART must come AFTER 2-T1's launch manifests (f77). Candidate: rf=80. Next test: champion press + SMART rf=80; verify 2-T1 curve identical to champion (arrive f94/orderless f97) and 1-T3 pickup edge from wherever it settles after being pushed by 2-T1's departure (champion run: T3 settled near SMH 127.06,19.35 by f75-76 then pushed E).

## SMART-frame sweep (jitsmart80 / jitsmart82) — f80 wins

1-T3 pickup edge = SMART frame + 48 exactly (f70→116, f80→128, f82→130). 2-T1's curve is binary: any SMART ≥ launch-manifest (f77) preserves the kick; any SMART pre-manifest anchors 1-T3 and kills it.
- f80: 2-T1 arrive f93 / orderless f95 (1-2 better than champion f94/f97), 1-T3 pickup f128. STRICTLY dominant vs champion, whose 1-T3 had only a move→SMH f69 and never picked up TA in-window (TA idle).
- f82: identical 2-T1 (f93/f95), pickup f130. Every SMART frame past f80 is pure loss on 1-T3, zero gain on 2-T1.
Kept in code: GatherRow(taTag, 80) tol=0. Untested micro-window f78/f79 could buy 1-T3 1-2 frames if the kick survives — offer only if owner wants it.

## T1 Return -> TB (jitret1, owner 21:01 "let me see T1 Return and then go to mine TB")

Booked 2-T1 JIT tail: Move(jit, rf0 flip frame) -> ReturnRow(taTag) -> HandoffWait -> GatherRow(tbTag,-1,nc=true) terminal.
MECHANICAL SURPRISE: ReturnRow is NoCondition+Queue, so the same-frame chain consumed it ON THE FLIP FRAME f69 — the return was issued QUEUED right behind the MOVE (log: MOVE idx4 + SMART->hatchery 4350803969 queued=true, both f69). This truncates the JIT-point walk ~0.15u short (within the 0.25 tolerance) but OVERLAPS the return with the move's deceleration: deposit observed ~f91-92 at hatchery rim (127.481,21.698), HandoffWait passed f92. Versus the old arrive-then-return estimate (~f105) this is ~13 frames EARLIER — the "earliest deposit" accidentally achieved via queue-chaining, same pattern as W3's cycle ReturnRow.
Timeline: flip f69 -> move manifests f77 -> return manifests f89 -> deposit f92 -> SMART TB f92 -> nose-on TB stand (128.315,18.369) f125 -> SITS 48 frames -> TB pickup f173 -> steady TB cycles (295/419/541).
3-T2 (role 2 JIT book alternates TB->TA): TB pickup f79, release ~f113-116 (queued return manifests f113, gather-walk to TA f116), TA pickup f191.
OPEN: why 2-T1 sat at free TB f125->173. TB released ~f116; 2-T1's standing SMART did not latch until f173 (no re-command in between — book ended f92, healer would only poke at ~f263). Not yet explained; candidates: busy-mineral claim release timing vs order re-check interval. Owner stepping through.

## No-champion baseline (jitbase1, owner 21:24) — the true cost ledger

Baseline = no press/bump, 2-T1 returns on its own (ReturnRow queued on flip frame, no JIT move), 1-T3 SMARTs TA ON THE FLIP FRAME (rf=69, tol=0) from the f9 wait point. Baseline book patch: test-runs/baseline-book-20261120.patch; champion restored from test-runs/champion-book-20261120.patch (both build-verified).

Measured (jitbase1_se_20261120212843.log):
- 2-T1: flip f69, return manifests f77 from STANDSTILL (no kick), deposit at rim (127.164,21.616) f102-103 (SMART TB f103). Walk 2.29u in 26f, avg 0.088 u/f.
- 1-T3: SMART f69 -> walks wait point->SMH (127.066,19.340) by f81 -> pickup edge f125.
- 2-T1 TB: SMART f103 -> pickup f181 (sit ~48f again — the sit is NOT champion-caused; it reproduces in the baseline).

LEDGER champion vs baseline:
- 2-T1 deposit: f92 vs f103 = champion +11 frames
- 1-T3 TA pickup: f128 vs f125 = champion -3 frames
- NET: +8 frames for the champion, and 2-T1's whole TB cycle rides 8 early (f173 vs f181) with identical cadence after.

## Test A — stay on 1184 (jit1184a, owner 21:54 idea 1)

Champion press in place (1-T3 at (126.735,19.250) f60-85, pickup f126), but 2-T1 got NO move at the flip — natural post-pickup 1184 return. RESULT: the press gives the natural return ZERO bump. 2-T1 departs f77 from standstill (0.01 first step), walks 0.088 u/f avg, deposits f103 at rim (127.165,21.626) — IDENTICAL to the no-champion baseline (f103, 127.164,21.616), as if 1-T3 weren't there. Then naturally walks back toward TA (1183 by f105). MECHANISM: the kick comes from the move command's manifest forcing separation out of the overlap; the gentle natural 1184 slide-out doesn't trigger it. Deposit f103 vs champion f92 = the move-at-flip is worth 11 frames; staying on 1184 throws all of it away.

## RelativeFrame semantics (booking-critical, learned from the jitb70 mistake)

RelativeFrame on a row counts from THAT ROW'S OWN START (the frame the previous row passed / InstructionStartFrame), NOT from book start. Row 0 starts at book start, so early rows behave like absolute frames; any row after a Wait (e.g. after FlipWait passes at f69) needs rf=N for "N frames after the wait passes". jitb70 booked rf70 after FlipWait → gate = 69+70 = absolute f139, fired there, tested nothing. Champion MoveRow(jit, rf0) after FlipWait is unaffected (0 always satisfied).

## Test B rf1 (jitb1) — issue window is wider than the flip frame

Move issued f70 (rf1 — one frame after the flip) with champion press: manifested f77 ANYWAY (the issue->manifest dead window flexed from 8 to 7 frames), launch position f77 (127.021,19.404) d=0.131 BYTE-IDENTICAL to champion, deposit f92. So issuing one frame late costs nothing. Open: whether manifest f78 (rf2, issue f71) still preserves the kick — if deposit slips to f93, f77 is the last good manifest.

## Test B2 rf2 (jitb2) — manifest frame is engine-pinned at f77

Issue f71 (rf2): manifested f77 (dead window flexed to 6), f77 launch position (127.021,19.404) and deposit f92 BYTE-IDENTICAL to champion and to rf1. Three issue frames (f69/f70/f71) -> same manifest f77 -> same numbers. REVISED DEAD-WINDOW LAW: a post-flip command manifests at the engine's post-flip transition frame (f77) as long as it is issued by ~f71; the issue->manifest gap flexes to hold the manifest at f77. Untested: issue AFTER the transition (f78+, manifest f86+) — does a post-transition manifest still get the press kick? That distinguishes "kick needs manifest-during-transition" from "kick comes from the press regardless of manifest frame".

## Fine press sweep 22:17 (owner: beat 93/get 92, else most-east for T3's walk)

NOTE metric change: champion book now chains ReturnRow behind the move (consumed at 0.25u tol), so DEPOSIT frame (SMART TB frame) is the uniform metric, not the old within-0.07 decelerating arrival (old grid used BankGateWait hold — not comparable).
- -0.18 (jitsw18): kick 0.137 (strongest), cruise sustained 0.176, within-0.25 at f88 (0.122), return manifests f89, DEPOSIT f92. Within-0.07 pass at f89 with overshoot to 21.722 then return redirect. T3 pushed to (126.378,19.250), pickup f128.
- -0.22 (jitsw22): kick 0.124, within-0.25 at f88 (0.233), return manifests f90, DEPOSIT f92.
- -0.20 (champion): kick 0.131, deposit f92.
Kick strength is monotonic in east-ness (0.124/0.131/0.137). Deposit f92 flat across -0.18..-0.22. Deposit f91 needs within-0.25 at f87: -0.18 was at 0.297 f87 — 0.05u short. Sweeping east (-0.16) for a stronger kick.

## Fine lateral sweep conclusion (22:17) — deposit floor f92, kick aim is the next lever

| offset | kick f77 | within-0.25u | return manifest | deposit | T3 landing | T3 pickup |
| -0.16 | 0.145 | f88 | f89 | f92 | 126.393 | f128 |
| -0.18 | 0.137 | f88 | f89 | f92 | 126.378 | f128 |
| -0.20 | 0.131 | f89 | f89 | f92 | 126.363 | f128 |
| -0.22 | 0.124 | f88 | f90 | f92 | — | — |

Deposit f91 is geometrically blocked laterally: it needs the move consumed (within 0.25u) at f87 = covering 1.869u in 11 frames = 0.187 u/f avg, above the 0.176 cruise cap. Best measured cover at f87: 1.841u (-0.16), 0.028u short. Kick strength rises monotonically east (0.124->0.145) but cruise caps the flight; a STRONGER kick cannot fix it — a better-AIMED kick could (shorter path). The unswept lever is the RADIAL press distance (the fixed 0.25u toward-TA component), which sets the launch angle. Standing most-eastern f92 = -0.16 (T3 lands 0.03u closer to TA than -0.20, same f128 pickup). Note: under the OLD within-0.07 arrival metric, -0.16/-0.18 PASS at f89 but blow through the point (return chain redirects) — they don't stop there.

## Radial press sweep (22:30) — aim is engine-clamped, f92 is the floor

Radial press distance (toward TA) swept at lateral -0.16: 0.20 (kick 0.143, deposit f92), 0.25 (0.145, f92), 0.30 (0.146, f92). Launch positions f77-80 near-identical across all three — the engine clamps 1-T3 nose-on-mineral, so the requested press point barely changes the contact geometry or kick AIM. The radial lever is clamped away; kick strength is capped by the mineral face, and the flight is cruise-capped at 0.176. CONCLUSION: deposit f92 is the floor for this choreography; no lateral (-0.16..-0.22) or radial (0.20..0.30) setting reaches f91. Standing champion: lateral -0.16, radial 0.25 (most-eastern f92, 1-T3 lands 126.393, pickup f128).

## TB-biased return point (owner 22:40) — overshoot exploited, free TB frames

Shifting the JIT return point toward TB along the hatchery ray (same radius) consumes the move EARLIER on the overshoot flight (worker passes through at cruise) without costing the deposit:
- bias 0.15 (jittbbias): point (127.519,21.226), return manifests f88 (was f89), deposit f92, TB pickup f172 (was f173).
- bias 0.30 (jittbbias30): point (127.538,21.077), manifest f87, deposit f92 (worker farther from rim at manifest, rim walk absorbs it), TB pickup f171.
Deposit floor f92 holds (rim-walk distance grows as the point moves south, absorbing the earlier manifest). Gain is on the TB leg: 2 frames free so far. Further bias trades deposit risk for TB angle — untested past 0.30. Standing: lateral -0.16, radial 0.25, TB-bias 0.30.

## TB post-deposit MOVE leg (owner 23:22) — executor gate law discovered

Spec: 2-T1 gets a MOVE from the return-cargo point to TB's SMH-ray point, then a chained SMART (cruise, no harvest deceleration on that leg).
First attempt (jittbmove_se_20261120232436) FAILED instructively: MoveRow(x, y, rf=-1) never fires. Executor gates (BabySharkMiningManager.cs :2742 `frameSatisfied = RelativeFrame >= 0 && relativeFrame >= RelativeFrame`; :2780 only NoCondition rows bypass the gates). rf=-1 -> frameSatisfied always false. Book parked at row 7 from f92; only command rows 0,1,2,4,5 ever issued for tag 4353949697; engine's natural resume carried the worker back to TA's SMH (127.143,19.366) where it stood from f118. The HandoffWait DID pass (deposit happened) — the stalled Move blocked everything after.
GATE LAW for book authors: a row with rf < 0 and NoCondition=false NEVER fires. Chained rows must use rf=0 (fires the frame the previous wait row passes). A SMART row with rf=-1 + NoCondition=false IS valid via the position gate alone (positionSatisfied fires it when within PositionTolerance of the point) — it holds until position-tolerance, which doubles as a stand/sit mechanism.
Fix applied: w2Book row 7 = MoveRow(tbSmh, rf=0) (fires on HandoffWait-pass frame, i.e. the deposit frame ~f92), row 8 = GatherRow(tbTag, rf=-1, noCondition=false) (position-gated at TB stand ~0.25u).

## TB post-deposit MOVE leg result (jittbmove2_se_20261120234158) — net -6, two leaks found

Chain fired as designed: MOVE row 7 issued f92 (the deposit frame — HandoffWait passed on the deposit edge, rf=0 chained), position-gated SMART row 8 issued f126 (position gate passed at f123, 0.25u). But vs champion (SMART from hatchery at f92): pickup f177 vs f171 = 6 frames WORSE.
- Leak 1 — post-deposit leg speed is ~0.10-0.13 u/f REGARDLESS of command type. Move variant: deposit f92 (127.504,21.627 — exactly the hatchery south-rim stand, 24.5-2.5-0.375=21.625) -> within 0.25u of TB stand f123 -> 0.105 avg. Champion SMART leg f92->f120 = 0.117 avg. Both far below cruise 0.176. The worker departs a standstill deposit pressed on the hatchery rim; the MOVE gains nothing over SMART on this geometry. Not a deceleration-into-point artifact — the whole leg is slow.
- Leak 2 — 0.25u position gate made the SMART issue while the worker was still 0.19u out (f123 pos 128.389,18.574 vs stand 128.315,18.369): the worker then crept f123->f130 at 0.028 u/f (7 frames) decelerating into the SMH-ray point — the classic "SMART issued after deceleration began" problem. Champion had no such creep (SMART issued from afar, engine harvest-walk handles the final approach).
- The engine sit from stand is UNCHANGED: champion stand f120 -> pickup f171 = 51; move variant stand f130 -> pickup f177 = 47. The ~47-51 frame mineral-acceptance quantization is anchored at the stand/harvest arrival, not the command issue frame. Confirms the sit is engine-side and cannot be commanded away.
SMART->pickup gaps: champion 79 (SMART at hatchery), move variant 51 (SMART at stand) — the gap shrinks only because the SMART is issued later; pickup is what matters.
UNTESTED follow-up: tighten row 8 position tolerance (~0.05u) so the worker cruises to the point before the SMART chains, removing leak 2. Leak 1 (post-deposit departure speed) appears to be engine physics, not command-selectable.

## Opening geometry measured (openbase_se_20261121084019.log, seed 3, telemetry TEMP-widened to f0)

Worker starts (f0): 2-T1 (126.500,21.500), 3-T2 (127.500,21.500), 1-T3 (125.500,21.500) — all on the hatchery south-rim line (rim stand y=21.625; hatchery (127.5,24.5) r=2.5).
- 2-T1 baseline: mineral walk toward BB (134.0,20.5) f0-7 (reaches 126.767,21.466), f7-move manifests f8 ALREADY AT ~0.176 (the walk hands off speed — the opening move does NOT ramp from rest), walks to its TA stand (126.906,19.341), arrives f23. Already at cruise and aimed at TA by f8 — an opening kick can only help via DIRECTION, not speed. Flip f69.
- 3-T2 baseline: f0-7 west crawl to (127.227,21.500) (~0.04 u/f — crowded-rim separation speed), f8 move manifests, walks SE to TB stand (128.332,18.370), arrives f33. SMART TB issued f24 manifests ~f32. TB flip f79. The west staging detour costs ~0.27u west then 3.2u back east.
- 1-T3 baseline: f9 move to wait (127.096,19.751), f27 stack to 2-T1's stand, f31 press manifests f38, settles nose-on-TA (126.775,19.250) f37.

## Frame-zero pin-bump experiment (owner 2026-11-21 08:34) — design + run 1

Owner hypothesis: a worker PINNED against the hatchery gives 2-T1 a reaction when 2-T1 switches from its f0 mineral walk to its f7 move; then 1-T3 walks into the pinned 3-T2, 3-T2 gets its move to TB in the bump — 3-T2 utilized twice (boost + TB), workers reach TA and TB faster. Roles may swap after ("T2 would then be T3") — labels NOT changed yet, conditioned on it working.
Booked (UseOpeningPinBump, SE Pattern JIT only): w3 = [pin: MoveRow(own live start, rf0) -> parks orderless at (127.5,21.5)], [SMART TB rf20], then the proven JIT TB/TA alternate tail. w1 = terminal single row [MoveRow(3-T2 start +0.4u E, rf9)] — walk into the pin after 2-T1 clears the lane; no press, no SMART. w2 unchanged.
Telemetry window TEMP-widened f60->f0 in BabySharkMiningManager.cs for this experiment (marked TEMP in code; revert when concluded).
Known risk going in: contact with the pinned cell happens during the WALK (f5-7), not at the f8 move manifest — the kick window may not exist as hypothesized; 2-T1 may shove 3-T2 east (desired: 3-T2 ends closer to TB's x) or deflect around it.

## Pin-bump run 1 RESULT (pinbump1_se_20261121084807.log, seed 3) — hypothesis NOT confirmed

Booked as designed above. Live: 3-T2 pin command f0 (froze f0-16), 1-T3 walk-in f9, contact ~f17 (1-T3 pushed 3-T2 0.46u east to (127.957,21.548) by f20), SMART TB issued f20 (self-heal double-fired a queued duplicate HARVEST_GATHER TB same frame, same target — harmless), manifested f21, 3-T2 walked south, TB stand (128.317,18.340) f48, TB flip f93. 1-T3 parked at (127.742,21.483) f29 = inherited the pin spot, no SMART, terminal as booked.
- 2-T1's mineral walk NEVER touched the pin (max x f5-7 = 126.700-126.767, gap 0.73-0.8u — no shove; the BB walk angle misses the pin cell).
- 2-T1's f7-move corridor to (127.5,19.1) passes within 0.63-0.77u of the pin f9-12 -> SIDESWIPE, not kick: path bent around the pin's west side, stand shifted east to (126.980,19.373) (vs champion (126.906,19.341)), stand arrival f29 (vs baseline f23).

| metric | champion/baseline | pinbump1 | delta |
|---|---|---|---|
| 2-T1 TA flip | f69 | f75 | +6 WORSE |
| 3-T2 TB flip | f79 | f93 | +14 WORSE |
| 2-T1 TB pickup | f171-177 | f193 | +16-22 WORSE |

Mechanics learned: (1) the bump TRANSFER works — a walking worker pushes a pinned orderless worker 0.46u over ~3 frames and the pin spot is cleanly inherited; (2) a pin ON 2-T1's move corridor deflects it — contact mid-move bends the path, costs 6 frames, shifts the TA stand; (3) 2-T1's opening is already at cruise from f8 (the f0 mineral walk hands off speed) so a pin kick could only ever help via DIRECTION, and the measured direction effect is NEGATIVE; (4) 3-T2 sitting at the pin until a fixed rf20 SMART wastes the whole staging window — baseline walks toward TB from f8.
Levers if pursued: SMART TB at contact (~rf10-12 from telemetry) and/or pin east of the corridor — but a pin east of the corridor no longer touches 2-T1 at all, so the 2-T1-reaction hypothesis is dead on this geometry. The 3-T2-pin-only variant (skip the 2-T1 interaction entirely, pin + early bump to TB) might still beat baseline TB f79 — untested.

## Pin-bump run 2 RESULT (pinbump2_se_20261121093818.log, owner 09:30 spec) — worse; bump never happened

Booked: 3-T2 [SE return-circle (129.71,22.29) rf0] [move INTO hatchery center rf44] [SMART TB rf46]; 1-T3 [walk-in to pressed cell (129.53,22.47) rf9]. All fired on schedule (MOVE f0, MOVE f44, SMART f46; 1-T3 MOVE f9).
- 3-T2 arrived SE point f28, then was EXTERNALLY shoved NE (130.16,22.35) by f42 — the SE staging point sits on another team's BB mineral-walk lane (10-Y1/8-B2 walk to BB (134,20.5)).
- 1-T3 arrived (129.490,22.506) f41 and PARKED (0.25u tolerance at its target cell) — 0.69u short of 3-T2's drifted cell: NO CONTACT, no squeeze, press never formed. 3-T2 turned south f47-48 from (130.13,22.33), TB pickup f129 (baseline f79, run 1 f93).
- 2-T1 TA flip f75 again, stand (126.980,19.373) — IDENTICAL to run 1.

## MAJOR secondary discovery: the champion TA f69 is an ACCIDENTAL-contact artifact

2-T1's book is identical in openbase vs both pinbump runs, yet openbase flips f69 (stand (126.906,19.341)) and both pinbump runs flip f75 (stand (126.980,19.373)). Diff traced to the f8 move-manifest frame: in openbase, 3-T2's WEST staging crawl puts it at (127.287,21.523) at f8 — 0.69u from 2-T1, INSIDE contact — and 2-T1's manifest jumps SW to (126.614,21.379) at cruise (pushed toward its TA stand: a free west clip). In the pinbump runs 3-T2 is >=0.73u away at f8 (pinned at 127.5,21.5 in run 1; east at 127.84 in run 2) and 2-T1 manifests clean NE at (126.789,21.393), then takes 6 extra frames to the shifted stand. So: (a) 2-T1's clean/unbumped opening flips TA at f75, not f69; (b) the champion's f69 is bought by 3-T2's west crawl accidentally clipping 2-T1's manifest SW; (c) the pinbump runs didn't "cost" 2-T1 anything vs its clean kinematics — they removed the accidental clip. A deliberate version (3-T2 stops 0.1-0.2u closer west, clipping the manifest SW deterministically) is the natural next test of the owner's frame-zero-bump instinct.

## T2 west-hold TEST 1 RESULT (westhold1_se_20261121110255.log) — f69 CONFIRMED

3-T2 west-only (terminal single move row, no TB leg): 2-T1's opening path BYTE-IDENTICAL to the champion (f8 manifest SW (126.614,21.379), stand f23 (126.906,19.341)), TA flip f69. 3-T2 crawled west f0-7 to (127.227,21.5), then continued west at ~0.13 to (124.64,21.52) by f30. CONCLUSION: the f69 clip comes from the f0-7 west crawl alone; 3-T2's later SE-to-TB leg is irrelevant to it.

## T3 east-walk bump TEST 2 RESULT (t3eastbump1_se_20261121110837.log) — fails on all three counts

Booked: 3-T2 bumper park at (126.9,21.8)=start+(-0.6,+0.3) rf0; 1-T3 SMART BB f0 (east mineral walk), move->(128.8,18.05) rf24, SMART TB rf26.
- 1-T3's mineral walk ACCELERATES (unlike 2-T1's f0-7 crawl): 0.147 avg f8-24, cruise 0.18 by f20-24 — the lane clears ahead of it.
- THE BUMP NEVER HAPPENED — the interaction was REVERSED: 1-T3's mineral walk bulldozed 3-T2. 3-T2 crawled WNW to (127.254,21.603) f7, then 1-T3's walk hit it (0.52u at f10) and shoved it 0.6u EAST; 3-T2 ended parked (127.848,21.750) — never reached its bumper cell, never touched 1-T3's f25 manifest.
- 1-T3's walk->move switch DID hand off speed (0.175 from the first manifest frame, smooth straight south f25-48) — but the path is the problem: 2.7u east along the rim + 2.7u south = 5.4u two-leg vs champion 3-T2's ~3.5u direct diagonal. TB stand arrival f47-48, TB flip f93 (champion f79).
- 2-T1's accidental clip did NOT reproduce (3-T2's f8 cell had the wrong offset after being bulldozed): TA flip f75, clean stand (126.971,19.368).
| 2-T1 TA flip | f69 champion | f75 | 3-T2 TB flip | f79 | f93 |
Lane conflict is structural: 3-T2's bumper cell sits ON 1-T3's walk lane, and a mineral-walking worker shoves (not passes through) a worker in its way — 1-T3 clears its own bumper. Untested lever if the owner wants to continue: switch 1-T3 to the south move much earlier (rf14) to cut the east detour — estimate stand f34/flip ~f80, i.e. matching at best, not beating.

## Teal TB stand + delayed return (owner 2026-11-21 14:39, one leg at a time)

Plan: after 2-T1's TA flip/return/deposit it PARKS at the legal stand TB+0.75E/+0.55N = (128.75,18.05) and waits (no SMART TB yet). 3-T2 mines TB, and its FIRST TB return is delayed to ~f100 (rf21 off the flip f79) so its SMART-Return walk north passes THROUGH the standing 2-T1 (head-on bump on the TB<->hatchery lane). Test 1 = both changes + telemetry; STOP the sequence if the return does not move straight through. Test 2 = adjust the stand point if it slides. Test 3 = time 2-T1's SMART TB to harvest/flip after 3-T2 vacates. Future: 1-T3 flips -> returns -> switches to TB (full teal rotation).
Booked (UseTealTbStandTest, SE Pattern JIT): w2 rows 7-8 replaced by a single terminal MoveRow(tb.X+0.75, tb.Y+0.55, rf0) (fires on the deposit edge like the old row 7). w3 = champion opening + AppendPatternTail with firstReturnDelay=21 (new optional param threaded through AppendPatternTail->AppendCycle; default -1 = flip-frame chain, all other callers unchanged).

## Teal TB stand TEST 1 RESULT (tealtbstand1_se_20261121144748.log, owner 14:39 request)

Booked/fired exactly as planned: W2 row 7 = Move rf0 -> (128.75,18.05) issued f92 (deposit frame, fires on deposit edge); W3 firstReturnDelay=21 -> SMART Return fired f100 off TB flip f79. Champion opening intact: 2-T1 TA flip f69, stand (126.906,19.341); 3-T2 TB flip f79.

- 2-T1: deposit f90-92 at hatchery rim, walks south f93, PARKED at (128.750,18.250) from f123. Stand point works (actual park 0.2u N of booked, legal, no slide).
- 3-T2: keeps harvesting TB to f95, SMART Return f100, walks north f96-115, deposits ~(127.5,21.68) f115, tail routes it to TA (pickup f188 at (127.146,19.369) = TA).
- THE MEETING: closest approach 0.66-0.69u at f105-107 on the TB<->hatchery lane.
  * 2-T1 (southbound): essentially straight line, ACCELERATED through the pass: 0.104 u/f at f104-105 -> 0.17-0.21 u/f sustained f109-123. Its pre-pass crawl south was the usual slow ~0.11-0.13 u/f.
  * 3-T2 (northbound): BENT WEST ~0.3u around f105-107 (x 128.0 -> 127.5), hugged x=127.5 to the corridor; small 0.17-0.21 blip f106-108. It routed AROUND 2-T1, did not pass through it.
- NET: the pass bought ~2 frames to the stand at most (arrival f123 either way) — they met mid-lane, not at the stand point.
| metric | champion | test 1 |
| 2-T1 TA flip | f69 | f69 (intact) |
| 3-T2 TB flip | f79 | f79 (intact) |
| 2-T1 park at stand | n/a | f123 at (128.75,18.25) |
| 3-T2 deposit | natural ~f79+chain | f115 (delayed rf21) |

AMBIGUITY on owner's stop condition ("If Test 1 results in T1 not moving straight thru T2 end testing and report"): two readings —
(a) the RETURN must pass straight through the stander: NO. 3-T2 bent ~0.3u west around 2-T1 at f105-107.
(b) the stander (2-T1) must hold a straight line as it moves to the stand: YES. 2-T1 did not deviate and got a 0.104 -> 0.17-0.21 u/f boost through the pass.
Owner ruling awaited before Test 2/3.

## Mineral unit-tag sources for mineral-walk commands (research, owner 2026-11-21 15:54)

Verified in live code + current dat (Version0.15, dumped via `--dump-dat`):
1. DAT (map played before): MawBaseLocationData persists mineral tags in StartingMinerals[startIndex][].UnitTag, MineralTagToIndex, MainMineralCargoPoints[].UnitTag, MiningTargetCrossTables[].Routes[].ResourceUnitId. The dat holds ONLY the last-played start's tags — the save (Program.cs WriteBaseDataSnapshot) overwrites the whole file after each non-flip68 game; InitialMapData's f0 scan can only tag the visible (own) start. Current 0.15 dat: start1 (NW) has all 8 tags (TA=4305977345 TB=4302045185 SA=4319346689 SB=4323278849 BB=4336910337 BA=4341891073 YB=4307025921 YA=4317511681); start0 (SE) empty. SE tags from the older 0.11-era dump (TA=4299423745 etc.) match today's live runs — pre-placed mineral tags are stable across games/days (seed-independent).
2. LIVE OBSERVATION (every frame, any map incl. never-played): ObservationManager.ClassifyNeutralUnit (ObservationManager.cs:469-487) copies every neutral mineral in observation.Observation.RawData.Units into Globals.CurrentObservation.Minerals[unit.Tag] (MineralDto: UnitTag, position, contents, IsVisible=DisplayType.Visible). SC2 keeps revealed neutrals in raw units as Hidden snapshots, so a mineral's tag stays available after its first reveal. At f0 only own-base minerals are present; enemy-base minerals appear only after vision.
3. NEVER-PLAYED PATH: InitialMapData single-pass scan tags only minerals within 9u of a start (InitialMapData.cs:458 multiMainMineralTags). Map-wide: MapLocationData.MineralPatches has all 124 mineral POSITIONS, no tags.
ISSUE PATH (already exists): WorkerInstruction rows carry TargetId=mineral tag; CreateInstructionGatherAction (BabySharkMiningManager.cs:9164) issues HARVEST_GATHER/SMART with TargetUnitTag=mineralTag = mineral walk when out of range. Precedent: BuildBumpInstructions (BabySharkBuildManager.cs:1338-1362) books Gather rows with TargetId=walkMineral.UnitTag from teamAssignment.Minerals, with explicit UnitTag==0 guard + fallback log.
GAP: enemy-base minerals have NO tag in the dat and none at f0; the only valid ID source is Globals.CurrentObservation.Minerals after reveal, matched by position against MapLocationData.MineralPatches.

## 3-T2 NW mineral-walk test RESULT (t2nwwalk_se_20261121161121.log, owner 2026-11-21 16:08)

Booked (UseT2NwWalkTest, terminal two-row W3 book): [0] GatherRow SMART -> NW TA tag 4305977345 (KNOWN test-only ID from Version0.15 dat, dumped today); [1] ReturnRow(tbTag, rf110) non-queued. Seeded + fired EXACTLY: f100 command=SMART targetTag=4305977345 queued=false; f110 command=SMART targetTag=4350803969 (= our hatchery, resolved via 3-T2's TB mining target — the Return-row path works).
- ALL 12 workers start f0 with the engine-default ability 1183 order (harvest-gather, inert if left alone — 3-T2 stood at (128.430,18.347) f0-110 with it).
- THE WALK DID NOT MOVE THE WORKER: positions f100-110 identical to 4 decimals, ability stayed 1183. The command WAS issued (LogMiningCommands is the single funnel every issued command flows through, BabySharkMiningManager.cs:10480). Game received SMART->4305977345 and produced no movement in 10 frames.
- THE RETURN WORKED: f110 SMART->hatchery, ability 1183->16 at f111, worker walked south toward the hatchery at ~0.15-0.17 u/f.
CONCLUSION: booking + issue path is proven end-to-end (both rows, exact frames, correct hatchery resolution). A mineral walk to a FAR/UNSEEN mineral tag produced zero movement — candidate causes: (a) orders to units outside vision are dropped by the engine (NW base unscouted at f100), or (b) the NW tag is not valid in this SE session (per-session tag assignment). DISCRIMINATOR (not yet run): same two rows, walk target = own-base BB 4337958913 (the tag 2-T1's proven f0 walk uses). If BB walks -> mechanic works, remote/fog tag is the problem -> runtime resolver must wait for scout vision. If BB also fails -> mid-game walk-row issue.

## 3-T2 NW mineral-walk test 2 RESULT — WALK WORKS WITH LIVE TAG (t2nwwalk2_se_20261121170237.log)

Root cause established (owner's own f100 raw-unit dump): far-base mineral tags are PER-SESSION. Own base = dat tag range (4.3e9, stable across games — all mining works). Far base (NW when playing SE) = 8.79e9 range, differs per game instance; the NW dat tag 4305977345 is only valid when playing FROM NW. Raw observation carries EVERY mineral map-wide from f0 (static neutrals), so live tags are resolvable at booking time.
FIX (UseT2NwWalkTest branch, MagannathaSeFlip68Build): resolve the walk target LIVE at booking — NW TA = 180° rotation of SE TA about (76,76) = (25.00,133.50), nearest observed mineral within 3u. Booking log: `[T2NW] walk target resolved: rotatedTA=(25.00,133.50) pos=(25.00,133.50) tag=8813805569 dist=0.00`. Unresolved -> tag 0 -> row no-ops loudly (no invented fallback).
Booked + fired exactly (5 rows): Move f0 (124.5,21.5), Move f8 (128.5,18.1), SMART TB f24, SMART walk->8813805569 f100, SMART Return->hatchery f110 (non-queued).
RESULT:
- Champion intact: 2-T1 TA flip f69 @ (126.906,19.341); 3-T2 TB flip f79 @ (128.332,18.370).
- f100 walk: worker ACCELERATED to cruise 0.174 u/f (DroneCruisePerFrame 0.176) heading W/NW — the mineral walk MOVES with a live far-base tag. (Dat tag = zero movement, proven in test 1.)
- f110 return: turned f111, walked NE, decelerated into the hatchery rim (126.94,21.64) by f127 — deposit.
- Post-book engine epilogue: by f1220 3-T2 PICKED UP at (24.431,132.658) = the NW TA — after the deposit the engine resumed the interrupted gather and the worker eventually walked the whole way to NW and mined it.
CONCLUSION: runtime ID resolution by position works end-to-end; a mineral walk to a correctly-resolved far-base mineral moves at full cruise. The dat-tag failure was purely the per-session far-base tag block.

## Mineral-walk pathing law (owner 2026-11-22 08:21)

A mineral walk (SMART/HARVEST_GATHER to a mineral unit) does NOT move the worker straight toward the mineral's x,y — it moves the worker along the SHORTEST PATH to the mineral from the worker's CURRENT position. Consequence observed in the NW-walk test: from the SE base, the shortest path to an NW mineral routes toward THE RAMP first — the f100-f110 telemetry showed the worker heading west at cruise (toward the ramp) rather than northwest straight at the target. All mineral walks share this: the direction of travel is whatever the shortest path from the current position dictates, not the mineral's bearing.

## T2 NW-aim sidestep test RESULT (t2nwaim_se_20261122085222.log, owner 2026-11-22 08:46)

SPEC: instead of the NW mineral walk, T2 aims NW just enough to miss T1's corridor — at ~f107 T2 one drone width (0.75u) west of T1, so T1 reaches TB asap.
Booked/fired exactly (W3): Move f0 (124.5,21.5), Move f8 (128.5,18.1), SMART TB f24, MOVE f98 -> (127.13,20.39) [0.75u west of T1's measured f107 corridor pos (127.884,20.386) from t2nwwalk2], SMART Return f110 (non-queued). W2 = untouched champion.
- Champion intact: TA flip f69 (126.906,19.341), TB flip f79 (128.332,18.370).
- T2 transited NW f98-110, parked (127.312,20.181) at f110, then the f110 return walked it north (hatchery-ward) from f110 on.
- THE PASS: closest approach 0.745u at f107 -> 0.726u at f108 -> then opening. West offset: 0.585u at f107 (still transiting), 0.779u at f109 (parked). T1 did NOT bend — its path stayed within ~0.15u of the t2nwwalk2 reference the whole leg (unlike Test 1 where the returner bent 0.3u west around the stand).
- METRIC: T1 first TB pickup f178 @ (128.367,18.353) — vs f175 in t2nwwalk2 (reference: T2 left entirely on the NW walk at f100). NO GAIN, 3f slower (single samples, no variance baseline).
- KEY CONTEXT: T1's post-deposit leg is a slow harvest-walk (~0.11-0.14 u/f f96-125, SMART-TB position-gated deceleration leg), not cruise — pass interactions are small vs that leg's own variance (T1's own f107 position varied 0.19u between the two runs).
VERDICT: sidestep meets the geometric spec (one drone width west, no bend) but does not speed T1 vs T2 simply leaving the corridor. Tunables if pursued: fire rf96 to be fully parked by f107; the real limiter is T1's slow final leg.

## T1 return-leg sweep RESULT — 20 runs, champion f92 floor UNBEATEN (owner spec 2026-11-22 11:04)

SPEC: "Smart Returns at f91 thru f87, then extend the Move thru point by 0.176 increment longer so the worker runs into the hatchery ... then 2 times 0.352 and 3 times 0.528 with Frame Sweeps. The metric is What frame T1 returns Cargo at the hatchery." = 4 extensions {0, 0.176, 0.352, 0.528} x 5 return frames {91..87}.
MECHANISM (plumbing): `--t2ret=N` / `--t2ext=U` args -> Settings.T2MoveExt/T2ReturnFrame -> JitFirstReturnBump branch overrides W2 rows 4/5 ONLY when T2ReturnFrame >= 0 (champion book untouched otherwise). Row 4 move-thru extended U units along the unit vector JIT->hatchery. Row 5 = ReturnRow NON-QUEUED with RequireFrame=N.
CRITICAL MECHANICS FACT: WorkerInstruction.RelativeFrame is measured from InstructionStartFrame (the last wait/passage = the f69 flip), NOT the absolute game frame — booking rf=91 fired at f160 (69+91) in the first probe. RequireFrame (default -1, manager ~line 2738) is the ABSOLUTE game-frame floor. Absolute-frame sweep rows must use RequireFrame.
SIDESTEP OFF for the battery (UseT2NwWalkTest => false, result recorded 2026-11-22 10:23: meets geometry, no gain) so telemetry is clean.
VALIDITY: all 20 runs TA flip f69 @ (126.906,19.341) — champion choreography intact. Ext targets booked + fired exactly ([T2SWEEP] line + row W2 [4]/[5] dumps in every log).
DEPOSIT-FRAME TABLE (cell = frame idx=7 MOVE fired = deposit edge; champion queued-return floor = f92):
            ret f91  ret f90  ret f89  ret f88  ret f87
ext 0       100      102      100       98       97
ext 0.176   101       99       99       98       97
ext 0.352    98       98       97       97       96
ext 0.528    96       96       96       95       96
BEST CELL: ext 0.528, ret f88 -> deposit f95 = 3 frames WORSE than the f92 champion floor. Every one of the 20 variants loses.
PATTERNS: (1) monotonic in depth — each +0.176 ext buys ~2-3 frames (deeper target = worker is ~0.18u closer to the hatchery at the SMART frame). (2) return-frame sweet spot f88 (f87 loses 1 frame at ext 0.528: 96 vs 95 — SMART fired while still at cruise wastes the turn geometry). (3) A non-queued SMART Return fired mid-cruise costs a hard brake + turn (~7-9 frames from SMART to deposit even 0.55u from the rim); the champion's QUEUED return chains at move completion (f92) with zero gap.
MECHANISM CONFIRMED (best run e0.528/f88 telemetry): cruise toward (127.53,21.61) f84-88, SMART f88 from (127.455,21.078), decel-turn to the rim (127.46,21.63) f94, deposit f95. The queued champion avoids this entirely by construction.
DOWNSTREAM (best cell only): T1 first TB pickup f184 @ (128.367,18.353) — vs f175 in t2nwwalk2 reference (that reference had the sidestep ON; sidestep OFF baseline not re-measured this session).
VERDICT: the f92 deposit floor is engine-pinned for the QUEUED-return champion. No non-queued later-SMART / deeper move-thru combination in the tested grid beats it. The queued return's f87-91 "braking" is not lost time — the worker arrives at the JIT point and deposits the same frame the brake completes.
Logs: BabySharkBot/test-runs/t2sweep_e{0,0.176,0.352,0.528}_f{91,90,89,88,87}.log (seed 3, 2026-11-22 ~11:15-11:35).

## T1 return-chain TEST 1 RESULT — "Smart Harvest while carrying" bounces (t1chain1/t1chain2, owner spec 2026-11-22 12:22)

SPEC TEST 1: T1 row 4 = legal rim move (2.875 from hatchery center on the champion ray) on the flip frame; row 5 = +0.528 deep move-thru at ABSOLUTE f77; row 6 = SMART Harvest TB at ABSOLUTE f90. 3-T2's post-flip command = MINERAL WALK to BB (replaces the SMART Return; T2 leaves the corridor, taps BB cargo, mines BB). Metric: frame T1 flips TB (its first TB pickup).
BUG FOUND + FIXED: the W3 chain branch was shadowed by `UseReturnMoveThru => true` (ON in the Pattern JIT build) — t1chain1 ran W3 = the corridor book. Moved the chain branch ABOVE UseReturnMoveThru; t1chain2 = true config (W3 = 5 rows, SMART->BB fired f79 on the TB flip edge).
COMMANDS FIRED EXACTLY (t1chain2): W2 row 4 MOVE f69 -> legal (127.53,21.63); row 5 MOVE f77 -> deep (127.53,21.61); row 6 SMART->TB f90; W3 SMART->BB f79.
T1 ABILITY TRACE (the verdict): f69 1183->1184 (TA pickup, carrying); f77 1184->16 (move manifests — the engine-pinned stand f69-76 held, legal move did NOT produce a kick); f91 16->1183 (the f90 SMART->TB manifests as GATHER, worker still carrying); f117 1183->1184 (arrived at TB CARRYING — engine refuses the gather, flips to return WITHOUT pickup); f153 1184->1183 (deposit done at the hatchery, flipped to gather); f234 1183->1184 + PICKED UP — FIRST TB PICKUP f234.
METRIC: T1 TB flip f234 — 59 frames WORSE than the champion f175. T2's corridor presence was irrelevant: t1chain1 (T2 in corridor, wrong book) and t1chain2 (T2 on the BB walk) produced IDENTICAL f234.
ENGINE LAW (new, recorded): a SMART HARVEST (1183) issued to a CARRYING worker does NOT chain deposit-first. It walks to the mineral, bounces (1183->1184 at contact), returns to the hatchery, deposits, then walks back out — a ~140-frame three-leg bounce. ONLY a SMART RETURN (1184) deposits on the way. Also: a MOVE into the hatchery footprint while carrying does NOT deposit (presses the rim, nothing else) — the +0.528 press by itself is not a deposit mechanism.
GEOMETRY: T1 cruised rim-ward f77-92 (~0.15 u/f accelerating to cruise), reached the rim f92, TB stand f112 — the launch-from-f77 leg works; the loss is entirely the f117-234 bounce (TB touch -> hatchery -> TB).
CONCLUSION: Test 1 as literally spec'd fails on the engine's gather-while-carrying semantics. The chain needs row 6 = SMART RETURN (deposit) at f90, then the proven champion TB tail (MOVE -> TB SMH on the deposit edge + position-gated SMART TB). Ceiling argument: deposit cannot happen before the rim arrival (~f92-93 from an f77 launch), so the champion's f92 deposit / f175 TB pickup is near the physics floor for a single-worker chain; the sweep variable that can still pay is the DEPARTURE-side geometry (where on the rim the deposit lands -> TB leg length/angle).

## T1 return-chain TEST 1 CORRECTED (SMART Return f88) — t1chain3, owner spec 2026-11-22 17:08

FIX over t1chain2: row 6 = SMART RETURN (ReturnRow taTag, NON-QUEUED, RequireFrame 88 — owner: "Frame 90 is too late, try 88") + champion TB tail (HandoffWait -> MOVE TB SMH on the deposit edge -> position-gated SMART TB). t1chain2's SMART HARVEST while carrying was the 140-frame bounce (below).
COMMANDS FIRED EXACTLY: MOVE f69 -> legal rim (127.53,21.63); MOVE f77 -> deep +0.528 (127.53,21.61); SMART Return->hatchery f88; MOVE -> TB SMH (128.39,18.48) f96 on the deposit edge; SMART TB f127 (gated, within 0.25 of stand).
ABILITY TRACE: f77 1184->16; f89 16->1184 (the f88 SMART manifests); f96 1184->1183 + HandoffWait passes = DEPOSIT f96; f97 move manifests; f127 gated SMART TB.
METRICS: deposit f96 (champion f92 — the non-queued mid-cruise SMART brake costs the same ~4f the sweep measured); T1 first TB pickup f178 (champion reference f175 had the sidestep ON; sidestep-off baseline never measured, but the post-deposit leg is 82f vs champion's 83f — IDENTICAL).
CONCLUSION: the corrected chain works end-to-end with no bounce, but cannot beat the champion: deposit is bounded by rim arrival (~f92-96 from an f77 launch) and the post-deposit TB leg is the same 82-83 frames because the deposit lands at the SAME south-rim cell regardless of the move-thru point (the skew the owner identified 11:47 — the engine's return path resets position; the extension only buys deposit timing, never TB-leg position). The only remaining lever on this leg is the DEPARTURE-SIDE geometry: shifting the pre-SMART trajectory EAST toward TB's ray so the deposit/departure lands on a TB-side rim cell.

## T1 outbound = engine speed-mining path RESULT — t1chain4, owner spec 2026-11-22 17:26

SPEC (owner): "The goal is mining TB asap... T1 would normally be just a frame or two in front of the pack and it is almost 2u closer to the Hatchery. So wouldn't the correct choice be for it to travel the Speed mining path to TB since that will involve being at zero speed and building up." — replace the post-deposit MOVE -> TB SMH-ray point with a NoCondition SMART TB on the deposit edge so the ENGINE paths the leg (the exact pack trajectory, built for zero-speed build-up).
CHANGE: chain rows 8/9 (MOVE SMH + position-gated SMART) -> single GatherRow(tbTag, -1, noCondition: true). Fired exactly: SMART TB f96 (deposit edge, same as the move row fired).
METRIC: T1 first TB pickup f176 — 2 frames better than t1chain3's straight-move f178, 1 frame off the f175 t2nwwalk2 reference (single samples).
TRAJECTORY A/B (both runs identical until f117): same south lane f96-116, then the straight-move run overshoots EAST to (128.385,18.477) at f126 and settles back, while the engine path holds x~128.32 and walks straight into the TB cell — reaches the stand ~3f sooner and harvests 2f sooner.
SPEED PROFILE of the outbound (both variants): zero-speed build-up f96-105 (~0.055 u/f), cruise ~0.14-0.15 u/f f105-123, final-approach slowdown into the cell. Total ~3.35u in ~80f from the deposit. The zero-speed build-up after a deposit costs ~10-15f vs a cruising worker — a deposit inherently parks the worker.
CONCLUSION: the owner's call is right and worth 2 frames. New chain shape = f69 legal rim move -> f77 +0.528 deep move-thru -> f88 SMART Return -> deposit-edge NoCondition SMART TB (engine path). Still-open lever (owner's axis): sweep the PRE-RETURN trajectory laterally from the champion ray toward TB's SMR bearing so the deposit/departure lands on a TB-side rim cell.

## CORRECTION (owner 2026-11-22 17:57, step-through evidence) — the champion's speed is KICK-ASSISTED; straight-to-hatchery is NOT shorter

The agent's earlier framing ("deposit is bounded by rim arrival ~f92-96 from an f77 launch, the champion is near the physics floor") was WRONG and must not be repeated. Correct understanding:
- 1-T3's press DOES accelerate 2-T1. Measured no-kick baseline: T1 arrives the hatchery ~f106-109 (matches Nov-20 jitplant evidence: kick-killed variant arrived f105 vs champion f97). The champion's f92-97 deposit is 7-9 frames of kick assistance, not plain rim arrival.
- Therefore the straight-to-hatchery / engine-pathed line is NOT the shorter path — it normally runs 7-9 frames LONGER because it lacks the acceleration. Recommendation retired: do not propose straight-to-hatchery or "physics floor" arguments for this leg again.
- Owner's live step-through (17:57): Y1 (yellow, going essentially straight to the hatchery) was only HALF WAY there in the time T1 took a LONGER line and arrived. The yellow kick (12-Y3) does not appear to deliver the same acceleration as teal's — yellow geometry/mirror suspected (code note from Nov-20: "possibly clockwise in mirrored spots like Y1"; jitplant2 started WEST).
- Chain tweak same message: T1 SMART Return moved f88 -> f89 — owner: f88 "turns into the Hatchery too soon".
- Open question for the sweep: since the kick is load-bearing, the +0.528 deep move-thru must be evaluated TOGETHER with T3's contact (they interact at the launch), not as an independent variable.

## T1 chain simplified: +0.528 moved to the flip frame, f77 row eliminated — SAME RESULT (t1chain5a vs 5b, owner spec 2026-11-22 18:05)

Owner hypothesis: booking the deep move-thru directly at the flip frame should match the two-move chain (legal f69 -> deep f77), since the f69 move manifests ~f77 anyway.
A/B (both with SMART Return f89, engine-pathed SMART TB tail):
- 5a (two-move): MOVE f69 legal (127.53,21.63); MOVE f77 deep (127.53,21.61); SMART Return f89; deposit f96; TB pickup f175.
- 5b (single deep move at f69): MOVE f69 deep (127.53,21.61) — queued behind the auto-return exactly like the legal move was (ability trace IDENTICAL: f69 1183->1184, f77 1184->16, f90 16->1184, f96 deposit); SMART Return f89; deposit f96; TB pickup f177.
VERDICT: SAME result — deposit f96 identical, ability transitions frame-identical; TB pickup differs by 2f (f175 vs f177), inside the ±1-2f run variance of the engine-pathed outbound (t1chain4 = f176 same config). The f77 row was redundant. Kept shape (owner 18:05): row 4 = flip-frame MOVE DIRECTLY to +0.528 deep point; row 5 = SMART Return f89 non-queued; HandoffWait; NoCondition SMART TB (engine path). Also recorded: SMART Return booked f88 vs f89 made no deposit difference (both manifest f90, deposit f96) — the engine's next-frame manifest lag dominates sub-frame booking differences.

## Facing telemetry + CW-nudge test — direction FIXED, frame NOT banked (t1chain6, owner spec 2026-11-22 18:19)

Facing logged (TELEMETRY76 now prints facing=, radians 0=East CCW+; owner research: no API turn-force, waypoint trick only — issue a short move offset to the desired side, then the real command once rotating).
MEASURED WRONG TURN (facing1.log / t1chain5b): the LAUNCH turn (f77, facing 4.823=SSW -> target bearing 1.34=NNE) already picks the shorter arc (CCW through east, 161 deg) — OPTIMAL, no loss. The loss is POST-DEPOSIT: facing ~1.515 (N) at the rim, engine sweeps CCW through WEST to the TB bearing 5.0 rad (~197 deg) instead of CW through east (~163 deg) — ~34 deg extra at 0.57 rad/frame ~= 1 frame.
Also measured: a CCW BLIP during the deposit itself — facing 1.515 -> 2.653 (152 deg) across f94-96, BEFORE the SMART TB resolves. From 152 deg, CCW to 284 deg IS the shorter arc — the blip pre-commits the wrong direction.
CW-NUDGE TEST (t1chain6): row 7 = MOVE 0.5u at bearing 0.55 rad from the deposit cell (127.96,21.89 — hatchery-legal, dist 2.65) on the deposit edge; row 8 = SMART TB rf=+1. Fired exactly (MOVE f96, SMART f97). Facing trace: f98 0.470, f99 5.903 — rotating CW through east, arriving at TB bearing 5.055 by f100 and holding. DIRECTION FIXED: 163 deg CW, the short way.
METRIC: TB pickup f177 — UNCHANGED vs f177 without the nudge. The +1 frame issue delay (SMART now fires f97 not f96) cancels the ~1 frame rotation saving: the extra rotation happened inside the zero-speed acceleration ramp where the worker covers almost no ground either way.
CONCLUSION: the wrong-direction turn is real and fixable with the waypoint trick, but its frame cost is masked by the post-deposit acceleration ramp. The true commit point is the f94-96 CCW blip DURING the deposit — whatever rotates the worker while the return completes. Interrupting it is impossible (a move before the deposit edge cancels the deposit); pre-committing via a queued nudge chains at the same f96.

## QUEUED face-east + SMART Return f87 — blip killed, direction correct, pickup f177 (t1chain7/8, owner spec 2026-11-22 18:29)

SPEC: SMART Return at f87 + a QUEUED face-east move issued the same frame.
t1chain7 (SMART TB at deposit+2): return f87 + queued MOVE east (128.13,21.63) both fired f87. Facing trace: the CCW blip at the deposit is GONE — the queued east order starts the instant the deposit completes (f96 facing 0.761 = already 47 deg rotated CW), locks TB bearing 5.05 by f100 via the short CW arc. Mechanism PERFECT — but pickup f179: the rf=2 issue delay cost 2 frames, exactly cancelling the rotation saving (same lesson as the nudge test).
t1chain8 (SMART TB at deposit+0, rf=0): SMART TB fired f96, replacing the queued east move the same frame — facing already CW-committed (0.761 at f96), rotation continues to TB bearing by f98. Pickup f177 — matches the best chain result but no better.
RUNNING TABLE (T1 TB pickup, single samples, seed 3): champion ref f175 (sidestep on) / 5a f175 (f89 two-move) / chain4 f176 (f88) / 5b,6,8 f177 / chain7 f179 / t1chain2 bounce f234.
KEY STRUCTURAL FACT: the deposit is f96 for EVERY non-queued return variant (f87/f88/f89 identical) — the mid-cruise SMART brake costs ~4f vs the champion's f92, whose QUEUED return chains at move completion with zero brake. And a queued return behind the +0.528 UNREACHABLE point would never fire (the move never completes) — the champion's reachable 3.125 point with its f87-91 brake is the price of chaining. RESIDUAL IDEA (not yet run): reachable LEGAL rim point (2.875) move-thru + QUEUED return (chains on completion ~f94, no brake) + queued face-east + SMART TB rf0 — could deposit ~f94-95, beating f96 by 1-2.

## T1 straight-line hatchery->deposit->TB (t1chain9, owner spec 2026-11-22 19:15) — NEW BEST f174

SPEC: "T1 has no move command after the Deposit... T1 is not even Close to the Shortest possible Path to Mining TB. If we made 0.5N/0.75E of TB the Target Line Then the deposit should be in a straight line to the Hatchery."
CHANGE (W2/canon-T1 chain rows): row 4 flip-frame MOVE target = +0.528-deep point ON the line hatchery -> (TB+0.75E/+0.5N) = hatch + unit(TBtarget-hatch) x (ReturnThruStandOffset-0.528=2.597) -> (127.99,21.95) seed 3, so the rim press + deposit land on that line. Row 5 SMART Return f87 non-queued (kept). Row 7 = MOVE -> (128.75,18.00) on the deposit edge (the post-deposit move the owner said was missing). Row 8 = position-gated SMART TB (champion row-8 shape, tol 0.25). QUEUED FACE-EAST ROW DROPPED (not owner-ordered, flagged in report): with the straight line the approach facing equals the outbound bearing, no turn to fix.
Booked exactly ([T1CHAIN] straightLine deep=(127.99,21.95) returnFrame=87 tbMove=(128.75,18.00)); fired exactly: MOVE deep f69, SMART Return f87, MOVE (128.75,18.00) f96 (deposit edge), SMART TB f127 (gate passed, worker within 0.25 of stand).
DEPOSIT: f95-96 (worker reverses y at f96) — same as every non-queued-return variant.
FACING TRACE f90-99: north (1.578) through f95; CCW rotation 1.578 -> 2.718 -> 3.808 -> 4.382 -> settles 4.963 (284.4 deg) by f99 = the outbound bearing to (128.75,18.00) ~286 deg — ON THE LINE. The wrong-direction CCW arc still occurs but overlaps the launch (worker already moving south by f97) — the face-east crutch was indeed unnecessary.
METRIC: T1 FIRST TB PICKUP f174 — NEW BEST (champion f175, prior chains f176-179). Steady state after: 1184 return f217 (43-frame harvest), then ~122-frame cycles.
ANOMALY (unresolved, reported honestly): T1 stood at the stand point (128.750,18.250) — 1.06u from TB center — in contact facing the mineral (facing 3.927=225 deg from f129) with live ability 1183 from f128, but the PICKUP did not happen until f174 (46-frame contact window). TB was free from ~f88 (T2 physically left after ~9 harvest frames; T2's booked SMART->BB tour walked it NE toward BB, BB pickup f257). The champion run shows the SAME ~50-frame arrive->pickup gap (engine-pathed SMART, contact ~f125, pickup f175), so the gap is NOT caused by this path change — but its mechanism is unproven (no telemetry past f130; candidates: out-of-range 1183 silently waiting until a steady-state re-issue at the pickup boundary, or a mineral scheduling gate). RESIDUAL TEST: fire the gated SMART only when the worker is INSIDE harvest range (tighter gate / closer stand), or issue SMART TB as NoCondition at deposit+0 with the straight-line move row still in place (engine paths into range).

## SMART TB at absolute f120 (t1chain10, owner spec 2026-11-22 19:27) — NEW BEST f170

SPEC: "That run should have a frame 120 Smart on TB."
CHANGE: row 8 SMART TB = NoCondition + RequireFrame=120 (absolute floor only — manager line ~2738 breaks the row until the absolute frame; NoCondition passes every other gate). Replaces t1chain9's position gate (tol 0.25), which fired f127 and left the worker standing 1.06u from TB center in a 46-frame contact stall.
Fired exactly: SMART TB f120 (Mining Command), ability 16->1183 f121. Everything else identical to t1chain9 (deep move f69, SMART Return f87, MOVE (128.75,18.00) f96).
METRIC: T1 first TB pickup f170 (was f174) — NEW BEST. Pickup pos (128.379,18.312): the f120 SMART DID re-path the worker into closer range (0.60u from TB center vs t1chain9's 1.06u static stand), but a ~45-49-frame contact->pickup window REMAINS (1183 live from f121, pickup f170).
T2 unchanged: TB pickup f79, physically leaves ~f88 on the booked SMART->BB tour (ability 1184 f79 -> 1183 f87 -> 1184 f132 -> 1183 f166 -> BB pickup f257). TB free from ~f88; nothing else books or steady-states onto TB (verified: no other worker's ability transitions touch it).
OPEN: the residual ~45f window is NOT pathing (worker in range, facing the mineral, ability 1183 live) and NOT occupancy (TB free since f88). Suspects: (a) these long PURIFIERMINERALFIELD750 minerals gate re-attachment to a harvest-cycle boundary (~45f after the previous attach at f79 -> ~f124-170), or (b) the 1183 on a non-carrying worker bounces once per ~45f cycle. Diagnostic: TELEMETRY76 window widened 130 -> 180 (TEMP, log-only) to watch T1 f130-170 directly.

## DIAGNOSTIC VERDICT: the ~45f contact->pickup window is the mineral's own harvest handshake, not pathing/occupancy (t1chain11, telemetry widened to f180)

T1 per-frame trace (t1chain11, same config as t1chain10): f122 arrives TB cell (128.379,18.312) with 1183; f124-168 FROZEN in position, facing 4.275 rad = EXACTLY the bearing to TB center (delta (-0.379,-0.812) -> 245 deg), order [1183] live the whole time; f170 ability flips to 1184 = pickup.
CROSS-RUN LAW (fits all 7 samples): pickup = worker-first-in-harvest-position + 45-46 frames. t1chain10/11 arrival f124 -> f170; t1chain9 f128 -> f174; champion ~f130 -> f175; 5a ~f130 -> f175; chain4 ~f131 -> f176; t1chain8 ~f132 -> f177; t1chain7 ~f134 -> f179. Champion's TB was FREE since ~f79 (proper 45f flip) and its worker STILL waited arrival+45 — so the wait is NOT mineral-cycle occupancy. It matches the same 45-frame number as the flip cycle and the first-game attaches (T1 SMART TA f13 -> pickup f69; T2 SMART TB f24 -> pickup f79): these NEUTRAL_PURIFIERMINERALFIELD750 long minerals run a ~45-frame per-worker harvest handshake (in-position -> cargo). No command-side fix exists; the only lever on first-TB-pickup is arrival time, and the f96-launch straight-line leg is already near-cruise (4.6u in 28f = 0.164 u/f vs 0.176 cruise).
PRACTICAL CONCLUSION: f170 is the floor for this leg given T2's f79 TB pickup. An earlier T1 arrival would require an earlier deposit (the f92 queued-return champion shape, which trades deposit time) — net wash per the sweep table (deposit floor f95+ non-queued). TELEMETRY76 reverted to <= 130.

## CORRECTION (owner 2026-11-22 19:33): it is not a stall — mining a mineral takes 45 frames

The agent's "harvest handshake" framing above was overcomplicated. Owner's statement, which the data confirms: THERE IS NO STALL. T1 sat at TB f125-170 because that IS mining — it takes 45 frames to mine a mineral, and the pickup event fires at the end of the 45 frames (cargo gained when the mining completes, not at first contact).
Consistency check across the run: T2 SMART TB f24 -> pickup f79 = walk ~10 + 45 mining. T1 SMART TA f13 -> pickup f69 = walk ~11 + 45. T1 TB: in position f125 -> pickup f170 = 45. The earlier "flip after 45 harvest frames" knowledge is the same fact viewed from the mineral side: the mineral frees when the miner's 45 frames complete.
CONSEQUENCE for the TB leg: pickup = arrival + 45, always. The only lever on "TB mined sooner" is ARRIVAL time: deposit earlier and/or a faster outbound leg. Current: deposit f96, arrival f125 (near-cruise), pickup f170. A queued-return shape that deposits at f92 (champion) would shift arrival/pickup ~4 earlier IF its brake cost doesn't eat the gain — that comparison is now a clean A/B: same straight-line TB leg + SMART timed off the earlier deposit.

## SMART Return frame sweep on the straight-line leg — later is NOT better (owner spec 2026-11-22 19:41)

SPEC: test a LATER T1 SMART Return — longer distance to TB, so the hatchery SMART should correspond later; metric = T1 position at f119 (closer to TB), which sets up the f120 SMART TB. Owner suspected f88/89 was too soon.
MECHANISM OBSERVED (deposit reversal trace): the SMART Return manifests 1-2f after issue and the deposit completes ~f96 for EVERY frame tested (87/89/91/93/95) — the worker rides the row-4 move toward the deep point and is already pressed at the rim when the SMART lands, so a later frame does NOT delay the deposit; it only changes WHERE the worker is when the SMART interrupts the move (f94 x: ret87=127.664 -> ret95=127.921, deeper east press).
METRICS (seed 3, all with f120 SMART TB):
- ret=87: f119 pos (128.453,19.068), dist TB 1.632, pickup f170
- ret=89: f119 pos (128.476,19.041), dist TB 1.613, pickup f170
- ret=91: f119 pos (128.446,19.224), dist TB 1.781, pickup f171
- ret=93: f119 pos (128.467,19.212), dist TB 1.775, pickup f171
- ret=95: f119 pos (128.491,19.167), dist TB 1.738, pickup f171
VERDICT: the owner's suspicion is NOT supported — 87/89 are the sweet spot (pickup f170), 91+ loses a frame (f171) and sits FARTHER from TB at f119. The f119 spread is small (1.61-1.78u ~ 0.16f of cruise) because the deposit anchors at ~f96 in all variants; the post-deposit walk is already near-cruise, so the return-frame lever is nearly exhausted. The leg's floor stands at pickup f170 = arrival f125 + 45 mining.
SWEEP PLUMBING: --t2ret=N now drives the chain's SMART Return (Settings.T2ReturnFrame, default -1 -> 87); the [T1CHAIN] log prints the active frame.

## QUEUED return on the straight-line leg — NEW BEST pickup f167 (t1chain12, owner spec 2026-11-22 19:48 "worth a try")

SPEC: test the queued-return deposit-f92 shape with the straight-line TB leg.
CHANGE (--t1queued): row 4 = flip-frame MOVE to the REACHABLE 3.125 stand point ON the hatchery->TB line (128.09,21.43); row 5 = QUEUED SMART Return (chains at move completion, zero brake — the deep 2.597 point is UNREACHABLE so a queued return behind it would never fire; 3.125 is the closest legal stand). Rows 7-8 unchanged (MOVE TB+0.75/+0.5 on deposit edge, SMART TB f120).
NOTE: --t1queued had to be added to IsHarnessArg (Program.cs) — a non-whitelisted arg sends the bot down RunLadder with port 0 ("Connecting to 127.0.0.1:0"). The two earlier failed attempts (blamed on the owner's SC2 — WRONG, corrected) were this.
TIMELINE (all from telemetry/commands): MOVE+queued Return both issued f69; worker CRUISES (no brake) to the stand, arrives (128.087,21.426) f90 = the booked point exactly; queued return fires on completion, ability 16->1184 f91, deposit f92-93 (northmost y=21.741 f92); row-7 MOVE fires f93; facing settles 4.851 rad (~278 deg = outbound bearing, on the line) by f95; f119 pos (128.645,18.605) = dist TB 1.28 (vs 1.61-1.63 for the f87 non-queued variants — MUCH closer); SMART TB f120 -> 1183 f121, in position (128.605,18.354); pickup f167 = position+46.
METRIC: T1 first TB pickup f167 — NEW BEST (non-queued best f170, champion f175). Deposit f92-93 vs f96 bought 3 frames end-to-end, exactly the deposit delta, because pickup = arrival + 45 and the outbound walk was already near-cruise.
OPEN LEVERS: (a) stand-offset micro-sweep 3.125 -> 3.0/2.95/2.9 (2.875 = rim contact, the closest legal stand; each 0.1u ~ 0.5 frame on the press walk); (b) the f93-94 deposit bounce (ability 1184->1183->16 across f93-94 before the row-7 move manifests) costs ~1 frame.

## Stand-radius sweep for the queued-return point — CHAMPION r=2.95, pickup f166 (owner spec 2026-11-22 20:22)

SPEC: sweep the queued-return stand radius (3.125 -> 2.875 rim contact) to crown the champion.
RESULTS (seed 3, --t1queued, T1 first TB pickup): 3.125 -> f167; 3.0 -> f167; 2.95 -> f166; 2.925 -> f166; 2.9 -> f167; 2.875 (rim contact) -> f167. The move still COMPLETES at 2.875 (rim contact is a legal arrival, queued return fires) but gains nothing.
CHAMPION: r = 2.95 (2.925 ties at f166; 2.95 chosen as the middle of the winning pair). The whole landscape is +/-1 frame — the press walk is ~1.8u and the radius shift moves at most ~0.25u (~1.5 frames of cruise), partially absorbed by the engine's arrival/press behavior.
PLUMBING: --t1stand=U drives Settings.T1StandOffset (default -1 -> ReturnThruStandOffset 3.125).

## T2 A/B return move + head-on pass telemetry (t2ab-colmission, owner spec 2026-11-22 20:22)

SPEC: with the champion stand (r=2.95), put 3-T2 back in the corridor: after its TB flip, MOVE to the A/B return point +0.528 move-thru (TB->TA pair) instead of the BB mineral walk, and see what the collision looks like with T2 moving to the hatchery area and 2-T1 moving to TB.
BOOKED ([T2AB] moveTo=(127.46,21.61) jit=(127.45,21.08)): 3-T2 row 4 = MOVE to the TB->TA JIT pair return point (JitPairReturnPoint(tb, ta, r=3.125) biased 0.30 toward TA, extended 0.528 toward the hatchery) — fired on the TB flip edge f79, terminal book (T2 stays CARRYING; a MOVE does not deposit).
HEAD-ON PASS (per-frame telemetry, both workers): T2 leaves TB ~f88 heading north (facing ~1.6-2.0), parks at (127.456,21.607) by f118. T1 leaves the deposit ~f94 heading south (facing 4.86). CLOSEST APPROACH 0.715u at f106 — essentially one worker diameter (0.75u): a brush, not a hit. T2 gives way west through the pass (x 127.92 -> 127.76 -> 127.67, f104-108); T1 holds its straight lane (x monotone increasing, no dodge). Speeds through the pass: T1 0.149 u/f, T2 0.160 u/f (cruise 0.176) — but T1 is still in its normal post-deposit acceleration ramp there, so no measurable collision cost.
METRIC: T1 first TB pickup f166 — IDENTICAL to the no-T2 champion run. The brush cost T1 nothing.
COMPARISON: tealtbstand1's accidental head-on (T2 SMART Return, both workers bent, closest 0.66-0.69u) vs this booked pass (only T2 bends, T2's westward target gives the room).
OPEN: if a real BUMP is wanted (speed boost, the Nov-20 idea), T2's target must sit ON T1's straight line so the workers cannot merely brush — e.g. aim T2 at the deposit cell (128.04,21.68) or the 2.95 stand point itself.
PLUMBING: --t2abreturn drives Settings.T2AbReturn. VS profile "Magannatha SE Pattern JIT champion f166 (step)" = --t1queued --t1stand=2.95 (the old "queued f167" profile renamed/replaced).

## T2 back to normal mining (owner spec 2026-11-22 21:10)

3-T2's chain-book row 4 reverted from the 12:22 SMART-walk->BB to ReturnRow(tbTag) (SMART Return, queued default — deposits, then the engine's steady state owns the cycle). Verified in t2normal-return2.log: row 4 booked Return tgt=TB q=True, fired f79; T2 returns, deposits, and resumes a steady TB cycle (pickups f212, f336 at the TB stand (128.312,18.37) — the engine rotates T1/T2 on TB: T1 pickup f166 -> 45-frame mine -> TB frees ~f211 -> T2 pickup f212). T1 first TB pickup f166 UNCHANGED — the head-on pass with T2's northbound return (f79-120) vs T1's southbound departure (f94-121) cost nothing, matching the t2ab brush finding.
PROCESS NOTE: the first verification run after this edit booked the OLD BB walk — the combined build+run command's build had failed silently (grep 'error CS' filter missed it) and --no-build ran the stale binary. Always verify the booking line in the log before trusting a run.

## T2 TB->TA line test — pass 1, three circle points, NO winner (owner spec 2026-11-22 22:04)

SPEC: apply the T1->TB lessons to 3-T2's TB->TA switch (no T3 kick available). All three points ON the return circle (reachable stand, no +0.528 in pass 1) + QUEUED SMART Return + QUEUED SMART TA. 2-T1 mineral-walks f101-108 in all runs (phase through the corridor pass). METRIC: T2 first TA pickup.
BOOKED/FIRED exactly in all three ([T2LINE] + live commands): T2 MOVE to circle point + queued Return (hatchery) + queued SMART TA all issued f79 on the TB flip edge; T1 mineral walk f101 + move re-issue f108 + SMART TB f120 all fired; T1 pickup f166 UNCHANGED in all three (the mineral walk fully protects T1's leg).
RESULTS (T2 first TA pickup): mode 1 JIT point (127.54,21.08) f188; mode 2 SMH bearing point (127.86,21.40) f189; mode 3 middle point (127.68,21.38) f187. Deposits f114-115 in all three (queued return chains at move completion ~f112). Spread = 2 frames = noise; NO winner.
TIMELINE (mode 3): flip f79 -> launch ~f88 (auto-return owns f79-87, no kick) -> cruise 2.85u in 24f (0.119 u/f, SLOW post-launch ramp — the missing T3 kick) -> circle point ~f112 -> deposit f114 -> walk to TA -> TA arrival ~f142 -> 45-frame mine -> pickup f187.
Pass 2 (authorized "make more passes" — sweep the SMART Return frame / deep move-thru): --t2retframe=N (non-queued return) and --t2linedeep (r-0.528 point, requires a return frame). Runs p2a-d.
VISION NOTE (owner 22:04): if bank 200 is ever reached with 4 teams doing this, the spawning pool builds and Zerglings do T3's burst job for every return cargo.

## T2 line test — pass 2 + pass 3 VERDICT (owner spec 2026-11-22 22:04)

PASS 2 (non-queued SMART Return / deep move-thru — all mode 3 unless noted, T2 first TA pickup):
- non-queued ret f100: f197 | non-queued ret f110: f195 | mode 1 non-queued ret f105: f193 | deep point (2.597) + ret f110: f191.
Every non-queued/deep variant LOSES by 4-10 frames to the queued chain (deposit f114 -> f120+). Same lesson as T1: the mid-cruise brake and the issue->manifest lag dominate any theoretical gain from a deeper point or earlier return.
PASS 3 (queued shape, mode 3, radius sweep): 3.0 -> f187 | 2.95 -> f188 | 2.9 -> f188 | 2.875 -> f188. Flat.
FINAL TALLY (T2 first TA pickup): QUEUED shape (MOVE to circle point + QUEUED SMART Return + QUEUED SMART TA), any of the 3 bearings, any radius 2.875-3.125 = f187-189. Non-queued or deep = f191-197.
VERDICT: the QUEUED SHAPE is the clear winner (structural, 4-10 frames). No point/radius within the queued shape is a clear winner — the surface is flat at f187 +/- 1 because the three bearings are only ~0.57u apart and the limiter is structural: launch ramp f88-100 (no T3 kick — cruise only 0.119 u/f), deposit f114, TA walk, 45-frame mine. CHAMPION (nominal): mode 3 (middle bearing), radius 3.125 or 3.0, pickup f187. VS profile "Magannatha SE Pattern JIT T2 line f187 (step)".
CONTEXT (owner 22:04): the only remaining accelerator for this leg is the thing T1 has and T2 lacks — a bumper bursting it off the mineral. Zerglings doing T3's job post-200-minerals is the planned answer.

## T1 f101-108 mineral walk — cost check (owner question 2026-11-22 22:55)

ANSWER: T1 lost NOTHING for the f101-108 mineral walk. Verified across all 16 logs in test-runs/:
T1 first TB pickup = f166 in every T2-line run that contains the walk (t2line-1/2/3, p2a-d, p3-2.875/2.9/2.95/3.0) — identical to the no-walk champion (t1stand-2.95, t1stand-2.925, also f166).
Position trace (walk run t2line-1 vs no-walk t1stand-2.95): f100 (128.077,21.212) vs (128.060,21.208); f108 (128.201,20.180) orders=[1183] (walk active) vs (128.279,20.190) orders=[16] — only 0.078u west, facing 4.853 vs 4.876; f109 (128.245,20.011) vs (128.316,20.021); f119 (128.691,18.417) vs (128.699,18.409) — paths fully converged. The 7-frame mineral-walk window through T2's corridor pass costs zero frames and <=0.08u of lateral deviation.
KNOWLEDGE: a short mineral walk mid-cruise between TB deposit and the TB leg, bracketed by a move re-issue on exit, is a free way to phase one worker through another worker's corridor — no frame cost, ~0.08u lateral cost.

## Corridor pass telemetry during T1 mineral walk f101-108 (owner question 2026-11-22 23:07)

SOURCE: t2line-1.log, per-frame displacement from TELEMETRY76 positions, hatchery (127.5,24.5).
T2 (tag 4353425409, TB->return circle): accelerating f95 (0.095 u/f) -> hits CRUISE 0.176 at f104 -> holds 0.176 through f110 -> decelerates into its stand f111+ (arrives ~f115). YES, T2 is at full cruise speed for the ENTIRE T1 mineral-walk window f101-108.
T1 (tag 4353949697, deposit->TB): NOT at cruise during the window — still ramping from the deposit departure: 0.097 (f100) -> 0.106 -> 0.115 -> 0.125 -> 0.136 -> 0.145 -> 0.154 -> 0.165 (f107) -> 0.175/0.176 only AFTER the move re-issue at f108.
CLOSEST APPROACH: f106 at 0.41u (combined radius 0.75) — they pass ONLY because mineral-walking T1 is collision-immune. At f105 dist 0.598, f106 0.411, f107 0.429, f108 0.650. Relative geometry at the pass: T2 is W and slightly S of T1; both are between y=20.1 and y=20.6, i.e. on the corridor between TB and the hatchery.
IMPLICATION (owner hypothesis): ending the walk a few frames sooner (move re-issue at f104/f105/f106 instead of f108) makes T1 solid at the deepest overlap -> collision. Push direction: T2 would be pushed W/N (toward its return-circle stand point), T1 pushed E/N (east = the desired TB overshoot side). Both pushes are directionally favorable, but T1 would be kicked at 0.15-0.17 u/f (not cruise) and any uncontrolled lateral deviation has historically cost a frame (stand radius 3.0/2.875 -> f167).

## T1 mineral-walk exit sweep f104/105/106 (owner spec 2026-11-22 23:10 "worth a try")

HYPOTHESIS: ending the walk a few frames sooner makes T1 solid near the deepest overlap with T2 (closest approach f106 at 0.41u) so the two push each other — T2 W/N toward its stand, T1 E/N toward TB. DRIVER: --t1walkend=N (Settings.T1WalkEnd, default -1 -> 108). All runs champion shape (--t1queued --t1stand=2.95 --t2line=3), bookings verified in every log ([T1CHAIN] mw=101-N, [T2LINE] mode 3 r 3.125 queued).
RESULTS (T1 first TB pickup / T2 first TA pickup): exit f104 -> f169 / f189 | exit f105 -> f167 / f188 | exit f106 -> f166 / f189. Champion (phased pass, exit f108): f166 / f187.
TELEMETRY (the push DOES happen exactly as hypothesized): exit f104 -> T1 solid from f105, x jumps +0.084 in one frame while southward progress stalls (20.778->20.765), facing swings 4.95->5.67 (~41 deg) f106 as it slides east along T2, back on line ~f110; T2's facing knocked 1.77->2.47->2.15->1.91 before settling f109, positions lag the phased run. Exit f106 -> T1 walks clean through f106 (phased) then goes solid at ~0.28u separation f107 = instant deep contact, x jumps +0.168, T2 facing knocked 1.77->2.19->1.94.
VERDICT: the mutual push is real but strictly WORSE than the free pass. Every early exit costs T2 1-2 frames (its facing wobble bleeds speed on both legs), and T1 loses 0-3. The phased free pass (walk f101-108, exit at f108) remains champion: T1 f166, T2 f187. KNOWLEDGE: a mineral walk is only free while it lasts — converting the pass into a solid-again collision to harvest a push converts 0.08u of lateral deviation into a 41-degree turn and a 2-frame wobble for the other worker. The corridor pass stays phased.

## TA/TB vs Sharky speed mining comparison (owner spec 2026-11-22 23:30)

Sharky source: Sharky_Measured_SE_mining_test_6_20261027061818.csv + worker_commands jsonl (full bot, spends on pool/extractor/hatchery). COLUMN MAP VERIFIED: MiningResultsManager.cs sorts minerals by Pos.X then Pos.Y -> M1=TA (127,18.5, 1800), M2=TB (128,17.5, 900), M3=(130,18.5), M4=(133,19.5), M5=BB, M6=(134,22.5), M7=(134,24.5), M8=(135,23.5). Frame-0 contents (1800/900) match. CSV events are DEPOSIT-frame events (rows written on bank change).
BabyShark source: t2line-1.log (champion T2-line shape, pickups are exact pickup frames).
IMPORTANT FACT (verified): in the current FLIP68 test runs the non-teal workers (S/B/Y teams) each pick up exactly 4 times then idle — teal books are the only rotating ones. Pre-existing (same in t1stand-2.95 champion, which has no T2-line code). Whole-economy bank comparison is INVALID from these runs; per-mineral TA/TB comparison is valid.
SHARKY: TA first deposit f101 (pickup ~45-55f earlier, not directly observable), cadence avg ~100f (intervals 100,101,80,113,105,82,104,112,89,109,101,99), 16 TA deposits by f1700. TB first deposit f101, cadence ~105f (100,101,105,110,135,101,101,101,121,96,113,110), 15 TB deposits by f1700. Sharky bank >= 200 at f335 (spends after). Income ~765 by f1700 (all 8 minerals, 12 workers).
BABYSHARK CHAMPION: TA first pickup f69 (T1) -> rotation T3/T2 steady, intervals alternating 49/56 (avg 52.5f), 31 TA pickups by f1658 (~155 minerals). TB first pickup f79 (T2) -> T1 f166 -> T1 alone every ~122f, 14 TB pickups by f1635 (~70 minerals).
VERDICT: TA — BabyShark flips ~1.9x as often as Sharky (52.5f vs ~100f cadence; 31 vs 16 yields by f1700). TB — roughly tied (14 vs 15), slightly behind, because the T2-line champion permanently moved T2 to TA leaving TB single-worker (~122f full-cycle cadence vs Sharky's ~105f from ~1.2 effective workers). This is the designed JIT trade: overweight the A mineral, let the B mineral run at single-worker cadence. Sharky's first deposits (f101) vs our first TA pickup f69: Sharky's raw speed mining starts depositing at f101 with zero choreography; our choreography trades a slightly later first pickup for double the steady-state cadence.

## Pattern A health check 2026-11-23 (owner question "Do we have a working Pattern A")

Fresh run: --seed=3 --patterna --nocolavoid --stepwindow=450 (patterna-check-20261123.log). VERDICT: 6 of 8 minerals rotate correctly; SA and BA lose their role-1 worker after one pickup.
PER-MINERAL (positions corrected: SA=(130,18.5) tag 4304142337, SB=(133,19.5), BA=(134,22.5) tag 4295491585, BB=(134,20.5), YA=(134,24.5), YB=(135,23.5)):
- TA: T1/T3 alternate, 8 pickups, intervals 48-56 (avg ~51.6) — CORRECT.
- TB: T2 solo every 116 — CORRECT (Pattern A B-mineral).
- SB: S2 solo every ~114 — CORRECT. BB: B2 solo every ~115 — CORRECT. YB: Y2 solo every ~115 — CORRECT.
- YA: Y1/Y3 alternate, intervals 46-54 — CORRECT.
- SA: S1 f71 ONLY, then S3 alone every ~105 — BROKEN (role-1 S1 never returns).
- BA: B1 f69 ONLY, then B3 alone 3x until the bank-200 gate — BROKEN (role-1 B1 never returns).
MECHANISM (command traces): working role-1 T1 receives idx4 MOVE + idx5 QUEUED SMART Return TOGETHER on the flip frame (f69/173/275) and loops. S1 and B1 receive the idx4 flip-frame MOVE (f71/f69) but the idx5 SMART Return NEVER issues — the book stalls at idx4->5. AppendCycle rows are FlipWait/Move/Return(queued)/HandoffWait; the stall is in the W5/W7 books' execution of the Return row, not the choreography design.
COSMETIC: '[WORKER INSTRUCTION FAILURE] instruction list ended without a jump row' spams 2620x (every frame) after books reach the terminal attack row — books DO end there by design (bank-200 suicide gate fires f368-453). Nov 19 logged the same failure once per worker (12x); the per-frame re-log is new since. Not a behavior change.
REGRESSION CHECK: behavior identical to Nov 19 Pattern A runs (12 failures / 41 pickups then, same shape now). Salmon/Blue role-1 legs were never rebuilt after the Nov 16 team-role swap made old books obsolete.

## ROOT CAUSE + FIX: S1/B1 book stall (owner: "fix the broken workers" 2026-11-23 05:21)

ROOT CAUSE: BabySharkMiningManager.ExecuteWorkerInstruction Return case resolved the SMART Return's hatchery by looking up the row's mineral tag ONLY in THAT worker's assignedWorker.MiningTargets (line ~3750). 5-S1's targets do not list SA and 7-B1's do not list BA (asymmetric assignment from the Nov-16 team rebuild — role-3 S3/B3 DO have them). Lookup -> TownHallUnitId 0 -> CreateInstructionReturnAction null -> "instruction execution returned no action" every frame from the flip frame on; the worker never deposits and the book stalls. T1/Y1 worked only because their targets happen to include TA/YA. A champion-copy build would NOT have fixed this — champion returns execute through the same lookup.
FIX (additive, BabySharkMiningManager.cs): new ResolveReturnTownHallUnitId helper — same-worker MiningTargets lookup first (unchanged), then fall back to ANY assigned worker at the current start with that mineral in its targets (S3 has SA, B3 has BA -> hatchery 4350803969). Build clean, 0 errors.
VERIFICATION RUN patterna-fix1-20261123.log (--seed=3 --patterna): failures 2620 -> 12 (the 12 are the terminal book-end at the bank-200 suicide gate, by design). ALL 8 MINERALS NOW ROTATE:
- TA: T1/T3 alternate 48-56 (avg 51.6) | SA: S1/S3 alternate 46-60 (avg 52.6) | BA: B1/B3 alternate 46-57 (avg 51.8) | YA: Y1/Y3 alternate 46-54 (~50).
- TB: T2 solo 116 | SB: S2 solo 114-117 | BB: B2 solo 116-117 | YB: Y2 solo 115 (Y2's stand (133.6,23.6) is 1.36 W of YB center — the normal west-side SMH stand, same 1.35 W pattern as Y1/Y3 at YA; earlier "Y2 mines YA" was center-distance attribution error).
NO A/B SWITCHING anywhere: every A mineral is served by its role-1 + role-3 pair, every B mineral by its role-2 worker, each worker's loop only ever re-gathers its own mineral.
VS SHARKY SPEED MINING ( Sharky_Measured_SE CSV): A minerals flip ~1.9x as often (52f vs ~100f); B minerals ~115f vs Sharky ~105f (Sharky crowds ~1.2-1.5 workers onto close minerals, Pattern A runs exactly 1). Income rate 45 pickups by f430 (0.105/f) vs Sharky 143 by f1700 (0.084/f) = ~25% more minerals per frame. Estimated bank 200 ~f300 vs Sharky f335.
OWNER CLARIFICATION 2026-11-23 05:40: the goal for Pattern A is NOT an A/B switch — it is a BETTER VERSION OF SHARKY-STYLE MINING (2 on A, 1 on B, speed mining). The fixed build is exactly that.

## CORRECTION 2026-11-23: bank-200 estimate was wrong

Owner asked "which pattern goes to 300 frames" — checking the fix run's own [BANK-200] line: Pattern A (fixed) bank 200 = f344, NOT ~f300. Sharky = f335 (CSV bank rows). Pattern A is 9 frames SLOWER to bank 200. The earlier "~f300 / 25% more income" claim mixed windows (our dense 430f startup vs Sharky's full 1700f run that includes 3 build commands and near-idle far minerals) and ignored the pickup->deposit lag. HONEST NUMBERS: Pattern A 30 deposits by f344; Sharky 30 deposits by f335 — near-identical income rates (~0.13 deposits/frame over the race window). WHY: a mineral yields 5 minerals per 45-frame mine no matter who mines it — the 2x A-mineral cadence buys mineral AVAILABILITY (JIT saturation), not raw bank speed. With 12 workers on both sides and similar trip times, bank rates converge. The Pattern A value proposition is flip availability (A minerals ready every ~52f vs ~100f), not beating Sharky to bank 200.

## Pattern A burst-swap BASELINE 2026-11-23 (v1 comparison numbers)

Measured from patterna-fix1-20261123.log (fixed Pattern A, analysis script analyze_burst.py, center-attribution tol 2.5):
- A minerals paired: TA T1/T3 alternate (69,125,173,226,275,327,376 — worker gaps ~101-104) | SA S1/S3 (71,117,176,222,282,328,388) | BA B1/B3 (69,115,172,218,274,320,376) | YA Y1/Y3 (69,115,169,218,270,319,370) — mineral-level cadence ~50-53f.
- B minerals SOLO: TB T2 79,195,311 (116f) | SB S2 68,185,298,412 (~115f) | BB B2 80,197,313 (116f) | YB Y2 77,193,308 (~115f).
- Bank 200 = f344 ([BANK-200] frame=344); 12 ATTACK suicides fire f344-453 (by design).

## Pattern A BURST SWAP v1 2026-11-23 (owner spec 06:55, run paburst-v1.log, --seed=3 --patternaburst)

IMPLEMENTATION: --patternaburst selects new MagannathaSePatternABurstBuild (subclass of Pattern A, Role3BurstSwap => true). Role-3 books (1-T3/4-S3/11-B3): opening + rf13 A re-gather + ONE A AppendCycle, then on the A deposit edge Move to the B SMH stand (the press) + rf2 B gather (send gate holds it while role 2 mines) + B AppendCycle + LoopJump to the rf2 gather. 12-Y3: one YA cycle + pool-builder tail (GateJump bank>=200 -> skip pool rows; Move PoolPlacement; Wait RequireMinerals=200; BuildSpawningPool; resume loop). Plain AppendPatternTail with Role3BurstSwap loops forever: NO bank-200 suicide, no terminal attack row. RewriteTargets gives each swapped role-3 worker BOTH team minerals. VS profile "Magannatha SE Pattern A burst (step)". Bookings verified: W1/W4/W11 rows +4 vs Pattern A, W12 +2. 0 build errors, 0 instruction failures in the run, 0 ATTACK commands.
RESULTS (game ran ~10.5k frames, no early end):
- SWAP WORKS: T3 one TA pickup (f125) then TB f241,357,... alternating with T2 (79,195,311,427,543 — personal gap UNCHANGED at exactly 116). Same shape SB (S3 f231 alternates S2) and BB (B3 f243 alternates B2). Send gate holds the rf2 gather until the role-2 flip, then releases (T3 SMART TB f178 issued pre-flip, pickup f241 = T2 flip f195 + 46).
- B-MINERAL YIELD DOUBLES: TB/SB/BB mineral-level pickup gap ~58 (46/70 alternation) vs 116 solo baseline. Each worker keeps ~116 personal cadence (mine 45 + return/trip ~70).
- ROLE-1 PERSONAL CADENCE UNCHANGED: T1 102-104, S1 105-106, B1 102 — identical to paired baseline (they always alternated).
- COST: A minerals drop to single-worker cadence ~101-106 (TA 69,173,275; SA 71,176,282; BA 69,172,274) vs ~51 paired. YA keeps Y1/Y2 (~116 personal each, mineral ~58).
- NO KICK VISIBLE: T2's personal gap is EXACTLY baseline 116 with zero deviation — the press did not measurably accelerate the role-2 return. All the B gain comes from the second worker filling the gap, not from bursting role 2 home faster. (Kick may need T3 nose-on-block geometry per the Nov 20-22 rim-press tests; v1 presses from the SMH stand arrival, not a measured rim stand.)
- Y3 = POOL: mined YA once (f115), built the spawning pool f347 at (127.63,30.61) when bank hit 200, drone consumed by the morph (never mined again — Zerg physics, not a book bug; the resume loop row is unreachable dead code by design).
- BANK 200 = f347 vs f344 baseline (3f SLOWER): 30 pickups by f344 in both — the swap is bank-neutral. The early A second-pickups (T3 f125, S3 f117, B3 f115 baseline) are replaced 1:1 by later B pickups (f231-243), and A-mineral availability halves while B doubles.

## LEG-SPEED AUDIT 2026-11-23 (owner spec 11:06 "every return maximized, decel = investigate"; run paburst-wpos2.log, --wpos per-frame trace of all 12 workers)

TOOLING: --wpos flag (Settings.WorkerPositionTrace + WorkerCommandTelemetry) dumps [WPOS] frame/tag/pos/ability/carrying every frame for every self worker (book path has empty Labels -> tag authoritative, joined to labels via [FLIP68] booking lines). analyze_legs2.py splits legs at carrying transitions + pickups into MOVE phase (to stand/hatchery arrival) and DWELL phase (45-51f mining = by design, NOT a defect).
FINDING 1 — 8-FRAME POST-FLIP STAND ON EVERY RETURN, EVERY WORKER: Y1 direct trace: pickup f69, book issues MOVE (idx5, non-queued, return move-thru) + SMART Return (idx6, queued) BOTH at f69 — worker stands motionless f70-76 (ability stays 1184), SMART Return manifests f77 and drives the entire 2.32u leg from ZERO speed, deposit f99. Uniform across all 12 workers: every return shows accel=11-12 sub-cruise prefix frames. The flip-frame MOVE never produces movement; the queued SMART return owns the leg. Return moves run 29-36f for 2.3-3.5u vs 13-20f ideal = ~12-16 frames lost per return.
FINDING 2 — HARVEST LEGS NEVER REACH CRUISE: A-workers (Y1/T1/S1/B1) leave the hatchery at 0.01-0.02 u/f and ramp LINEARLY ~0.01/frame over 15+ frames (NOT the engine's 4-6 frame accel curve), holding 0.10-0.15 the whole leg (24-33f for 2.3-3.5u vs 13-19 ideal). B-workers show the same signature slightly milder (accel=12). Linear creep = physically pushing through teammate traffic on shared hatchery corridors (--nocolavoid mode has no avoidance code), compounded by starting from a dead stop after the deposit.
NET: every cycle burns ~25-30 frames below cruise on the two move legs (~25% of a ~100f cycle). If both legs cruised, solo A cadence ~102 would drop toward ~75 and B ~116 toward ~90 — before any burst work.
NOT YET ROOT-CAUSED: why the flip-frame non-queued MOVE doesn't manifest for ~8 frames (order latency? harvest-lock? action assembly?) — needs a lead-frame pre-issue sweep (return MOVE issued 2-8 frames BEFORE the pickup edge) on one clean-lane worker (3-T2, TB) with telemetry.

## RETURN-LEAD SWEEP RESULTS 2026-11-23 (owner "cobra kai sweep the leg", runs retlead-2/4/6/8.log, T2 only)

MECHANISM BUILT: --retlead=N -> RequireHarvestFrames Wait gate (passes at cycle-N harvest frames) -> return MOVE issued QUEUED behind the in-progress harvest + FlipWait gates the pickup for the queued SMART Return.
RESULT: BROKEN AT EVERY N (2/4/6/8) — T2 exactly ONE pickup (f79), then parked carrying forever.
TRACE (retlead-8): queued MOVE+SMART issued f70 behind the harvest (orders=[1184,16,16] at pickup — the queue DID wait). Pickup f79 -> INVARIANT 8-frame 1184 window f79-86 (identical to baseline's f69-76 — the window anchors to the PICKUP, not the issue frame; pre-issue buys NOTHING) -> SMART manifested f87 = pickup+8, drove the leg -> worker reached the move-thru (127.72,21.38) at f114 and STOPPED at (127.708,21.667) — the queued SMART Return behind the completed move NEVER MANIFESTED. Dangling queued return reproduced (the Nov-20 10:37 hazard): book parked at HandoffWait, zero failures logged, T2 carried forever, 0 further commands.
BASELINE VERIFIED: N=0 return legs rock-stable at 35f for 3.39u (ideal 19.3): 8f window + ~4f accel + cruise + walk-in.
KEY FACTS: (1) post-pickup 8-frame window is an engine constant across all 96 measured pickups — no issue frame beats it. (2) A queued MOVE whose completion strands a queued SMART Return kills the deposit — never queue a move ahead of the return. (3) In the baseline the flip-frame non-queued MOVE is silently dropped when issued in the SAME ACTION as the queued SMART (worker never moves under it) — suspect one-order-per-unit-per-step keeps only the last command.
NEXT PROBE: split the issue across frames — MOVE alone on the flip frame, SMART Return queued at flip+M (--retsmartdelay=M, M=1/2): tests whether the window is a same-action overwrite (MOVE manifests f70, big win) or a true pickup lock (same 35f).

## SPLIT-ISSUE SWEEP RESULTS 2026-11-23 (runs retsmartdelay-1/2.log, T2 only)

VARIANT: --retsmartdelay=M -> return MOVE issued ALONE on the flip frame (non-queued), SMART Return queued M frames later (M=1,2).
RESULT: IDENTICAL TO BASELINE — 35f return legs, all six cycles. Direct trace (M=1): MOVE alone at f79, worker locked f79-86 in 1184 (standing), SMART Return manifested f87 = pickup+8 and drove the leg. VERDICT: the 8-frame post-pickup window is a TRUE ENGINE PICKUP LOCK, not a same-action overwrite — the drone accepts no orders for 8 frames after minerals are awarded. No issue timing (same-frame, split-frame, pre-issued queued) beats it. Baseline same-frame issue stays champion for the return SMART.
PHYSICS DECOMPOSED (T2 TB return, 3.39u, 35f): 8f pickup lock + ~18f from-stop acceleration (clean constant accel 0.0095 u/frame^2, no collision noise — covers ~1.6u) + ~8f cruise + walk-in/deposit. The from-stop ramp after the lock is the biggest recoverable cost (~15f equivalent per leg). The hatchery end has the symmetric problem: the SMART return decelerates into the hatchery, so the worker deposits at low speed and the harvest leg re-accelerates from ~0.02 (the linear creep on every harvest leg) — a decel+accel bubble of ~15-20f per cycle.
NEXT LEVER (untested): kill the hatchery decel bubble — return MOVE aimed PAST the hatchery (move-thru into/through the footprint, deposit on contact at cruise — the Nov-22 +0.528 direction), then the harvest SMART issues on the deposit edge. If contact-deposit-while-moving works, both legs keep cruise through the hatchery and the bubble disappears. Risks: plain-MOVE contact deposit needs engine verification; no SMART on the return leg means no auto re-harvest anchor.

## F126 STOP MACHINERY + REVERSAL v1 RESULTS 2026-11-23 (runs freeze126.log, burstrev1.log; owner specs 16:08 f126 stop / 16:31+16:38 reversed first set)

F126 STOP — TWO BUGS FOUND AND FIXED: (1) The terminal Stop row (RequireFrame=126) NEVER FIRED in freeze126: zero command=STOP in the log. Root cause: the executor treats a Move/Stop whose point resolves to NULL as WAITING forever ("point could not resolve" break) — a Stop row with no LiteralX/LiteralY never executes even when its frame floor passes. Fix: freeze Stop rows carry a literal point (home mineral x,y; the stop action is tag-only, the point only satisfies the resolver). (2) The retlead/retsmartdelay sweep left the original AppendCycle ReturnRow UNCONDITIONAL — every book at defaults ran a DUPLICATE queued SMART Return (all books +1 row vs v1). Restored: the trailing ReturnRow now emits only in the lead branch; defaults produce the exact v1 shape (verified burstrev1 booking dumps: W1=8, W2 miner shape single-Return, all books back to v1 counts).
F126 VERIFIED in burstrev1: STOP emitted f126 for 5-S1 + 7-B1 ([Mining Command] trace 64/65), both decelerate to ability-0 halt by f133 and PARK. 5-S1 sat motionless f133->f10041 (9,914 frames); at f10041 a NON-book path claimed it (ability-16 move to (134.67,18.82) — coincides with [BUILD DISPATCH] frames; source not yet identified, OUTSIDE the step window). 7-B1 parked f133 onward with only minor contact drift. IN-WINDOW: the freeze works.
OWNER SPEC 16:31+16:38 (reversed first set, burstrev1): 1-T3 = LAUNCHED miner (2-T1's old book verbatim: f0 BB walk, f7 reposition, f13 SMART TA); 2-T1 = PINNER (JIT 1-T3 champion mirrored: f9 wait point, f27 stack, f31 press, SMART held to f80 tol=0).
REVERSAL v1 MEASURED: 1-T3 locked on TA through the press (abilities f24->flip = 1183->1184, continuous) — the engine-sticky lock works, no re-Smart needed. 1-T3 flip f73 (4f LATE vs the f69 the same book produced unbumped in freeze126 — 2-T1's approach crossed 1-T3's walk-in lane). 1-T3 deposit f104 = the UNBUMPED f97-98 baseline: ZERO kick. 2-T1 froze nose-on-mineral at (126.775,19.250) from f40 (the engine halt worked) but 1-T3's measured pickup stand was (126.583,19.342) — the JIT stack constant (126.906,19.341 = ta-0.094/+0.841) is 0.32u EAST of where 1-T3 actually stands (1-T3 walks in from the east, slides to the west vertex). The 0.16u stack miss = press never touched 1-T3 = no launch. SECOND DEFECT: 2-T1's SMART f80 landed while 1-T3's book LOOPED TA (AppendPatternTail plain tail) — 2-T1 stood on a busy mineral and waited 46 frames, pickup f126 instead of ~f85.
REVERSAL v2 FIX (in code, run pending): stack point moved to 1-T3's measured stand (ta-0.417/+0.842); steady state JIT-mirrored — the launched miner (1-T3) BURSTS to TB after its first TA return (TA frees at the flip so 2-T1's f80 SMART lands open), the pinner (2-T1) STAYS on TA speed-mining forever (rf13 anchor + AppendCycle + LoopJump, the v1-W1 shape). Expected: 1-T3 flip ~f69-73, kick = deposit earlier than f97-98 baseline, 2-T1 pickup ~f80-90, 1-T3 alternating TB with 3-T2 from ~f200.

## REVERSAL v2 + v3 RESULTS 2026-11-23 (runs burstrev2.log, burstrev3.log)

REVERSAL v2 (stack point corrected to 1-T3's measured stand ta-0.417/+0.842 = (126.583,19.342), steady state JIT-mirrored: launched miner 1-T3 BURSTS to TB after its first TA return; pinner 2-T1 STAYS on TA speed-mining):
- 2-T1 stacked NOSE-ON: froze (126.551,19.250) from f40, 0.097u from 1-T3's stand (126.583,19.342) — the engine halt + contact both correct.
- 1-T3 TA pickup f73, deposit f104, TB pickup f183 (burst works; TB alternates with 3-T2).
- 2-T1 TA pickup f126 = the JIT-mirror mineral-cycle time (1-T3's flip f73 + ~53 = the same ~45f mineral cycle + engage that produced T3's f125 in the Nov-20 champion). NOT a defect — TA cannot yield again until the cycle completes.
- 5-S1/7-B1 f126 freeze VERIFIED CLEAN: both ability-0 halt by f133 and PERFECTLY static f140-1000 (single position, zero drift).
- KICK = ZERO, and worse: 1-T3's return leg = 31f (deposit f104 - flip f73) vs 2-T1's unbumped 28f baseline (freeze126 deposit f97 - flip f69). The press cost ~3f on the return instead of buying the Nov-20 13f rim-press kick.
REVERSAL v3 (stack delayed f27->f35, press f31->f39 so 2-T1's approach clears 1-T3's walk-in): flip STILL f73, deposit STILL f104, T1 pickup f127. DIAGNOSIS: the 4-frame flip delay is NOT the press — it is 1-T3's own start position. The miner book was authored for 2-T1 starting 2u WEST (126.5,21.5; pickup f69 in freeze126/v1). 1-T3 starts 2u EAST (128.5,21.5) and its f0 BB-walk + reposition path is ~4f longer to the same TA stand. f73 is T3-as-miner's inherent number, consistent across rev1/2/3 (all f73).
BANK 200 = f400 (v1 f347): fully accounted by the intentional f126 freeze — S1/B1 contribute 1 pickup each by f344 (vs 3 each in v1 = -4), 1-T3 +1 (TB pickup f183 vs v1's f231), 3-T2 -1. 27 total pickups by f344 vs v1's 30. The press itself is bank-neutral.
OPEN: the mirrored press (2-T1 nose-on at (126.55,19.25) at the flip) does NOT reproduce the Nov-20 kick on 1-T3's return (leg 31f vs 28f unbumped-equivalent). The Nov-20 lateral sweep (-0.16 champion) was tuned for the ORIGINAL orientation (presser 1-T3 pushing 2-T1 north onto the return line). Mirrored geometry needs its own lateral/press sweep (owner method 2026-11-20 20:27-20:38): candidates = lateral sign flip (+0.16), press distance sweep (0.15/0.25/0.35), stack timed closer to the flip.

## 2026-11-23 17:40 — stop-bump work reverted (owner decision)

Owner: "The stop bump did not work... restore to before the failed Stop Bump
from today." The 16:31/16:38 reversal (2-T1 pinner / 1-T3 launched miner) and
the 17:12 kick restore are BOTH out of `MagannathaSeFlip68Build.cs`. The
patternaburst build is back to the v1 16:08 shape: 2-T1 = TA miner with the
f126 freeze, 1-T3 = plain second TA miner (rf13 cycle, no press, no burst),
4-S3/11-B3 keep their burst-swap tails, 5-S1/7-B1 keep the f126 freeze,
12-Y3 pool builder. VS profile renamed back to "Magannatha SE Pattern A
burst f126 stop (step)" (`--seed=3 --patternaburst --nocolavoid
--stepwindow=450`). Measured facts that stand: rev3 press landed nose-on
(0.097u) but kick = ZERO in mirrored geometry (1-T3 leg 31f vs 28f
unbumped); the 17:12 JIT-orientation restore fired the kick (2-T1 deposit
f91 vs 97/98 unbumped, log test-runs/burstkick1.log) — retained for the
record in case the press is ever revisited on the original orientation.

## 2026-11-23 17:52 — 12-Y3 pool-builder removed (owner spec)

Owner: "Do not send Y3 to build the Spawning Pool, have Y1 and Y3 continue
Speed Mining." 12-Y3's book now runs the plain second-YA-miner
AppendPatternTail (same shape as 10-Y1) — the AppendRole3PoolBuilderTail
branch is out of its book. AppendRole3PoolBuilderTail remains defined but is
no longer referenced by any book (kept per additive rule; the executor-side
BuildSpawningPool support is unchanged). CONSEQUENCE (flagged to owner): no
worker currently builds the spawning pool — the build manager returns
actions=0 every frame in this test build, so bank 200 will sit unspent
until a pool builder is re-seated.

## 2026-11-23 ~23:00 — Pattern A leg-maximization loop closed (palegs1/2/3)

Owner standing order 18:02: "Work on Pattern A until you can not get faster."
Mandate 11:06: every leg = move-thru + latest Smart, no deceleration, workers get only commanded orders.

MEASURED KINEMATICS (palegs1, log test-runs/palegs1.log, 12 workers decomposed by analyze_pa.py):
- All Pattern A legs are STRAIGHT (bend ~0) and run at the kinematic start-stop optimum T = 2*sqrt(L/a) with accel a = 0.0105 u/f^2, cruise 0.177 u/f (3.96 u/s @ 22.4 fps). Legs 2.3-3.4u are pure accel/decel triangles — ZERO cruise frames. Idle ~1 frame at each leg end.
- Cycle times: A-miners ~100-106f (return 30-32f + walk-back 25-29f), B-miners ~113-117f (return 36-37f + walk-back 32-35f).
- Return move-thru (UseReturnMoveThru) is in and clean on all books.

ONE-SHOT REGATHER GATE (owner approved 22:13 "try one shot gate", verified in test-runs/palegs3.log, ran to f12693):
- palegs2 FAILED first: a naive rf2 loop row placed before the gate/loop-back rows re-fired SMART every 1-2 frames. Root cause: the executor's frame gate is a FLOOR, not a latch — the chain re-walks whenever every intermediate row passes, so a row that flows back into itself refires. FIX (in AppendPatternTail plain tail): the loop re-gather is its own GatherRow(homeTag, 2) followed by LoopJump FORWARD into the cycle FlipWait (the re-gather must flow FORWARD into a blocking row).
- palegs3 VERIFIED CLEAN: exactly ONE regather SMART per cycle at deposit+2, no re-fire storm.
- RESULT: cycles IDENTICAL to baseline (mean 107.0f -> 106.8f, every worker unchanged across 6+ cycles). SMOKING GUN: 2-T1's frame-by-frame positions after deposit are BYTE-IDENTICAL in palegs1 and palegs3 — the worker starts accelerating back toward the mineral at f101, the frame AFTER deposit at f100, with NO new SMART yet issued.
- ROOT CAUSE: the engine's harvest-order auto-renew re-transits the worker immediately after deposit (same behavior as the freeze126 comment). The book regather SMART only re-aims an already-moving worker, so its issue frame is motion-irrelevant. There was never an 11-frame stand to reclaim.

CONCLUSION: Pattern A per-cycle legs are at the physical optimum within start-stop semantics. Every per-cycle lever is exhausted: straight paths, max-accel triangles, latest-frame Smarts, move-thru returns, idle ~1f. The only remaining theoretical levers are momentum transfer (bumps/presses — owner killed this work 17:40, "the stop bump did not work") and stand distance (already at the physical cells). The one-shot gate change is kept: verified clean, zero-cost, removes the rf13-from-deposit ambiguity. First-handoff gap (~11f once per game, role-3 walk-in ends ~11f after role-1's opening flip) is the last unmeasured micro-item but is one-time, not per-cycle.

## 2026-11-24 ~03:45 UTC — 1-T3 pre-positioned for the TA flip (owner 22:34 "a waiting worker should be in position for a flip")

CHANGE (MagannathaSeFlip68Build.cs, UseReturnMoveThru branch of the 1-T3 book ONLY): replaced the
f9 wait-point (0.4u short of TA's SMH) + GateWait(2-T1) + at-flip one-shot takeover SMART with the
pre-position shape 4-S3/11-B3/12-Y3 already run (owner spec 2026-11-18 09:12): f9 move to the TA
SMH stand + SMART at TA flip-5. JitFirstReturnBump / pin-bump / plain books untouched. Verified in
test-runs/palegs4.log (ran past f10000):
- 2-T1 first TA pickup f69 in BOTH palegs1 and palegs4 — TA flip unchanged.
- 1-T3 first TA pickup f125 -> f115 (engaged f70, 1f after the f69 flip; theoretical ideal f114).
  TA idle between the first flip and the second pickup: 11f -> 1f. The -10f shift persists through
  every later cycle (216, 318, 422...) with the cycle length unchanged (~101f).
- 2-T1's later pickups drift -3/-4f EARLIER (173->170, 275->271) — a consequence of the mineral
  freeing 10f sooner, not a regression; 2-T1's first pickup and engage are identical.
- The other 10 workers' pickup schedules are BYTE-IDENTICAL to palegs1 (delta 0 on every pickup).
- 1-T3 parks at the TA SMH stand (127.062,19.352), 0.156u from 2-T1's harvest stand
  (126.906,19.344) — the engine allows the adjacency during harvest; no push events in telemetry.
CONCLUSION: the first-handoff gap is closed; Pattern A now has every role-3 worker in position for
its flip. This was the last open item in the leg-maximization loop.

## 2026-11-24 ~06:00 UTC — Pattern A team-member switch (owner 23:03 + 23:36)

SPEC (owner 2026-11-23 23:03 and 23:36): role 1 workers (2-T1, 5-S1, 7-B1, 10-Y1) do TWO sets on
the A mineral, then return cargo and switch PERMANENTLY to the B mineral. Role 2 workers (3-T2,
6-S2, 8-B2, 9-Y2) do THREE sets on the B mineral, return the B cargo, and trade places with role 1
(pairing with role 3 on A). Role 3 (1-T3, 4-S3, 11-B3, 12-Y3) never changes minerals.

MECHANISM (MagannathaSeFlip68Build.cs AppendPatternTail, swapToAltAfterSets passed EXPLICITLY per
call site — a flag read inside the helper swaps all 12 books, paswap1): after the last home set,
MOVE row to the alt SmHarvestPoint (fires on the last home deposit edge) -> arrival-gated Gather
(rf=-1, NoCondition=false, PositionTolerance 0.75 on BOTH rows) -> AppendCycle(alt) -> LoopJump.
RewriteTargets under both flags must carry BOTH team minerals for every swapped worker.

ROOT CAUSES FOUND ALONG THE WAY (do not re-learn these):
1. paswap2: a frame-gated swap SMART piggybacks the manifesting MOVE (ABIL 1183->16) and harvests
   "nearest at arrival" -> on arrival the occupied stand re-resolves to the 1.4u neighbor mineral.
2. paswap3/4: rf1/rf2 gathers WITHOUT the MOVE row walk clean en-route but the engine re-resolves
   the ~25-40f wait on the occupied mineral back to the old mineral.
3. paswap5/6 (8-B2 idle 13,700f): BA was never in W8's MiningTargets — the comment "w8 already
   carries {sa,bb}" was wrong; its swap target BA is in neither list, so the Gather's Harvest
   point resolved to null and NO gate (position or lost-tread self-heal, which needs targetPoint
   != null) could ever pass. Tolerance on the rows was irrelevant while the target was missing.
4. THE lesson: a Gather row's Harvest point resolves from the worker's OWN MiningTargets entry for
   TargetId; a missing mineral in that list silently nulls the point and parks the book forever
   with no log line. Always diff the book's TargetIds against RewriteTargets after any change.

VERIFIED (test-runs/paswap8.log, ran to f14146, stand-based pickup classification):
- Role 1 -> B: 2-T1 TBx122, 5-S1 SBx122, 7-B1 BBx120, 10-Y1 YBx121 — zero excursions.
- Role 2 -> A: 3-T2 TAx135, 6-S2 SAx130, 8-B2 BAx133, 9-Y2 YAx136 — zero excursions.
- Role 3: 1-T3 TAx137, 4-S3 SAx129, 11-B3 BAx135, 12-Y3 YAx138 — 4-S3's single f352 pickup was
  at (131.64,19.43) = SB's west node: an ENGINE re-path during the swap-window cross-traffic
  (5-S1's SA->SB walk crossed 4-S3's SA stand arrival at f284; the book only ever commanded SA).
  One set lost, self-healed, clean SA stands for the remaining 13,000 frames.
- [BANK-200] frame=349 (pre-switch champion: f344, +5 — the switch cost, one-time).
CONCLUSION: the team-member switch is in and correct. End state per team: role 1 solo on B,
roles 2+3 Pattern A pair on A, role 3 never moves.

## 2026-11-24 ~11:45 UTC — role-1 swap walk = mineral walk thru role 2 (owner 05:33)

CHANGE (MagannathaSeFlip68Build.cs AppendPatternTail, swapMineralWalkThru param, true at the four
role-1 call sites ONLY): role 1's swap walk to B is a NoCondition Gather on the B mineral (the
book's mineral-walk idiom, same row shape as the f0 BB walks) instead of a tolerant MOVE. Role 2/3
books untouched. Verified test-runs/paswap9.log (to f9194):
- Every command issued matches the books; the NoCondition walk fires ONCE (tread advances after
  execution — no per-frame reassert, confirmed by [Mining Command] counts).
- First B pickups: 2-T1 f278, 10-Y1 f278, 7-B1 f282, 5-S1 f289. S1's lag is WALK DISTANCE, not a
  stall: uninterrupted walk f208->244 (36f vs T1's 26f — SB's stand is ~0.5u farther from the
  hatchery deposit point than TB's), then a clean 45f wait. No book can shorten a straight walk.
- Salmon corridor node fight (SA east node and SB west node are 0.8u apart): when role 2
  re-anchors on B within ~10f of role 1's mineral-walk arrival, the engine displaces the LATER
  waiter to the neighboring mineral's node. 6-S2's role-2 waiter pickup landed on SA's east node
  (f319, SA cargo) and 4-S3 was bumped to SB's west node for one set (f352). Both self-heal;
  both cost-neutral — [BANK-200] f349, unchanged from paswap8.
CONCLUSION: the mineral-walk swap is behaviorally correct and matches the owner's instruction;
the residual one-time deltas are engine node arbitration in the crowded SA/SB corridor, visible
but economically free.

## 2026-11-24 ~13:30 UTC — Test 1: Yellow no crossover + reachable bank-200 suicide (owner 07:24)

CHANGE 1 (owner spec 07:24 "Yellow does not do the Cross Over"): new virtual flag YellowCrossover
(base true, SE Pattern A override false) gating ONLY the W9 (9-Y2) and W10 (10-Y1) swap
parameters. Yellow end state: 10-Y1 loops YA, 9-Y2 loops YB, 12-Y3 YA — no Yellow worker ever
touches the other team mineral. Teal/Salmon/Blue keep the full 23:03/23:36 switch.

CHANGE 2 (owner spec 07:24 "for this series suicide at 200 or just end on frame 350"): the
bank-200 GateJump was DEAD CODE in both tails — it sat after an unconditional LoopJump, so the
tread never fell through to it (paswap8/9: bank 200 from f349, zero attack commands in 14k
frames, books looped forever). Fix in BOTH AppendPatternTail tails: gate row moved INTO the loop
path (re-gather -> GateJump -> LoopJump -> AttackRow LAST; swap tail: cycle -> GateJump ->
LoopJump(altGather) -> AttackRow LAST). The 202611191240 lesson still honored: attack is the last
row, nothing after it.

VERIFIED (test-runs/pat1.log): [BANK-200] f348; all 12 workers issued ATTACK on the own
hatchery on their next cycle pass (f350 1-T3, f353 11-B3, f355 12-Y3, f405 10-Y1, f417 4-S3,
f430 2-T1, f436 7-B1, f441 5-S1, f460 9-Y2, f466 6-S2, f500 8-B2, f504 3-T2) — own-hatchery
attack IS accepted by the engine; hatchery dead, game over f2018 (~42s wall). Pickups: 10-Y1
YAx17 / 9-Y2 YBx14 / 12-Y3 YAx17 (zero cross-mining); T/S/B switches intact (2-T1 TB 278/394,
3-T2 TA from 465, 5-S1 SB 289/405, 6-S2 SA from 434, 7-B1 BB 282/400, 8-B2 BA from 468). The one
residual anomaly is the known 4-S3 SB-node blip f352 (SA/SB corridor engine arbitration).

## 2026-11-24 ~14:15 UTC — Test 2: T/S/B role 2 stays on B (owner 09:06)

CHANGE (owner spec 09:06): new virtual flag Role2StaysOnB (base false, SE Pattern A override
true) gating the W3/W6/W8 swap parameters (swapToAltAfterSets: Role2ASwapAfterThirdSet &&
!Role2StaysOnB ? 3 : -1). End state per owner spec: roles 1+2 pair-mine the B mineral, role 3
alone on A. Yellow unchanged (Test 1 no-crossover). RewriteTargets left as-is (extra A-mineral
entries in role 2's list are unused but harmless — the book only touches B).

VERIFIED (test-runs/pat2.log): 3-T2 TBx27 / 6-S2 SBx26 / 8-B2 BBx28 — ZERO A pickups after the
crossover window; role 1 crossed (2-T1 TB 278/394, 5-S1 SB 289/405, 7-B1 BB 282/400); Yellow
unchanged (10-Y1 YAx32, 9-Y2 YBx27, 12-Y3 YAx32); role 3 on A (1-T3 TAx32, 4-S3 SAx30, 11-B3
BAx31). [BANK-200] f348, all 12 ATTACK commands issued, game over f3616. The 6-S2 displaced-node
pickup @319 (SA east node, SA cargo, one set) still appears — the known SA/SB corridor engine
arbitration; role 2 still never leaves B.

## 2026-11-24 ~22:30 UTC — Test 3 interim: role 2 stages on role 1's 32 harvest frames (owner 16:25)

CHANGE (owner spec 16:25, interim before the pin/launch): new AppendPatternTail param
stageAfterSets (after swapMineralWalkThru). When swapToAltAfterSets < 2 && stageAfterSets >= 2:
role 2 runs its stageAfterSets home sets untouched, then a one-shot Wait row
(TargetId = homeTag, RequireHarvestFrames = 32). Wired at W3/W6/W8 as
stageAfterSets: Role2StaysOnB ? 2 : -1 — symmetric with the Test-3 spec (T1/S1/B1 all launched).
Intent: role 2 parks until the CROSSED-OVER role 1 is the active home harvester with >= 32
harvest frames, then walks back and takes over as incumbent just before role 1's flip.

VERIFIED (test-runs/pat3a.log) — the stage holds and releases exactly on the 32-frame gate:
3-T2 held from its 2nd TB return until T1 (anchored TB f233) hit 32 frames -> T2 resume SMART
f265; 8-B2 held until B1 (anchored BB f235) -> f267; 6-S2 held until S1 (anchored SB f245) ->
f277 (owner's "perhaps wait to frame 280" — landed f277). Post-release handoff is clean: S1
flipped SB f290 (45-frame cycle, undisturbed by the waiting S2), S2 promoted, pickup f337.
4-S3 gathered SA only (4 commands), 6-S2 SB only (5 commands) — the SA east-node displacement
anomaly is GONE. [BANK-200] f348, all 12 ATTACK commands issued.

NEW ENGINE FACT (matters for the pin/launch design): after a SMART-return deposit the engine
AUTO-RESUMES the drone's previous gather — 6-S2 deposited f224 and the engine walked it back to
SB on its own (1183 from f221, at SB stand f257) while the tread sat on the gated Wait issuing
nothing (next [Mining Command] for it is the f277 resume SMART). So a "parked" worker that
deposits will drift back to its mineral and wait there as a passive waiter unless the book
overrides it. In this test that is harmless (waiter beside S1, no cycle cost); for the pin cell
the book must explicitly own role 2's position from the deposit edge onward.

## 2026-11-24 ~23:00 UTC — Test 3 stage gate: S2 waits for S1's FLIP EDGE at SB (owner 16:40)

CHANGE (owner spec 16:40 "S2 fixed so that it is waiting for S1 to flip on f289"): new
AppendPatternTail param stageGateWorkerTag (default 0). When nonzero the stage Wait becomes
PickupAtTargetWait(stageGateWorkerTag, homeTag) — holds role 2's book until the CROSSED-OVER
role 1's physical pickup edge at the home mineral (carrying-edge + 2u proximity, latched per
worker+mineral), replacing the 32-harvest-frame RequireHarvestFrames count. Wired ONLY at the
W6 call site (stageGateWorkerTag: w5.UnitTag) per owner's S2 scope; W3/W8 keep the 32-frame gate
(f265/f267 in pat3a).

VERIFIED (test-runs/pat3b.log): S1's SB flip edge is EXACTLY f289 (owner's number — WPOS
carrying edge at the SB stand). 6-S2's book held silent from its f224 deposit (next [Mining
Command] is the resume SMART f291, +2 frames = gate-latch eval lag; zero cost — S2 was already
standing at SB as the engine's passive auto-resume waiter). 6-S2 gathered SB only (5 commands),
4-S3 SA only (4); S2 promoted after the flip, pickup f351 (same 60-frame displaced-stand cycle
as pat3a — unchanged). T2/B2 untouched. [BANK-200] f348, all 12 ATTACK commands.

## 2026-11-24 ~23:20 UTC — ROOT CAUSE of "the profile we were running is garbage": step profile launched the OLD base build

Owner's VS step profile "Magannatha SE flip68 (step)" passed --flip68build = the BASE
MagannathaSeFlip68Build, while every Test 1/2/3 verification ran --patterna =
MagannathaSePatternABuild. The base build predates the whole day's canon: YellowCrossover=true
(Yellow still crosses), Role2StaysOnB=false (T/S/B role 2 swaps to the A mineral after 3 sets —
6-S2 "wanders away and takes SA away from S3", owner's 16:25 complaint verbatim), and no stage
at all. Nothing fabricated — pat3b's numbers are real — but the fix landed in a build his
profile never launched.

FIX (no code touched): Properties/launchSettings.json — "Magannatha SE flip68 (step)" now passes
--seed=3 --patterna --nocolavoid --stepwindow=450 (same build class as every verified run from
pat1 through pat3b). Base --flip68build behavior left unchanged on purpose: MagannathaSePatternJitBuild
derives from the same base class, so flipping the base virtuals would silently rewrite JIT books.

## 2026-11-24 ~23:45 UTC — Test 3 stage park: COMMANDED press, engine no longer chooses S2's cell (owner 16:59)

ROOT CAUSE of the owner's "screenshot verifies fabrication" (16:59): the pat3b stage gated S2's
COMMANDS but left its POSITION to the post-deposit engine auto-resume; arbitration shoved S2 from
its walk target to (130.918,19.354) — 1.09u WSW of 5-S1's stand (131.685,20.190), floating OFF
SB's face toward SA's corridor (owner screenshot f270). The agent then DESCRIBED S2 as "the
passive waiter beside S1" — false, and the screen proved it. Lesson (again): never assert a
worker is "in position" without the WPOS coordinate.

CHANGE (W6 stage, stageGateWorkerTag path): one commanded park row — MoveRow to the jitplant
press point (stand + 0.25u toward SB center, -0.16 lateral champion offset, UNREACHABLE/
in-footprint), PositionTolerance 0.3 so the row passes at the grind halt. No stop row — the
press is the freeze (jitplant1 lesson). Overrides the engine auto-resume the frame S2's deposit
edge passes.

VERIFIED (test-runs/pat3c.log): S2 gets exactly ONE park command f221 (MOVE (131.83,19.93) =
the computed press point), grinds to a halt at (131.750,19.906) by f258 and freezes there
(ability 0) f258-f291 — 0.29u from S1's stand, nose-on SB's face (1.31u from center). No drift,
no SA corridor. S1's cycle untouched (flip edge f289 exactly, stand never displaced). Gate
releases on the f289 edge; S2's SMART f291 — and because it is ALREADY pressed at the mineral,
the takeover cycle is 45 frames (pickup f337) vs the 60-frame displaced-node cycle in pat3a/pat3b
— ~15 frames recovered per set for free. One executor self-heal line (queued HARVEST_GATHER to
SB, set=heal) fired the same frame as the gate-passed Gather — same target, not a conflicting
command; watch it if the park freeze ever spans a heal-enabled wait. 6-S2 SB-only (5), 4-S3
SA-only (4), [BANK-200] f348, 12 ATTACKs.

## 2026-11-24 ~23:55 UTC — JIT role-3 PRESS-PIN transfer: S3/B3/Y3 learn T3's champion pin (owner 17:58)

SPEC (owner 17:58): "have S3, B3, and Y3 learn the pin and burst that T3 is doing" — T3's
champion kick (press at the A-mineral face, stop-bump role 1 off the flip, role 1 busts to the
hatchery at full speed) extended to all four teams in the SE JIT build. Scope: SE JIT only
(`UseJitRole3PressPin` virtual, override true in MagannathaSePatternJitBuild; base false, so NW
JIT keeps its stop-bump cells untouched).

CHANGE (smallest additive): new helper `AppendJitPinCells(book, mineral, mineralTag, standDx,
standDy, role1FlipFrame)` — stack MoveRow(stand, flip-42), press MoveRow(stand+0.25u toward
center, lateral -0.16 champion offset, UNREACHABLE), SMART GatherRow(tag, flip+11) with
PositionTolerance 0f; book TERMINAL after the SMART (engine owns role 3 on A, same as T3).
Stand offsets + flip frames measured from jitbase.log (SE): S1/SA stand (-0.266,+0.817) flip
f71; B1/BA stand (-1.372,+0.009) flip f69; Y1/YA stand (-1.341,+0.166) flip f69. W1/T3 champion
block NOT touched.

BUG LESSON: the initializer leaves a leftover pre-pin Gather row (rf66/67/64) in W4/W11/W12's
books. If it survives, role 3 re-anchors at the old stand and the pin never forms — the kick
never happens and the run is IDENTICAL to the stop-bump baseline (jitpin1.log, all four metrics
matched jitbase exactly). Fix: `w4Book.RemoveAt(1)` etc. before appending the pin cells. Tails
and bank/attack else-branches guarded with `!(JitFirstReturnBump && UseJitRole3PressPin)`.

VERIFIED (test-runs/jitpin2.log vs jitbase.log, analyze_jit_burst.py):
- Role-1 flips UNCHANGED: T1 f69, S1 f71, B1 f69, Y1 f69. S1 stand (129.734,19.317) undisplaced
  through f65+ — the pin does not disturb the harvest.
- S1 deposit 105 -> 97 (-8f); halfway 95->87, arriveRP 101->93. B1 deposit 100 -> 92 (-8f),
  92->84 halfway — EXACTLY T1's champion curve (T1 84/90/92 both runs). Y1 deposit 103 -> 98
  (-5f), halfway 92->85 — gained but still ~6f behind T1 at deposit.
- S3 froze at (129.659,19.250) ability 0 from f42 to the f82 SMART; B3/Y3 SMARTs f80. Books
  clean 4-row terminal (park, stack, press, SMART tol=0).

DIAGNOSIS (unconfirmed): Y1's weaker burst matches the 20:24 note "possibly clockwise in
mirrored spots like Y1" — Y3's press lateral offset (-0.16, tuned for TA's geometry) likely
pushes the wrong way on YA's mirrored face. Next: sweep Y3 lateral sign first (+0.16), then a
-0.10/-0.15/-0.20 fine sweep like the TA champion, metric = Y1 halfway/arrival/deposit vs
current 85/91/98.

## 2026-11-25 ~14:00 UTC — Pattern A SPLIT formation (owner spec 05:30): new build, converged sweep (runs pasplit1-4)

SPEC (owner 2026-11-25 05:30): the inside six split at frame zero and walk straight to their
nearest mineral, speed-mining on the 6-S2 model — W4->TB, W5->SA (unchanged champion), W6->SB
(the model, unchanged), W7->BB, W8->BA, W9->YB (owner 07:48: "W9 is nearest remaining, assigned
YB"). W1-W3 open unchanged to get W2 mining TA as fast as possible; W3 then parks as SA's
SECOND miner (supersedes its TB leg). Yellow wing rotates: W10 does the W2-shape BB mineral
walk, stages at the NE corner of the hatchery rim to bump W11 to YA, then is BA's second
miner; W11 is the YA first miner (f0 SB mineral walk + stage + frame-swept SMART); W12 stays
YA role 3 without the burst. No crossover, no team switch, no stage gates — everyone repeats
their own mineral ASAP. Pairs flip ASAP: first miner earliest, role-3 engages at flip+1
(pickup flip+46, the 45-frame handshake — VERIFIED champion pattern, palegs4).

CHANGE (all additive): new `MagannathaSePatternASplitBuild` (+ `--patternasplit`, SE only,
implies --flip68build). Base flip68 gained `UseSplitFormation` + seven SMART-frame virtuals
and a split block in TrySeed that rebuilds W3/W4/W7/W8/W9/W10/W11/W12 books + retargets
(W3{sa}, W4{tb}, W7{bb}, W8{ba}, W10{bb,ba}, W11{sb,ya}). W1/W2/W5/W6 books untouched.
launchSettings: "Magannatha SE Pattern A split (step)" = --seed=3 --patternasplit --nocolavoid
--stepwindow=450 --wpos. BUG FIX en route: --patternasplit had to be added to IsHarnessArg —
without it hasLadderArgsEarly went true and the bot died in RunLadder ("Connecting to
127.0.0.1:0").

ROUND-BY-ROUND (bank-200 / first flips):
- pasplit1 (initial: SMARTs TB16/BB16/BA12/YB20, W11 stage = E-W mirror (127.5,19.1), W10
  "NE corner" with +y): bank f343. FAILURES FOUND: (a) +y is SOUTH — the "NE corner" was the
  SE corner on the seats' own side; real NE = hatch(+3.125*0.7071 in x, MINUS in y) =
  (129.71,22.29). Hatchery center measured (127.50,24.50); seats: north row W1-W6 y=21.5,
  east column W7-W12 x=130.5. (b) W12 flipped the EMPTY YA first (pickup f77) and DEMOTED
  W11 to second miner (f123) — the teal W1 never races T2 because TA is busy until the flip
  gates it; YA had no such gate. FIX: W12's SMART held at PickupAtTargetWait(W11, YA).
  (c) role-3 pickup flip+46 verified as CORRECT (engage flip+1) — not a bug.
- pasplit2 (NE corner fixed, W11 stage = 180-degree rotation (127.5,29.9), W12 gated,
  SMARTs 21/19/14/23): bank f339. W11 first-miner restored (f84) but the south stage is a
  4.4u detour: W11's SMART fired at f13 mid-detour, arrived YA stand f40, pickup f84.
- pasplit3 (W11 stage = YA's SMH (132.754,24.523) — W2's stage point IS its target's SMH
  area ((127.5,19.1) vs TA SMH (127.06,19.35)), the faithful analog; SMARTs 25/22/14/26):
  bank f340. YA 75, TB 76, YB 74.
- pasplit4 (SMARTs 27/22/14/28): BYTE-IDENTICAL flips to pasplit3 — sweep converged.

CHAMPION (pasplit3/4 config): first flips SB 68 (W6), TA 69 (W2), BA 71 (W8), BB 71 (W7),
SA 72 (W5), YB 74 (W9), YA 75 (W11), TB 76 (W4). Second miners engage flip+1: T3 pickup 115
(69+46), Y3 121 (75+46), T2 118 (72+46, SA), Y1 117 (71+46, BA). SMART sweep table:
TB {16:81, 21:77, 25:76, 27:76} / BB {16:74, 19:71, 22:71} / BA {12:71, 14:71} /
YB {20:77, 23:75, 26:74, 28:74} / W11 stage {E-W mirror: demoted, 180-deg:84, YA-SMH:75}.
Bank-200: f339-340 (pasplit2 f339, pasplit3/4 f340 — one frame of deposit-interleave
quantization; the round-4 config has strictly better flips). Old Pattern A comparison:
pat3c bank f348 with TA 69 / SA 72-ish champion flips but BB/YB/TB/YA flipped later and by
choreography. vs Sharky speed mining: Sharky's measured SE run flips A minerals later
(Sharky reaches first pickups ~f74-80 per the Nov-22 comparison entry).

OPEN: W10's bump of W11 unverified — W10 sits at the NE corner (129.71,22.29) through the
bump window (release rf30), but W11's SB-walk path passes ~2u east of that cell, so the
physical bump may not fire. Owner to confirm in the VS step-through whether the NE cell is
where he wants the bumper (or whether the bump should come from W12's side). Sweep knobs
left: W11 walk-exit rf7->5-9, W10 release rf30, role-3 SMART offsets per pair.

### 2026-11-25 ~19:30 UTC — W10 bumper cell correction (owner 13:50: "10-Y1 is going the wrong direction to give 11-B3 a bump")

- The rim-NE-corner stage made 10-Y1 cut back WEST off 11-B3's lane — no contact
  (owner screenshot). Fix: bumper cell = 0.8u short of YA's SMH stand toward the
  hatchery, ON the lane (virtuals `SplitBumpOffset` / `SplitBumpLaneShift`).
- **Lane geometry (seed=3, measured pasplit5-7):** 11-B3's SMART-YA walk lane runs
  y≈25.1-25.6 through x 131.3-132.7 — ~0.85u SOUTH-on-screen (+y) of the
  SMH-hatchery line (y=24.52). 12-Y3 walks the SAME lane ~8 frames behind
  (f24-36 vs f18-26). Consequence: any cell within contact range of 11-B3's lane
  is also inside 12-Y3's lane — the bumper may only RENT the cell, not own it.
- Sweep: 0.8/0.0 (pasplit5) min d 0.846 NO contact. 0.45/0.0 release rf30
  (pasplit6) contact f19-31 (min d 0.46) BUT the 12-frame pin-drift sat in
  12-Y3's lane -> Y3 parked 0.78u short at (131.97,24.30), pickup slipped
  121->134 (one lost cycle on YA). **Champion: 0.45 lane shift + release rf22**
  (pasplit7): contact f19-23 (min d 0.458 f21), 10-Y1 exits north to BA
  (steep path clears 12-Y3's arrival by ~0.9u), 12-Y3 parks at the SMH
  (132.75,24.52), pickup 121 restored. BA SMART gated at f65 — rf22 release
  costs 10-Y1 nothing (Y1 117 unchanged).
- Note: the contact does NOT deflect 11-B3 — it is already at cruise on a
  straight walk; flip YA 75 and path identical with/without the bump. The bump
  is a physical tap, not an acceleration, at this approach angle.
- Flips/bank unchanged from the converged sweep: SB 68, TA 69, BA/BB 71,
  SA 72, YB 74, YA 75, TB 76; second miners T3 115, Y1 117, T2 118, Y3 121;
  bank-200 f340 (pasplit7 byte-comparable champion).

### 2026-11-25 ~15:30 UTC — North-3/West-3 shape alignment (owner 14:51: "Frame 0 thru 24 The North 3 need to act like the West 3 except their mineral YA is East")

- Mapping: North 3 = 12-Y3/11-B3/10-Y1 (north end of the east column), West 3 =
  1-T3/2-T1/3-T2 (teal, TA/TB wing). Role-for-role: 11-B3<->2-T1 (A-mineral
  first miner), 12-Y3<->1-T3 (A second), 10-Y1<->3-T2 (B-side detour, then
  second miner). 12-Y3 and 10-Y1 already replicate their counterparts' shapes.
- 2-T1's f0-24 shape (measured): SMART-creep->BB f0-7 (0.27u), fast MOVE f8-13
  toward (127.5,19.1) — the NOSE point ~0.65u short of TA's center on the
  hatchery->TA line, MOVE covers 0.85u, SMART->TA rf13 covers the last 1.25u,
  PARKED + harvest-locked f24 -> flip 69 (= 24 + 45).
- 11-B3's gap: SAME row structure but (a) seat->stand leg 2.59u vs 2.36u,
  (b) f0-7 creep dead at 0.08u — pinned between W10/W12 in the east column
  (pasplit10: a plain MOVE row-0 is byte-identical — traffic, not command type),
  (c) SMART walk speed == MOVE speed at this acceleration regime (~0.10-0.125
  u/f), so SMART-frame sweeps (rf13 vs rf17, pasplit8/9) buy ~1 frame total.
  Park floor f29 -> flip 74-75.
- Changes kept: W11 row-1 reposition retargeted from ya.SMHarvestPoint to the
  nose point on the hatchery->YA line (`SplitW11NoseDist` 0.65 — the faithful
  analog of W2Reposition (127.5,19.1)); `SplitW11YaSmartFrame` 17 (pasplit9
  champion: YA flip 74, Y3 120 = 74+46 handshake preserved, W10 bump contact
  intact min d 0.51 f21, 12-Y3 untouched at the SMH).
- The residual 5-frame gap to 2-T1's f24 is seat geometry (longer leg + dead
  creep), NOT command-tunable. The only remaining lever is a physics launch
  (10-Y1 ramming 11-B3 from behind — pin+launch from 2026-11-24), untested.

### 2026-11-25 ~16:20 UTC — North 3 = team teal, inverted mirror (owner 16:10)

- Owner correction: the yellow wing is teal's trio yawed, not a bumper
  exercise. "W10 goes North, W11 goes South same as Teal going East and West.
  W10 needs to do the same thing W3 does in a different direction."
- Implemented (pasplit11): W10 = W3's exact book rotated — stage 3u outward
  (NORTH to (130.5,22.5)) f0, reposition f8 at 55% toward BA's lane, BA SMH
  rf24, SMART 65 (BA second-miner role unchanged, Y1 pickup 117 held). W11 =
  W2's book rotated — SOUTH jog f0 (plain MOVE to (130.5,29.5); no mineral
  lies south, stands in for W2's SMART->BB cut at rf7), nose reposition rf7,
  SMART->YA rf17. W12 = W1 unchanged. Bumper-cell virtuals REMOVED
  (SplitBumpOffset/LaneShift/SplitW10BaWalkFrame) — superseded, not layered.
- Pasplit11 telemetry: W10 stages north then east to BA SMH (132.75,22.79)
  parked ~f40 — the W3 S-curve rotated. W11 south jog only crawls 0.2u in
  f0-8 (W12's lane blocks it), collides W12 (min d 0.272 f27), parks f34,
  YA flip 78 (regressed from 74 — south jog + W12 shove cost 4 frames).
  12-Y3 still parks at the SMH f34, pickup 124 = 78+46 handshake intact.
  All other flips unchanged (SB 68 TA 69 BA/BB 71 SA 72 YB 74 TB 76), bank 341.
- Run ended f5342 (external session close, not the bot — the one-time
  post-bank-200 hatchery taps are 12 in both pasplit10 and pasplit11).

### 2026-11-25 ~16:30 UTC — OWNER'S SCREEN COMPASS (permanent lesson) + direction fix

- **The owner's game screen renders game +y as UP** (verified on his 16:22
  screenshot: the north-row workers 1-T3/2-T1 at game y=21.5 show at the
  BOTTOM of the screen; 12-Y3 at game y=27.5 shows at the TOP; +x is normal,
  east = right). Therefore HIS compass is: north = +y, south = -y,
  east/west = +/-x. Any direction he states verbally ("W10 goes North") is
  in SCREEN compass. pasplit11 inverted both workers (W10 staged to y=22.5
  = down-screen; W11 jogged to y=29.5 = up-screen) — the exact opposite of
  his instruction, because the game compass was used.
- Fix (pasplit12): W10 stages 3u toward his north = (130.5,28.5) (W3's 3u
  west stage rotated, same magnitude). W11's "south" jog = the SMART walk
  toward SB (133,19.5), which from the yellow seats (y~26) bears almost
  exactly down-screen — owner spec 05:30 "mineral Walk to SB" restored; it
  WAS the correct W2 analog all along (W2's SMART->BB is W2's sideways jog).
- Teal part geometry (measured): W2 jogs toward BB only ~0.27u in f0-7 and
  W3 stages west ~0.27u — they LEAN toward each other (gap 1.0 -> 0.46) but
  do NOT pass through; then each takes the lane nearest its own seat: W2
  (west seat) -> TA (west target), W3 (east seat) -> SA (east target). No
  crossing. The yellow mirror: W10/W11 lean toward each other, then W10
  (seat y 25.5) -> BA (y 22.5, the north target) and W11 (seat y 26.5) ->
  YA (y 24.5, the south target). Also no crossing — but the lean itself is
  the clip, fired simultaneously at f0.

### 2026-11-25 ~17:45 UTC — CANONICAL BASE: Pattern A split champion (owner: "Save this as a book to return to")

- The pasplit12 configuration IS the canonical Pattern A split base. Bank it
  before the pin/burst chain experiments:
  FLIPS: SB 68, YA 68, TA 69, BA 71, BB 71, SA 72, YB 74, TB 76; second
  miners T3 115, Y3 114, Y1 117, T2 118 (flip+46 handshake); bank-200 f340.
  Books: inside six = 6-S2 model move-thru + swept SMART onsets; W1-W3 teal
  canon (W3 = SA second miner); W10 = W3 rotated (stages 3u toward owner's
  north = (130.5,28.5), BA second miner); W11 = W2 rotated (SMART walk->SB
  = the south jog, nose reposition rf7, SMART->YA rf17); W12 = W1 (gated YA
  second). Swept virtuals: SplitTbSmartFrame 27, SplitBbSmartFrame 22,
  SplitBaSmartFrame 14, SplitYbSmartFrame 28, SplitW11YaSmartFrame 17,
  SplitW3SaSmartFrame 66, SplitW10BaSmartFrame 65, SplitW11NoseDist 0.65.
- To return: this subclass state (MagannathaSePatternASplitBuild +
  UseSplitFormation block) with NO pin/burst rows after the first cycles.

## PIN/BURST CHAIN 2026-11-25 (owner spec 17:39) — pasplit13/14/15 RESULTS

BUILD UNDER TEST: `Magannatha SE Pattern A split (step)` (MagannathaSePatternASplitBuild, --patternasplit --seed=3). Baseline champion pasplit12: bank-200 **f340**, no pool.

### FIX B VERIFIED — delayed burster SMART preserves the kick (pasplit15)
- Burster STAY cell: plant (move) on burstee-flip−3, self-STOP, SMART held to flip+8 (after the burstee's move manifests ~8f late). Champion jitplant press: stand + 0.25u toward mineral + lateral −0.16.
- 2-T1 TA→hatchery deposit: **193 vs 200** (champion/p14). WPOS: T1 leaves the stand f178 ALREADY AT CRUISE — (127.21,19.40)→(127.27,21.45) = 2.07u in 12f = **0.17 u/f from the first step** (champion averages 0.11 u/f with a ramp). 1-T3 pinned at press (126.72,19.25) throughout.
- 8-B2 BA→hatchery deposit: **196 vs 204**; B2's BB second-miner pickup **272 vs 281** (p14) / 275 (champion).
- COSTS (A-side cadence): T3 next TA pickup 217→225, Y1 next BA 221→228, B3 YA 265→281. Bank-200: p14 358, p15 358, champion 340.

### ENGINE LAW (new, high confidence, all samples log-cited) — SECOND-MINER ATTACH SPACING
A mineral admits a second gather-attach only ~45f after the incumbent's attach. An arriving gather walk that reaches the mineral inside that window is REJECTED and the engine re-routes the walker onto the nearest OTHER mineral's face — it then mines THAT mineral (SMART target does not re-assert).
- ADMITTED: champion SA S1 attach 242 → T2 attach 285 (43f) — same face slot 0.3u apart, both mine SA. Champion TA T3 70 → T1 125 (55f). p15 TB S3 238 → T1 284 (46f).
- REJECTED: p15 SB S1 attach 242 (S1's burstee switch from the chain!) → S2's walk arrives 252 (10f) → S2 expelled west, re-attaches SA's NE face (130.92,19.35), mines SA there (its cycle-3 SMART was a legal SB SMART, fired f223 IDENTICAL frame to champion). p15 SA S2 attach 274 → T2's walk arrives 282 (8f) → T2 expelled, wanders to TB stand, eventually re-attaches SA's far EAST face f365, pickup 410 (vs champion attach 285/pickup 330). p14 same rejection → T2 re-attached **BA's face (132.84,21.66) and MINED BA** — SA left idle, BA double-staffed with Y1.
- NOT contradictory: p15 opening B1 (133.03,21.32) and B2 (132.66,23.00) both pickup f72 — they are on DIFFERENT minerals (BB / BA), 1.7u apart.
- CHAMPION NEVER TRIGGERS IT because S1 stays on SA and S2 on SB — attaches naturally ≥43f apart. THE CHAIN'S S1→SB BURSTEE SWITCH CREATED THE SB CROWD: S1 expelled S2, S2 duplicated T2's SA, T2 got expelled in turn (or to BA in p14), SB left single-staffed (S1 alone; SB idle f332–399 = 67f). This, not abstract "cadence", is the bank-200 −18f.
- CONSEQUENCE FOR DESIGN: any deliberate same-mineral pairing must time the second worker's attach ≥~45f after the incumbent's (or have it waiting in position to take over at the flip). A burstee-switch onto a mineral whose role-2 is incumbent ~now will expel the role-2. S1→SB is net-harmful AS PLACED; the kick that works (T3 STAY on T1@TA) does not require it.

### v1 FAILURE (pasplit13, fixed by FIX A + FIX B)
- Burstee got a direct switch-move; its arrival-gated SMART fired while CARRYING → engine converts gather-while-carrying to return (Engine Law above) → FlipWait false-passed → T1 deposit 254, TB flip 331. FIX A = return-first burstee (ReturnRow on the flip edge + HandoffWait + move to B SMH) — T1 deposit restored to 200 (p14) / 193 (p15).
- v1 burster SMART fired stop+1 = 2-9f BEFORE the burstee's flip-frame move manifested (~8f harvest-renewal lag) → zero kick (owner law 11-20 20:51). FIX B = hold burster SMART to flip+8.

### OPEN FOR OWNER DECISION
- (a) Keep yellow-only chain (Y3 pool builder at (127.6,30.6), built f367 p13/p14 — real asset per spec) + revert teal/salmon/blue chains to champion rows.
- (b) Keep T3 STAY kick (works, −7f on T1 return) + revert S1's SB switch (the walkabout source). Estimated bank ~345-350 with T1's kick and no salmon damage — UNVERIFIED, needs a run.
- (c) Engineer cadence-aware pairings (attach spacing gates) — larger effort.
- NOTE: kick gains on the teal wing are partially clawed back at TB: chain T1 TB pickup 284 vs champion 271 (T1 waits out S3's 238 attach +45).
- SWEEP DIMENSION if kicks ever need more: press lateral per kick direction (press currently mineral-side of the stand = correct per owner 19:16 blocked-path lesson; separation pushes burstee onto its return line).

## CANON WORKER LABELS — PatternASplit (owner spec 2026-11-25 18:47 "Trade Names")
The label IS the identity (no overlay/patch/old-name parenthetical). Rule: role 1 =
mines the team's A mineral FIRST, role 2 = mines the team's B mineral, role 3 = waits
for the A mineral. First-mined minerals verified from pasplit15 WPOS pickup stands.
- W1=1-T3 (TA, takes over f115), W2=2-T1 (TA first f70), W4=4-T2 (TB first f76)
- W5=5-S1 (SA first f72), W6=6-S2 (SB first f68), W3=3-S3 (SA second f118)
- W8=8-B1 (BA first f72), W7=7-B2 (BB first f71), W10=10-B3 (BA second f117)
- W11=11-Y1 (YA first f68), W9=9-Y2 (YB first f74), W12=12-Y3 (YA second f114)
Implemented in TeamLabelRegistrationHelper (PatternASplitBuildMode-gated flip68 table)
and BabySharkMiningManager display map (same gate). The plain flip68 family
(SE/NW/Pattern A/Pattern JIT) keeps its 2026-11-20 table — the split opening is the
only family member that crosses teams. AssignedWorkerDto.Role = FinalLabel, so
GetInstructionLabels' role→{team}A/{team}B targets now MATCH each split worker's
actual book (the old labels generated mismatched targets, e.g. old 4-S3's targets
said SA while its book mined TB). "W*/canon-*" SeedBook names are row-template
lineage, not worker identity — intentionally unchanged. Analyzer tools
(chain_trace/chain_frames/chain_stands/analyze_pa/analyze_paswap/baseline_halfway/
measure_drift) had the old map hardcoded — updated to canon. Verified end-to-end in
pasplit16 (Assignment lines + f60-70 stands all agree with the table).

## YELLOW BUILDER SWAP 2026-11-25 19:27 — pasplit19 RESULTS + fixes (pasplit20)

Owner spec (three parts, all in `Magannatha SE Pattern A split (step)`, seed 3):
(1) switchers park ON the busy incumbent and hold the SMART until the
    incumbent has 32 harvest frames ("workers wandering is unacceptable");
(2) yellow builder swap — 12-Y3 mines ONE MORE TURN and stays on YA;
    11-Y1 gets burst off YA to build the pool (route: north rim close-but-
    not-dragging, redirect at pool-2W/2.5S, double SMART return north of
    the hatchery, move PAST the pool + redirect ~1 frame before the halt,
    build at bank 200);
(3) the builder must not carry 5 minerals into the build — deposit first.

pasplit19 (first implementation, all three parts) RESULTS — bank-200 f379
(champion f340), two failure modes:

FAILURE A — transition latch vs frame-gated stop (deadlock). The launch
gate was PickupAtTargetWait(Y3) AFTER the kick stop (RequireFrame 215).
The pickup-transition latch only sets when the gate row is the book's
current row ON the single transition frame; the stop held the book until
f215, five frames AFTER Y3's real pickup (f210), so the latch never set.
11-Y1 sat at the YA press with ability 0 forever and its frozen press
PINNED 12-Y3 — Y3 never returned its f210 cargo (deposits=1, stuck at
(132.68,24.51) through f286+). FIX: GateWait(w12) — a STATE latch on
Y3's ReturnDrone (1184); evaluated from f216 while Y3 is carrying, it
passes immediately. Lesson: PickupAtTargetWait must be the CURRENT row
on the transition frame — never place a frame-gated row between the
transition and the latch.

FAILURE B — SMART from the open SMH stand on a busy mineral is spacing-
rejected. Part 1 parked the switcher at the B SMH stand (~1.4u out) and
fired the SMART in place; TB/SB/BB attaches were rejected and re-pathed,
pickups 363/344/351 vs the pasplit18 arrival-gated champion 268/290/274
(54-95 frames lost). The champion's tol-0.75 gate had forced the worker
to grind INTO the mineral face (within 0.75 of the center) before the
SMART fired. FIX: grind-press row first (ChainPressPoint from the B SMH
stand, 0.25u inside the face, the stage-park idiom), THEN the 32-frame
wait, THEN the in-place SMART nose-on.

Part 2 verified working: 12-Y3 mined its one-more-turn (pickup f210) and
its new loop tail held it on YA; the pool walk is gone from its book.
Part 3 structurally guaranteed: 11-Y1 never harvests after its f68 set,
so it arrives at the pool empty; the route's two SMART returns deposit
any unexpected cargo.

## FREE WINDOW CORRECTION 2026-11-25 (pasplit19/20 post-mortem, supersedes
## the earlier "45f attach-spacing" shorthand)

A miner's cycle is: attach -> 45 harvest frames -> PICKUP (mineral frees,
carry walk ~43f) -> deposit -> ~35f walk back -> re-attach. The mineral is
FREE from pickup to re-attach (~79 frames on the Magannatha SE split). The
harvest-frame tracker's ACTIVE-harvester count reads 0 for the whole free
window (it only counts the harvest handshake, not the return).

Consequences (all log-cited, pasplit19 + pasplit20, seed 3):
- A Wait with RequireHarvestFrames=32 parked on a mineral whose incumbent
  is RETURNING holds through the entire free window (0 active frames) and
  fires ~9 frames AFTER the incumbent's re-attach; the SMART is
  spacing-rejected (fired <45 after the incumbent's pickup) and the
  switcher attaches one full cycle late (2-T1 TB pickup f363 vs champion
  f268; 5-S1 SB f344 vs f290; 8-B1 BB f351 vs f274).
- The champion plant (arrival-gated in-place SMART, PositionTolerance 0.75
  on the mineral, send gate on) attaches INSIDE the free window at
  pickup+75 and wins the claim; the incumbent's next cycle defers
  (4-T2's following pickup = T1's +76).
- The owner's "park and wait 32 harvest frames" rule can only work when
  the parked worker arrives while the incumbent is HARVESTING (frames
  accumulate). For chain switchers arriving mid-return it is strictly
  harmful. The executor's gather-send gate (IsGatherRowSendReady, the
  32-frame release lead, owner spec 2026-10-16) already implements his
  32-frame concept for the harvest-phase case.
- Same-frame command cascade: the control-advance loop can execute
  multiple book rows in ONE frame. A Stop (RequireFrame) followed by a
  gate that passes in the same cascade fires STOP+MOVE in one step; the
  engine keeps the STOP (pasplit20: 11-Y1 froze at the YA press with
  ability 0, [Mining Command] flip68.8 STOP and flip68.10 MOVE both at
  f215). Fix: rf=1 on the row after a frame-gated Stop. (A queued
  ReturnRow behind a move is safe — Queue=true rides as the secondary.)
- PickupAtTargetWait transition latches only set when the gate row is the
  book's CURRENT row on the single carrying-transition frame; a
  RequireFrame-gated row in front deadlocks them (use GateWait, a state
  latch on the gate worker's 1184, instead).

## IDLEWAIT CASCADE SERIALIZER 2026-11-25 (pasplit25)

- Two PRIMARY moves fired in one cascade step fight UNPREDICTABLY and the
  loser is CONSUMED (book advances, command lost → stall). pasplit23: a
  queued SMART between two same-step MOVEs became the worker's effective
  order (11-Y1 walked back to the hatchery rim, stalled at (126.15,27.16)).
  pasplit24: with a big-tolerance leg absorbing the cascade, the FIRST move
  won instead — 11-Y1 crept to the approach (125.60,28.10) and the
  past-leg row was consumed; the book then stalled on a 0.2u fine gate,
  the pool was NEVER built, bank-200 came at f356 with no SPAWNINGPOOL.
- A bare Wait row (no gates) passes on ANY frame — it cannot serialize two
  moves behind a position gate (rf is ABSOLUTE from InstructionStartFrame=0,
  not relative to the row in front).
- Reliable serializer = the engine halt: a worker that reaches a move
  target shows CurrentAbilityId = 0 while standing (proven by the
  pasplit20 STOP+MOVE post-mortem "the STOP stuck, ability 0 forever").
  A Wait row with TargetAbilityId = 0 (and PreviousAbilityId = -1)
  passes ONLY on that halt. Bracketing each leg's move with this IdleWait
  guarantees every following move fires ALONE in its own cascade step.
- The owner's "1 frame before the halt, no deceleration" micro-redirect
  (same-frame MOVE + MOVE, last wins) is engine-unsafe — sacrificed in
  the pasplit25 builder route (region gate → IdleWait → past leg →
  IdleWait → pool move → bank wait → build).
- CORRECTIONS (pasplit25/26): (1) An orderless worker reads
  CurrentAbilityId = -1, NEVER 0 (ObservationManager: no orders → -1) — a
  Wait gated on TargetAbilityId = 0 can never pass. The pasplit20 "STOP
  stuck, ability 0 forever" was the STOP ORDER lingering, not the halt
  state. (2) The flip68 book-executor path (the one that logs "[Mining
  Command flip68.N]") had NO position term for Wait rows at all — the
  positionSatisfied check lives in a different executor path — so a Wait
  with LiteralX/LiteralY + PositionTolerance stalled the book forever.
  Fix (pasplit27): additive waitPositionSatisfied term in the flip68 hold
  check, active only when a Wait row sets PositionTolerance > 0 (no
  pre-existing Wait row does).
- VERIFIED (pasplit27, seed 3): 11-Y1 builder route fires one command per
  frame — approach move f250 (region gate), past-pool leg f265 (idx15, 15
  frames after the approach halt, ALONE in its cascade), pool move f297
  (idx17), parked at the pool (127.600,30.600) from f332, bank-200 f356,
  BUILD_SPAWNINGPOOL (127.63,30.61) issued the SAME frame. 12-Y3 loops YA
  (114P 139D / 210P 235D / 307P 337D / 408P 438D). Switchers hold champion
  pickups 268/290/274. The book-end "instruction list ended without a jump
  row" at f356 (Y1, index 20) is the terminal row after the build — by
  design. 3-S3's cycle-3 walkabout (380P vs ~332 clean) remains the open
  item — the spacing-reject self-reattach on an empty mineral.

## YELLOW BUILDER MANEUVER 2026-11-26 05:09 (pasplit28)

- Owner spec: BOTH yellow workers do NORMAL MINING on YA until the
  appropriate time ("walking to a mineral and not collecting a harvest is
  a total failure"). Whichever is LAST to mine YA gets burst off BY THE
  PARTNER. The burstee returns (path close to the hatchery, not dragging),
  deposits its 5 minerals, then the SHORTEST walk to the pool: a
  move-THRU point (NOT a destination — never decelerate), and ONE FRAME
  BEFORE passing the pool a move to the pool, then the shortest
  coordinated bank-200 wait, then build. Which worker builds is
  UNDECIDED — run the maneuver both ways and time it.
- pasplit28 shape (builder = 12-Y3): W11 = opening + cycle1 (68P) +
  STAY-cell press plant on the f99 deposit + kick stop f207 + GateWait +
  re-gather on the freed YA (f+2) + cycle + loop tail (normal mining
  resumes — Y1 keeps looping YA). W12 = opening + cycle1 (114P) + cycle2
  (210P, the KICKED cycle — kick is physical, the book runs a standard
  cycle) + pool build tail (move-thru pool+1.5N -> IdleWait(pool, 0.25)
  -> pool move rf1 -> bank wait -> build).
- DEPOSIT-EDGE CASCADE LEAK (pasplit28): CargoReturned is a computed
  TRANSITION edge (WasCarrying && !IsCarrying, WorkerInstructionRuntime)
  — true only on the single deposit frame — and ANY plain Wait row
  current on that frame passes via cargoHandedOff. Chaining AppendCycle
  directly on AppendCycle put cycle-2's FlipWait current ON cycle-1's
  deposit frame: it leaked, fired the return while the worker stood at
  the hatchery, and the book blew through to the pool leg carrying (the
  owner's "pool with a mineral" failure) while the partner's GateWait
  never saw the 1184 and froze. LAW: a COMMAND row (the loop-tail
  re-gather GatherRow, rf2) must absorb the deposit-edge cascade between
  two cycles — never let a bare Wait be current on a HandoffWait's pass
  frame.
- MANEUVER VERIFIED (pasplit30, seed 3, builder = 12-Y3): 11-Y1 mines
  its f68 set, plants on the f99 deposit, kicks Y3 at f207; 12-Y3 is
  burst off YA at its f210 flip, kick-accelerated deposit f240, pool leg
  f241 (thru = deposit→pool bearing + 1.5u past, (126.96,31.95)), the
  IdleWait(pool) passed ~f285 — 1 frame before the pass — pool move f286
  ALONE, parked (127.60,30.60), BANK-200 f356, BUILD_SPAWNINGPOOL
  (127.63,30.61) the same frame. 11-Y1 re-gathered the freed YA at f212
  and loops forever (258P 288D / 358P 388D / 459P 489D). All four listed
  failure modes excluded structurally: both mined (no "doesn't mine"),
  tail chains off the deposit edge (no "pool with a mineral"), the kick
  is the proven STAY-cell stop (no "un-burst"), the thru point on the
  travel line + IdleWait serializer (no "never goes to the pool").
- THRU-POINT GEOMETRY LAW (pasplit29 post-mortem): a move-thru point NOT
  on the worker's travel line is just a bad destination — the pasplit29
  thru aimed straight north of the pool while the deposit stand is the
  hatchery's EAST rim (130.34,24.50), the cruise line missed the pool by
  0.5u laterally, the IdleWait never passed, builder froze AT the thru
  point. The thru point must extend the DEPOSIT→POOL bearing past the
  target so the cruise path crosses the redirect gate.
- MINERAL-WALK WALK-THRU SWEEP (pasplit31): 2-T1/8-B1/5-S1's f115/117/121
  SMARTs never appeared as separate commands — each worker already had a
  LIVE gather order from its second-set re-gather (send gate admitted
  ~f107 while the partner mined on), so the duplicate SMART was deduped
  and the walk-thru was already implicit (second flips unchanged:
  170/173/180). 11-Y1 was the only real case (it had a MOVE in flight,
  not a gather): its SMART fired f119 (4f send-gate lag on the free
  window) and an rf116 press re-issue was CONSUMED in the same cascade
  (MOVE+SMART one step, SMART won) — Y1 stayed under the gather, mined a
  second set (168P 201D), Y3's re-attach spaced to 217, the f207 kick
  fired 10f early and MISSED (Y3 deposit 247 vs the kick-accelerated
  240). Fixes (pasplit32): press re-issue at rf120 (clears the SMART's
  issue frame), kick const 210 -> 217.

## pasplit33/34 (2026-11-26): W11 kick fix + 9-Y2 f98 NW-walk test RESULTS

### W11 second-set tracking fix (pasplit33 + pasplit34, identical telemetry)
SPEC (owner 06:00): the f115 YA SMART is a WALK-THRU, not a destination. pasplit31's
failure: the SMART auto-completed a full second set while the book parked Y1 at the
press under a re-issue MOVE — Y1 attached anyway, the kick stop (rf chainY3SecondFlip-3)
fired AFTER 12-Y3's flip, kick LOST (Y3 deposit 247 unaccelerated).
FIX: AppendCycle immediately after the f115 SMART so the book TRACKS Y1's second set;
the press plant MoveRow now fires on the second-set DEPOSIT edge; the stop follows.
VERIFIED (both runs): 11-Y1 68P 99D 172P 202D; press plant MOVE (132.91,24.34) fired
EXACTLY on the f202 deposit edge; STOP at f214; 12-Y3 114P 145D 218P 248D (kick stop
4f before the flip); kicked return fired on the 218 pickup edge; pool leg 249/294;
BANK-200 f356; BUILD_SPAWNINGPOOL f356 — identical to the pasplit30 champion.
Note: second-set edges are 172P/202D (not pasplit31's 168/201) — the rf115 SMART now
fires at f122 (7f send-gate lag vs 4f in pasplit31), sliding Y3's flip 217->218 by one
frame. chainY3SecondFlip const stays 217 (the stop is a frame FLOOR, not a latch).

### LOOP-GATHER INDEX LAW (pasplit33 post-mortem — executor fact, applies to every book)
AppendPatternTail's LoopJump targets loopGatherIndex + 1 and that target MUST be the
tail's FlipWait — i.e. loopGatherIndex is ALWAYS "the last row before the tail", never
"the opening SMART row" by coincidence. Inserting one-shot rows between the opening
rows and AppendPatternTail with a LITERAL loopGatherIndex makes the loop jump back INTO
the one-shot rows every cycle (observed: 9-Y2 re-fired its one-shot f98 NW-walk at
f214/f332 — a perpetual NW-walk loop). Fix: pass w9Book.Count - 1. With no insertion
it equals the old literal (1); with insertions it lands on the last one-shot row.

### 9-Y2 f98 NW-TA mineral walk + f104 SMART Return (owner spec 2026-11-26 06:23)
Booked/fired EXACTLY (pasplit33/34): f98 SMART walk -> live NW TA tag 8813805569
(resolved at booking: 180-deg rotation of SE TA about (76,76) = (25.00,133.50), the
per-session 8.79e9 block — the t2nwwalk2 resolver, unchanged); f104 non-queued SMART
Return -> our hatchery; HandoffWait; YB re-gather fired the deposit-edge pass frame
(f114); Y2 re-mined YB every cycle after (192P 229D 307P 343D 422P 458D) and never
pathed toward the NW ramp/base (WPOS checked to f458).
MEASURED SIDE-FACT: at f98 9-Y2 is 24f into its 40f CARRY leg (74P 114D), not
harvesting. A mineral-walk SMART issued to a CARRYING worker does NOT divert it — the
engine continues the return leg and deposits first (f114); the walk is swallowed with
zero observable movement (positions f98-114 stay on the straight return line). So the
walk phased NOTHING — unlike the 11-21 3-T2 test where T2 was mid-HARVEST at f100 and
the walk yanked it. To phase Y2 mid-harvest the walk must land inside its
attach(->~f29)->pickup(f74) harvest window (roughly f50-70), which sacrifices that
set's pickup; owner's call.

## pasplit35/36 (2026-11-26): loopParkStand experiment + harvest move-thru mandate RESULTS

### owner diagnosis 07:34/08:07 (verbatim laws)
"S2 is wandering away from SB. Do not have Workers wandering away from mineral. When a
mineral is busy the worker Parks there and waits." + "you are not doing Move thru commands
to make the legs as fast as possible and that is why the workers are not in position to
burst."

### pasplit34 ROOT CAUSE of the S2 wandering (WPOS-measured, not assumed)
5-S1's chain-burstee switch (AppendChainBursteeSwitch, owner 11-25 17:39 spec) parks S1 on
SB permanently from f239; S2 (SB incumbent via AppendPatternTail) re-gathered at 223,
arrived SB's face ~253 WHILE S1 occupied the face cell, and the engine's busy-arrival
arbitration parked S2 1.7u WSW at (130.918,19.354) f274-319 (VISUALLY "wandered away";
also cost ~14f on the re-engage: pickup 319 vs ~305). MECHANISM FACT: a busy-mineral
waiter's parked cell is engine-chosen; no command shape puts a second drone nose-on an
occupied face — face-adjacent contact is the best a book can command.

### loopParkStand experiment (pasplit35) — REVERTED, two hard lessons
Shape tested: loop re-gather = Move(SmHarvestPoint, rf2) + SMART. LESSON 1: a Move row
PASSES the frame it is issued, so a SMART directly behind it fires the SAME frame —
same-frame two primary commands, loser consumed (pasplit35 f225: the engage SMART lost,
S2 lost the SB race to S1, flipped 339; the f376 pair split by chance). A position-gated
IdleWait between them is required. LESSON 2 (superseded): a Move to the SMH STAND is a
DESTINATION — the worker decelerates into it. The owner's law (11-23 11:06 + 11-26 08:07)
is move-THRU + latest SMART, never a destination. Reverted in favor of the harvest
move-thru (below).

### 11-19 harvest-thru sweep verdict (recovered from the session record)
Champion = SMH-ray move-thru at offset 1.05 + onset-1 SMART, avgCycle 108.1. The
west-vertex POINT-SMART pin (westsmart run, bank f349) was REJECTED: pins the stand
exactly but the worker walks to the literal point and fully decelerates before
harvesting (~7f/cycle, avgCycle 115.2); and the west vertex is only the true closest
point for YA — for SB/BB the hatchery bearing is ~42 deg off west and the game's natural
center-aim stands land within ~0.25u of the true closest edge anyway.

### pasplit36 (harvest move-thru ON for the split build) — VERIFIED
`UseHarvestMoveThru => true` in MagannathaSePatternASplitBuild only (additive; all other
builds keep the bare-SMART loop). Every steady-state loop re-engage leg is now: MOVE-thru
to the SMH-ray point (HarvestThruPoint, offset 1.05) + onset-1 SMART (the same shape as
AppendPatternTail's 11-19 harvest-thru branch) — on AppendPatternTail books (W2/W3/W6/
W7/W9), the chain-loop tails (AppendChainLoopTail — W5 after its SA->SB switch, W8, W11,
the stay/visit chain cells), and the burstee/visit B-legs (move-thru instead of the
SmHarvestPoint destination move). Command traces verified: one command per frame (S2: thru
f105 -> SMART f122 = onset-1 of the f123 arrival; B2: thru f108 -> SMART f126), no
re-fire storms, loop jumps unchanged. Edge timing: cycles within +-2f of pasplit34
(S1's SB loop 1f faster, bank 200 f357 vs f356 — the thru is position/timing-neutral on
uncontested legs by design; its value is the mandated no-deceleration shape and the
consistent arrival STAND on the SMH ray for the burst geometry).

## TEAL BURST TEST pasplit37 (owner spec 2026-11-26 08:40) — VERDICT: NO KICK, on teal OR yellow

SPEC: give 2-T1 a SMART to remain on TA until 1-T3 is in position to pin and burst; move T1 on
f171; report if T1 is at burst speed matching JIT (champion bar: first-step 0.131-0.137, cruise
0.176 from step 1-2, deposit = flip+23 with kick vs flip+34 without).
IMPLEMENTED EXACTLY (command trace): remain-SMART TA fired f170 (the f170 pickup-edge pass
frame); launch move fired f171 ALONE (new launchMoveFrame=chainT1SecondFlip+1 param on
AppendChainBursteeSwitch; the queued return chained behind it). No same-frame stack.
TELEMETRY (per-frame WPOS): T1 stands motionless f170-177 (ability 1184) — the 8-frame post-
pickup lock is ENGINE-PINNED: the remain-SMART at f170 cannot preempt it. Move manifests f178
(transition frame, correct per the JIT manifest law). Launch first-step 0.122, then 0.137/
0.141/0.127/0.146... a NORMAL ACCEL RAMP reaching cruise ~f188 (10f after launch). Deposit
f193 = flip+23. BYTE-IDENTICAL to pasplit36 (the pre-fix run) — the fix changed nothing
because the dead window is not command-fixable.
CONTACT WAS REAL: 1-T3 halted STOPPED (ability 0) at (126.889,19.250) f169-177 — 0.20u from
T1's stand (127.070,19.335), stacked. When T1's move manifested f178, T3 was shoved W to
(126.719,19.250) at f179 — the separation impulse fired, but the energy went to DISPLACING
THE STOPPED BURSTER, not launching T1: T1 departed from standstill.
YELLOW CROSS-CHECK (same run, same engine — the "working" champion): 12-Y3's kicked launch at
its f218 flip is THE SAME STANDSTILL PROFILE: first steps ~0.015-0.035/f, full accel ramp,
carry 218->248 = 30f. THE KICK IS NOT WORKING ON YELLOW EITHER in the current build; the
earlier "kick-accelerated" claims were misreads (30f carry both ways — there never was a
delta). JIT's champion kick (0.131-0.176 from step 1) has NOT been reproduced by the
stop-press shape in the split build.
PRIME SUSPECT (jitplant1 vs jitplant2, knowledge lines 166-167): jitplant1's clean 0.176 x4
kick had the burster ORDERLESS (live gather order); jitplant2's STOPPED burster produced the
wrong-way hook and no clean burstee launch. The stop turns the burster into an anchor that
absorbs the impulse. NEXT TEST: drop 1-T3's stop row (orderless press, gather held OFF the
kick window per the reqBump law) and re-measure T1's first steps.

## 2026-11-26 pasplit38 — orderless press (owner 09:13 "change what is different")
Context: split-build kick (teal 2-T1 second-set flip f170) failed to reproduce JIT champion launch. pasplit37 diagnosis: burster 1-T3 STOPPED (ability-0 row in AppendChainStayCell) absorbed the separation impulse as its own displacement (shoved W f179, 0.20u creep) while 2-T1 left from standstill 0.122/f.
Change: removed the Stop row from AppendChainStayCell (both call sites: w1Book TA kick, w10Book BA kick). RecordBumpFrame moved onto the press MoveRow (it executes on the burster's deposit edge, satisfies RequirePriorBumpFrame without any stop command — verified in BabySharkMiningManager 2773/3011). Post-bump SMART kept RequireFrame=flip+8.
Result (pasplit38, seed 3, per-frame WPOS):
- 1-T3 orderless: engine grind-halted (126.890,19.250) f176, ability 0 at f177, EJECTED 0.174u W in one frame at f178, SMART f179, pickup f225 (unchanged).
- 2-T1 launch: first step 0.152/f (was 0.125), cruise 0.175 from f181 (was f183). Kick confirmed harder — the stop was eating impulse.
- BUT deposit f193 = UNCHANGED (flip+23). Stronger kick bent T1's path ~0.04u further east (x peak 127.353 vs 127.313); extra distance ate the speed gain.
- Knock-on: 2-T1 later cycles faster (P382 vs 386, D418 vs 422); 10-B3 second set 1f earlier; others ±1 cascade.
Law: a stopped burster absorbs the kick as self-displacement; an orderless burster is ejected and the burstee keeps more momentum. But the kicked trajectory BENDS — the stronger the impulse, the more lateral deviation, and on short legs the bend can cost what the speed gains.
Open: JIT champion (0.175 from step one) still unmatched; JIT had the press planted 30+f pre-flip with T1 mining into it (contact duration), and the kick was on FIRST-return geometry. Next lever: aim the burstee's post-kick return move slightly west to straighten the kicked trajectory.

## 2026-11-26 pasplit39 — anti-bend launchLateral 0.25 west (owner 11:25 "next leg as short as possible") — REVERTED
Test: shift T1's post-kick launch move-thru 0.25u perpendicular-west (new AppendChainBursteeSwitch launchLateral param, T1 only). Rationale: pasplit38 WPOS showed ~0.28u eastward kick drift (~0.35u path penalty).
Result (pasplit39, per-frame WPOS):
- Path became an S-curve (east to x 127.309 f180, then west to 127.027 f189, then east into deposit) — SAME total length as the C-curve. Deposit f193 UNCHANGED (third consecutive run at flip+23).
- Downstream cycles REGRESSED to pasplit37 numbers (306/386/422 vs pasplit38's 305/382/418): the deposit rim point shifted west (127.094 vs 127.287), changing the B-leg start and the TB plant timing.
- Reverted launchLateral to 0f — pasplit38 book restored exactly (deterministic build). Param kept.
LAW (important): the kicked burstee's return leg is NOT distance-bound. It is pinned at flip+23 = 8f post-flip manifest stand (f170-178, the non-queued flip move manifests late; remain-SMART/move-at-171 changes nothing) + ~12f cruise travel + ~3f return-cargo anim at the rim. Kick speed and path micro-geometry are second-order against the 11f fixed overhead. The deposit rim point VARIES with approach angle, so any geometry perturbation propagates ±4f downstream (B-leg plant vs incumbent's mining).
Consequence: to move the deposit frame, attack the 8f manifest stand, not the path. The proven lever is the "cobra kai sweep the leg" queued pre-issue (AppendCycle returnLeadFrames: queued return move-thru issued during cycle-N, manifests instantly at flip — eliminated the same 8f stand on normal returns). Next test: queue the burstee's launch move the same way instead of issuing it non-queued at flip+1.

## 2026-11-27 pasplit41 — TEST (c): hold the incumbent at the stand post-flip — REFUTED, reverted (pasplit42)
Context: pasplit40's working law said the parked burstee's pending harvest is admitted ~7f after the incumbent's body returns and re-claims the stand (T2 arrived f262 -> T1 attach f269). Owner-approved test (c) 2026-11-26 12:00: hold T2 AT the TB stand after its second flip (stop row on the flip edge, release on 2-T1's TB pickup edge), expecting the gate to open ~flip+7 (~f243).
Implementation (reverted after the run): w4Book extended past AppendCycle — second-set re-gather (deposit edge +2), FlipWait (second pickup edge), Stop row with literal point (freeze126 resolver shape) holding T2 at the stand WITH cargo, PickupAtTargetWait(2-T1, TB) release, then return move-thru + queued return + HandoffWait.
Result (pasplit41, seed 3, per-frame WPOS + commands):
- The hold executed perfectly: T2 flipped f193, ability 0 with cargo at (128.324,18.250) from f205 through f270, released on T1's attach, deposited f297 (baseline f236).
- T1->TB pickup f270 — ONE FRAME WORSE than the f269 baseline. The incumbent's body present at the stand for the ENTIRE window changed nothing.
- T1's own timeline: plant SMART issued f218, walk-in f219-223, STATIONARY with 1183 at (128.302,18.371) from f224, pickup f270 = arrival + 46 EXACTLY (DefaultCycleFrames). Same arithmetic in the baseline runs: parked f223, pickup f269 = +46.
LAW (supersedes the pasplit40 proximity law): there is NO incumbent-proximity admission gate. The burstee's B-mineral harvest is admitted immediately on arrival at the face (the tracker's active-harvester episode starts when the worker goes stationary with 1183) and the pickup is simply ARRIVAL + one harvest cycle (~46f). The f262+7 pattern was a coincidence (262+7 = 223+46 = 269). The send gate's blocked retries (pasplit40, f226-250) are explained tracker-side: once the burstee's f218 SMART issued, the BURSTEE ITSELF was the mineral's active harvester with <32 accumulated frames, so its own retries were self-blocked until f254 (254-218 = 36 >= 32).
Consequence for the metric (role-1 B pickup ASAP): the ONLY lever is the burstee's ARRIVAL frame at the B stand = deposit frame + B-leg walk. Deposit frame is pinned at flip+23 (8f manifest stand + ~12f cruise + ~3f rim anim, pasplit39 law); the proven lever on the 8f stand is the cobra-kai queued pre-issue (AppendCycle returnLeadFrames). B-leg is ~25-30f of plain walking — move-thru shaping already applied.
Revert verified (pasplit42, deterministic): w4Book back to 6 rows; all 11 chain lines byte-identical to pasplit38/40 (T1->TB 269, B1->BB 274, Y1->YB 280, S1->SB 289).

2026-11-27 11:30 — NEW BUILD: Magannatha SE Pattern JIT stay f166 (--patternjitstay, owner spec 11:08)
Copy of the f166 JIT champion with all workers staying on their own start
minerals. Owner: "First Test is all workers remain on their own Minerals. All
Speed mining the Mineral they Start on. The Legs must be Optimum."
Files: new BabySharkBot/Builds/MagannathaSePatternJitStayBuild.cs (subclass of
MagannathaSePatternJitBuild carrying its own copy of the BuildIne mining-test
CSV logger, TestNumber 166 -> mining_test_166_SE_*.csv); flag --patternjitstay
(Settings.PatternJitStayBuildMode, implies flip68build); VS profile
"Magannatha SE Pattern JIT stay f166 (step)" =
--seed=3 --patternjitstay --nocolavoid --stepwindow=450 --t1queued --t1stand=2.95
(t1queued/t1stand inert with the chain off; kept for copy fidelity).
Flag overrides vs the champion: AlternateAbMinerals=false,
UseT1ReturnChainTest=false, JitFirstReturnBump=false,
UseJitRole3PressPin=false, UseHarvestMoveThru=true (the 11-19 champion
re-engage legs = the optimum legs). UseReturnMoveThru and UseTeamCorridor
stay inherited-true.
Verified run (BabySharkBot/test-runs/pjitstay1.log, seed 3, --wpos):
- [FLIP68] seeded 12 worker books at frame 0; CSV written to data/mining_tests
  under the run cwd (bin\Debug\net9.0\data\mining_tests when launched from VS,
  BabySharkBot\data\mining_tests under dotnet run from BabySharkBot/).
- Every worker's pickups cluster at ONE mineral all game (WPOS pickup
  positions; max spread 0.2u = stand wobble, a mineral switch would be ~3u):
  1-T3 + 2-T1 share TA (127.1,19.4); 4-T2 + 5-S1 share (129.8,19.3);
  3-S3 alone (128.3,18.4); 6-S2 alone (132.0,20.3); 8-B1 alone (132.9,21.4);
  7-B2 + 11-Y1 share (132.6,22.8); 9-Y2 alone (133.6,23.6);
  10-B3 + 12-Y3 share (132.7,24.5). 2 book workers per A mineral, 1 per B;
  nobody switches minerals.
- First pickups f68-80 (6-S2 f68, 2-T1/7-B2/10-B3 f69, 5-S1 f71, 9-Y2 f77,
  3-S3 f79, 8-B1 f80); the four second miners f115-117. 2-T1 TA cycle ~104f
  (69/172/277/381) — NO f166 TB switch (chain off, as intended).
- No deadlocks; clean run to the f1175 ling-rush end.

2026-11-27 12:10 — Stay-f166 suicide gate moved to 350 bank (owner 12:02 "Change the suicide to 350 bank")
The flip68-family suicide gate threshold is now a virtual property:
MagannathaSeFlip68Build.SuicideBankMinerals (default 200 — pasplit/champion
behavior unchanged); GateJump/AttackRow/BankGateWait became instance members
to read it. MagannathaSePatternJitStayBuild overrides it to 350.
Verified run (BabySharkBot/test-runs/pjitstay2.log, seed 3): bank hit 350 at
f622 (mining_test_166_SE_20261127120842.csv) and the FIRST attack command is
the same frame (9-Y2, the depositor); 12 attack rows total, one per worker as
each tread passes the gate. Zero attacks before f622. Mining chains identical
to the 200-gate run (2-T1 pickups 69/172/277/381, 6-S2 68/189/310/426, etc.)
and now extend to 4-5 full sets before the suicide; game ends ~f1510.
Note: in the 200-gate run the attackers swarming the hatchery delayed 2-T1's
4th deposit (f421 vs f411 clean) — return-leg traffic interference from the
suicide swarm, worth remembering when reading post-gate CSV rows.

2026-11-27 13:25 — Stay-f166 pair-up: 6-S2 SB->TB (with 3-T2), 8-B2 BB->YB (with 9-Y2) (owner spec 12:52)
Owner: "On the first return Mineral returns for 6-S2 and 8-B2 Have them Pair
up with the Teal and Yellow B workers ... S2 will mine SB once, return cargo
and go to TB, S2 and T2 will need to coordinate waiting to mine if TB is busy
so that no worker wonders away from it's mineral. 8-B2 will do likewise
(mining BB one time) ... coordinating with Y2 on the YB mineral."
Implementation (MagannathaSeFlip68Build, flag UseStayPairUpSwap, overridden
true only in MagannathaSePatternJitStayBuild):
- New AppendStayPairUpTail: ONE home AppendCycle, then a swap MOVE to the
  partner mineral's SMH stand (tol 0.75, paswap6 lesson) firing on the home
  deposit edge, an arrival-gated gather (rf -1, tol 0.75 — the gather-send
  gate holds the SMART while the partner mineral is busy beyond the 32f
  release lead, the paswap2/3/4 wander fix), one partner AppendCycle, then
  the harvest-thru loop on the partner mineral.
- AppendHarvestThruLoop EXTRACTED from AppendPatternTail (verbatim, now
  parameterized by mineral + flipIdx) so both the home tail and the pair-up
  tail share it.
- w6/w8 call sites branch on UseStayPairUpSwap (corridors: home set uses the
  normal home corridor; partner cycles use the partner team's corridor —
  TeamCorridorPoint(tb,ta) / (yb,ya)).
BUG + FIX (paswap7 repeated): pjitstay3 — both workers parked on the partner
stand and froze orderless for 500+ frames; the swap gather's Harvest point
resolved null because TB was not in w6's MiningTargets ({ sb }) nor YB in
w8's ({ sa, bb }). Added the UseStayPairUpSwap rewrite block:
w6 { sb, tb }, w8 { sa, bb, yb }.
Verified (test-runs/pjitstay4.log, seed 3; CSV mining_test_166_SE_20261127131831.csv):
- 6-S2: 68P@SB 114D (one SB set) then TB pickups 243/525/645. 8-B2: 80P@BB
  128D then YB pickups 242/361/480/596/721. 3-T2 and 9-Y2 chains undisturbed.
- Suicide still exact: bank 350 at f638, first attack f638, all 12 attack.
- RESIDUAL WANDERS (4, all to the FREED SB, self-correcting next book cycle):
  6-S2 399P@SB, 2-T1 427P@SB, 3-T2 735P@SB, 12-Y3 685P@SB. Root cause traced
  (S2 f298-322): the loop gather's send gate releases at the incumbent's 32nd
  harvest frame, but the deposit-point -> TB walk is ~18-20f — LONGER than
  the ~15f engine re-path window — so the en-route SMART is still unserved
  when the timer fires and the engine redirects the worker to the nearest
  free mineral (SB, deliberately emptied by the pair-up). B2/Y2 never bounced
  (YB walk is shorter); run 3 (frozen pair-up) had the same effect on T3/B1/Y1.
  NOTE for any follow-up: the executor's pickup-edge latch
  (_gateWorkerPickupLatch) is PERMANENT per (worker,mineral) — it cannot
  re-arm per cycle, so gating each loop gather on the partner's pickup edge
  would need a new re-armable gate. The 32f release is owner-spec'd global
  behavior; the pair books inherit it.

=== 2026-11-27 ~15:05 — pjitstay5: PARK-AND-POUNCE replaces the harvest-thru
    loop for the four pair workers (owner 14:39: no wandering, no override
    code, no conflicting commands; fix is book shape only) ===

Owner 14:39 ruling (verbatim, governs): workers are absolutely not allowed to
leave their assigned minerals; no wandering; no code that overrides bad
commands; no multiple conflicting commands; minerals have a set 45-frame
harvest.

Change (MagannathaSeFlip68Build.cs):
- New AppendParkPounceLoop(book, mineralTag, mineral, flipIdx, hatchTag):
  GateJump(gateIdx+5); LoopJump(gateIdx+2); park MoveRow(SmHarvestPoint,
  tol 0.75); ONE arrival-gated GatherRow(tag, -1, noCondition:false,
  tol 0.75); LoopJump(flipIdx); AttackRow last. The worker parks ORDERLESS
  at the face (engine never re-paths an orderless worker — pjitstay3 proof),
  then the single send-gated SMART is issued when the incumbent's 32nd
  harvest frame arrives (<=13f before the flip, inside the ~15f re-path
  window, so zero post-release walk).
- New AppendPairHomeTail = AppendCycle + AppendParkPounceLoop; wired for the
  two incumbents 3-T2 (TB) and 9-Y2 (YB) under UseReturnMoveThru &&
  UseStayPairUpSwap (pair branches inserted BEFORE the plain
  UseReturnMoveThru branches). 6-S2 / 8-B2 tails now end in
  AppendParkPounceLoop instead of AppendHarvestThruLoop.
- AppendHarvestThruLoop retained — still used by the 8 non-pair workers.
- Build: 0 errors (repo-root cwd, --no-restore; absolute-csproj builds from
  another cwd pick SDK 11 and fail NETSDK1127 on S2ClientProtocol).

Verified (test-runs/pjitstay5.log, seed 3; CSV mining_test_166_SE_20261127145946.csv;
analyzer test-runs/pjitstay5_chains.py — chain_frames.py tag map is STALE, do not use):
- YB pair PERFECT: 9-Y2 all YB (77/194/312/441/589/713); 8-B2 80P@BB once
  then 240/358/487/635 all @YB. B2 takeovers land 1f after Y2's flips.
- TB pair: 6-S2 68P@SB once then 196/312/423/562/678 all @TB — clean.
  3-T2 ONE transient bounce: 397P@SB (441D), self-corrected, re-locked TB
  (516/631).
- S2/B2 never left their pair minerals after the swap.
- Suicide gate EXACT: bank hits 350 at f647, first attack (2-T1) issued f647;
  all 12 workers attack (647-797).
- RESIDUAL WANDERS (A-pair spillover — the freed SB/BB are re-path magnets
  for the OTHER workers' harvest-thru loop SMARTs): 2-T1 bounced to SB twice
  (426P 479D, 603P 647D) and never returned to TA (TA ran solo-1-T3 for the
  back half); 10-Y1 bounced to BB once late (723P 797D). 5-S1, 7-B1, 4-S3,
  11-B3, 12-Y3 clean.

EMPIRICAL RULE (traced per-frame on T2 f280-530): pounces issued >=~12f
before the incumbent's flip (or when the face is free) are clean; issued
<~10f before the flip, SC2 slides the worker off the busy face and its ~15f
unserved-order patience redirects the order to the now-free SB/BB. T2's f308
pounce was only 4f pre-flip (its return leg ran 41f so the park finished
late) -> slid f308-324 -> redirected to SB ~f325. The T1/Y1 bounces are the
same disease on their harvest-thru loops: the loop SMART's post-issue
walk/wait outlasts ~15f with SB/BB free as re-path targets.

OPEN (owner decision, NOT silently expanded): extend the park-and-pounce loop
shape to the four A-pair second miners (2-T1, 5-S1, 7-B1, 10-Y1) — their
loops still use AppendPatternTail's harvest-thru.

=== 2026-11-27 ~15:35 — pjitstay6: 6-S2's first return is an NW-TA mineral
    walk (owner 15:17: "Frame 92 Mineral Walk 6-S2 to NW-TA until frame 102
    then Smart Return to the Hatchery then move towards TB") ===

Implementation (MagannathaSeFlip68Build.cs):
- New flag UseS2NwWalkReturn (base false; stay build overrides true).
- w6 stay-pair call site resolves the NW walk target LIVE (the 9-Y2
  UseY2NwWalkTest pattern): NW TA = 180-deg rotation of SE TA about (76,76),
  nearest observed mineral within 3u. Unresolved -> plain return cycle; no
  invented fallback. Log tag [S2NW].
- AppendStayPairUpTail gained optional nwWalkReturn=(tag, walkFrame,
  returnFrame): the ONE home set's return leg becomes FlipWait -> SMART on
  NW TA -> NON-queued SMART Return -> HandoffWait, then the unchanged swap
  move toward the partner stand.

EXECUTOR LAW (load-bearing, cost a missed run): RelativeFrame on a COMMAND
row anchors to the last WAIT row's pass frame (command-row advances do NOT
reset InstructionStartFrame — manager 3114 vs 3666). y2's "f98/f104" walk
rows only read as absolute frames because NO Wait row precedes them in w9's
book. For a row behind a FlipWait, use the RequireFrame ABSOLUTE floor
(jitRMFineTune mechanism, manager 2818) — rf alone would have fired S2's
walk at pickup+92 (~f160), not f92.

Verified (test-runs/pjitstay6.log, seed 3; CSV mining_test_166_SE_20261127153002.csv):
- [S2NW] resolved rotatedTA=(25.00,133.50) tag=8813805569 dist=0.00.
- f92 SMART->NW TA, f102 non-queued SMART Return->hatchery, deposit f108
  (pjitstay5's plain leg deposited f114 — the walk is 6f FASTER), f108 swap
  MOVE toward TB SMH, f126 arrival-gated SMART->TB, pair-up intact.
- Suicide gate exact: bank 350 at f640, first attack f640, all 12 attack.
- RESIDUAL BOUNCES (freed-SB magnet, set shifts run to run): 3-T2 385P@SB
  433D (self-corrected, TB 508), 6-S2 576P@SB 621D (self-corrected, TB 698)
  — same <12f-pre-flip pounce slide as pjitstay5's T2; 7-B1 305P@SB 344D
  (harvest-thru loop; was clean in pjitstay5). 2-T1 and 10-Y1 CLEAN this
  run (they were pjitstay5's bouncers) — which worker the engine redirects
  is nondeterministic; the disease is unchanged: any unserved gather order
  older than ~15f with SB/BB free can be re-pathed there.
- OPEN (owner decision): park-and-pounce for 2-T1, 5-S1, 7-B1, 10-Y1.

=== 2026-11-27 ~16:00 — pjitstay8/9: 7-B1 f106 BA mineral walk + pair
    coordination with 11-B3 (owner 15:38: "f106 Mineral Walk 7-B1 to BA,
    then Coordinate with 11-B3 for BA") ===

Implementation (MagannathaSeFlip68Build.cs):
- New flag UseB1BaCoordinate (base false; stay build true). w7 stay branch:
  opening rows unchanged, AppendCycle (first BA set, deposit ~f100), then
  GatherRow(baTag) with RequireFrame=106 (ABSOLUTE floor — the f92/f102 S2
  law), then AppendPairHomeTail (FlipWait + cycle + park-and-pounce loop on
  BA). The pounce's send gate holds until BA is free or B3 hits 32 harvest
  frames — that IS the coordination.
- MININGTARGETS CONTRACT (pjitstay7 lesson, third occurrence): an
  ARRIVAL-gated gather (rf=-1, PositionTolerance) resolves its Harvest point
  from the worker's MiningTargets by TargetId (manager 4501) — if the
  mineral is missing, tp=null and the row holds SILENTLY forever (the
  lost-tread self-heal also requires tp != null). w7's assigned targets
  lacked BA; its old harvest-thru loop gathers never noticed because they
  are FRAME-gated (rf>=0 fires without a position). Fix: RewriteTargets
  w7 -> { ba } under UseB1BaCoordinate. Frame-gated rows hide missing
  targets; arrival-gated rows expose them.
- Diag method (removed after use): temporary [GATE-HOLD pos]/[GATE-HOLD
  send] lines in the executor hold paths showed tp=null at idx 15.

Verified (test-runs/pjitstay8.log == pjitstay9.log, seed 3; CSV
mining_test_166_SE_20261127155826.csv):
- f106 SMART->BA exact; first pounce f225 (3f after B3's f222 flip); B1 all
  BA: 69/176/278/380/477/579/681. B3 all BA: 115/222/324/426/528/630.
  Clean interleave, zero wanders for the BA pair.
- S2's f92 NW-TA walk return intact (deposit f108), all TB after.
- Suicide gate exact: bank 350 f635, first attack f635, all 12 attack.
- RESIDUAL bounces (same freed-SB/BB magnet on harvest-thru loop workers):
  1-T3 twice to SB (361P, 530P — back on TA 681), 3-T2 once (621P@SB),
  9-Y2 once early (226P@BB). Which worker it bites shifts run to run;
  T1/S1/S3/Y1/Y3 clean this run.
- OPEN (owner decision): park-and-pounce for the remaining harvest-thru
  loop workers (1-T3, 2-T1, 4-S3, 5-S1, 10-Y1, 12-Y3 run it; 11-B3 too).

## 2026-11-27 ~16:45 — seven-worker park-pounce conversion; S2NW tag=0 was a STALE SC2 PROCESS, not code

Owner 16:06 ("Yes fix the other from wondering off"): the seven remaining
harvest-thru loop workers (1-T3, 2-T1, 4-S3, 5-S1, 10-Y1, 11-B3, 12-Y3)
converted to the park-and-pounce loop on their home minerals
(`UseStayParkPounceLoops`, base false / stay true; AppendPairHomeTail on
each, RewriteTargets so every arrival-gated pounce target is in the
worker's MiningTargets).

S2NW ROOT CAUSE (pjitstay10-12 resolved tag=0):
- FIRST check `RawUnitsCount` at frame 0. Normal = 200 (all map minerals
  visible as frame-0 fog snapshots). pjitstay10/11/12 = 30 ALL GAME — a
  stale SC2_x64.exe left over from an earlier run was serving the games
  with fogged observations (no snapshot minerals, NW TA not observable at
  any frame). Killing the leftover process restored 200 immediately
  (pjitstay13). The 2026-11-26 "frame-0 mineral set is racy" note was this
  same artifact, not an observation timing race.
- The map-data alternative can NEVER source far-spawn tags here:
  InitialMapData populates only the CURRENT spawn's OrderedMainMinerals
  (MAP HANDOFF: orderedLists=2 but the far spawn's list count = 0; the
  raw scan sees only 9 Visible minerals). Do not retry that approach.
- Resolver restored to the proven live-observation pattern (same as Y2NW):
  nearest Globals.CurrentObservation.Minerals within 3u of the 180-deg
  rotated TA. Unresolved -> tag 0 -> loud log, plain leg, no fallback.
- Housekeeping: kill leftover SC2_x64.exe between sessions; a degraded
  process silently changes game observations.

Verified (pjitstay13 == pjitstay14, byte-identical chains, seed 3; CSV
mining_test_166_SE_20261127163908.csv copied to bin\Debug\net9.0\data\mining_tests):
- S2NW resolved tag=8813805569 dist=0.00; S2 f92 SMART->NW TA, f102
  non-queued SMART Return, f108 MOVE toward TB, f126 SMART TB, first TB
  pickup f176. Exact to spec.
- All seven converted workers CLEAN on home minerals, zero wanders:
  T3/T1 all TA; S3/S1 all SA; Y1/Y3 all YA; B3 all BA. B1 all BA
  (69/176/278/380/482/584/686). Y2 all YB.
- Suicide: bank-350 gate, first attack f647 (S1), all 12 attack
  (last = S2 f771, delayed by its bounce cycle below).
- RESIDUAL bounces — now ONLY the three pair-up role-2 workers, one each:
  3-T2 384P@SB, 8-B2 406P@BB, 6-S2 707P@SB. Mechanism (S2 measured):
  S2's pounce SMART fires f624 while T2's own return re-gather lands for
  the f639 TB flip — T2 wins the face, S2's SMART sits unserved ~15f, the
  engine re-paths it to the freed SB (pickup f707). The pair send gate
  (release at the incumbent's 32nd tracked harvest frame) does not
  protect against the incumbent's OWN re-gather colliding with the
  pounce. Lever if the owner wants it gone:
  StagedReleaseHarvestFrames/ReleaseLeadFrames (owner-spec'd 32 — not
  changed without an explicit owner decision).

## 2026-11-27 ~19:15 — S2's return line corrected: aim at the TB RETURN-CARGO point, walk window = the S1/S3 crossing

Owner 19:00: "6-S2 Starts on a line to TB-Return Cargo Point. When that
line crosses S3 and S1 then S2 Mineral Walks West to NW-TA to avoid
collision. From Just before to Just after. For some reason you changed
the line." The NW branch of AppendStayPairUpTail had NO line move — the
engine's default SB return was walking S2 to the NE rim (~(128.9,21.9)),
so the f92-102 west jog plowed head-on through S1's shuttle path at
y=21.3 (pjitstay14: same-y convergence ~f100).

Fix: one MoveRow fired on the SB pickup edge (rf=0 frame-satisfies
immediately, never arrival-gates the chain) aimed at the PARTNER corridor
point — T2's TB return-cargo point (127.50,21.38) — then the unchanged
f92 NW-TA walk, f102 non-queued Return, deposit, swap move to TB. The
final segment of that line runs nearly due west, so the westward phase
walk IS the line's last stretch.

Verified (pjitstay15, seed 3; CSV mining_test_166_SE_20261127191051.csv):
- Deviation from the SB-stand -> (127.50,21.38) line = 0.00 f68-92.
- The walk window brackets the crossing exactly: S2-S1 closest approach
  0.55u at f96 (overlapping radii) — S2 phases through, S1's shuttle is
  untouched (no bump, no deflection either side).
- Deposit edge f110, first TB pickup f182.
- S2's old residual bounce (707P@SB in pjitstay13/14) is GONE — S2 chain
  is now 68P@SB 110D then ALL TB (182/312/426/551/680). The 4-frame
  later TB SMART (f132 vs f126) dodges the T2 re-gather collision.
- Residual bounces this run (same known pounce-vs-incumbent-re-gather
  mechanism, victims shift with the interleave): T2 383P@SB, B2 406P@BB,
  T1 635P@SB, S3 691P@SB. Suicide bank-350 gate, first attack f640, all
  12 attack. Lever stays StagedReleaseHarvestFrames (owner decision).

## 2026-11-27 ~21:20 — Speed-mining returns (SMR) on the stay build + the fail-open double-evaluation bug

Owner 20:43: "Please change the returns to the Speed mining returns." The
stay-f166 book's corridor/3.125-line return move-thru is replaced by the
proven staymin SMR shape. New `UseSpeedMiningReturns` flag (base
MagannathaSeFlip68Build false — flip68/PatternA/JIT unchanged;
MagannathaSePatternJitStayBuild true). AppendCycle SMR branch: FlipWait,
SmrThruMoveRow x2 (second = the gate jump's loop-back target),
SmrArrivalGateJumpRow, SmrPointMoveRow, queued ReturnRow, HandoffWait —
exact copies of the staymin rows (BabySharkBuildManager.cs:2535-2565).
S2's 19:00 line now aims at TB's SmR point (127.838,21.573) instead of
the corridor point (127.50,21.38).

SMR speed win is REAL (pjitstay16/17): pickup->deposit 30-35f (was ~44),
e.g. 1-T3 pickups 115/222/324/425/529/634, 2-T1 69/170/273/375/479/581.
S2 opening re-verified both runs: f68 MOVE (127.84,21.57), f92 SMART->
NW TA 8813805569, f102 SMART Return, f110 move to TB stand.

BUG FOUND (pjitstay16) + FIXED: the SMR arrival gate's 60-frame fail-open
could never release the book. The transition-frame suppression check
(owner 2026-10-25) resolves the gate TWICE on the release frame — once
from the command row ahead of the jump, once from the jump row itself.
First call fired the fail-open and REMOVED carryingSince; the second
re-armed it at the current frame and failed the distance check, jumping
back. Result: fail-open re-fired every 60 frames forever. Post-suicide
(first attacks ~f611-640) the hatchery rim is crowded with 11 attackers
and TB's SmrThruPoint sits inside the hatchery footprint, so late
returners (S2 pickup f671, B1 f632) orbit ~1.2-2.2u from the SmR point
and never trip the 0.75u corridor: S2 carried 318 frames (671P->989D),
B1 carried forever (632P@BB, no deposit, no attack — 11 attacks total).

Fix (one block, BabySharkMiningManager.ResolveSmrArrivalGatePoint): the
fail-open branch no longer removes carryingSince, so both same-frame
evaluations fail open and every later evaluation fails open until
delivery; the !IsCarrying branch still re-arms per trip. Verified
(pjitstay17, seed 3; CSV mining_test_166_SE_20261127211631.csv): S2
671P@TB -> 785D (was 989D), B1 632P@BB -> 727D (was stuck), B3's f727
fail-open released same frame (667P@BA -> 750D). All three fail-open
events (B1 f692, B3 f727, S2 f731) are post-suicide rim crowding — the
60f fail-open is the designed escape for exactly that; mid-game cycles
never needed it. 12/12 ATTACKs. Residual pounce-collision bounces
unchanged (T2 507@SB, B2 233@SB, B3 350@BB, B1 632@BB).

2026-11-27 21:19 spec — S1/S2 + S2/T2 first-return crossing gates (stay-f166,
pjitstay18-20). Three parts, all verified in pjitstay20 (seed 3):

1. S2's NW-walk-cancel Return moved f102 -> f100 ("Give S2 Return Cargo
   command sooner f100"): s2NwWalk = (tag, 92, 100). S2 first deposit
   110D -> 109D.
2. New WorkerInstructionPoint.WorkerCrossOutGate + WorkerInstruction.
   CrossPartnerTag (purely additive — NOT GateWorkerTag, whose ability-gate
   path skips non-Wait rows when unsatisfied). Book shape (CrossBumpGate
   precedent): NoCondition Gather (SMART mineral walk, rf=-1) + InvertGate
   JumpToPreviousRow jump with Point=WorkerCrossOutGate. The walk re-issues
   every frame while the gate is unresolved; the gate resolves once the
   worker is closer to the TargetId mineral than the partner is AND the
   partner is closer to the hatchery than the worker is.
   - S1 (AppendPairHomeTail, crossPartnerTag=w6): deposit f103 -> SMART
     walk to SA f103-107, gate flip f107 -> park MOVE (was plain ability-16
     MOVEs f104-118).
   - S2 (AppendStayPairUpTail, crossPartnerTag=w3, runs ONCE — it sits
     before the swap move, outside the park-pounce loop): deposit f109 ->
     SMART walk to TB f109-114 ("mineral walk thru T2"), gate flip f114 ->
     MOVE to the TB stand.
   - T2's first deposit improved 135D -> 115D (-20f): S2's phasing walk no
     longer body-blocks T2's inbound cargo line.
3. NoCondition is REQUIRED on the walk gather: a condition-gated Gather
   whose target mineral is busy (T2 is mining TB) is held by the
   gather-send gate and never fires as a walk.

Two pitfalls hit and fixed:
- Mid-game stall (pjitstay18): S1's rows sit INSIDE the park-pounce loop
  (LoopJump targets the cycle FlipWait), so the gate re-evaluates every
  cycle. TB and SA are adjacent (~1.8u apart), so with S2 parked at TB the
  partner-closer-to-hatchery leg can never hold and the gate held S1's walk
  22-28f/cycle. Fix: the resolver passes through immediately when the
  partner is NOT carrying (no crossing possible — the CrossBumpGate
  precedent, owner 2026-11-08 16:08). Pickup frames unchanged (the send
  gate is the binding constraint), stall gone (pjitstay19).
- Suicide collision (pjitstay18/19): on the bank-350 trip S1's deposit-edge
  gather and the GateJump attack fired in ONE frame's batch; the harvest
  order survived and S1 default-mined SA to f1675 (11 phantom trips,
  polluting the CSV). Fix: a duplicate GateJump (bank gate) sits BEFORE the
  gather — when the bank gate has latched, the book jumps to the attack row
  before the gather can issue. Verified pjitstay20: S1 attacks f637 at its
  deposit and stops; chains end at every worker's suicide deposit; CSV
  mining_test_166_SE_20261127222520.csv clean (copied to bin output dir).

pjitstay20 chains (seed 3, 12/12 attacks f629-776): S2 68P@SB 109D then TB
paired; S1 71P@SA 103D; T2 79P@TB 115D; S2 6th deposit 704D (was 785D in
pjitstay17). 4 SMR fail-open log lines (2 events, post-suicide rim
crowding, designed escape).

2026-11-28 ~08:00 — owner 06:27/06:28 spec: "5-S1 frame 0 Move to 2W/1uN of
starting position; 4-S3 Mineral Walk to BB; S1 pin and burst S3 off the
Hatchery so that S3 can mine SA asap" + "S3 mines first" (verified
pjitstay24, seed 3).

Mechanics (all gated on UseS1PinS3BbLaunch, stay build only):
- S1's f0 move targets the unreachable hatchery-interior point 2W/1N of its
  start (S1StartSouth=0, S1StartNorth=1 overrides) — the engine grinds S1 to
  a halt at the rim = the PIN.
- S3 opens f0 SMART mineral walk to BB; at the computed S3-ray x S1-ray
  crossing frame (f6 on the SE seed-3 spawn) the walk is canceled by a MOVE
  to SA's move-thru point — collision re-enable at the overlap kicks S3 off
  the hatchery (the BURST) and S1 NE.
- S3's arrival-gated SMART SA (tol 0.75) claims the mineral ~f20.

Three lessons learned the hard way (pjitstay22/23 failures):
1. A Gather row fires on frameSatisfied OR abilitySatisfied OR
   positionSatisfied — the POSITION gate ignores RelativeFrame entirely.
   rf=28 still fired at f23 when S1 reached within 0.25 of the harvest
   point. A plain rf delay can never hold a gather back.
2. RequireFrame is the ABSOLUTE floor that overrides all three gates
   (owner 2026-10-22 jitRMFineTune mechanism). S1's opening SMART carries
   RequireFrame=36 under the flag.
3. CLAIM ORDER IS NOT PICKUP ORDER. pjitstay23: S3 Smarted SA at f25, S1 at
   f28 — but S1 was PARKED ON the SA face, its Smart engaged instantly,
   while S3 was still walking in. S1 mined first (79P), S3 waited (125P).
   Fix: S1 holds the pin grind after the burst (NO move-thru row under the
   flag); its floored SMART fires past S3's stationary-harvester
   registration (~f30) so the send gate (HarvestFrameTracker counts only
   stationary-at-footprint-with-gather-order workers as active) holds S1
   to S3's 32nd harvest frame (~f59). S1 pounces as second miner — no
   engine-queued wait, no ~15-frame re-path leak.

pjitstay24 results (exit 0, RawUnitsCount=200, 12/12 attacks):
- S3 74P@SA (was 119P in pjitstay21 — a full 45-frame cycle sooner), S1
  137P@SA as the second miner (was 73P).
- S1 ability stream: f1-25 MOVE to pin, f26-59 orderless parked at
  (127.5,21.75), f60 HARVEST_GATHER (gate released f59). No wander.
- S2 opening intact: f16 SMART SB, f68 line move (127.84,21.57), f92 NW-TA
  walk, f100 Return.
- Mid-game bounces reshuffled (S3 318P@SB, S1 486P@SB — the same engine
  re-path-off-a-busy-mineral mechanism as pjitstay21's T2/B2/Y2 bounces,
  not a new leak; no SB-targeted commands in either worker's book).
- 3 SMR-ARRIVAL FAIL-OPEN events (f704/705/714, post-suicide, designed
  escape).
- CSV mining_test_166_SE_20261128074657.csv (copied to bin output dir).

2026-11-28 ~08:35 — owner 08:20: "S1 is getting stuck at the Hatchery and
not being to to move to S3 position and wait for a harvest frame." Fix
(verified pjitstay25): after the burst, S1's book gains an f28 MOVE to S3's
SA-face wait point (129.67,19.50). f28 is past S3's burst move (f6-20,
ability 16 — a collision path) and arrival claim (~f20), so S1 arrives
~f45-59 with S3 already mining and parks orderless at the face (orderless
workers never re-path — the ~15-frame engine re-path only hits
gather-ORDER waits). The floored SMART (RequireFrame=36) + send gate hold
the pounce to S3's 32nd harvest frame (f59); S1 is already on the face so
the Smart engages instantly, engine-queued f59->f75 (S3's cycle end) —
inside the re-path window because the 32-frame release was tuned for a
~20-frame walk-in and S1's walk-in is 0.

pjitstay25 results (seed 3, exit 0, 12/12 attacks): S3 74P@SA first miner,
S1 120P@SA (was 137P holding at the pin) — the SA pair then interleaves
cleanly (S3 180P, S1 226P, S3 283P, S1 332P...). Both S workers pure @SA
all six pickups (the pjitstay24 @SB bounces gone). S1 ability stream:
16 pin f1-26, orderless f26-28, 16 face-move f29-59, 1183 at the face f60+.
S2 opening intact (f68 line move, f92 NW-TA, f100 Return). 4 SMR fail-open
events f711-733 (post-suicide, designed). CSV
mining_test_166_SE_20261128082909.csv (copied to bin output dir).
NOTE: --patternjitstay does NOT set Settings.StayMineralLoop — the
wait-nudge re-Smart path (TryFireWaitNudgeArrival / IssueWaitNudges) is
staymin-only, so park-at-face waits rely on the send gate + the 32-frame
release margin alone.

2026-11-28 ~12:20 — owner 11:43: "Run a sweep of frames that the move
starts. the Harvest of SA should be consistent with the other A minerals
not 5 frames later" (TA/BA/YA first miners all pick up 69P; S3 was 74P,
S1 120P — both 5 late). 12:05: "Also try mineral walk to BA for the
starting angle". Three new CLI knobs (all whitelisted in IsHarnessArg —
an unlisted arg silently routes the bot to RunLadder and it dies with
"Unable to make a connection" on 127.0.0.1:0): --s3burst=N (burst move
start frame, -1=computed), --s3walkba (opening walk targets BA not BB),
--s3smarttol=X (S3 SMART-SA arrival position tolerance, default 0.75).

Sweep results (seed 3, all exit 0, 12/12 attacks, T2 79P everywhere):
- Burst frame (BB walk, tol 0.75): f2 72P, f3 72P, f4 73P, f5 74P,
  f6 74P (baseline), f7 73P, f8 71P <-- best, f10 76P.
- BA starting angle (geom/f2/f3/f5/f8): 73/73/74/75/75P — no better than
  BB; the angle is not the constraint.
- SMART tolerance (computed burst): 1.0 73P (SMART f18), 1.25 73P (f16),
  1.5 72P (f14), 1.75 72P (f12), 2.0 72P (f10).
- Combos: B2/T2.0 72P (SMART f9), B2/T1.75 72P, B4/T2.0 76P, B8/T1.5 73P.

LESSON: the ~5 frames are NOT the burst frame or the walk angle — they
are the burst MOVE's deceleration into the face before the arrival-gated
SMART fires (the owner's own move-thru lesson: Smart before the decel
phase). Enlarging the SMART tolerance recovers ~2 frames (SMART f18->f10,
74P->72P) but the floor is 71-72P: the residual ~3 frames behind the
other A minerals are the BB-walk detour itself (S3 walks ~0.9u east away
from SA, then back). The system is non-monotonic at the 1-frame level
(f8/tol0.75's kick vector beats f8/tol1.5 despite a later SMART) — engine
pathing quirks, not logic. S1's first pickup chains at exactly S3+46 in
every run. NOTE: default build behavior unchanged (computed f6, BB walk,
tol 0.75 = 74P); sweep knobs are opt-in pending the owner's pick.

2026-11-28 ~15:15 — owner 14:50: "then there must be something wrong with
the other worker. other teams are clearly bursting teammates Away."
VERIFIED TRUE — the burst kick is the whole game, and the sweeps prove
S1's f6 burst was under-kicking:

The other A teams' first miners get a FULL CRUISE-STEP collision kick
toward their mineral at the contact frame (measured pjitstay25): T2
walking west collides with T1 turning SW at f7-8 -> T1 displaced
(-0.153,-0.087) = 0.176u in ONE frame = instant cruise; T1 stationary
f23 -> 69P. Drones otherwise need ~10 frames to accelerate from rest —
the kick erases the acceleration phase. Kick magnitude scales with
overlap depth at contact: 0.26u separation -> full 0.175 step; 0.46-0.51u
-> ~0.067 weak step.

S3's kick vs burst frame (BB walk): f6 = 0.067u weak (shallow overlap,
S1 still closing) -> 74P; f8 = 0.175u FULL step toward SA (deep overlap —
S1's westward grind closes on S3's eastward walk for 2 extra frames) ->
71P. f8 IS the other teams' burst mechanic working on the S team.

The residual 2 frames (71P vs 69P) are kick-point geometry: S3's kick
lands at f9 with 2.19u to travel; T1's at f8 with 2.07u. After the kick
both ride cruise then the gather-approach decel (final ~1u at ~0.1u/frame
— stationary ~= SMART frame + dist_at_SMART/0.1, verified on T1/S3/B8
runs). SMART tolerance only picks WHERE in the decel zone the engage
starts: B8 tight-tol sweep T0.65 f19 -> 71P, T0.5 f20 -> 72P, T0.25 f23
-> 73P; big tols fire early but the decel eats the gain (T1.5 f13 ->
73P). Plateau 71P at B8/T0.65-0.75. Closing the last 2 frames needs the
kick ~0.3u closer to SA = an S1 pin-line change (owner's 2W/1N spec), not
a timing change.

2026-11-29 ~07:40 — owner 06:57: "bake that in, then TB and YB, workers
arriving at a busy Mineral need to remain and not wonder away." DONE
(pjitstay27, exit 0, RawUnitsCount=200, 12/12 attacks).

Two lessons here:

1. THE ENGINE REDIRECTS IMMEDIATELY, not after a wait. Old model: a
   worker Smarted onto a busy mineral idles ~14-15 frames, then the
   engine reassigns it to a neighbor patch. Measured pjitstay26 WPOS:
   T2 parked at the TB stand f300-303 (send-gate hold), SMART fired
   f304, and at f305 — ONE frame later — T2 was already accelerating
   toward SB on a straight beeline, ending 394P@SB. Previous cycle same
   book was fine (236P@TB): redirect is timing/geometry-dependent, not
   guaranteed. So a periodic re-Smart is RECOVERY, not prevention — the
   nudge at f318 (WaitNudgeIntervalFrames=14) pulled T2 back onto TB
   after it had walked ~2u toward SB. TB was free by then (S2 flipped
   ~f317), so the recovery is nearly lossless: T2 went 372P@TB.

2. A flip68-family build gate silently disabled the wait-nudge loop.
   OnFrame wraps IssueReturnInterrupts + IssueWaitNudges +
   IssuePreFlipQueuedReturns in `if (!Settings.Flip68BuildMode)` — and
   --patternjitstay implies Flip68BuildMode=true, so IssueWaitNudges
   NEVER RAN for the stay build. Arming and loop-gate edits were
   correct but unreachable (grep -c "WAIT NUDGE" = 0). Fix: WaitNudges
   pulled out for the stay build
   (`!Flip68BuildMode || PatternJitStayBuildMode`). Second latent bug:
   the disarm check demanded the parked row be the FlipWait shape
   (Wait + prev 1183 + target 1184), but the stay build's park-pounce
   loop parks ON the pounce Gather row during the send-gate hold
   (pjitstay26 f302: T2 curInstrIdx=13 = Gather TB) — entry would have
   self-cleaned. Disarm now also accepts `Gather && TargetId ==
   mineralTag`.

pjitstay27 results: 18 WAIT NUDGE lines. All 12 workers pure on their
assigned minerals for every pickup — T2 79/236/372/482/593P@TB (no
@SB), S2 68P@SB then 190/319/429/538/648P@TB, B2 80P@BB then
239/364/476/586P@YB, Y2 77-640P pure @YB, S3 71P@SA / S1 117P@SA
(burst preserved). S1 gets periodic SA nudges while parked waiting for
harvest frames — harmless, keeps it locked on SA.

2026-11-29 ~09:15 — owner 08:03: "Anytime a worker is approaching a
mineral that a teammate is on... we know it takes 45 frames to mine that
mineral, so we should know as we're approaching if it's going to be busy,
if we have to wait, or if the worker is going to be moving in our
direction and we have to mineral walk through it." DONE (pjitstay30,
exit 0, 200 units, 12/12 attacks, all 12 workers pure on assigned
minerals; CSV mining_test_166_SE_20261129090413).

MECHANISM (all stay-build gated):
- AppendParkPounceLoop gained an optional crossPartnerTag. When set, the
  loop opens with GateJump(attack) -> mineral-walk Gather (nc) ->
  CrossOutGate jump -> park Move -> pounce -> loop jump -> attack. The
  walk + gate now run on EVERY deposit edge of every shared pair
  (T3<->T1 on TA, T2<->S2 on TB, S3<->S1 on SA, B1<->B3 on BA,
  Y2<->B2 on YB, Y1<->Y3 on YA), not just S1's first cycle. The old
  first-cycle-only cross block in AppendPairHomeTail was removed — the
  loop rows follow the first HandoffWait directly, same shape.
- ResolveWorkerCrossOutGatePoint learned the PREDICTIVE hold: partner
  not carrying BUT the tracker's active harvester on OUR target mineral
  AND its remaining harvest (measured cycle - accumulated harvest
  frames) < our walk ETA (distance to the SmHarvestPoint / 0.176
  cruise) => keep holding the walk (the partner WILL be carrying toward
  us before we arrive). Otherwise pass to the park move (busy case =
  park-and-pounce wait as before). ETA must be to the STAND, not the
  mineral center — center-based eta overstates by the center-to-face
  standoff (~20f on far patches).
- S1's cross partner changed w6(S2) -> w4(S3): the S2 gate never fired
  in steady state (S2 is never carrying during S1's outbound legs and
  never harvests SA).

LESSON — same-frame Gather+Move coalesce: the cross-block walk row MUST
be rf=0, not rf=-1. rf=-1 rows execute via the executor's early-return
path and never reach the transition-frame suppression (manager ~3688),
so on the gate's PASS frame the walk SMART and the park Move BOTH fired;
the engine kept the gather order and the worker slot-drifted past the
stand, missing the flip promotion by ~8f (Y3 f248, pjitstay29: 326P@YA).
With rf=0 the suppression skips the walk on the pass frame and the Move
fires alone (pjitstay30: Y3 back to 318P). Same fix applied to
AppendStayPairUpTail's first-trip walk (S2's f114 double-command gone).

MEASURED (pjitstay27 -> 30): TB pair much faster (T2 372/482/593 ->
360/472/582; S2 319/429/538 -> 301/411/532); BA faster (B3 549 -> 530);
TA slightly faster; SA slightly faster (S3 601 -> 597); YA Y3 restored
to parity after the rf=0 fix. Bank milestones: 350@605 (was 606),
400@741 (was 747) — fastest final bank of the three runs. YB pair has
late-run noise (Y2's 4th deposit 478 vs 460 in 27 — return leg met B2's
approach); worth watching, not yet attributed.

## PIN & BURST at TB/YB — VERIFIED FULL SPEED 2026-11-29 (owner spec 10:22 "T2 and B2 Pin and Burst S2 and Y2 off TB and YB... until they bust at full speed"; runs pjitstay32-36, seed 3)

MECHANISM (what finally worked, pjitstay34-36): the pinner STACKS on the
departing partner's EXACT stand (the SmHarvestPoint), orderless. A worker
holding a live 1183 is PHASED, so the pinner's pin Move drives THROUGH the
harvesting partner and parks on the same cell (measured: B2 arrived exactly
coincident with Y2 (133.750,23.502); T2 stopped 0.10u short). At the
partner's flip+8 its return Move manifests, both workers are suddenly
collision-solid in one cell, and the repulsion launches the partner at FULL
CRUISE FROM THE FIRST MANIFEST FRAME — S2 f308->309 (128.339,18.362)->
(128.414,18.521) = 0.175 u/f, then 0.176/0.175; Y2 f316->317 0.176 west.
Same jitplant1-class launch as the 2026-11-20 T1 stack. The pinner takes
the counter-eject toward the mineral (T2 ejected to 0.14u off the stand,
B2 zero eject) and its pounce SMART lands it harvesting with no walk.

FAILED GEOMETRY (pjitstay33): pin 0.5u PAST the SMH on the exit lane =
0.41u separation — the weak-kick zone. The departing worker's engine paths
AROUND the pin (S2 deflected east), pays a 13-frame ramp (0.055 -> 0.17),
and shoves the orderless pin 0.31u backwards. Separation, not intent,
decides the kick: ~0u = full cruise frame one; ~0.4u = barely better than
no pin.

ROOT CAUSE found by pjitstay32 diagnostics (was mis-attributed to the
tracker): the free-only HarvestReleaseGate Wait row PASSED ON THE DEPOSIT
EDGE via cargoHandedOff (WasCarrying && !IsCarrying). Rows 9-13 cascade
through on the deposit frame, so the edge flag is still true when the gate
row evaluates — the pin released 31 frames before the flip. The tracker
was healthy the whole time (tbActive=S2 H=15 at the bad pass). FIX: Waits
carrying HarvestReleaseGate join the gatedWait exclusion (same class as
RequireMinerals/RequireFrame/RequireHarvestFrames, manager ~3637).

NEW GATE — RequireFramesSinceCycleEnd (WorkerInstruction + tracker
GetLastCycleEndFrame + IsCycleEndHoldElapsed): the pin's post-flip hold
anchors to the mineral's LAST MEASURED FLIP, not to the row's own anchor
frame. A pinner arriving at an ALREADY-free mineral (last flip >= N frames
past) pays ZERO hold; one that caught the flip holds through the flip+8
manifest. Replaced the rf=10 anchor (pjitstay34 paid 8-16f on free-arrival
cycles; pjitstay35 recovered it: T2 cycle-4 477->469, cycle-5 603->582).

PIN BOOK SHAPE (AppendParkPounceLoop pin branch): GateJump -> walk Gather
nc (rf=0!) -> CrossOutGateJump -> pin Move literal tol 0.75 -> Wait
HarvestReleaseGate+FreeOnly TargetId (holds to the flip) -> Wait
RequireFramesSinceCycleEnd=10 TargetId (holds past the manifest) -> pounce
Gather tol 0.75 -> LoopJump -> AttackRow. Both new Waits carry
PositionTolerance=0 explicitly so waitPositionSatisfied can never fire.

MEASURED (pjitstay35/36 chains, vs pjitstay31 pin-inert baseline): Y2
417/527/660 (was 423/564/678 — 37f faster on cycle 5); S2 403/526/643 (was
415/527/641); T2 469/582 (was 461/582 — equal at window end); B2 365/480/
608 (was 356/473/612 — equal at window end). Cumulative pickup frames
7809 vs 7861 (52f earlier). 12/12 attacks, zero order retargets (the
pjitstay32 busy-mineral SMART engine re-path is gone — the pounce now
always lands on a free mineral). CSV mining_test_166_SE_20261129114552.csv.

WATCH: after the first burst cycle the partner's cycle outruns the
pinner's, so later cycles are free-arrivals (no burst, no penalty either).
The burst pays when the pair's phases collide; consider whether the
pinner's home-mineral leg could be shortened so it arrives mid-harvest
more often.

## EXPERIMENT — DOUBLE HOME TRIPS BEFORE PAIR-UP 2026-11-29 (owner spec 15:20 "SB and BB being mined twice before those workers move to TB and YB"; run pjitstay37, seed 3)

BOOK CHANGE: AppendStayPairUpTail gained extraHomeCycles — each extra home
set is deposit-edge Move to the home stand (tol 0.75) + arrival-gated gather
(tol 0.75) + one AppendCycle (speed-mining return). S2 and B2 wired with
extraHomeCycles: 1.

WORKED AS SPEC'D: 6-S2 68P@SB 109D 187P@SB 222D then TB (344/468/585);
8-B2 80P@BB 117D 192P@BB 228D then YB (310/423/557/675). Second SB trip
+119f deposit-to-pickup, second BB +112f.

BANK VERDICT (milestone frame deltas vs pjitstay36, negative = faster):
faster EARLY (150@-17, 165@-21, 170@-19, 225@-15 — the extra home trips
bank while T2/Y2 are still solo), parity mid, SLOWER LATE (375@+26,
380@+19, 385@+19, 390@+22, 405@+41). TB and YB each lost one late cycle
(9 pickups vs 10 in run 36) — the delayed pair-up costs more at the window
end than the extra home trips gain early.

SIDE EFFECT — B3 BOUNCE: run 37 shifted B1's BA episode to f554-599; B3's
SMART landed on busy BA at f586 and the ENGINE walked B3 south to free BB
(stand (132.73,21.79), 0.36u off BB's center) — 647P@BB, off assignment.
The f600 wait-nudge re-SMART on BA did not recover it (engine had already
locked BB). Class: arrive-at-busy-mineral inside the ~15f re-path window —
the same class the pin/pounce books eliminated for T2/B2/S2/Y2; B3's book
still has the plain loop. 12/12 attacks; every other chain pure.

CSV mining_test_166_SE_20261129152313.csv (copied to bin output dir).

## 2026-11-30 — 2027 Season 1 port: Blackrock map data + first SW Teal test (blackrockswteal01)

First session of the 2027 port (seed doc: 2027-Map.MD). Blackrock is a
2-player SW/NE map (townhalls (16.5,16.5) SW = StartIndex 0, (121.5,121.5)
NE = StartIndex 1; the map is 180-degree rotation symmetric, (x,y) <->
(138-x,138-y)). `BlackrockAIE.SC2Map.Version0.15.dat` now carries BOTH
spawns: NE from a plain no-seed run, SW from a plain `--seed=2` run
(SecondaryMapData filled Start[0] live, saved at game end). SEED MAP:
no-seed/no-flag game rolls NE; --seed=1 NE; --seed=2 SW.

SW mineral line (south/west of the hatchery, chain order M[1]..M[8]):
TA(17,10.5) TB(16,9.5) SA(14,10.5) SB(11,11.5) BB(10,12.5) BA(10,14.5)
YB(9,15.5) YA(10,16.5). SMH/SMR points in the dat (--dump-dat).
TRUE f0 worker positions (seed 2, [TELEMETRY76 f0]): W1..W6 are the row
y=13.5 at x=18.5/17.5/16.5/15.5/14.5/13.5 (W1 eastmost); W7..W12 the
column x=13.5 at y=14.5..19.5 (W12 northmost). GOTCHA: the dat's
TeamPatchAssignments worker Position fields are END-OF-GAME positions
(e.g. W7 recorded at (21.19,12.56)) — never read f0 starts from the dat,
use TELEMETRY76. Also each spawn's Teal/Yellow team carries a stray 13th
"B4" entry (a mid-game-created drone persisted at game end) — ignore it.

NEW BUILD `BlackrockSwTealBuild` (`--blackrockswteal`, implies
flip68build; selected first in the BabySharkBot.cs SetBuild chain; VS
profile "Blackrock SW Teal f24 (step)"). Owner spec 2026-11-30 ("2027
Season 1 ladder map rotation.MD"): self-contained UNIQUE build order (no
Magannatha inheritance — those frame rows are SE-tuned), SW spawn:
- W1: f0 mineral walk (nc SMART) to BA; suicide f24.
- W2: f0 mineral walk to BB, f6 MOVE to TA x,y (17,10.5); f15 telemetry.
- W3: f0 MOVE E1/N1 of live start (16.5,13.5)->(17.5,14.5) = pin press.
- W4-W12: f0 MOVE to 2u north of W12's live start (13.5,21.5); suicide.
- All 12: FrameWait(24) -> AttackRow(own hatchery). Game ended f809.
Walk rows needed RewriteTargets (W2 <- {BB,TA}, W1 <- {BA}) — the
pjitstay7 tp=null lesson applies to every cross-mineral walk.
Verified blackrockswteal01 (exit 0, RawUnitsCount=199, 12/12 ATTACKs at
f24, every row fired on its booked frame; dat save correctly skipped
under flip68).

MEASURED (blackrockswteal01, f0-15 traces):
- W3 pin: pressed onto the hatchery rim as spec'd — from f9 it slides
  purely EAST along y=13.750, which IS the hatchery footprint's south
  edge (center (16.5,16.5), half-width 2.75). f15: (17.19,13.75), still
  moving, 0.79u short of the (17.5,14.5) press point.
- W2: the f0-6 BB walk ground head-on against W3's converging press
  (0.20u total, ~0.033 u/f — the pin contact the test was built to
  measure). Turned south at f6 from (17.30,13.47); accelerating
  0.115 u/f avg f6-15; f15 (17.227,12.448) = 1.96u from TA center,
  0.92u from TA's SMH (16.772,13.241) — on line for a ~f28-30 stand
  arrival had the suicide not hit at f24.
- W1: clean phase-through west walk, no contacts after f7, steady
  0.13-0.14 u/f; f15 (17.357,13.551) on the BA line.
- OPEN (owner decision): T1/T2/T3 role assignment for Blackrock SW —
  this run is the telemetry base for that pick.

2026-11-30 15:33 spec — Blackrock SW T2 hug + T1 walk-angle sweep (6 runs).
Owner: "moved T2 to 2u East of H1 and Mineral Walk T1 to SA,SB,BB,BA,YB,YA —
T2 hugging the hatchery and T1 finding different angles". Implemented: W3's
pin is now a f0 MOVE to hatchery center +2u east ((18.5,16.5) — interior
footprint point, engine grinds T2 onto the rim); new --brswalk=SA|SB|BB|BA|
YB|YA knob (default BB) sweeps W2's f0 mineral-walk mineral. Everything else
unchanged (f6 TA move, f15 telemetry, f24 suicide). All six runs exit 0,
RawUnitsCount=199, 12/12 attacks, YA==YB frame-identical (determinism check).

T2 HUG (deterministic, identical all runs): T2 barely moves — starts 0.25u
south of the footprint and grinds immediately; f6 (16.70,13.54), slides EAST
along the south rim (y≈13.7), f15 (17.5,13.68). So T2 is a near-static wall;
the "crossing" is T1 walking INTO T2's grind position (minsep 0.600-0.669 at
f6 in every run — the move frame is the closest point because T1 turns away).

RESULTS (kick = W2's f6->f7 displacement at the collision re-enable; cruise =
0.176; TA face = first frame within 1.5u of TA center):
- BA walk: kick 0.154 (87% cruise), 0.175 by f9, TA face f16  <== champion
- BB walk: kick 0.151 (86%), 0.175 by f10, TA face f16
- SA walk: kick 0.099, 0.175 by f15, TA face f16
- SB walk: kick 0.072 (weak), TA face f18
- YA/YB walk: kick 0.073 (weak), TA face f19
vs the old E1/N1 pin + BB walk: kick ~0, full accel ramp, no burst.

LESSON: same 0.60u pair separation produces wildly different kicks
(0.154 vs 0.073) — the overlap depth is identical, so the differentiator is
the walk HEADING entering the re-enable frame (BA/BB west-heading walks kick
near-full; YA/YB north-west-heading walks kick weak). Non-monotonic at the
micro level — engine quirk, same class as the Magannatha f8-vs-tol lesson.
NEXT LEVER (not built — owner decision): the minsep sits at f6 only because
W2 turns away; T2 is static, so each extra walk frame closes ~0.05u
(f5=0.714, f6=0.602). Delaying the TA move to f7-f9 should reach the 0.26u
overlap = Magannatha full-kick zone. Sweep f7/f8/f9 on the BA walk.

2026-11-30 15:56 spec — Blackrock SW T1 move-frame sweep + T3 corridor
(7 runs). Owner: "sweep the frame for a champion. Also, lets give T3 a
move to on frame 10,11,12 to a point between TB and SA that will give it
a corridor that misses TA and should burst off T2" (with a Paint diagram
of the debug overlay: T3 stacked on the "3-T2-T3" hug point, corridor
drawn between TB and SA).
Implemented: new knobs --brsmove=N (T1/W2's TA-move frame, default 6)
and --brst3=N (T3/W4's midpoint-move frame, default 11). T3 = W4, f0
MOVE to the SAME 2u-east hug point as T2 (stacks on the stack), then on
the swept frame MOVE to the TB-SA midpoint (15,10) — resolved live from
the TB/SA mineral entries, never hardcoded; then FrameWait(24)+attack.
Squad shrinks to W5-W12. Everything else unchanged. Analyzer:
test-runs/analyze_brsweep2.py (kick/minsep/TA-face/TA-clearance/f15-SMH).

PHASE 1 (logs brsmv_6..9: walk=BA, T3 f11 fixed; all exit 0, raw=199,
12/12 atk f24). Hypothesis from the 15:33 entry confirmed: each extra
walk frame closes on the static T2 hug and the kick jumps to full:
- T1move f6: sep 0.602, kick 0.154 (88%), TA face f16
- T1move f7: sep 0.468, kick 0.176 (101% = FULL BURST), TA face f17 <== champion
- T1move f8: sep 0.318, kick 0.176 full, TA face f18
- T1move f9: sep 0.154 (deepest stack), kick 0.176 full, TA face f18
Champion f7: full kick AND earliest TA arrival of the full-kick frames.
f8/f9 kick equally full but arrive a frame later; f9's 0.154u overlap is
basically stacked on T2 pre-kick and buys nothing extra.
NOTE: full kick at 0.468u separation (f7) is SHALLOWER than the old
Magannatha "~0.26u overlap" law — on Blackrock's south-rim geometry the
heading/grind combination kicks full earlier. Kick-law threshold is
map/geometry-local, not universal.

PHASE 2 (logs brst3_10..12: walk=BA, T1move=f7 champion locked; all
exit 0, raw=199, 12/12 atk f24). T1 identical in all three runs (kick
0.176, TA face f17, f15 (17.36,12.22)) — champion reproduces. T3:
- brst3 f10: sep2 0.818, kick 0.106 (61%), TA clearance 1.877
- brst3 f11: sep2 0.812, kick 0.115 (66%), TA clearance 1.839
- brst3 f12: sep2 0.804, kick 0.125 (71%), TA clearance 1.846 <== champion
Monotonic in the swept window (later = stronger) but NONE reach full.
Cause: the two workers grinding to the same hug point settle ~0.80u
apart — no overlap, so T3 never enters the full-burst zone; what we see
is a partial push + accel ramp (kick2 keeps rising: 0.115/0.125/0.136).
TA corridor clearance ~1.84u everywhere = corridor misses TA in-game as
drawn. Midpoint (15,10) arrival is beyond f24 (hug->mid ~4.4u at cruise
~25f => ~f35+); the suicide ends the game before arrival — the test
measures the burst, not the landing.

OPEN (owner decisions):
- T3 burst ceiling: raise the kick by (a) sweeping f13+ (monotonic trend
  suggests more), or (b) giving T3 its own press point offset from T2's
  (deeper stack -> real overlap), or accept 71% cruise.
- Final T1/T2/T3 assignment for Blackrock SW: T1=W2 (BA walk, f7 TA
  move, full kick) and T2=W3 (2u-east hug) are measured; T3=W4 corridor
  measured at 71%.
Housekeeping: stale SC2_x64.exe (PID 28072) killed after the sweep —
check `tasklist //FI "IMAGENAME eq SC2_x64.exe"` before every run; a
stale SC2 fogs the game (RawUnitsCount=30 instead of 199).

2026-11-30 16:06 spec — sweep extensions: T1 early frames f3/f4/f5 and
T3 f13/f14/f15 (6 runs, all exit 0, raw=199, 12/12 atk f24). Owner:
"yes and check f5,4,3 on T1 just to be sure too".

T1 EARLY CHECK (logs brsmv_3..5: walk=BA, T3 f11 — same phase-1
conditions so comparable to brsmv_6..9). Full T1 curve now monotonic
both directions, f7 confirmed champion:
- T1move f3: sep@move 0.886, kick 0.038 (22%), TA face f18
- T1move f4: sep@move 0.810, kick 0.048 (27%), TA face f18
- T1move f5: sep@move 0.714, kick 0.064 (37%), TA face f18
- T1move f6: sep@move 0.602, kick 0.154 (88%), TA face f16
- T1move f7: sep@move 0.468, kick 0.176 (101% FULL), TA face f17 <== champion
- T1move f8: sep@move 0.318, kick 0.176 full, TA face f18
- T1move f9: sep@move 0.154, kick 0.176 full, TA face f18
The kick is not cosmetic — it buys arrival time DIRECTLY: f3-f5 depart
1-3 frames EARLIER than f6 yet arrive LATER (f18 vs f16) because the
weak kick means a full accel ramp en route. Sharp transition zone is
f5->f7 (0.064 -> 0.154 -> 0.176 as separation passes 0.714 -> 0.602 ->
0.468); the 0.5u-ish contact band is the full-burst threshold on this
geometry.

T3 EXTENSION (logs brst3_13..15: walk=BA, T1move=f7 locked; T1 traces
identical in all three = determinism). Trend continues LINEAR (+~0.010
kick/frame), no plateau through f15:
- brst3 f10: sep2 0.818, kick 0.106 (61%)
- brst3 f11: sep2 0.812, kick 0.115 (66%)
- brst3 f12: sep2 0.804, kick 0.125 (71%)
- brst3 f13: sep2 0.792, kick 0.135 (77%)
- brst3 f14: sep2 0.780, kick 0.145 (83%)
- brst3 f15: sep2 0.765, kick 0.154 (88%), TA clearance 1.954 <== champion
Mechanism visible now: T2 keeps sliding east along the rim and T3 keeps
grinding, so the pair converges ~0.01u/frame (0.818 -> 0.765 over
f10-f15) — later departure = deeper contact = stronger push. Still no
true overlap, so still partial-kick territory, but linear trend says
f16-f18 (~f24 suicide caps measurement at ~f23) should reach full
0.176. Trade-off: every extra frame is a frame T3 is NOT en route to
its mineral.
OPEN (owner decision): extend T3 to f16-f18 (or wherever the linear
trend hits 0.176) vs lock f15 at 88%, vs the press-offset option for
real overlap.
Housekeeping: stale SC2_x64.exe (PID 23220) killed after the sweep.

2026-11-30 16:16 spec — T3 full-burst hunt f16/f17/f18 (3 runs, all exit
0, raw=199, 12/12 atk f24). Owner: "Hunt for full burst". walk=BA,
T1move=f7 locked; T1 traces identical in all three (kick 0.176, TA face
f17, f15 (17.36,12.22)) — determinism holds. The linear trend from the
16:06 entry terminates exactly where projected:
- brst3 f16: sep2 0.751, kick 0.164 (94%), kick2 0.174, TA clear 2.033
- brst3 f17: sep2 0.740, kick 0.173 (99%), kick2 0.175, TA clear 2.136
- brst3 f18: sep2 0.723, kick 0.175 (100% = FULL BURST), kick2 0.176,
  TA clear 2.269  <== champion of the burst hunt
Full T3 curve f10-f18: 0.106/0.115/0.125/0.135/0.145/0.154/0.164/0.173/
0.175 — strictly linear +~0.010/frame from f10 to f17, then saturates at
full on f18. Mechanism as logged 16:06: the grind pair converges
~0.01u/frame (0.818@f10 -> 0.723@f18); departure frame is a
contact-depth dial.
QUIRK (engine, logged not theorized): T3 kicks FULL at 0.723u separation
while T1 needed 0.468u for its full kick — same heading-dependence class
as the 15:33 walk-angle lesson (the differentiator is departure HEADING,
not raw separation). Kick thresholds are per-geometry/per-heading, not a
universal number.
CHAMPIONS LOCKED (Blackrock SW Teal, all measured, all deterministic):
- T1 = W2: mineral walk BA, MOVE to TA x,y at f7 -> full 0.176 burst off
  T2, TA face f17. (f8/f9 also full, arrive f18.)
- T2 = W3: f0 MOVE hatchery+2u east -> deterministic south-rim hug.
- T3 = W4: stack on T2 hug, MOVE to TB-SA midpoint (15,10) at f18 ->
  full 0.175 burst off T2, corridor misses TA by 2.27u; f17 (99%) buys
  one more travel frame if arrival time matters more than the last 0.002
  of kick.
OPEN (owner decisions): T3 f18 leaves only 6 frames before the f24
suicide — fine for burst measurement, but a real build needs T3's
~25-frame hug->midpoint travel; if the build's suicide/role frame moves,
re-verify. Then repeat the pattern for the other teams (rotation doc).
Housekeeping: stale SC2_x64.exe (PID 28352) killed after the sweep.

2026-11-30 16:37 spec — suicide extended f24 -> f35 for telemetry + the
two T3 corridor extremes (2 runs, logs brsx35_10/brsx35_18, both exit 0,
raw=199, 12/12 atk at f35). Owner: "These are the two extremes if T3 went
strait to the corridor and then moves to TB after missing TA or T3 gets
Maximum burst and needs to divert less to have a corridor to TB. Extend
the suicide to f35 for better telemetry. Then we might need to adjust our
champions based off what point we need to best mine in later testing"
(with a two-panel Paint diagram: left = corridor through to SA then TB;
right = max burst then a shorter corridor to TB).
Changed: SuicideFrame const 24 -> 35 (Settings/launchSettings comments
follow). Analyzer: TA-clearance window now caps at f35 so the post-attack
return leg does not contaminate the outbound corridor number; adds
TAland (<=0.5u) and pre-attack final positions.

MEASURED (f35 window; T1 identical in both runs — walk=BA, T1move=f7):
- T1 (W2): full 0.176 burst at f7, cruises north, decelerates f21->f31
  and PARKS at (17.00,11.25) from ~f31 — that is TA's SOUTH FACE (TA
  center (17,10.5) is interior to the mineral footprint, so the MOVE
  grinds onto the rim exactly like T2's hatchery hug). TAland(<=0.5u)=
  none because the stand point is 0.75u from center; this is the correct
  mining stand, not a failure. At f35 the attack fires and it turns back.
- T3 f10 (straight extreme): kick 0.106 (61%), cruises steadily, arrives
  corridor endpoint f28-33, PARKS at (15.25,10.25) — 0.35u NE of the
  (15,10) midpoint. TA clearance (outbound) 1.750. From the park point
  TB(16,9.5) is ~1.06u away ("moves to TB after missing TA").
- T3 f18 (max-burst extreme): full 0.175 burst, cruises NW the whole
  window, f35 at (15.63,11.08) — STILL TRAVELING, 1.25u short of the
  midpoint; would land ~f42 (outside the window). TA clearance (outbound)
  1.471 — passes closest to TA deeper into the corridor; still misses.
  Correction: the 2.269 clearance reported 16:16 was window-clipped
  (measured only to t3move+14); the full-travel outbound minimum is 1.471.
KICK-vs-LANDING TRADE-OFF (the owner's "adjust champions based off what
point we need to best mine"): f10 parks on the corridor endpoint at f33
vs f18 lands ~f42 — the max burst costs ~9 frames of landing time. The
burst is not free: strongest burst != fastest onto the mineral. Champion
adjustment deferred to later mining-point testing (owner decision).
Housekeeping: stale SC2_x64.exe (PID 14860) killed after the runs.

2026-11-30 18:03 direction — round mineral footprints, approach learning.
Owner: "With these mineral footprints being round we should have different
dynamics. Mostly the center x,y of the Hatchery and the mineral will be
the optimal line, and A/B switches will allow approaches to and from at
angles. The shortest return cargo leg might mean that we aim off center
for the initial leg for the next leg to be optimal. We were returning
Cargo to a point 0.528 inside the Hatchery then smart return before
deceleration. This shape means we probably need to learn how to best
approach the mineral."
FIRST EVIDENCE already on disk (brsx35_10/18): T1's MOVE to TA's exact
center (17,10.5) ground onto the rim and PARKED at (17.00,11.25) — only
0.06u off the hatchery-center->TA-center line (hatchery (16.5,16.5) ->
TA (17,10.5); the line at y=11.25 is x=17.0625). So the round-footprint
rim grind naturally lands the approach ON the center-center line when
aimed at the center — consistent with the owner's "center x,y = optimal
line". Rim contact at ~0.75u from center (park distance) = footprint
radius + worker radius on this geometry.
OPEN (owner decision): design the approach-learning measurement —
approach-angle sweep into a mineral (along-line vs off-center aims via
the A/B switch angles), measuring rim park point, deceleration profile,
and the resulting return-leg length to the 0.528-inside-hatchery return
point; find which initial-leg aim makes the NEXT leg optimal.

2026-11-30 18:04 spec — round-footprint approach learning: TA aim sweep
(7 runs, logs brsaim_m45..p45, all exit 0, raw=199, 12/12 atk f35).
Owner: "sure" on the --brsaim fan. Implemented: new --brsaim=DEG knob
(null = aim TA exact center, original behavior preserved) rotates T1's
TA-move aim around TA's center at the measured 0.75u rim-stand radius,
off the hatchery-center->TA-center line (CCW in the x-y plane). Locked
conditions: walk=BA, T1move=f7. Analyzer reports rim park point, signed
rim angle, and return-leg distances to TA's dat ReturnPoint
(16.728,13.759 — hatchery south rim) and SmReturnPoint (16.583,15.503 —
interior).

RESULTS (park = settled f33 position; rimAngle = signed park angle
around TA center vs the center line):
- aim -45: park (17.484,11.250) rTA 0.893 rimAngle -37.6 dRp 2.620 dSmr 4.347
- aim -30: park (17.320,11.250) rTA 0.815 rimAngle -27.9 dRp 2.578 dSmr 4.316
- aim -15: park (17.133,11.250) rTA 0.762 rimAngle -14.8 dRp 2.541 dSmr 4.288
- aim   0: park (16.938,11.250) rTA 0.753 rimAngle  -0.0 dRp 2.518 dSmr 4.268
- aim +15: park (16.746,11.250) rTA 0.792 rimAngle +13.9 dRp 2.509 dSmr 4.256
- aim +30: park (16.572,11.250) rTA 0.864 rimAngle +24.9 dRp 2.514 dSmr 4.253
- aim +45: park (16.427,11.250) rTA 0.944 rimAngle +32.6 dRp 2.527 dSmr 4.256

LAWS MEASURED:
1. The burst is aim-heading-robust in this fan: kick = full 0.176 at ALL
   seven angles (unlike the walk-angle lesson — the departure headings
   here stay within +-45deg of the same northward line).
2. The north rim of a "round" mineral footprint is FLAT in engine
   behavior: every park lands at exactly y=11.250 (= TA center + 0.75u),
   x tracking the aim from 16.43 to 17.48. The rim grind slides along
   that line; aim angle controls the park x nearly 1:1 up to saturation
   (+-45 aims saturate at rimAngle ~+-33/38 because the aim point itself
   goes inside the footprint).
3. Return-leg scoring: all legs shortest at small POSITIVE aim angles —
   dRp min at +15 (2.509 vs 2.518 baseline), dSmr min at +30 (4.253 vs
   4.268 baseline), dSMH min at +15 (1.991 vs 1.998). Effect size on
   this geometry is small (<=0.11u, under a frame at cruise) but the
   direction is unambiguous: aiming ~+15-30deg off center (west-of-line,
   toward the hatchery-center side of the approach) makes the next leg
   optimal — exactly the owner's "aim off center for the initial leg for
   the next leg to be optimal".
OPEN (owner decision): whether +15 is worth taking as the T1 champion
   aim; repeat the rim map for other minerals (A/B switches) where the
   hatchery line isn't nearly vertical — the flat-north-rim law may be
   orientation-specific.
Housekeeping: stale SC2_x64.exe (PID 12208) killed after the sweep.

2026-11-30 18:20 spec — T2/T3 RENAME + suicide f80 + flip learning
(logs brsflip3_base/brsflip3_p15, both exit 0, raw=199, 12/12 atk f80).
Owner: "First lets rename T2 and T3 as they swapped roles. Lets move
the suicide to 80 and learn the fastest flip for TA and TB. A move thru
of 0.528 inside the mineral may or may not be possible, and may result
in the worker trying to mine the backside of the mineral. The move thru
for the initial angle may be different for Speed Mining and for A/B
Switches".
RENAME (all code/logs/knobs): W3 hug = T3, W4 corridor = T2.
--brst3=N -> --brst2=N (Settings.BlackrockSwTealT2MoveFrame). New:
--brsflip appends flip legs (W2: f32 return to the 0.528-inside-
hatchery point on the TA line, f60 move-thru probe 0.528 inside TA;
W4: f34 TB rim stand, f46 return on the TB line; tuned for --brst2=11).
Suicide const 35 -> 80.
BUG FIXED mid-task: HatcheryReturnPoint ray-box used the FAR edge
(exit) — brsflip1's return points landed behind the hatchery
(taRp=(16.227,19.776)). Slab ENTRY logic fixed it
(taRp=(16.685,14.276), tbRp=(16.341,14.277)).

MEASURED (flip legs; leg = MOVE fired from rest):
- TA return leg: stand (17.00,11.25) -> 0.528-inside-hatchery
  (16.685,14.276) = 3.04u in 23-24 frames (f32->f55/56). ~0.16 u/f avg
  after the ~10-frame accel ramp — legs are NOT cruise-speed from rest.
- TA out leg (context): f7 full burst -> rim park f31 = 24 frames.
  => TA flip (out+return) ~= 47-48 frames with the f7 burst.
- TB return leg: NW-rim park (15.75,10.25) -> (16.341,14.277) = 4.03u
  in 30-32 frames (f46->f76/78).
- TB stand from corridor: midpoint park (15.25,10.25) -> f34 move ->
  parks (15.75,10.25) by f43 = 0.30u SHORT of the line rim point, at
  rTB 0.79 / rimAngle +22.5deg — the west-side approach grinds onto the
  NW rim, NOT the hatchery-line stand. Approach direction decides the
  park, same flat-rim law as TA.
- MOVE-THRU 0.528 INSIDE THE MINERAL: NOT possible on a hatchery-side
  approach. Aiming 0.222u from TA's center (inside the footprint) the
  engine refuses entry and parks the worker on the NEAR rim at 0.75u,
  on the approach line (rimAngle -1.5/-5deg across runs). NO backside
  mining observed. The 0.528-inside depth works on the SQUARE hatchery
  (pathing enters the footprint region) but not on the round mineral.
- SPEED-MINING vs A/B initial angle (aim 0 vs +15): return arrival
  f55 vs f56, park dRp 2.503 vs 2.499 — a wash on this geometry (<1
  frame). The +15 aim costs nothing on the return; its return-leg
  geometry win (dRp 2.509 vs 2.518 from the 18:04 sweep) is ~0.5 frame.
LEG-TIME LAW (MOVE from rest, this map): ~0.16u/f average incl. the
  ~10f accel ramp => 3.0u ~= 23-24f, 4.0u ~= 30-32f. Choreography rows
  must budget ramp+cruise, not cruise alone (the brsflip1/2 retries were
  exactly this estimation error).
Housekeeping: stale SC2_x64.exe (PID 26076) killed after the runs.

2026-11-30 18:32 report + 18:49 spec — Blackrock gets its OWN canon
display table. Owner saw "4-S3 approaches the mineral" on the overlay
and reported "the instructions got wrong somehow". Investigation: the
books were correct — the overlay paints from the MAGANNATHA canon seat
map (BabySharkMiningManager.FormatWorkerDisplayLabel flip68 branch,
owner canon 2026-11-16: W1=T3, W2=T1, W3=T2, W4=S3 parked), which
predates Blackrock; --blackrockswteal implies Flip68BuildMode so that
table was painting Blackrock seats. Owner: "Each Map has it's own
Cannon". Implemented (display-only, additive): a BlackrockSwTealBuildMode
table checked FIRST in the flip68 branch — W2=T1 (TA first), W3=T3
(hatchery hug), W4=T2 (TB corridor) — every other seat falls through to
its assignment label until the owner canonizes it for this map.
Magannatha tables untouched.
Verified brscanon_1 (exit 0, raw=199, 12/12 atk f80): frame-identical
metrics to brsflip3_base (kick 0.176, TA rp arrive f55, TB rp arrive
f78) — display change is behavior-neutral. The overlay now shows
2-T1 / 3-T3 / 4-T2.
Housekeeping: stale SC2_x64.exe (PID 28076) killed after the run.

2026-11-30 18:58 spec — CANON SEAT CORRECTION: T2 = W1, not W4 (log
brst2w1_base, exit 0, raw=199, 12/12 atk f80). Owner: "Put S3 back on
W4 and send it to the Suicide zone with the rest of the non-Teal
workers. Rename W1 1-T2 and rerun the testing to get the correct T2 to
TB asap". My 18:20 T2/T3 reading was wrong — the swap was W1<->W3
(W1's registration label was already T3; W3's canon was T2), so the
corridor role moves W4 -> W1 and W4 rejoins the park squad. Display
table now: W1=T2, W2=T1, W3=T3, W4=S3 (Blackrock-specific, Magannatha
untouched). Books: W1 carries the spec'd T2 role verbatim (f0 stack on
the 2u-east hug, f{--brst2} TB-SA midpoint, --brsflip TB legs f34/f46);
W4 parks 2u north of W12 with W5-W12. T1 (W2) and T3 (W3) unchanged.

MEASURED (W1 as T2 — the spec'd route does NOT deliver W1 to TB):
- W1 spawns EAST (18.5,13.5). Its f0 hug move grinds the SE corner —
  at f11 it is at (18.66,14.01), 1.857u from T3 (17.40,13.72): NO stack,
  NO burst pairing (kick 0.116 = plain accel ramp, not a kick).
- f11 corridor move: heads SW, passes TA at 1.181u clearance (west
  side), then DEAD-ENDS into the TA-TB pocket: TA(17,10.5) and
  TB(16,9.5) centers are 1.41u apart — the gap is impassable. W1 grinds
  onto TA's rim line and PARKS at (16.10,11.25) from f38, 1.63u short
  of the midpoint, 1.75u from TB — never reaches TB.
- Return leg from the pocket: f46 -> f70 (24 frames, ~3.5u) completes
  to the hatchery rim.
- T1/T3 numbers unchanged (T1 kick 0.176, TA face f17, park
  (16.999,11.263); T3 hug f6 (16.70,13.54) f15 (17.40,13.72)).
CONTRAST: W4 (west-of-hatchery spawn) stacked cleanly (sep 0.81) and
its corridor landed (15.25,10.25). The south-rim corridor was built for
W4's geometry; W1's east spawn defeats both the stack AND the corridor.
OPEN (owner decision — no instructions invented): W1's route to TB.
Options visible from the data: (a) different corridor waypoint that
rounds TA's EAST side (W1 approaches from the east — its natural line
to TB passes east of TA), (b) a different T2 opening instruction for
W1 (skip the hug stack — it can't reach T3's rim arc anyway), or
(c) something else the owner specs.
Housekeeping: stale SC2_x64.exe (PID 2352) killed after the run.

## 2026-11-30 - W1-as-T2: Frame-0 BA mineral walk opening (owner spec 19:07) - WORKS, corridor clears, no burst

Owner spec: "Frame 0 Mineral Walk 1-T2 to BA" - replaces the failed
hug-stack opening for W1 (east spawner 18.5,13.5). W1 book row 0 =
GatherRow(BA, f0) + RewriteTargets(BA); corridor row (f11 MOVE to
TB-SA midpoint (15,10)) kept; flip rows (f34 TB rim stand, f46 return)
unchanged. Champion T1 config carried: --brswalk=BA --brsmove=7
--brsflip. Log: test-runs/brst2w1_walk.log (raw=199, atk=12).

Measured (seed 2, W1 tag traced f8-f50):

- BA WALK + f11 CORRIDOR CLEARS THE MAP. Path arcs SW from
  (17.87,13.53)@f11 down the south side; min distance to TA = 1.25u
  (f38-f40), no TA-TB pocket trap (compare: hug-stack opening
  dead-ended W1 at (16.10,11.25) from f38, never reached TB).
- NO BURST OFF T3. sep from T3 at f11 = 0.978u (no contact) ->
  kick = 0.114 (65% cruise) is just the MOVE accel ramp; full cruise
  0.176 by f18. The W4-era burst window (contact kick) is gone from
  this seat; W1's east spawn cannot reach T3's hug arc.
- CORRIDOR NEVER REGISTERS ARRIVAL at the (15,10) midpoint
  (closest dMid = 0.79 @ f42, tol 0.25) because the f34 TB-stand row
  preempts it - harmless, the stand is the real destination.
- TB RIM STAND: row fires f34, parked at exactly (15.750,10.250)
  (rTB = 0.791, rimAngle +22.5deg) by ~f42-44. Arrival timing matches
  the W4-era f18-burst landing (~f42) WITHOUT any burst.
- RETURN LEG: f46 row -> return point arrive f77 (31f leg, matches
  the 30-32f W4-era law). Fits the f80 suicide window with 3f slack.
- T1 (W2) UNCHANGED: full 0.176 burst off T3's hug, TA face f17.

Law update: T2TbMoveFrame=34 / T2ReturnMoveFrame=46 still fit the
BA-walk timing (stand parks ~f42, return lands f77) - tuned for
W4's ~f33 midpoint arrival but the slack absorbs the difference.

Open for owner decision: the f11 midpoint corridor target (15,10) is
never actually reached (preempted at 0.79u out) - could retarget or
re-time the stand row if the corridor itself ever needs to complete;
burst is structurally unavailable from W1's spawn, so any T2 burst
would need a different contact partner (T1's BA walk passes nearby?)
or a later move frame to let the walk build speed.

## 2026-11-30 - W1 T2-move-frame sweep f12-f16 (owner spec 19:14): burst window f14-f15, champion f15

Owner spec: "Extend the Mineral Walk one frame at a time the Move was
too soon." Swept --brst2 = 12,13,14,15,16 (walk=BA, T1 f7, flip on).
Logs: test-runs/brst2w1_f12..f16.log (all raw=199, atk=12).

T2 kick at move frame (share of 0.176 cruise):
  f11 = 0.114 (65%)  sep to T3 = 0.978
  f12 = 0.122 (70%)  sep = 0.764
  f13 = 0.149 (85%)  sep = 0.535
  f14 = 0.175 (100%) sep = 0.301   <- FULL BURST
  f15 = 0.176 (101%) sep = 0.175   <- FULL BURST, direct contact
  f16 = 0.166 (95%)  sep = 0.372   (past peak)

Law: the BA mineral walk carries W1 west into T3's hug arc around
f14-f15 - the walk IS the stack. Move too soon (<=f13) and the
redirect happens before contact/cruise; too late (f16) and W1 has
drifted past T3's rim. Burst window = f14-f15, champion f15
(contact burst 0.176, TAclear 1.387 - best of sweep).

Downstream unchanged at f15: corridor clears TA (min 1.387u), TB rim
stand parks (15.750,10.250) rTB=0.791 by ~f42, return leg lands f77
(fits f80), T1 full burst TA face f17 in every run.

Champion config now: --seed=2 --blackrockswteal --brswalk=BA
--brsmove=7 --brst2=15 --brsflip
(Default in code still --brst2=11 - awaiting owner word to retune.)

## 2026-11-30 - T2 corridor-slide sweep (--brst2t) f14+f15 (owner spec 19:21): max clear t=0.60, trap cliff at t=0.625

Owner spec: "sweep the move thru point to see how close to
Mineral/Hatchery center line we can get and still clear TA for both
frames." New knob --brst2t=T slides T2's corridor target from the
TB-SA midpoint (T=0) toward TA's center (T=1); Settings
BlackrockSwTealT2CorridorT, applied in BlackrockSwTealBuild (t2X/t2Y),
parsed+whitelisted in Program.cs, logged as T2t= in the seed line.
Logs: test-runs/brst2w1_f14t*/f15t*.log (14 runs, all raw=199 atk=12).

Results (identical for f14 and f15 at every t):
  t=0     (15.0,10.0)   CLEAR  TAclear=1.39/1.31  stand f35 rp f77
  t=0.25  (15.5,10.12)  CLEAR  TAclear=1.30       stand f34/35 rp f77
  t=0.50  (16.0,10.25)  CLEAR  TAclear=1.25       stand f34/35 rp f77
  t=0.60  (16.2,10.30)  CLEAR  TAclear=1.25       stand f34/35 rp f77
  t=0.625 (16.25,10.31) TRAP   TAclear~1.0  parked (16.1,11.25) rTB=1.75
  t=0.65  (16.3,10.33)  TRAP   TAclear~1.0  parked (16.1,11.25) rTB=1.75
  t=0.70  (16.35,10.35) TRAP   TAclear~0.9  parked (16.2,11.25) rTB=1.79
  t=0.75  (16.5,10.38)  TRAP   TAclear~0.9  parked (16.2,11.26) rTB=1.79

Distance from corridor target to the TA-center/hatchery-center line
(TA 17,10.5 -> hatch 16.5,16.5): t=0.60 = 0.81u (CLEAR), t=0.625 =
0.76u (TRAP). The passable corridor edge is between 0.76u and 0.81u
off the center line.

Trap signature: W1 parks FLAT on TA's north rim at y=11.25 (same flat
park line as T1's rim probe), rTB~1.75, never reaches the TB stand;
path clearance ~1.0u is NOT sufficient - clearance alone does not
predict the trap, the approach wedge NE of TA does.

Burst is UNAFFECTED by the slide at every t (f14: 0.175-0.177; f15:
0.176-0.177 contact burst) - the slide only changes the post-move
corridor. f14 vs f15 corridor behavior identical; f15 remains champion
(contact burst, best sep 0.175) - owner's prediction confirmed.

Champion config unchanged: --brst2=15 --brst2t=0 (default slide).
Closest-to-line valid config if wanted: --brst2=15 --brst2t=0.6.

## 2026-11-30 - Time-to-TB metric across the slide (owner spec 19:34): t=0.25-0.6 park f40 (2f faster than t=0), zero drag

Owner spec: "the best metric is what gets it to TB and mining asap.
Close but dragging against TA is not good or anything that slows it
down." Measured W1 TB arrival + corridor cruise speeds from the
TELEMETRY76 traces of the f15 sweep logs.

TB arrival (f15 frame, all clearing configs):
  t=0     2u@f30  1u@f39  parked(<=0.80u) f42  settled f42
  t=0.25  2u@f29  1u@f37  parked f40  settled f40
  t=0.50  2u@f29  1u@f37  parked f40  settled f40
  t=0.60  2u@f29  1u@f37  parked f40  settled f40
Sliding toward TA is FASTER by 2 frames - when the f34 stand row
fires, W1 is already closer to TB.

Drag check (corridor f16-f34 cruise): t=0 mean 0.1725 with 3
sub-cruise frames (extra turning from the wide western approach);
t=0.25/0.5/0.6 mean 0.1751, min 0.165, 1 sub-cruise frame - NO rim
drag at any clearing t, and t=0 is itself the slowest corridor.

By the owner's metric (fastest TB + no drag + margin from the 0.625
trap cliff): t=0.25/0.5/0.6 tie on speed (park f40); t=0.25 has the
widest safety margin of the fast group (1.53u off the center line vs
the 0.76-0.81u cliff). t=0.6 is fastest but sits 0.025 from the cliff
- fragile. PROPOSED champion: --brst2=15 --brst2t=0.25 (parks TB f40,
return leg f77, no drag, 2x margin). Defaults in code unchanged
(t=0) pending owner word.

## 2026-11-30 - TB harvest probes (owner spec 19:46): stand distance, smart frame, move-thru - first laws

Owner spec: "where it wants to Harvest, How close, How far away. and
what Move Thru point works best, and Smart Frame activation."
New knobs (BlackrockSwTealBuild / Program.cs / Settings):
--brstbstand=R (0 = REMOVE the stand row, SMART fires off corridor),
--brstbang=DEG (stand angle, swept later), --brstbsmart=N (SMART gather
TB at fN; replaces the f46 MOVE return - natural cargo return is the
learned quantity; W1 hold extends to f160 when probing),
--brstbthru=D --brstbthruframe=N (TB move-thru probe after return).
Logs: test-runs/brstb_smart*.log, brstb_nostandsmart*.log,
brstb_r*.log, brstb_thru*.log (all raw=199).

ORDER IDS (TELEMETRY76): 16 = MOVE, 1183 = SMART/harvest-gather (the
f0 mineral walk is also 1183 - detect gather only after a 16),
1184 = harvest-return (appears ~10f before the worker starts moving).

EXECUTOR LAW: a book row whose frame passes while the previous MOVE
row is incomplete is SKIPPED entirely (smart@15/20/25/30/34 after the
f34 stand row never fired - worker idled). Earliest firing frame for
any row = the previous row's completion frame (stand parks ~f40 ->
smart fires f41; corridor completes ~f34 -> smart fires f35).

HARVEST POSITION LAW: the game gathers from WHEREVER the worker
contacts the rim - no relocation to a preferred slot. Stands at R =
0.25/0.5/0.75 all gather at the identical contact (15.75,10.25),
0.79u from TB center. Stand radius only ever COSTS walk-in time when
>0.75 (smart@50 runs, SMART order -> return-cargo order):
  R<=0.75: 46f (pure gather)   R=1.0: 51f (+5)
  R=1.5: 58f (+12)             R=2.0: 66f (+20)

SMART FRAME / SPEED-MINING RESULT: SMART straight off the corridor
(--brstbstand=0 --brstbsmart=34) fires f35 at 1.148u out, walks in,
gathers, delivers first cargo f124 - 4 FRAMES FASTER than the best
stand route (smart@40 -> f128). smart@36 delivers f125. The stand row
itself is dead time; the corridor IS the approach.

CYCLE LAW (TB): gather contact -> 46f -> return order -> ~42f ->
delivery. Full cycle ~88-90f (~4.0s at 22.4fps).

MOVE-THRU LAW (TB, A/B probe f80 after f46 return): the round rim is a
HARD WALL - commanded depths 0.222/0.4/0.6 ALL park at actual depth
0.730 (rim contact, hatchery side (15.75,10.25)); no penetration, no
backside. Depth knob is irrelevant; the second-approach leg (return
point -> TB rim) = 29-30f regardless. The remaining move-thru degree
of freedom is approach ANGLE (--brstbang), not depth.

Open for owner: --brstbang angle sweep (off-center aim for the next
leg, per the 18:03 round-footprint note); telemetry/game window ends
f130 - second full cycle not observable without a longer window.

## 2026-11-30 - TB second-approach angle sweep (owner go 22:55): angle buys NO speed; dead band +10..+35deg off the 0.528-inside return point

New knob --brstbthruang=DEG rotates the TB move-thru probe target
(depth 0.6, fired f80 after the f46 return leg from the 0.528-inside
hatchery point). Logs: test-runs/brstb_thruang*.log (13 runs).

SECOND-APPROACH LEG TIME: 29-31f at EVERY working angle
(-45..+5, +40, +45) - angle buys no speed on the return-to-mineral
leg. On-line (0deg) remains champion.

CONTACT POINT: all working angles except +40/+45 land the SAME rim
contact (15.750,10.250), rimAngle +22.5deg off the hatchery line
(engine rim-grind quantization), return-leg length 6.295u. +40/+45
shift contact to +31.7deg rim (15.648,10.25) with a slightly LONGER
return (6.313u) - no benefit.

DEAD BAND (follow-up aims from the 0.528-inside return point):
  -45..-15: REACH (leg 30-31f)   +5: REACH (f110)
  +10..+35: WEDGE - worker presses the hatchery's south rim at
            (16.154,13.750) by f90 and never leaves (the exit from
            the 0.528-inside point can't route that far west while
            inside the footprint)
  +40/+45:  REACH (f110)
Law: a follow-up MOVE aimed 10-35deg west of the mineral->hatchery
line from the 0.528-inside return point is a hard fail. Keep A/B
switch aims on-line, east-of-line, or past +40deg.

## 2026-11-30 - TA second-approach angle sweep (owner go 23:23): dead band -20..+10deg (INCLUDES on-line); contact TRACKS the aim; fastest -25/-30 at 28f

New knobs --brsathru=D / --brsathruang=DEG / --brsathruframe=N mirror
the TB probe for W2 (TA depth 0.6, fired f60 after the f32 return leg
lands ~f55; W2 hold extends to f160 when probing).
Logs: test-runs/brsa_thruang*.log (11 runs, all raw=199).

TA IS NOT A MIRROR OF TB. Dead band (wedge on the hatchery south rim
at (16.962,13.750), park f77, never arrives):
  TA: -20..+10deg (the ON-LINE aim 0deg WEDGES; -15, +5, +10 too)
      clear at -25 and +15 outward
  TB: +10..+35deg (on-line 0deg CLEAR)   [earlier entry]
The bands differ because the TA/TB return points exit the hatchery
slab at different spots (TA rp=(16.728,13.759), TB rp=(16.341,14.277)).

TA CONTACT TRACKS THE AIM (unlike TB's pinned +22.5deg rim spot):
aim +15 -> contact +10.4deg rim; +30 -> +19.7; +45 -> +26.6;
-25 -> -20.3; -30 -> -23.6; -45 -> -32.1. All contacts sit on the
y=11.25 flat park line (TA's rim grind). So TA's harvest contact is
STEERABLE by the approach aim - the "aim off center so the next leg
is optimal" lever exists on TA, not TB.

LEG TIMES: 28-31f at all working angles (angle buys ~3f at most:
-25/-30 = 28f, +45 = 31f). Return-leg lengths from the shifted
contacts differ by ~0.1u - negligible. Champion TA second approach:
aim -25 or -30 (28f, clears the band with 5deg margin).

## 2026-12-01 - Flip champions wired as defaults + end-to-end confirmation

Owner approved wiring the sweep champions into the flip defaults:
- TA second approach default aim = -30deg (BlackrockSwTealTaThruDeg
  default changed 0 -> -30; rotation now applied in BOTH the default
  0.528-inside probe and the --brsathru branch; depth default stays
  0.528-inside = 0.222 from center).
- TB second approach stays on-line (TbThruDeg default 0 - champion).

End-to-end run (test-runs/brs_endtoend.log): --brswalk=BA --brsmove=7
--brst2=15 --brst2t=0.25 --brsflip --brstbthru=0.6 --brstbthruframe=80
--brsathru=0.6 --brsathruframe=60 (both probe holds extended to f160).
raw=199, atk=12.
  W1/TB: second approach settles f110 (30f leg) at (15.750,10.250)
         rTB=0.791 - on-line champion.
  W2/TA: second approach settles f88 (28f leg) at (17.256,11.250)
         rTA=0.792 - exactly the -30deg sweep contact (-23.6deg rim).
  T1 burst intact (0.176, TA face f17); T2 contact burst intact
  (0.176 off T3 at f15); T3 hug on schedule f6/f15.

Full champion cycle timing (first approach -> second contact):
  TA: face f17 -> return f32 -> rp f55 -> probe f60 -> contact f88.
  TB: park f40 -> return f46 -> rp f77 -> probe f80 -> contact f110.

## 2026-12-01 - Suicide moved to f200 ("bank 200") + banking telemetry

Owner spec 2026-12-01 07:52: "Change to suicide to bank 200."
- SuicideFrame 80 -> 200 (all 12 books hold to f200, then attack).
- W1/W2 probe holds unified to SuicideFrame (the f80/f160 split is
  gone - everything holds to f200).
- TELEMETRY76 ceiling 130 -> 200 (BabySharkMiningManager, telemetry-
  only) + new per-frame "[TELEMETRY76 fN] BANK minerals=M" line so
  banking is measured directly.

Verification run (test-runs/brs_bank200.log, speed-mining champion
--brstbstand=0 --brstbsmart=34, raw=199, atk=12):
  f35 gather order (walk-in from 1.15u) -> f83 return order ->
  f124 BANK +5 (55 total) -> f124 second gather leg starts
  (16.100,13.620). Second delivery lands ~f214, just past the f200
  window - one full banked cycle + second cycle in flight by f200.
  Cycle period confirmed ~90f (~4.0s).

## 2026-12-01 - launchSettings profile for the bank-200 champion (owner spec 08:07)

Added profile "Blackrock SW Teal bank 200 (step)":
  --seed=2 --blackrockswteal --brswalk=BA --brsmove=7 --brst2=15
  --brst2t=0.25 --brsflip --brstbstand=0 --brstbsmart=34
  --nocolavoid --stepwindow=450
The old "Blackrock SW Teal f80 (step)" profile is untouched (its f80
name is now stale - suicide is f200 for all books since 07:52).

## 2026-12-01 - Profile fix (owner report 08:11): T1 harvests; TB cycle-2 stall diagnosed + unstick pattern verified

Owner report: "T1 never harvests, T2 collects once then suicide
happens at 55 [minerals]." Findings and fixes:

T1 NEVER HARVESTED because W2's book had no TA gather row - the flip
legs are approach probes only. FIX: --brstasmart=N (W2 SMART gather on
TA replacing the flip legs) + --brstasmart2=N (cycle-2 re-issue).
Verified (brs_t1harvest.log): smart@18 fires f19 at 1.08u, walk-in,
delivers +5 at f103; TA's auto-loop does NOT stall (cycle-2 return
order f174, delivery ~f208).

T2 CYCLE-2 STALL (engine-side): after the f124 delivery the auto-loop
re-approaches TB from the north and parks at (15.688,10.368), 0.92u
out (0.17 short of rim contact), order 1183 stuck, NEVER gathers. A
re-issued SMART on the same target is a NO-OP (brs_t1harvest2.log,
smart2@165 had no effect). UNSTICK PATTERN (brs_unstick.log,
--brssuicide=280 verification): MOVE-thru to the rim
(--brstbthru=0.75 --brstbthruframe=165, fires f166, pushes to
dTB=0.85) THEN re-SMART (--brstbsmart2=175, fires f176) -> gather
restarts, return order f221, BANK +5 at f262. TA does not need the
push - the stall is TB-specific (north approach).

New knob --brssuicide=N (default 200 contract kept) + TELEMETRY76
ceiling 200 -> 300 for long-window verification.

Bank timeline (unstick run): f103 (T1), f124 (T2), f208 (T1 cycle 2),
f262 (T2 cycle 2, unstuck) -> 70 minerals by f262.

TIMING LAW under the f200 contract: the 46f gather means any cycle-2
gather starting after ~f113 cannot deliver by f200; cycle-1
deliveries are f103/f124, so f200 caps at 2 visible banks (T1 cycle 2
lands f208, T2 f262). Banking more by f200 requires faster cycles,
not more rows.

Profile "Blackrock SW Teal bank 200 (step)" updated with the full
working pattern: --brstasmart=18 --brstbthru=0.75 --brstbthruframe=165
--brstbsmart2=175 added.

## 2026-12-01 - Suicide contract f762 (owner spec 12:35) + full-window banking picture

Owner spec: "fix the suicide to frame 762, about 30 game seconds."
Settings.BlackrockSwTealSuicideFrame default 200 -> 762; TELEMETRY76
ceiling 300 -> 800 to cover it. Verified (test-runs/brs_bank762.log,
full profile args, raw=199): attack order (23) fires f763.

13 BANKS by f749 (50 -> 115 minerals):
  T1 (W2, TA): f103, 208, 313, 418, 523, 628, 733 - period 105f,
    auto-loop, never stalls, return leg fires from 0.86u contact.
  T2 (W1, TB): f124, 262, 382, 504, 626, 749 - period ~121f after
    the one-time unstick pair (thru@165 + smart2@175).

NEW OBSERVATION - the TB "stall" may be a SLOW TRIGGER, not a hard
stall: cycles 3+ self-complete from the SAME 0.92u park with no push
(gather order f262 -> return order f339 = 77f vs 45f for the pushed
cycle 2). The 0.92u gather eventually fires, ~30f slower. Open
question for a control run: does cycle 2 complete WITHOUT the
thru/smart2 pair, just later? If yes, the pair buys ~30f once and the
engine handles the rest.

## 2026-12-01 - T1 flip Move + smart return (owner spec 12:45 "T1 Flips on frame 67 and is not being given a Move command")

New knobs: --brstasmartflip=N (MOVE to the 0.528-inside-hatchery TA
return point at the flip frame) and --brstasmartreturn=N (ReturnRow =
return-cargo on the townhall, Queue=false so it interrupts).
ReturnRow helper mirrors MagannathaSeFlip68Build.ReturnRow.

Measured (brs_t1flipmove.log, flip Move only): the Move row fires f67
but the engine QUEUES it behind the natural return order
([1184,16] f68-74); it takes control f76, arrives the return point
f98-100 (22f leg), settles f108 - and NEVER delivers (plain MOVE does
not deposit cargo; worker sat idle with cargo until suicide).

With --brstasmartreturn=100 (brs_t1smartreturn.log): delivery at f101
(2f faster than the natural f103), then the engine auto-loops cleanly.
T1 banks: f101, 208, 315, 422, 529, 636, 743 = period 107f (vs 105f
pure auto-loop) - the commanded flip as timed is a WASH on period,
-2f on first delivery only.

SKIP-LAW CONSTRAINT: the Return row cannot fire before the flip Move
completes (arrival tol 0.25, ~f97 from f67) - "smart return BEFORE
deceleration" (decel starts ~f94) needs the Move row to complete
earlier (wider arrival tolerance is the missing lever).

Profile updated: --brstasmartflip=67 --brstasmartreturn=100 added.
13 banks / 115 minerals by f749 (T1 first bank 2f earlier).

## 2026-12-01 - Distance-triggered Smart Return, both miners (owner spec 13:02)

Owner law: smart return must trigger off DISTANCE to the hatchery, not
an exact frame (frames unknowable past initial sets; T3's return shifts
frames). Flip Move goes 0.528 past the hatchery footprint so the worker
never decelerates; smart return fires on the last frame before arrival.

Mechanism (already native): a Return row with Point=Return,
PositionTolerance=D, RelativeFrame=-1 fires the instant the worker comes
within D of the resolved return point. New helper DistanceReturnRow +
knob --brsretdist=D (both miners); --brstasmartreturn (frame-based)
superseded.

T1 sweep (flip Move@67 fixed): D=0.3/0.6/1.0 -> Return fires f97/95/93,
bank f99. D=1.5/2.0 -> bank f103 (fires too early, worker re-paths and
decelerates). Champion D=1.0 (robust middle; 0.3 and 0.6 tie). Frame-
based Return@100 gave f101, natural auto-loop f103 -> distance trigger
wins by 4f vs auto.

T2 commanded cycle (brs_t2flipret.log): smart@34 -> flip Move@83 ->
distance Return D=1.0 fires f115 -> bank f121 (natural was f124).
Cycles 2+ self-complete with NO unstick pair: banks f241, 363, 486,
609, 731 (~121f period). THE THRU@165/SMART2@175 HACK IS UNNECESSARY
once flip Move + distance Return are commanded - dropped from profile.

Move-thru chain (brs_t2chain.log, --brstbchain): queued
[return-cargo, move-thru, gather] chain verified mechanically -
deposit f121 -> 33f move-thru leg -> rim contact (15.75,10.25, dTB
0.79) -> queued gather engages -> fast 46f gather -> bank f242. Net
WASH vs auto (f241): the engine's auto re-gather after a commanded
return is already efficient. Chain exists but NOT in the profile.

Profile verify (brs_profile_verify.log, raw=199): 13 banks,
50 -> 115 minerals by f749. T1: f99,206,311,416,521,626,731 (~105f);
T2: f121,241,363,486,609,731-732 (~121f).

Current profile ("Blackrock SW Teal bank 200 (step)"):
--seed=2 --blackrockswteal --brswalk=BA --brsmove=7 --brst2=15
--brst2t=0.25 --brsflip --brstbstand=0 --brstbsmart=34
--brstbsmartflip=83 --brsretdist=1.0 --brstasmart=18
--brstasmartflip=67 --nocolavoid --stepwindow=450

Open: T3 rejoining the cycle will shift return frames - distance
triggers are the answer (no frame edits needed). Possible separate D
sweep for T2. Book-looping (Jump/LoadInstructionSet) would let cycles
2+ be commanded too.

## 2026-12-01 - Gather-leg chains on BOTH miners (owner spec 13:24 "now we work on the gather leg ... a move thru to the mineral and a Smart Harvest")

New: --brstachain / --brstachaindepth=D (TA mirror of the TB chain) and
--brstbchaindepth=D (TB depth override, previously fixed 0.6). Both
chains: QUEUED move-thru + queued SMART gather behind the distance
Return - on deposit the move-thru leg fires and the gather engages at
the rim. TA chain point angle rides --brstathruang (default -30; the
on-line aim wedges in the measured -20..+10 dead band).

Verified queued mechanics (brs_bothchain.log): T1 f93 Return fires ->
[1184,16,1183] -> deposit f99 -> move-thru -> gather engaged f125 at
(17.256,11.25); T2 f115 -> deposit f121 -> gather f154 at (15.75,10.25).

TA chain depth sweep (TB fixed 0.6), T1 cycle-2 bank vs auto f206:
- 0.222: BROKEN - the deep point sits inside the footprint; worker
  grinds into the mineral, second bank f265 (+59f). The "mine the
  backside" failure mode, measured.
- 0.45: f209 (+3). 0.6: f209 (+3, then 105f period).
- 0.75 (rim, at -30 deg): f206 = AUTO PARITY, then 107/105f period.
  CHAMPION. The -30 deg rotation is what makes rim depth reachable.

TB chain depth: 0.6 costs +1f constant (f242 vs 241). 0.75 on-line
BREAKS it - the MOVE target sits inside the collision boundary, never
completes, +23f stall (second bank f265). TB stays 0.6. ASYMMETRY LAW:
rim-depth chain points are only reachable off-line.

Profile (both chains now in): T1 99,206,313,418,523,628,733; T2 121,
242,364,486,609,732 - 13 banks / 115 minerals by f733 (auto baseline:
115 by f731). Cost vs auto in this 2-worker harness: T1 +2f/cycle from
cycle 3, T2 +1f constant. In a real 12-worker game the engine's auto
re-gather is NOT guaranteed to send the worker back to its assigned
mineral - the commanded chain is the determinism lever.

Defaults updated: BlackrockSwTealTaThruChainDepth 0.6 -> 0.75.
SCOPE NOTE: the chain rows are one-shot (book is consumed) - cycles 2+
still auto-loop. Commanding every cycle needs the book to loop
(Jump/LoadInstructionSet) - owner's call.

## 2026-12-01 - Queued facing commands at the flip/return (owner spec 13:48) - MEASURED NET LOSS

Built per spec: hf Wait (RequireHarvestFrames=43, --brsfacehf) passes ->
QUEUE face move behind the gather (origin = mineral dat HarvestPoint +
--brsfacedist u at --brstbface/--brstaface degrees; TB East=0, TA
West=180) -> flip move QUEUED behind the face (no frame gate). Return
side: face queued between the distance Return and the chain move-thru.

MEASUREMENTS (brs_face1.log @0.5u, brs_face2.log @1.0u):
- 0.5u: face targets sit inside the mineral stand circle - T2's east
  face GROUND on TB's rim 211f (face move never completed; second bank
  f330). 11 banks / 105.
- 1.0u: T1 first bank f104 (+5 vs 99), period 105; T2 first bank f149
  (+28 vs 121) - 12 banks / 110. NET LOSS both workers.

MECHANICS LEARNED (the real yield of this probe):
1. PICKUP STALL FREEZES FACING: at the flip the engine injects its own
   return-cargo (1184) AHEAD of our queued rows; for ~7f (f83-90 T2,
   f67-74 T1) the worker is stationary AND its facing is frozen - no
   queued command can turn it during the pickup animation. Untouchable.
2. TURN RATE ~50 deg/frame: the full 148-159 deg flip turn costs only
   ~3f once the move takes control. Max theoretical facing win ~1-1.5f.
3. ROTATION IS CONSERVED: East (0 deg) lies exactly ON T2's natural
   293.6->81.3 deg CCW path; West (180 deg) lies ON T1's 258.2->99.1 CW
   path. Pre-facing only SPLITS the same total rotation - it cannot
   shorten it. The only possible win would be turning during otherwise-
   idle time, and (1) forbids that.
4. DAT HarvestPoint != corridor mining spot: TB's dat HarvestPoint is
   ~1.6u from where our corridor worker actually mines (15.65,10.30) -
   face aims computed off dat points detour the worker (the 33f face
   leg). Any future facing work must aim off the LIVE flip position.

Knobs exist but are OFF and NOT in the profile: --brstbface=DEG,
--brstaface=DEG, --brsfacehf=N (43), --brsfacedist=U (1.0).
Untested residual: interrupt-style face (non-queued at hf44/45, burning
the gather's last frames as turn time) is the only variant with a
theoretical win - risks losing the pickup; owner's call.

## 2026-12-01 - Facing probe DEFERRED (owner 14:21)

"We will skip it until we need to do a TB/TA Switch and it wants to
turn the long way around." The interrupt-style face (hf44/45) is NOT
run. The queued-face knobs (--brstbface/--brstaface/--brsfacehf/
--brsfacedist) stay in the harness, OFF. Activation condition for
future facing work: a TB/TA mineral SWITCH whose flip geometry puts
the return direction the LONG way around (target not on the short
rotation path - e.g. >180 deg away from the mining facing).

## 2026-12-01 - No-deceleration move legs (owner law 14:23 "every leg that has a move by the worker must be a move that defeats deceleration")

--brsnodecel: the corridor move and both chain move-thrus keep their
PROVEN targets but never arrive - each following gather is a new
DistanceGatherRow: literal gate = MINERAL CENTER, D = the leg's natural
gate distance (corridor-point distance 0.80 / chain depths 0.75 TA,
0.6 TB) + --brsgatetol margin (default 0.4). The SMART interrupts
mid-flight (Queue=false) and the engine takes ONE continuous decel into
the mining spot. Literal points win gate resolution (executor law), and
a literal-gated Gather still issues SMART on the TargetId mineral unit.

FAILED FIRST DESIGN (brs_nodecel1.log): aiming the moves THROUGH the
destinations - the through-line (midpoint->TB extended) did not pass
the corridor gate point (missed by 1.43u; the worker approaches from
the northeast, not on that line), the gather never fired, the move
completed, the orderless worker self-healed the gather 17f late, and
the frame-gated f83 flip move then killed the gather BEFORE the pickup
(empty worker -> return fizzled, chain cascaded). T2 first bank f249.
LESSON: gate on mineral-center DISTANCE, not on path points - circles
fire on any approach line. SECOND LESSON: frame-gated flip moves break
when the gather engagement shifts - another vote for hf-gated flips.

VERIFIED (brs_nodecel2.log + brs_profile_nodecel_verify.log):
- T2 gather leg: deposit f120 -> gather engaged f148 = 28f (old chain
  33f, and no stand-point stop). Corridor gather fires mid-flight off
  the D=1.2 circle; flip still f83 (gather 47f).
- T1 gather leg: deposit f99 -> gather f122 = 23f (old chain 26f).
- Banks: T1 99,203,308,413,518,623,727 (period ~105); T2 120,235,359,
  482,604,727. 13 banks / 115 minerals by f727-728 - BEATS the queued
  chain (f733) AND the auto baseline (f731) on total, and beats auto
  per-cycle from cycle 2 on (T1 203 vs 206, T2 235 vs 241).
- --brsnodecel added to the profile. Old queued-gather chain path
  preserved when the flag is off.

Open: margin sweep (--brsgatetol 0.0-0.6) may shave more; cycles 2+
still auto-loop (book consumed); T3 not yet back in.

2026-12-01 15:00-16:20 — STEADY-CYCLE LOOP (owner report "T1 has flip and
is not being given a move command, T2 flips a few frames later and also
is not being given a move command"): the one-shot book was consumed
after cycle 1, so cycles 2+ ran the engine auto-loop with NO flip move.

--brsloop (new, IN THE PROFILE): the flip/return/chain tail is replaced
by a Jump-looped steady cycle per miner —
  hf-Wait(43) -> queued flip Move to the 0.528-inside-hatchery point
  -> DistanceReturnRow(D=1.0) -> queued chain move-thru
  -> DistanceGatherRow(center, chainDepth+0.4) -> Jump(loop start).
No absolute frames anywhere in the loop. The hf Wait rides
RequireHarvestFrames=43 (46f cycle, so flip-3): HarvestFrameTracker
clears the active harvester AT the 1183->1184 flip
(DetachFromMineral flippedToReturn), so GetActiveHarvestFrames reads 0
through the return+approach legs and the Wait can never pass early on
a stale count. Movement also zeroes a worker's count every frame
(tracker law). Jump mechanics: Command=Jump + rf<0 + TargetAbilityId<0
= unconditional; executor sets CurInstrIdx=JumpToInstructionIndex and
resets InstructionStartFrame. Miners in loop mode drop the
FrameWait/Attack suicide tail (book never ends); W3 + the park squad
still kill the hatchery at f762 and end the game.

VERIFIED (brs_loop1.log + brs_loop_verify.log, bit-identical banks):
- Cycle-2 T1 flip f169: [1183,16] at f166 (hf43 queue) -> flip f169
  [1184,16] -> move takes control f177 after the ~7f pickup stall ->
  distance return f194 -> deposit f201 -> chain move -> gather SMART
  f223 at D~0.99 (gate 1.15) -> mining f224. Gather leg 23f, EXACTLY
  the champion's cycle-1 leg.
- T2 same shape: deposit f231 -> SMART f259 (gate 1.0) -> 28f leg.
- Banks: T1 99,201,302,403,506,607,710 (period ~102, was ~105 drift);
  T2 120,231,342,453,564,675,786 (period exactly 111, was 115-123
  drift). 14 bank events / bank 120 at f786 (the hatchery dies ~f786
  with only 10 attackers instead of 12 - the miners no longer attack).
- Every flip in the run carries the queued [1183,16] -> flip ->
  [1184,16] -> move pattern; zero instruction failures.

Profile: --brsloop added to "Blackrock SW Teal bank 200 (step)".

Open: margin sweep (--brsgatetol) still untested; T3 not back in;
the loop flip move is hf-gated off the SAME mineral the worker mines -
cross-mineral A/B switches would need the gate re-aimed.

2026-12-01 16:58-17:40 — T3 JOINS T1 ON TA (owner spec "Bring in T3"):
--brst3 (IN THE PROFILE) + --brst3move=N (default 17, "f17 it can be
moved without effecting either Burst"). W3 book: f0 hug (both bursts
ride it — unchanged), f17 MOVE onto TA center (grind-parks on the rim,
NO gather order — a parked move, not an 1183 waiter), hf-Wait(43) =
"just before T1 Flips", distance-gated SMART (parked inside the 1.15
gate, send-ready at hf>=32), ~3f waiter, engages at T1's flip, then
T1's exact steady loop on TA (hf43 Wait -> queued flip move -> distance
Return D=1.0 -> queued chain 0.75u@-30deg -> gated gather -> Jump).
W3 gets RewriteTargets {TA} (Return-point resolution contract).

VERIFIED (brs_t3_1.log + brs_t3_verify.log, bit-identical):
- Flips  T1: 67,184,286,388,513,623,725  T3: 113,236,341,445,549,695
- Banks  T1: 99,215,318,419,547,655,756  T3: 138,270,373,478,581,737
- Return legs (flip->bank): T1 31-34f (34 when a partner flip move
  crosses), T3 32-34f (first was 25f — empty hatchery).
- Gather legs (bank->arrive): both 22-26f steady (same as solo).
- WAITS (owner's question): T3 entry wait 3f BY DESIGN (hf43->flip);
  later waits: T3 21f (cycle 2), T1 25f (cycle 5), T3 42f (cycle 6).
  Steady cycles wait ~2f (estimation jitter) — the phase settles with
  the approacher landing at partner hf~44, just before the flip.
- 19 deposits / bank 145 by f756 vs 13 deposits / bank 115 solo-loop
  in the same window (+46% with the third worker on TA).
- T2 (TB, solo): period still 111f; ONE +4f return at cycle 3 (41f vs
  37f) when T3's flip move crossed T2's return path at the hatchery —
  the two return points are 0.5u apart; MOVE-vs-MOVE collision, the
  owner's predicted collision case. No other T2 cost.

THE 15-FRAME WAITER LAW (now measured, was executor-comment lore): an
1183 waiter standing past ~15 frames gets re-pathed by the game to
ANOTHER mineral — T3's cycle-6 wait hit 42f and at f621 (~14f into
the wait) it mineral-walked WEST off TA to BB (12.349,11.463), sat
there ~50f, came back after T1's flip, engaged 49f late. Flip-to-flip
146f. The gather-send gate (free-or-hf32) bounds waits to ~14f ONLY
when the row is current before arrival; a queued flip move + loop
re-entry can still strand a waiter past the window.

PHASE MATH (TA round): travel flip->arrive ~55f vs harvest 46f — the
approacher lands ~9f after the partner's flip in clean cycles (small
mineral idle), but drift accumulates and every few cycles an arrival
lands mid-harvest -> a 20-40f wait cycle. The waits are the tax; the
mineral idle gaps are the other tax.

2026-12-01 18:09-19:01 — hf-trigger experiment + THE HUG LAW (owner spec
19:01: "T3 can not be mineral Walking on frame 172, it needs to Hug the
mineral for T1 to Burst off. This should be in the worker knowledge").

THE HUG LAW: bursts ride a COLLISIONABLE body. A mineral-walking or
harvest-state (1183/1184) worker is collision-free — a burst move passes
THROUGH it and no burst happens. The pin/burst partner must be a parked
MOVE grind (hug), stationary BEFORE the flip, and may only receive its
gather after the burst clears. Same law as the f0 hatchery hug enabling
T1's f7 burst.

THE f169 WANDER, mechanism measured (brs_t3_hfwalk2 f167-195): T3
arrived as an 1183 waiter 5f before T1's flip carrying the queued flip
move ([1183,16]). At the flip (f172) the waiter acquire FAILED — the
flipper's body still occupies the harvest slot through the ~7f pickup
stall — and the engine re-pathed T3 WEST off TA (slid to
(15.344,11.069) by f195), re-engaging ~22f late. RULE: an 1183 waiter
present at the flip fails its acquire while the flipper's body is in
the stall; arrivals must land after the body clears (post-flip arrivals
engaged in ~2f all session) or not be in 1183 at all (hug instead).

hf-gated gather trigger (owner spec 18:09 "T3 is flipping so T1 needs
to mineral Walk to TA around f111"): loop gather rows carry
RequireHarvestFrames=--brsgatherhf (default 43); the executor fires the
SMART when the PARTNER's active-harvest count reaches it, BLOCKED while
the worker is carrying or 1184 is still the head order (the
brs_t3_hfwalk f271 tangle: fired mid-deposit -> [1183,16,16] -> bounce
-> phantom 1184 with no cargo, +50f). With the block (brs_t3_hfwalk2):
T1's targeted cycle-2 gather leg 37f -> 12f (mineral walk at f110,
arrive f111 exactly as called) BUT pre-flip arrivals pay the acquire
failure above; total deposits 18 vs 19 (wash). The trigger stays in the
loop rows (the pool test's f172 timing rides it); the T1/T3 alternation
design is superseded by the pin (owner 18:49).

2026-12-01 19:20-20:10 — SPAWNING POOL TELEMETRY (owner spec 18:49,
hug correction 19:01). Harness: --brspool + knobs --brspoolclear=U
(default 1.0) and --brst3gatherdelay=N (default 13). NOT in any
profile. Geometry for SW spawn (from mapData.SpawningPoolPlacements,
loud fail if absent — no fallback): pool P=(21.551,12.310);
u_HP = unit(P-H); G = hatchery slab exit along u_HP = (19.250,14.219)
(half=2.75, s=min(half/|u_axis|), NO 0.528 offset — mirror of
HatcheryReturnPoint); B = G + poolclear*u (burst move-thru target);
thru = P + 0.528*unit(P-G). T1 (W2) book: walk BA f0 -> move TA f7 ->
SMART@18 -> cycle 1 = normal loop legs -> cycle 2 = pool run: hf-Wait
43, queued burst move to B at flip, DistanceReturnRowAt literal gate G
D=1.0 (literal X/Y wins gate resolution; action still targets the
townhall), queued thru move, snap move to P tol=0.25 Queue=false, book
ends (T1 holds; ReportBookExhaustedOnce only logs). T3 (W3) pin book:
f0 hug -> f17 move onto TA center -> hf-Wait(43) -> entry gather
tol=0 rf=5 -> own hf-Wait(43) -> queued flip move -> distance return
-> queued hug move to TA center (grind-park) -> free-only
HarvestReleaseGate Wait on TA -> delayed gather tol=0 rf=13 -> solo
loop.

ROW-RELATIVE RELATIVEFRAME LAW: executor relativeFrame =
GetRelativeFrame(_currentFrame) - InstructionStartFrame, and
InstructionStartFrame RESETS on every row advance — a command row's
RelativeFrame counts from when its row became head. Powers the delayed
gather (rf=13 fires 13f after the gate row passes).

THE f63 CASCADE LESSON (brs_pool1 bug, fixed pool2/pool3): an hf-Wait
reads the mineral's ACTIVE harvester count. The pin's position-gated
entry gather (tol=1.15) fired at T1's hf43 (f63); T3's own hf-Wait
then evaluated the SAME frame while T1 was still the active harvester
and passed on T1's 43 — cascading the flip/return/hug rows 50f early.
The lost-tread self-heal (Return/Gather row with rf<0, tol>0 and
worker CurrentAbilityId<0 fires immediately) then burned T3's distance
Return on a no-cargo worker whose grind move had already dropped; T3
carried cargo 61f, no pin at f172. FIX PATTERN: entry gather at
flip+2 (tol=0, rf=5 off the hf43 wait) so the worker IS the active
harvester before its own flip wait evaluates — also dodges the
waiter-at-flip acquire failure (arrivals post-flip engage in ~2f).

BURST VERIFIED (brs_pool3): pinned flip (T3 parked MOVE grind on TA)
= INSTANT full cruise 0.176 u/f on the first frame out of the ~8f
pickup stall; unpinned cycle 1 accelerated from 0.009 over 17f. The
burst kick eliminates the entire acceleration phase. T3's parked body
physically slid west f180-182 from T1's burst contact — proof the pin
body is what the burst rides.

GRIND-MOVE LIFETIME: ~24-28f observed twice (T3's f17 move dropped
f41; pin hug f147 -> dropped f175). Harmless: the parked body stays
collisionable with no orders.

POOL-RUN COSTS measured (owner decides knobs): (1) the burst move's
own deceleration into B began f194, ~6f BEFORE the D=1.0 return gate
fired (f200 at 0.86u from G) — gate fired mid-decel; sweep
--brspoolclear / return distance so the return fires at cruise.
(2) The return fired OUTSIDE the footprint (G on the rim, no
0.528-inside offset) -> engine deposit decel crawl 15f (f200-215) vs
6f in the mining loop (gate 0.528 inside). Same law likely applies to
the pool-side snap.

POOL NUMBERS (brs_pool3, seed 2): T1 flip f172 (owner's exact call)
-> burst move f180 -> return fired f200 next to the hatchery ->
deposit f215 at (18.492,14.456) east side -> thru move from standstill
-> snap -> parked at exactly P (21.550,12.310) f246, held to game end.
flip->deposit 43f, deposit->pool 31f (owner estimated ~50f — beat it),
flip->pool 74f. T2 on TB untouched (deposits 120,231,342,453,563,673,
787, period 110-111f). T3: hug parked from f170, gate passed exactly
f172, delayed re-gather f185, then solo-looped TA (flips 232,335,438,
540,641,743, period ~102-104f). Bank 130 at f787 (pool run costs vs
partner run: T1 stops mining at f172 + TA idle f172-185 — by design).
STALE-DLL TRAP: brs_pool2 ran the pre-fix dll because a no-op
incremental build kept the old binary — after building, check the dll
mtime is fresh before trusting a run.

2026-12-01 20:14-20:35 — POOL LINE CORRECTED (owner 20:14 + diagram:
"you are not sending the worker haflway so that it needs to tur around
and then travel to the hatchery"). The burst target must never be a
halfway point toward the pool — that made T1 decelerate mid-line and
turn around back to the hatchery. New geometry: C = the hatchery box
corner between the pool side and the TA side, pushed --brspoolclear
units outward on the pool side (the "next to the Hatchery" return
gate); B = the TA->C line extended 1.5u past the hatchery's far rim —
unreachable by design so the move NEVER decelerates; the distance
return interrupts it mid-flight (executor distance-row interrupt law
makes a far target safe). HatcheryExitPoint helper removed (superseded
same-session geometry). Verified brs_pool4: burst f180; return fired
f198 AT CRUISE 0.175 u/f, 0.915u from C (pool3: f200, 6f into the decel
into the halfway B); the turn into the hatchery held full speed
(f198->f199 0.176 u/f); deposit f208 on the SE rim (pool3: f215);
thru from the deposit; snap f237; parked at exactly P f240 (pool3:
f246). flip->pool 68f (was 74f), deposit->pool 32f. No drag on the
graze — the actual burst line crossed the rim height ~0.14u east of
the corner at cruise (the kick starts the worker off the TA->C line
and it converges). T3 pin/gate f172/re-gather f185/solo loop and T2's
111f period all unchanged; bank 130 f788. RESIDUAL: the deposit leg is
10f vs the mining loop's 6f — the gate sits outside the footprint so
the engine decel-crawls the last ~1u; levers are a --brsretdist sweep
or an inside-the-rim gate (owner decision). COSMETIC: the command-trace
Label= prints W1 as T3 and W3 as T2 (books are the correct seats; the
screen canon table is a different code path, unaffected).

2026-12-02 02:47-03:55 — POOL LINE THRU THE CIRCLE POINT + NEXT-FRAME
DEPOSIT (owner spec 02:47 with diagram: line aims "Thru the point that
touches that circle that is the shortest distance to the Spawning pool";
T1 mines at the yellow point ON its burst line; T3 pins at the orange
point on the line; "The smart on the Hatchery takes 8 to 10 frames to
return cargo, and this should happen the very next frame").

THE DEPOSIT-CIRCLE LAW (measured brs_pool4/5/6, three runs identical):
the engine deposits at 2.76-2.77u from the hatchery CENTER, at the
circle point on the WORKER'S OWN RADIAL at the moment the Smart Return
fires — not where the worker touches the footprint box, and not toward
the move target. So the deposit leg length = (fire-point distance to
center) - 2.76, and a next-frame deposit requires firing ~0.2u outside
the circle with the worker ON the radial line it will dock on.

THE CORNER-BOW LAW (brs_pool7): a move target past the hatchery's SE
corner makes the engine BOW the path around the corner — the steep
TA->G_circle line (69deg) bowed 0.45u east of G and a 0.25u gate at G
never fired (self-heal fired the return at the far target B, +30f).
A literal gate AT a point on a corner-clipping line is fragile; gate on
DISTANCE TO THE HATCHERY CENTER instead.

FINAL GEOMETRY (brs_pool8, verified): G = H + 2.75*unit(P-H) (the
deposit-circle point closest to the pool); the burst move-thru aims
thru G to B = G + 4.0*ld (far enough that decel into B never starts
before the gate); the return gate = literal hatchery CENTER, D =
2.75 + --brspoolretd (default 0.25 -> fires at 3.00 from center, ~1.4f
before the dock at cruise). T1's cycle-1 chain move-thru aims 0.528
PAST the rim on the TA->G line (thru depth 0.75+0.528) so the approach
swings NE of TA and the engine's rim contact lands at the yellow point
— the hf trigger is DISABLED on this gather (-1): it fired during the
N-face approach (brs_pool5 f112) and the engine harvested at the N
face, 0.4u off the line. The swing gather gate = thru depth + 0.1.
T3's pin hug = the orange point TA + 0.35*ld (interior grind -> body
parks on the rim ON the line, SW of T1 -> kick launches along the line).

VERIFIED brs_pool8: T1 mines at (17.289,11.367) = on the line; burst
kick f188 (T3's body slid W from the contact), cruise 0.176 by f194;
return fired f210 at 2.993 from center AT CRUISE; DEPOSIT f212 = 2
FRAMES after the smart, at (19.05,15.06) — the E rim proper ("east
side"); thru from the dock; snap f241; parked at exactly P
(21.550,12.310) f246. flip(pickup f~179) -> deposit 33f, flip->pool
67f (pool4's shape was 64f — the 8f deposit saving is eaten by the
~4-6f longer stall and the steeper line; see the pin-timing note).
T2 untouched (120,231,342,453). T3 solo-loops TA from f236.
RESIDUAL (owner decision): the pickup stall ran ~16f (manifest f170 ->
kick f188) vs pool4's 8f — correlates with T3 parking f174, AFTER the
manifest; in pool4 the pin was parked 2f BEFORE the manifest and the
pickup completed in 4f. Lever: delay T1's cycle-2 swing gather ~6f
(frame floor) so the manifest lands after the pin parks, or shift T3's
pin earlier. --brspoolclear is currently UNAPPLIED (the line is fixed
thru G per spec; it was the 20:14 corner-geometry knob).

2026-12-02 04:36-05:35 — T3 AS POOL BUILDER (roles swapped), PIN-1183 LAW (brs_pool9/10)

OWNER SPEC (04:36): "Save that Profile with 'Pool 244' in the name. And
lets test mining another set with T3 as the Pool Builder. T1 will pin
and burst so the pair collects one more time and we get the next
available Pool timing." Profile renamed to "Blackrock SW Teal Pool 244
(step)" (args unchanged); new profile "Blackrock SW Teal Pool T3
builder (step)" = same args with --brspool3 instead of --brspool.

--brspool3 (+ --brst3pooldelay=N default 40, --brspool3pingather=N
default 28): same pool geometry (G/B/orange/thru all unchanged). T3's
book: hug, f17 onto TA, entry gather at T1's flip+2, ONE steady cycle,
then the SWING chain (move-thru 0.528 past the rim on the TA->G line,
hf trigger -1) so T3 mines set 2 at the YELLOW point, then the pool8
W2 pool legs verbatim (hf43 Wait -> queued burst move to B ->
deposit-circle return 2.75+--brspoolretd -> queued thru -> snap; book
ends at the pool). T1's book: ONE loop-champion cycle (the -30 chain;
T3 gets the burst-line contact this time), then the pin: distance
return, hug move QUEUED behind the return-cargo to the orange point,
release on an hf43 WAIT (NOT the free-only gate — that gate can pass
in the TA-free window between T1's flip and T3's set-2 engage; the hf
wait can only ever read T3's set-2 count), delayed re-gather, solo
loop.

NEW LAW — the pin must not be harvest-state at the manifest
(brs_pool9 NEGATIVE RESULT): T1's re-gather fired f231 = 4f BEFORE
T3's burst manifest (f235) and turned T1's body 1183 -> collision-free
-> the burst move passed THROUGH the pin: no kick, T3 ran a normal 17f
accel ramp (0.064 -> 0.176 over f236-254), parked f298. Compare
brs_pool8's kick window: the pin (T3) was orders=[] (grind dropped
f178, idle COLLISIONABLE body) at the manifest and re-gathered only at
kick+6 (f194). Rule: the pin body must be a MOVE grind or idle at the
burst manifest; never 1183/1184. Fix: the pin re-gather delay is now
--brspool3pingather (default 28; the hf43 wait passes ~9f BEFORE the
flip — hf43 != flip-3 in wall frames, the pickup animation stretches
it — so 28 ~= flip+19, after the kick window).

VERIFIED brs_pool10: T3 mines set 2 at (17.284,11.368) = the yellow
point (pool8's T1 spot to 3 decimals); T1's pin parks (17.125,11.250)
f229 (6f before the manifest — pool4-style timing); T3 flip f227,
pickup stall f228-235 (8f); KICK f236 — first step 0.322u, INSTANT
cruise 0.176 (pool9's unburst ramp took 17f); T1's body slid W
17.125->16.837 from the contact (the pool8 pin slide, roles swapped);
burst leg 22f at cruise; deposit-circle return fired f258 at 2.99 from
center; BANK f260 = 2 FRAMES after the smart (E rim dock (19.05,15.06)
— the next-frame deposit holds for the swapped roles); thru from the
dock; snap f289; PARKED AT EXACTLY P (21.550,12.310) f292 — the next
available pool timing after Pool 244's f246. flip->pool 65f (pool8's
shape 66f). The pair collects one more time: deposits f99 (T1), f120
(T2), f147 (T3), f204 (T1 set 2), f231 (T2), f260 (T3 set 2, banked on
the way to the pool) — 4 pair deposits by f260 vs Pool 244's 3 by
f212. T1 re-gathered f246 (kick+10), solo-loops TA (flip moves f290,
f391 — ~101f period). T2 untouched (120,231,342,453).

NOTE — the --brst3pooldelay anchor: the swing move fired at f152 in
both runs = the flip-move row's fire frame (f112) + 40, NOT the
distance-return's fire frame (f140) + 40 — the row-relative clock for
a move after a QUEUED row starts when that queued row fires (f112),
not when the return row between them fires. Effective: swing fires
~4f after the deposit regardless; T3 engaged ~f175, flip f227. The
knob still works (bigger values fire later) but anchors ~28f earlier
than its Settings comment implies.

2026-12-02 10:57 — POOL 340 (brs_pool11, --brspool340): the pool
ladder's third rung — T1 builds at its THIRD flip, T3 pins. 5 pair
sets (T1 x3 + T3 x2). Profile "Blackrock SW Teal Pool 340 (step)".
Design: T3 pins WITH CARGO at its set-2 flip (a deposit-first pin
parks ~f278-288, AFTER T1's third manifest — no burst); pin move
queued behind the set-2 gather, manifests at the flip, carries cargo
to the pin (~15f), banks only after the kick. T3's release chain:
hf43 wait (set 2) -> pin move -> free-only HarvestReleaseGate (passes
at T3's OWN flip when the tracker clears — cannot false-release while
T3 itself is the active harvester) -> hf43 wait (arms post-flip, only
ever reads T1's set-3 count) -> ReturnRow rf=
--brspool340pinret (default 25 ~= kick+7) -> re-gather SMART on TA
WITH cargo (deposit-then-gather semantics) -> solo loop. T1's book:
standard opener, cycle 1 loop-champion legs, cycle 2 swing chain
(gather hf=-1 so set 3 lands on the line), cycle 3 = pool8 pool-run
legs verbatim (queued burst move behind the hf43 wait -> deposit-
circle return at 2.75+brspoolretd from hatchery center -> queued thru
-> snap P tol 0.25).

VERIFIED brs_pool11: T1 engaged set 3 f227 on the line at the yellow
(17.279,11.351); T3 parked WITH CARGO at the pin (17.125,11.250) well
before the manifest; flip#3 manifest / KICK f288 — T1 first step
0.136u, cruise 0.175 by f290 (2 ramp frames); T3's body shoved W
17.125->16.754 (0.371u, f288-291) then stopped — the pin took the
contact and T1 burst NE clean. Burst leg f288-311; deposit-circle
return fired f311, facing flip f312, BANK f313 (2f after the smart —
the deposit-circle law holds for the 3rd rung). Thru from the dock,
snap f342, PARKED AT EXACTLY P (21.550,12.310) f344 — the next
available pool timing after Pool 292's f292 (label "340" ~ f344
measured). Kick->pool 56f (pool10's shape 56f). Deposits: f99 (T1),
f120 (T2), f147 (T3), f204 (T1 set 2), f231 (T2), f313 (T1 set 3,
banked at the pool dock), f330 (T3's pin cargo banked after release
f300 = kick+12), f346 (T2). T3 re-gathered TA f330+ and solo-loops.
T2 essentially untouched (120,231,346,462 — 3rd bank 4f late vs
pool10's 342, within jitter). The feared hf43-ordering deadlock did
NOT occur (T3's set-2 flip landed well before T1's set-3 engage).

2026-12-02 11:26 — ANTI-WANDER RULE AUDIT (owner: "when you are about
to issue a SMART to a worker that mineral must be either available or
the harvest frames need to be 32 or greater; if busy and < 32 the
worker parks and waits for frame 32"): the rule is ALREADY the law of
the executor, no code change needed. IsGatherRowSendReady
(BabySharkMiningManager) holds EVERY condition-gated Gather row until
the target mineral is free OR its active harvester has accumulated >=
StagedReleaseHarvestFrames (32, owner spec 2026-10-20); a held worker
keeps its current orders and parks — no SMART is sent, so no
backside acquire and no 15f re-path leak. Coverage: main dispatch,
collision-detour resume, and the lost-tread self-heal all re-clear
the gate before issuing. The count is the ACTIVE harvester's own
per-worker HarvestFrames (resets on harvester swap — a fresh
harvester at hf5 can never inherit a stale 32). Blackrock SW Teal
book: NO Gather row carries NoCondition (the only NoCondition SMART
is W1's f0 mineral-walk choreography onto a known-free mineral);
DistanceGatherRow is condition-gated by construction. Verified
against brs_pool11: every gather SMART fired on a free mineral or at
partner hf>=32 (T1's f112 re-engage fired at T3's ~hf40, a ~3f
waiter window, inside the re-path limit — exactly the book's design
comment at the T3 engage rows).

2026-12-02 13:22 — 13 POOL (brs_13pool2, --brs13pool --brsw4walk=YA):
W4 (S1) + W5 (S3) leave the suicide squad and pair-mine SA; the Pool
340 trio runs unchanged. Canon seats re-corrected per owner ("The
workers are in the wrong Order W4 should be S1 and W5 should be S3"):
W1=T2, W2=T1, W3=T3, W4=S1 (mines SA first), W5=S3 (waits for a
turn). LABEL LAW: the [Mining Command] Label= column comes from
TeamLabelRegistrationHelper.ApplyTwelveWorkerFinalLabels (registered
into WorkerLabelService), NOT from FormatWorkerDisplayLabel — both
tables now carry the Blackrock canon (the helper's is keyed by
proximity team, so the Blackrock branch applies absolute W-number
seats per team and skips the missing-seat warning).
W4 book = T1's whole champion book on SA: f0 mineral walk (knob
--brsw4walk=BA|YB|YA, default YA = the owner's guess), f7 move to SA's
x,y, f18 SMART, hf43 loop (queued flip move to the 0.528-inside return
point -> distance return -> queued -30deg chain -> gated gather with
the partner-hf trigger -> Jump). W5 book = W3's partner book on SA:
f0 MOVE STRAIGHT to the hatchery CENTER (owner: "It might be that W5
needs to move straight to the Hatchery to hug it" — W3 hugs +2u east;
the center is W5's own rim cell), f17 park-grind onto SA, hf43 wait,
gated mineral-walk gather, then the partner loop.
VERIFIED brs_13pool2: labels all canon (W1=T2...W4=S1, W5=S3). S1
engaged SA ~f25 off the YA walk (f15 pos (14.93,12.80)); first SA
deposit f109. S3 hugged the center, parked on SA's rim at
(14.000,11.250) by f55 (orders=[] — collisionable, the pin law), its
hf43 wait passed at W4's hf43 f69, waited as an 1183 waiter ~5f
(inside the 15f re-path limit — the anti-wander rule held), engaged
at W4's flip ~f76, first deposit f155. SA pair then alternates
~46-52f (216, 261, 318/323, 399, 432/437...). Bank 100 crossed f318.
T1's pool run with 5 workers mining: kick f292, deposit f318, PARKED
AT EXACTLY P f350 (+6f vs the 3-worker Pool 340's f344 — S-pair
traffic on the shared return corridor costs ~6f).
OBSERVED (harmless, owner decision pending): S3's loop DistanceReturnRow
fired ONCE at f69 with no cargo — W5's loop rows advanced the same
frame its walk-in gather fired (W4 still the active harvester at
hf43+, so the loop hf wait passed instantly) and the lost-tread
self-heal (idle body, CurrentAbilityId<0) fired the return off the
observation that still showed orders=[]; the idx=8 gather superseded
it next frame and W5 never left the rim. W3-on-TA never hit this
because T1 flips BEFORE W3's rows advance (mineral free -> hf=0 ->
the loop wait holds). Also cosmetic: S1's return+gather rows re-fire
2-3 frames while it deposits — the SA dock sits within D=1.0 of SA's
dat ReturnPoint, so the return gate stays true at the dock until the
gather sends it out (net behavior correct; banks unaffected).

2026-12-02 15:07 — 13 POOL MORPH (brs_13morph2, --brs13pool
--brs13morph): canon seats COMPLETED (owner: "W6 will be S2, W7=B2,
W8=B1, W9=Y3, W10=Y1, W11=Y2, W12=B3. W12 and W7 may need to decide
who can win the race to BB after the hugging for Y1 and B1. For now
W6 thru W12 are on suicide squad") — both label tables (the
TeamLabelRegistrationHelper registration AND FormatWorkerDisplayLabel)
now carry the full 12-seat Blackrock canon. S3 (W5) back on the
suicide squad ("Start S3 on suicide squad until we have data"); S1
(W4) solos SA. Profile "Blackrock SW Teal 13 Pool Morph (step)".
MORPH: the most-west larva (4352901121 at (15.354,13.659) — 0.22u
from S1's (15.5,13.5) start) got TRAIN_DRONE at f0; bank 50->0 at f1.
EGG VERDICT: TRANSPARENT — S1's f0-f16 positions are IDENTICAL to the
no-morph run (brs_13pool2) to 3 decimals; no bump, no delay on the
opening leg. The larva->egg morph does not collide with a worker
walking through it. (The hatched drone idles untracked; the squad
suicide still ends the game.)
S1 MOVE-THRU OPENER: f7 move to 0.528 INSIDE SA's rim on the measured
f7 approach line = center + 0.222 * approachDir (rim contact is 0.75
from center; 0.528 past the rim lands 0.222 from center ON THE
APPROACH SIDE), distance-gated SMART at D = 0.528 + --brsgatetol
(0.928). FIRED f25 mid-flight, settled mining the hatchery-side rim at
(14.298,11.250) by f26 — 2f ahead of the center-move opener
(brs_13pool2 settled f28 at (14.327,11.310)), first SA deposit f105
(vs f109). NEGATIVE RESULT (brs_13morph1): aiming the thru point
0.528 past the CENTER routes the engine AROUND the west side of the
mineral — the center-distance gate never caught the arc, the SMART
fired f44, and S1 mined the BACK (south) rim at (13.775,9.696). "A
move thru of 0.528 inside the mineral" means past the RIM on the
approach side, never past the center.
T1 pool run with S1 solo added: parked at exactly P f348 (3-worker
f344, 5-worker f350).

## PIN-AND-BURST CANON (owner 2026-12-07 13:25 + 13:43; every fact already measured in sections above)

- The mining worker holds order 1183 and is TRANSPARENT (collision-free). A
  mineral-walking worker is likewise transparent (HUG LAW 12-01). Two
  NON-transparent workers at/near the same spot REPEL (the kick).
- NORMAL CONDITION — partner arrives before the flip while the mineral is
  busy: the partner parks as a MOVE grind on/against the transparent miner.
  It is NOT dead weight and NOT blocking — the miner is 1183, the parked
  body passes through it. SMART only when the active harvester's frames are
  >= 32 (anti-wander gate; 45-32 = 13 < the 15-frame waiter re-path limit)
  or the mineral is free. The SMART makes the waiter 1183 = transparent; it
  decelerates into the SMH, and at the flip the miner's move passes through
  it; it mines the instant the mineral frees. An 1183 waiter standing > ~15f
  on a busy mineral IS the engine "trying to find a mineral that is not
  busy" — the re-path wander. That is why we park and wait without a SMART.
- PIN-AND-BURST CONDITION — the partner stays SOLID (MOVE grind or idle,
  NEVER 1183/1184, NO SMART; PIN-1183 LAW 12-02) on the miner's return line
  at the rim, parked before the flip manifest (measured best: >= 6f before,
  brs_pool10). At flip+8 the miner's queued move manifests into the solid
  body -> repulsion -> full-cruise launch (0.176 from the first manifest
  frame). The pin body takes the counter-shove (~0.3u) and re-gathers
  (pounce) only AFTER the kick clears (measured kick+10); pin cost ~1 frame
  of mining.
- TEAL POOL PUSH: pin every return leg — the pool-bound worker's final set
  is mined ON its burst line (pool8 yellow point); the pin holds in line
  with the return as close to the mineral as possible (pool8 orange point =
  TA + 0.35*unit(line), interior grind -> parks on the rim ON the line).
  Everyone else: same pin shape on the mineral->hatchery line, boosting the
  returner straight back to the hatchery -> bank 200 asap.
- 2026-12-07 AGENT ERROR recorded: booking the partner's arrival as a timed
  MINERAL WALK (8-S3 f249, 9-Y3 f23, 12-B3 f26) makes it transparent ->
  un-burstable, and a >15f wait in 1183 re-paths it away. The arrival leg
  must be a MOVE grind to the pin/stand cell.
- 2026-12-08 TRANSFER ARRIVAL LAW (owner report "S3 transferring to SB with
  two short legs ... then a long leg"): a Gather row's hf43 PARTNER TRIGGER
  is POSITION-LESS — it fires the SMART from 2-4u out when the resident
  hits hf43, and the rest of the leg is a decelerating gather-walk
  (measured brs_rotate2: S3's SB SMART fired f187 at 4.4u out). Rotation
  TRANSFER arrive rows must be arrival-gated ONLY (DistanceGatherRow
  0.85 + IsGatherRowSendReady free-OR-hf>=32, NO RequireHarvestFrames):
  one decel-defeating move leg to the face, SMART the frame position AND
  release both close (measured brs_rotate3: S3 single leg, SMART f216 at
  0.83u, 1183 f218). The hf43 trigger STAYS on steady-state loop rows
  (mineral-walk-before-collision canon) and on S2's SB opener (solo).
- 2026-12-08 S2 SB FACE LAW (owner report "S2 mining from the side of the
  mineral"): the loop gather-leg move-thru must ride the SAME
  mineral->hatchery line as the opener thru point. Booking it off the line
  (the TA-chain rotation, ~-30 deg in SB's frame) slid every re-anchor to
  SB's EAST face (measured (12.25,11.66) 7 deg vs opener (12.00,12.37) 39
  deg NE). Reusing the opener thru point + gate-rides-depth
  (max(0.528, depth) + tol) holds the NE face every cycle (45 samples,
  brs_rotate3). The gather gate can only be closed at the rim on a round
  1.125 mineral by a mid-flight SMART on the straight path — the move
  target itself stays OUTSIDE the footprint (1.2 deep @ 0 deg); an
  INTERIOR target (< 1.125) bows the path around the collision boundary
  and lands the anchor on N/E face.
- 2026-12-08 EMPTY-CORRIDOR RETURN LAW (measured brs_pool388c): a Return
  row gated by position alone (DistanceReturnRow, tol ~1u) passes EARLY
  while the worker walks the hatchery return corridor EMPTY — T1's flip-3
  return fired at f208 on the set-2->set-3 chain walk, 0.72u inside the
  gate, 61 frames before the flip. The no-cargo SMART fizzles, the row
  CONSUMES, and every row behind it (pin move, frame waits) issues bare:
  the whole flip choreography collapsed in one frame. A flip-leg return
  must carry RequireCargo (the executor's mirror veto to RequireNoCargo);
  champion cycles survived only because the worker happened to be
  carrying whenever the corridor gate armed (brs_pool388d f293: return
  fires on the carrying walk, deposit f300, pin parked f335).
- 2026-12-08 STALE SC2 INSTANCE LAW (measured brs_pool388b): Sharky reuses
  a leftover SC2_x64 listening on 127.0.0.1:5678 instead of launching
  fresh. The reused instance served a game where far-map minerals NEVER
  appeared in raw observation — the far-walk seed gate starved 5000+
  frames, no book ever seeded, all 12 workers ran engine defaults
  (zero [Mining Command] lines is the tell). Before EVERY headless rerun
  and before every VS profile launch: confirm 5678 is free (netstat) and
  taskkill the leftover (-displayMode 0 instance NOT owned by the user).
- 2026-12-08 POOL 388 PIN MEASUREMENT (brs_pool388c/d/e): the T1 pin
  target inside TA's body (0.35u = poolO) early-completes 0.42u short at
  the rim and T1 parks 15f AFTER T3's flip — the kick window is gone. The
  reachable rim stand (0.792u on the TA->pool burst line) parks T1 at
  0.104u of T3's stand by the departure, but the departure-leg burst
  caps at ~0.178 u/f vs 0.138 no-pin (~1.3x, NOT the 2x hatchery-line
  value) in BOTH pin depths — pool arrival f384 (0.35) / f380 (0.792)
  vs f390 (no pin). The departure move re-paths around the pinned body
  after the first contact; overlap depth at the flip did not change the
  leg speed (0.185u vs 0.104u contact -> same 0.175-0.178). Sweep knob:
  --brspool388pindepth (default 0.35).

2026-12-09 07:29 — NO-CANCEL MORPH BANK MEASUREMENT (owner: "when do we hit
bank if we do not cancel the morphing drone", brs_pool388_nocancel VERIFIED,
seed=2, champion flags minus --brs13t4cancelat=16):
Keeping the f0 13-T4 morph (50 minerals locked in the egg) vs the champion's
f16 cancel: bank 100 f245 (vs f156, +89f), bank 150 f354 (vs f243, +111f),
bank 200 **f440 (vs f349, +91f)**. The champion's cancel does NOT lose the
drone: the returned 50 funds the f390 pool, and stay12 shows a re-morph
TRAIN_DRONE at f451 (bank back to 50 after the pool) — the cancel is a
~430-frame loan of the 50, not a sacrifice. SECOND FINDING: the pool build
row is FRAME-GATED (reqFrame=390, no bank check) — in the no-cancel run it
fired at f390 at bank 170 and FIZZLED (insufficient minerals, row consumed,
pool never built). A no-cancel build needs the build row gated on bank>=200
(arrival+bank gating), which would have started the pool at ~f442.

2026-12-09 08:05 — POOL BUILD AT BANK 200 + SECOND DRONE DONE (owner spec
07:37; brs_pool388_bank200c VERIFIED, seed=2):
(1) POOL BUILD BANK-GATED: the T3 pool book's RequireFrame=390 absolute gate
replaced by a RequireMinerals=200 Wait row (B2-pool precedent) + Queue=true
on the BuildSpawningPool row. Build fires f382 (queued behind the snap move),
bank 220->20 by f383, structure observed f384 — 6-7f earlier than the old
f390 gate. No-cancel variants now HOLD to bank 200 instead of fizzling (the
f390 frame gate issued the build at bank 170 and consumed the row — pool
never built, brs_pool388_nocancel).
(2) CASCADE FIZZLE LAW: an interrupting (q=false) BuildSpawningPool issued in
the snap row's SAME-FRAME cascade (worker 0.16u out, orders=[16]) fizzles —
bank never spent, structure never appears, worker goes idle (measured
brs_pool388_bank200). Queued behind the move it activates the frame the
worker lands. Same class as the pool8 pin-idle requirement: a build must
issue on a clean order state.
(3) HATCHERY-ADDRESSED TRAIN_OVERLORD NEVER WORKS: the stay beat addressed
TRAIN_OVERLORD to the hatchery with "the game selects the larva" — bank kept
rising with no 50 spend and no egg in EVERY stay run (verified retroactively
in brs_pool388_stay12's bank curve: 105 at f654 -> 110 at f659, no dip); it
only surfaced when the new overlord-egg latch mis-latched the drone #2 egg.
The f0-morph law applies both ways: address TRAIN_OVERLORD to a live LARVA
(formal addressee; the game morphs its own pick). Fixed: overlord f654,
spend confirmed (bank 100->5 at f656), egg observed f655.
(4) SECOND DRONE (owner spec 07:37): after the overlord, bank >= 150 ->
TRAIN_DRONE #2; observed egg (not 13-T4's, not the overlord's) labeled T4
(the owner's 15-B4 — a T4 mining TB) and rallied to TB (f930/f931, the
later frame vs the broken run's f728 because the overlord now really spends
50). Full verified sequence: pool f382/384 -> 13-T4 f451 -> overlord f654 ->
drone #2 f930. VS profile "Blackrock SW Teal Pool 388 Stay (step)" unchanged
(all behavior under the existing --brspool388stay flag).

2026-12-09 10:35 — DESIRED DRONES = 14 IN THE BUILD MANAGER DONE (owner spec
09:07 "once the overlord begins to morph desire drones should be set at 14 in
the build manager"; brs_pool388_desired14b VERIFIED, seed=2):
The stay overlord beat now sets MacroData.DesiredUnitCounts[ZERG_DRONE]=14
the frame the overlord morphs; BabySharkBuildManager.OnFrame morphs larvae
toward it (one morph, f728 — the next 50 after the overlord, per the owner's
ladder). The manager's drone egg is caught by the stay drone-#2 latch and
labeled T4 + rallied to TB (the 15-B4 instruction preserved). The manual
drone-#2 TRAIN_DRONE beat was REMOVED (owner's 14 cap supersedes it — manual
+ manager would overshoot with a 15th drone). THREE MEASURED GATES, each a
real failure in brs_pool388_desired14: (1) UnitCountService reads 0 FOREVER
in this bot — Sharky's ActiveUnitData is not populated (BabySharkBuildManager
replaces the pipeline feeding it); counts must come from the RAW observation
(drone eggs count via TRAIN_DRONE order ability, overlord egg via
TRAIN_OVERLORD). (2) Same-frame double-address: the manager block runs after
_activeBuild.OnFrame in the same OnFrame, so on the overlord's frame it
addressed the SAME larva as the overlord command — one morph consumed both
commands. Gate production on the overlord EGG observed (one frame later).
(3) Pending counter: the egg registers one frame after the command; a bare
count double-issues (f933-935 triple-morph in the broken run). issuedPending
closes the race. Verified: exactly 1 manager morph, bank 50->0 at f728, 12
mining workers untouched, drone #2 egg labeled T4 rallied TB f729.

2026-12-09 11:20 — KEEP THE EGG + T1 BUILDS (owner spec 10:42; brs_pool388_t1build2 VERIFIED, seed=2):
New flags: --brs13t4keep (the f0 morph egg is KEPT — the cancelat firing and
the f0-block's W4-flip rally-to-TA are both suppressed under it; the egg
hatches into the 13-T4 drone BEFORE the pool, rallied to TB by the stay
latch) and --brspool388t1build (the builder SWAP: T3 never peels — sets 3+4
on the champion legs then the infinite TA loop; T1 runs the pool8
T1-builder legs at its FLIP 4 — three champion cycles after the opener, then
hf43 wait, queued burst to B, RequireCargo deposit-circle return, queued
thru, snap, the bank-200 Wait, the queued build). VERIFIED brs_pool388_t1build2:
kept egg latched 13-T4 + rallied TB f2 (hatches ~f400, drone 4361551873
mines toward TB), T1 issues BUILD_SPAWNINGPOOL f440 (the bank-200 Wait held
to f440 — the kept-egg bank curve, 200 at f440 measured brs_pool388_nocancel),
pool observed f441, overlord f615 (post-pool gate holds — the f1 egg latch
needed the explicit _stayPoolObserved term or the overlord would have fired
at f243), build manager morphs the 14th at f713 (single morph, pending
counter gates), drone #14 labeled T4 + rallied TB f714, T3 loops TA at f796
(pos (16.96,11.35) on TA's rim). STAY EGG-LATCH DEPENDENCY measured: the
latch gated on _stayT4MorphIssued (the f451 morph) — under keep the morph
never issues, so the gate now reads (_stayT4MorphIssued || 13T4Keep).
Profile "Blackrock SW Teal Pool 388 Stay (step)": --brs13t4cancelat=16
REMOVED, --brs13t4keep + --brspool388t1build ADDED. NOTE: drone-egg orders
do NOT carry TRAIN_DRONE in the raw observation (droneEggs reads 0 even
while an egg exists — same in desired14b); the manager gate stays correct
via the pending counter.

## 2026-12-09 13:10 — --brspool388t3late: T3 builds one set later (owner spec "lets try that one set later with T3 as the builder")

New flag `--brspool388t3late` (Settings + Program.cs whitelist). T3's w3bBook runs ONE
more champion cycle after the swing chain — set 4 on the champion legs verbatim — so the
pool run departs T3's FLIP 4 instead of its flip 3. T1's w2Book gets a new branch
(poolTest && T3Late) that loops TA on the champion legs forever — NO empty pin (nobody to
burst off; T3 departs a full set later, parking would bench T1 through set 4). The old
flip-3 builder path and the T1-builder path are untouched (empty-pin branch condition
gained `&& !T3Late`).

Measured brs_pool388_t3late.log (seed=2, keep-egg):
- bank 200 at f429 (the kept-egg curve)
- T3 arrives pool site ~f488, snap f490, BUILD_SPAWNINGPOOL issued f490 (bank-200 Wait
  passed at the dock — bank was already 200 well before flip 4), structure f492, bank 35
- pool f492 vs f440 (T1-builder) vs f384 (flip-3 T3 builder, cancel variant): the one
  set later costs ~52f vs T1-build, ~108f vs the flip-3 champion
- T1 loops TA indefinitely (still mining at f4985+ — verified)
- overlord f608, manager's drone #14 (labeled T4, rallied TB) observed f713
- kept egg: 13-T4 latched f2, rallied TB, hatches into the pre-pool 13th drone
- the f0 "instruction list ended without a jump row" failure line and the 12 total
  WORKER INSTRUCTION FAILUREs match the verified T1-build run exactly — benign startup
  artifact, not a regression

## 2026-12-09 13:20 — --brsstaydronefirst: post-pool ladder drone → overlord → drone (owner spec "The first Morph after the pool should be a drone at 50, followed by an Overlord then another drone")

New flag `--brsstaydronefirst` (requires --brs13t4keep; without keep the existing bank-50
13-T4 beat already is the drone-first morph). Stay block changes, all flag-gated:
1. New beat after the T4 rally: pool observed + bank >= 50 -> manual TRAIN_DRONE addressed
   to a live larva (f0-morph law). Opens the existing drone-#2 window so its egg is
   labeled T4 and rallied TB. Desired drones is deliberately NOT set at this beat —
   desired 14 there would make the build manager fire in the SAME bank-50 window and
   double-morph (the manual morph plus the manager's). The manual egg counts as
   in-progress when the overlord beat later sets 14.
2. Overlord-egg latch: under the flag, desired 14 -> 15 (the owner's "then another
   drone" — the manager morphs it at the next bank 50; count at the latch is 13 done +
   1 drone egg = 14, so exactly one fires).

Latch bug found and fixed (brs_pool388_dronefirst run 1): the overlord-egg latch excluded
only 13-T4's egg. With the drone egg still unhatched (~400f morph) when TRAIN_OVERLORD
issued at bank 100, the latch grabbed the DRONE egg as "the overlord egg" the same frame.
Fix: the latch now also excludes _stayDrone2EggTag (harmless in the old order — the tag
is 0 until the drone-2 morph, which there happens after the overlord).

Measured brs_pool388_dronefirst2.log (seed=2, t3late + keep + dronefirst):
- pool f492 (bank 35) -> drone-first TRAIN_DRONE f513 (bank 50), egg 4352638977 latched
  f514, labeled T4, rallied TB f514
- overlord f712 (bank 100); REAL overlord egg 4352901121 latched f713
  (eggs=[4352638977, 4352901121] — the exclusion works), desired 14 -> 15 f713
- build manager's third drone f793 (bank 50, done=13, target=15, exactly one morph —
  the pending-counter gate held)

## 2026-12-09 13:49 — --brst4gas: the drone-first hatchling mines TB once, returns, builds the VB extractor (owner spec "around f787 or 788, give it a move to mine TB once, return Cargo, then go to VB and build an Extractor")

New flag `--brst4gas` (requires staydronefirst + 13t4keep). Implementation laws learned:

1. EXECUTOR-WALKS-ASSIGNED-ONLY LAW: ExecuteRuntimeWorkerInstructions walks `assignedWorkers`
   only. Seeding Settings.RuntimeWorkers[tag] for a worker with NO assigned entry plants a
   book nothing ever executes (run 1, brs_pool388_t4gas.log: seeded f785, zero rows ran).
2. CONSUMED-TEMP-SPECS LAW: the three temp specs (W12 role B3, W5 role S3, 13-T4 role B4)
   are permanently consumed. A hatchling with no free spec is never onboarded. Fix: the
   tempSpecs array in BabySharkBuildManager became a List with a conditional 4th spec
   ("T4G","TB") under the flag; the T4G hatchling gets onboarded on the jitMH5x5 temp book.
3. The stay block latches the hatchling (egg tag gone from raw units + nearest self drone
   within 2.5u of the egg's latched spot — the owner's f787/788 IS the hatch frame, the
   egg's latched XY anchors detection), waits for the temp onboard (RuntimeWorkers entry
   with a non-empty book), then OVERWRITES the temp book with the 5-row gas book (only
   while the drone is not yet carrying, so a re-seed can never reset an in-progress trip):
   [0] SMART TB (mine TB once), [1] hf43 hold, [2] ONE RequireCargo distance return (the
   hf wait can pass on T2's 43rd frame — TB's active harvester — so the return must gate
   on the DRONE's own carrying leg, the brs_pool388c empty-corridor law), [3] queued MOVE
   to the VB geyser's persisted HarvestPoint, [4] queued plain BUILD_EXTRACTOR on the live
   VB geyser.
4. EXECUTOR VB BRANCH: the executor's BuildExtractor intercept previously re-targeted VA
   and fired the B3 trick (bonus larva morph + cancel/refund state). Rows with
   TargetPointReference=="VB" resolve the live VB geyser (OrderedMainVespene[startIndex],
   Label "VB", live match within 1.0u) and build plainly — no trick side effects. VA
   path untouched. Geyser types mirrored from ExtractorTrickService.IsGas.

Measured brs_pool388_t4gas2.log (seed=2, full profile):
- f785: [TEMP DRONE ONBOARDED] label=16-T4G + same-frame gas-book seed over the temp book
  (TB=4328783873 -> return -> VB=(19.76,10.80) geyser=4319346689)
- f785 row 0 SMART TB; waitnudge re-SMARTs f799/f813 (parked at busy TB while T2 finished
  its set — the hf43 hold working as designed); DRONE PICKED UP f876 (carrying)
- f907: row 2 return SMART to the hatchery + queued MOVE to VB + queued BUILD_EXTRACTOR
  on geyser 4319346689, bank 65; f918 ability 1184->16 orders=[16,1154] (move, build
  extractor queued — the game walks into range and morphs)
- OBSERVED SIDE EFFECT (owner's call, NOT fixed): the gas drone leaving the miner pool
  dropped the raw drone count 13->12, so the build manager re-fired at f959 (bank=70
  target=15 -> TRAIN_DRONE). Two extra drones hatched (f1065, f1231), both onboarded as
  16-T4G on the 5-row temp book (nobody overwrites them; _stayGasSeeded covers only the
  drone-first hatchling). Pre-gas verified runs fired only ONE manager morph (f793).
- COMPLETION GAP (closed in run 3, brs_pool388_t4gas3.log): the worker book ends at
  the build command ([WORKER INSTRUCTION FAILURE] idx=5) and the build-morph runs
  ~21 game seconds after the walk into range — run 2 recorded the issue but never the
  outcome. Added an EXTRACTOR-observed line (self ZERG_EXTRACTOR within 1.5u of the VB
  geyser position, logged once). Run 3 verified: EXTRACTOR observed f959 tag=4352638978
  @(20.500,9.500) buildProgress=0.000 — the morph started on the VB geyser cell. The
  f959 manager re-fire recurred unchanged (bank=70 done=12 target=15 -> TRAIN_DRONE).

## 2026-12-09 14:31 — the 16-T4G rerouted return (owner spec "when 16-T4G has collected minerals: move to the side of the Hatchery, Mineral Walk to M42 until 2-T2 has passed thru, back to the side, return cargo, then move on and build")

New executor machinery (all additive; existing rows unaffected — the new gates read as off unless set):
1. RequirePartnerWithin (command-row veto + CrossPartnerTag): the row may not pass while the partner is beyond the range. The executor ALSO passes the row once IsPartnerCrossed is true, so a pass that happened before the row armed can never park the book ("mineral walk UNTIL 2-T2 has passed thru" — if already past, the until-clause is satisfied).
2. PartnerCrossedRelease (Wait-row gate + CrossPartnerTag + TargetId/GatePoint anchor): passes once the partner is separated from the worker (>1.5u — two worker radii + a closing step) AND closer to the corridor anchor than the worker is. Anchor resolution: the row's GatePoint when set (the executor GatePoint-override precedent — REQUIRED because the trigger row's TargetId is the M42 walk target, not the corridor mineral), else the TargetId mineral's SmHarvestPoint when non-zero (the seed prints tbStand=none for some configs), else its center. Relative-distance comparison, so any anchor resolves the same ordering.
3. The partner's position is read LIVE from Globals.CurrentObservation.SelfUnits (WorkerEntryDto.Position) — the stay phase does not refresh RuntimeWorkers positions for workers whose books have ended, and the whole 16-T4G trip runs inside the stay phase.
4. Parked-gap law: the trigger radius (1.75u) must stay under the gap between the parked side point and the partner's corridor line (~2.2u here), or the walk false-triggers while parked.
5. The self-heal path cannot leak the walk: the heal's Gather branch breaks while IsCarrying (the parked-at-the-side carrying state is exactly its veto).

The 9-row gas book (TryBuildT4GasBook, seeded over the T4G temp book as before): [0] SMART TB, [1] hf43 hold, [2] MOVE to the E-side point (hatchery + 2u E, the T3hug precedent; NoCondition + RequireCargo — fires on the pickup edge), [3] Gather M42-E12 (NoCondition SMART walk; RequirePartnerWithin=1.75, CrossPartnerTag=W2's tag — W2 IS 2-T2, verified: W2's book worker 4355260417 == the 2-T2 assignment ID), [4] Wait PartnerCrossedRelease (gate-only, the walk stays live while it blocks), [5] MOVE back to the E-side, [6] the RequireCargo distance return, [7] queued VB move, [8] queued VB BUILD_EXTRACTOR (executor VB branch). M42-E12 resolves exactly like the W4 far walk (ExpansionMineralLabels -> position -> live neutral unit).

Measured brs_pool388_t4gas4.log (seed=2):
- f785: 9-row book seeded; f876: pickup — the E-side move fired the same frame; the M42 trigger evaluated IsPartnerCrossed TRUE (2-T2 had mined THROUGH the drone's parked stand until its f826 flip and was inbound — genuinely already past), so the walk engaged zero frames per the until-semantics; [4] passed, [5] re-issued the E-side move
- the E-side transit cleared 2-T2's next outbound with ~1.7u minimum separation — the f897-screenshot head-on did not recur; the walk arms only when the proximity window is real (the gate evaluates live every frame)
- ~f915 arrived E-side; f941 the no-orders self-heal fired the return SMART + queued VB move + queued BUILD_EXTRACTOR (bank 75); f942 [16,1154]; f983 EXTRACTOR observed — the reroute cost ~24f of extractor timing vs the straight return (f959 in t4gas3)
- no prior-step regressions: pool f492, drone-first egg f513/f514, overlord egg f713, manager drone f793; the f983 manager re-fire (done=12 target=15) is the known T4-GAS side effect, unchanged

## 2026-12-09 18:13 — the 16-T4G walk v2: BEFORE contact, and return the frame the through completes (owner report "T2 walks around to avoid T4G ... needs Mineral Walk Before contact ... does not need to walk 2-3u towards the ramp and then turn around ... once it has passed thru it can return cargo")

Two v1 flaws measured on the VS watch (t4gas4 + the f909 screenshot): (1) the 1.75u trigger fired inside SC2's avoidance radius — a SOLID side-parked drone made 2-T2 path around it; (2) the crossed gate was a distance comparison ("partner closer to the TB anchor than the worker") which both can release early on an approaching partner and hold the walk rampward. v2 changes, all under the same flags:
1. Trigger radius 1.75 -> 2.5u (T4GasPartnerTriggerRange): inside SC2's avoidance radius, so 2-T2 phases through instead of pathing around. The parked-side gap is no longer a concern — with a phased walker the E-side point is SUPPOSED to phase every pass.
2. IsPartnerCrossed is now a CONTACT-THEN-SEPARATION state machine (Dictionary<(worker,partner),bool>): crossed = the pair HAS been within 1.0u AND is now beyond 1.5u; the flag re-arms only past 3.5u so one pass cannot latch future approaches. No anchor distances.
3. The move-back-to-the-side row is DELETED; the return-cargo row (ReturnRow shape, NoCondition + RequireCargo) fires the FRAME the through completes, from wherever the drone stands.

Measured brs_pool388_t4gas5.log (seed=2):
- f876: pickup -> E-side move + the M42 walk fired together (2-T2 was 2.3u away, inside the new trigger) — the walk stayed live ~38 frames
- ~f900: 2-T2 outbound passed THROUGH the phased drone (contact flag set at <=1.0u, no avoidance detour)
- f914: separated -> crossed released -> the return SMART fired from the field position + queued VB move + queued BUILD_EXTRACTOR (bank 70); f915 deposit manifested; f917 [16,1154] to VB
- f949: EXTRACTOR observed — 10f EARLIER than the straight return (f959, t4gas3) and 34f earlier than v1 (f983, t4gas4)
- no prior-step regressions: pool f492, drone-first egg f513/f514, overlord f713, manager drone f793; the known f949 manager re-fire (done=12 target=15) unchanged


## 2026-12-10 03:47 — the 16-T4G macro hatchery (owner spec "When 16-T4G flips on SB around f1149: Mineral Walk around all its fellow workers so they can pass thru. Like the previous Extractor Builder, when it reaches the same place it can return cargo. After it has returned cargo move to 2.5 SE of the MacroHatchery Snap and build a Hatchery at 275 bank. Map editor is usually off by 14 — it has 53.5 49.5")

The book (TryBuildT4GasMhBook, seeded on the 16-T4G label holder's SB carrying edge — carrying buff + within 2.5u of SB center) is the extractor builder's shape verbatim with the single partner widened to the crowd (CrossAnySelfDrone): [0] Gather M42-E12 (NoCondition SMART walk; RequirePartnerWithin=2.5, crowd trigger — fires among the SB workers on the pickup edge), [1] Wait PartnerCrossedRelease (crowd contact-then-separation, gate-only), [2] ReturnRow (RequireCargo, "return from wherever it stands"), [3] queued MOVE to the snap + 2.5 SE (axis offset +2.5/-2.5 per the owner 12-07 08:11 0.2-SE precedent), [4] Wait RequireMinerals=275, [5] BuildHatchery (Point=MacroHatcherySite — the executor resolves the snap LIVE, never the row's persist; the build issued at bank exactly 275 and the game accepted it). The snap resolves like the mining manager's ResolveMacroHatcherySite (latched placement first, owner-placement table fallback): measured (32.50,23.50) for the SW start — the placement service's own computation (legalNear confirms a valid cell), NOT the map-editor reading (editor 53.5,49.5 minus the ~14 editor offset does not match either; the latched disk placement is the game-true coordinate).

The FIRST attempt (an E-side park variant: MOVE to hatch+2u E, position-pin wait, then the crowd walk) measured DEAD (brs_pool388_t4gas6.log) and is the reason the book has no park leg:
1. A plain MOVE stops 0.75u SHORT of its target — the drone parked at (19.25,16.5) vs the (18.50,16.50) pin, outside the 0.5u tolerance; the book sat at the pin 3725 frames ([DRONE NO ORDERS] f1218 curInstrIdx=1) until the mining fallback re-moved it.
2. No worker path ever comes near the hatchery's east side: all eight main minerals are W/N of the hatchery (TA 17,10.5 / TB 16,9.5 / SA 14,10.5 / SB 11,11.5 / BB 10,12.5 / BA 10,14.5 / YB 9,15.5 / YA 10,16.5 vs hatchery 16.5,16.5), so every return corridor approaches from the far side and a proximity-gated walk parked E could never arm. The walk therefore fires AT the SB flip among the workers — exactly where the extractor builder's fired (t4gas5 f876).

Also fixed: the completion check (a SECOND self hatchery observed) was nested inside the "!_stayMhSeeded" seeding block — unreachable the frame after the seed. Hoisted to a sibling gate (measured t4gas7: seed f1139, build f1418, no observation; t4gas8 after the hoist: observed).

Measured brs_pool388_t4gas8.log (seed=2):
- f1139: 16-T4G SB carrying edge latched @(11.900,12.352); crowd walk SMART to M42 fired the SAME frame (a fellow drone already inside 2.5u at the SB standoff)
- f1164: crowd crossed release (contact <=1.0u then separation >1.5u) -> the return SMART fired from the field + queued MOVE to the snap + 2.5 SE = (35.00,21.00)
- f1334: drone arrived (35.00,21.00) and held at the mineral-gated wait
- f1418: bank reached exactly 275 -> BUILD_HATCHERY issued at (32.50,23.50)
- f1448: MACRO HATCHERY observed tag=4363124738 buildProgress=0.000 (the morph consumes the drone — the building gets a FRESH tag, one past the gas drone's 4363124737) — 30f from issue to morph start
- no prior-step regressions: pool, gas book (extractor f949), drone-first/overlord/manager eggs all unchanged from t4gas5


## 2026-12-10 06:25 — macro hatchery SITE CORRECTION: the owner's editor point (39.5,35.5) IS the natural's vespene geyser; the natural townhall pocket is (35.5,42.5)

Owner report: "IT is not building in the right place. the place marked is not correct. First Mineral Walk to M42 correctly ... Mineral walk until the worker is east of the workers returning from TA."

Site investigation (new one-shot dump in UpdateMacroHatcheryPlacement, `_macroExpansionDumpLogged`): `expansions nearest this start: (46.5,13.5) d=30.1, (35.5,42.5) d=32.2 ...` and `vespene patches within 45u: (43.5,6.5) (20.5,9.5) (9.5,19.5) (28.5,44.5) (39.5,9.5) (39.5,35.5)`. The owner's map-editor reading 53.5,49.5 minus the ~14 editor offset = (39.5,35.5) is EXACTLY a vespene geyser — that is why the game rejected (39.5,35.5) itself (t4gas9 finalValid=False), the grid snap (39.5,36.5) (t4gas9 *** FAILURE ***), and the obstacle-aware snap (39.5,40.0) with finalValid=True (t4gas11/12/13 — build issued, drone never received 1152). Static data cannot see geyser-adjacency rejection margins; do not trust any cell within ~5.5u of a geyser without an in-game verify. The natural's townhall spot from ExpansionTownhalls is (35.5,42.5): mineral clearance 6.5u+ (nearest (29,42.5)), matching the main-base 6.02-7.5u pattern.

Owner-table entry (MacroHatcheryPlacementService) changed 16.5/16.5 -> 35.5,42.5. WithOwnerTargetSnap: a valid table entry wins outright — measured `ownerTarget=(35.50,42.50) final=(35.50,42.50) finalValid=True snapDist=0.00`.

The east-of-returners release gate (WorkerInstruction.EastOfReturnersGate + EastOfReturnersMineralTag, executor in AdvanceSatisfiedControlInstructions): the M42 walk's [1] Wait was changed from the crowd contact-then-separation release to the assignment-based gate — returners = workers ASSIGNED to the named mineral that are IsCarrying (live from CurrentObservation.SelfUnits); the gate passes only when >=1 returner exists AND the walker's live X > ALL their X. NOT a corridor distance: the corridor variant measured a release off an SA-side drifter at x=15.70 while the real TA stream lives at x 16.5-17.3. Measured t4gas15: `[EAST-OF-RETURNERS] frame=1187 worker=4361814018 released walker=(17.426,13.661) taReturners=2 maxX=17.159`.

Measured brs_pool388_t4gas15.log (seed=2), full chain:
- f1139: 16-T4G SB carrying edge latched; crowd walk to M42 fired the same frame
- f1187: east-of-returners gate released (walker x 17.426 east of both TA returners)
- f1417: bank exactly 275 -> BUILD_HATCHERY issued at (35.50,42.50)
- f1503: MACRO HATCHERY observed tag=4364435457 buildProgress=0.000 -> [MACRO HATCHERY TEST] *** SUCCESS *** — 86f issue-to-morph (the natural is ~25u from the release point; the old in-base site took 30f)
- Watchdog B3MhBuildVerifyFrames widened 45 -> 120 for exactly this reason: t4gas14 had the SAME accepted build (observed f1503) but the 45f watchdog reported a false *** FAILURE *** at f1463.
- KNOWN SIDE EFFECT (not fixed, existing guard): from f1504 the second hatchery trips `[MINING TARGET] ProcessFrameObservation suppressed: observed self town hall does not match cached starts` every frame — telemetry past the macro hatchery is frozen by design until the start-detection is taught about the expansion.
- no prior-step regressions: pool f492, drone-first egg f513, overlord f713, extractor f949 (verify against t4gas14 line numbers — unchanged)


## 2026-12-10 09:16-09:33 — the owner's editor point IS the natural's geyser: --brsmhprobe finds the closest game-accepted cell (39.5,42.5), 6.5u from (39.5,35.5)

Owner specs: 09:16 "You built the Hatchery at Exp 9 not where I want ... try the Bottom Left Yellow Circle that gets drawn" (screenshot arrow = the SW corner of the drawn Exp-circle L). 09:30 "Most Maps the Macro Hatchery location that gets drawn is correct, but some maps the calculation does not work." 09:33 "The Map Editor has the location of 53.5 X and 49.5 Y It is usually off by fourteen Put the hatchery there I don't wanna see you wandering off to some expansion."

Drawn-label ground truth (new one-shot dump of _mapData.ExpansionPoints in UpdateMacroHatcheryPlacement): Exp0=(46.5,13.5) Exp1=(33.5,107.5) Exp2=(15.5,82.5) Exp3=(23.5,123.5) Exp4=(104.5,30.5) Exp5=(42.5,89.5) Exp6=(114.5,14.5) Exp7=(64.5,121.5) Exp8=(95.5,48.5) Exp9=(35.5,42.5) Exp10=(122.5,55.5) Exp11=(91.5,124.5) Exp12=(73.5,16.5) Exp13=(102.5,95.5). The t4gas15 build at (35.5,42.5) was Exp 9 — matching the owner's label. Exp3 (23.5,123.5), the SW L's corner, build issued f1417 but the drone's 107u walk outlasted the 120f watchdog (t4gas17 FAILURE f1537 — walk latency, NOT rejection: bank was spent on ladder drones and the morph never got its window; far sites need a longer watchdog or a nearer release).

The --brsmhprobe site probe (owner 09:33, Settings.MacroHatcherySiteProbe, flag whitelisted in IsHarnessArg): the terminal BuildHatchery book row latches the drone and YIELDS (returns null — the harness reports the stalled terminal book once via _exhaustedBookReported); a per-frame driver (UpdateMacroHatcherySiteProbe, added next to UpdateB3ExtractorTrick in OnFrame) issues real BUILD_HATCHERY orders at .5-grid cells around the RAW owner-table point, nearest-first, 12f verdict window per cell: accepted = the drone's live order becomes 1152 (raw units latched per OnFrame into _lastRawUnits — ObservationSnapshotDto SelfUnits/WorkerEntryDto has no Orders), rejected = still no 1152 after 12f (a game-rejected cell never engages — t4gas11/12/13 order stayed 16/none 45f; an accepted cell engages within 1f). CRITICAL placement lesson from t4gas18: the probe CANNOT live inside the book row — a non-null return consumes the TERMINAL row, the book ends, and the sweep stalls after its first try (measured: try #0 f1417, then silence). Static prefilter = mineral/geyser clearance 4.25u only; the game is the arbiter for everything else.

Measured (seed=2, owner point (39.5,35.5) = editor 53.5,49.5 minus the ~14 offset):
- t4gas19 (disk 0-6u, 80 candidates): ALL 80 REJECTED by the game (f1418-2457). The owner point is the natural's vespene geyser (t4gas13 dump) and every cell within 6u is unbuildable — the 6u disk is measured-dead, not assumed.
- t4gas20 (annulus 6.1-9u, 80 candidates): ACCEPTED (39.5,42.0) after 34 rejections, f1887, dist-from-owner 6.5u. The game placed the hatchery center at (39.5,42.5): MACRO HATCHERY observed f1901, [MACRO HATCHERY TEST] *** SUCCESS ***. Pool f492, overlord f713, extractor f949 — unchanged.
- t4gas21 (probe OFF, owner-table entry baked to (39.5,42.5)): ownerTarget=final=(39.5,42.5) finalValid=True snapDist=0.00 (the entry wins outright), gate released f1187, BUILD issued f1417, hatchery observed f1491 (74f issue-to-morph), SUCCESS. The plain path builds the probe's answer with no sweep.

Owner-table entry for Blackrock LE SW (16.5,16.5) is now (39.5,42.5) — the closest game-accepted cell to the owner's editor point, 6.5u south of it, at the same (natural) base. If the owner wants the hatchery elsewhere than the probe's answer, the established reference-hatchery capture (he places one in VS, [MACRO HATCHERY] REFERENCE HATCHERY logs the exact center) is the remaining authority. The step profile "Blackrock SW Teal Pool 388 T3 Late (step)" runs the plain path (no --brsmhprobe) with breaks from f900.


## 2026-12-10 11:40-12:32 — ROOT CAUSE of the placement chase: the editor offset is (20,26) on this map, not (14,14); the real target was the main-ramp top (33.5,23.5) all along

Owner 11:40: "For many prompts now I have asked you to put the hatchery and it's specific location and you continuously disobey" (screenshot: the natural build marked "Wrong" in red, "RAMP" arrow, "TA" calibration panel). Owner 12:32 gave the calibration: "Mineral TA in the editor is X37,Y36.5 do the math" — game TA is (17,10.5), so editor-to-game on Blackrock LE is editor MINUS (20,26), NOT the ~14 both of us assumed on 12-10 09:33. His editor point (53.5,49.5) - (20,26) = (33.5,23.5) = "the spot at the top of the Ramp touching one side. Most of the time the calculator gets it right but not all maps." IN-BASE, top of the main ramp. Every detour to the natural (39.5,35.5)/(39.5,42.5) traced to the mis-calibrated 14 — the point (39.5,35.5) is the natural's geyser and was never his target.

Also fixed the drawing that translated his instructions into lies: DrawPlacement no longer draws the stale yellow `Candidates` dots (leftover in-base ramp-wall waypoints ~(33-40,20-27) that read as selectable sites — "the bottom left yellow circle") nor the red spec circle when an owner-table entry drives the placement, and now draws a white line + "forced offset N u" label between the raw owner point (white dot) and resolved Final whenever they differ.

Measured brs_pool388_t4gas22.log (seed=2): ownerTarget=final=(33.5,23.5) finalValid=True snapDist=0.00 (entry wins outright; it is in the static legal-near-ramp list and 1u from t4gas8's proven (32.5,23.5)); gate released f1187; BUILD issued f1417 at bank 275; MACRO HATCHERY observed f1446 (29f issue-to-morph — in-base distance); *** SUCCESS ***. Pool f492, overlord f713, extractor f949 unchanged. Step profile "Blackrock SW Teal Pool 388 T3 Late (step)" builds here on the plain path.

Lessons recorded: (1) NEVER apply an editor offset without a two-point calibration on the same map — ask for one game-known reference (mineral label) and compute the delta; (2) when the owner points at a drawn marker, verify what that marker CLASS is before treating it as a target (the yellow L was a stale candidate-dot draw, not a site); (3) the --brsmhprobe sweep remains in the codebase for future "the game won't take my cell" disputes — the game is the only arbiter.


## 2026-12-10 12:39-12:44 — ramp-top placement finalized at (32.5,21.5) after the grid-parity lesson

Owner adjustments on the verified (33.5,23.5) ramp-top site: 12:39 "Can it be built 0.5 SW" (close a zergling gap), 12:44 "nudge south".
- t4gas23: a 0.5u request (33.0,23.0) ISSUED at (33.0,23.0) but the GAME placed the hatchery back at (33.5,23.5) — building centers snap to the .5 PARITY grid; half-unit moves are the same cell. Smallest effective nudge = 1.0u.
- t4gas24: (32.5,22.5) (1u SW of the original) — issued AND placed exactly, observed f1446, SUCCESS.
- t4gas25: (32.5,21.5) (owner "nudge south", one grid step) — issued AND placed exactly, observed f1446, SUCCESS. FINAL. Pool f492 / overlord f713 / extractor f949 unchanged in all three.
Grid rule recorded: owner nudges in game units must be snapped to the 1u-parity step the game actually honors; always report the placed center from the observation, not the issued point.

## 2026-12-10 — Macro hatchery final placement (32.5,22.5), Blackrock LE SW Teal

- Owner tested (32.5,21.5) (t4gas25) and found Zerglings could still walk
  underneath the hatchery at the ramp. The second-to-last run, (32.5,22.5)
  (t4gas24), blocked them. Owner chose (32.5,22.5) as final.
- `MacroHatcheryOwnerPlacements` entry for start (16.5,16.5) reverted to
  (32.5,22.5); verified headless (t4gas26): ownerTarget=final snapDist=0.00,
  build issued at bank 275, hatchery SUCCESS at (32.5,22.5).
- Rule of thumb recorded: at the ramp top the hatchery center one grid step
  further south (21.5) re-opens the ling gap; (22.5) is the blocking spot
  for this ramp geometry. Half-unit nudges collapse (grid parity, t4gas23).

## 2026-12-10 — MH12 past-driver: seeded MOVE rows must be NoCondition (measured)

Owner spec 15:25 ("one frame before issue a move to the coordinate, then a build
next frame") implemented as a stay-section driver that watches the MH builder's
live velocity and, one frame of travel before closest approach to the site,
re-seeds the worker's book with [Move(site), Wait{bank}, BuildHatchery{queued}].

Measured law (brs_pool13_mh12_past3_bank220): a Move row seeded with
NoCondition=false is POSITION-GATED — it only passes within PositionTolerance of
its point. The builder's line passes 0.255u off the site center vs tol 0.25, so
the row never passed: the worker ran out its old thru order, stopped (DRONE NO
ORDERS f1022, curInstrIdx=0, row never issued). Fix: NoCondition=true on the
seeded move (choreography rows pass every gate). Verified brs_pool13_mh12_past4:
bank220 fire f1006 (spd 0.176 held through the redirect, no taper) → BUILD
issued f1006 (bank 320 ≥ 300) → SUCCESS f1008 (non-past 0.528 champion: f1009).
bank100: fire f796 → parked at site → bank gate f980 → BUILD f980 → SUCCESS f981.
Driver gate: along-track distance ≤ spd*1.25+0.02 with perp corridor ≤0.3 (raw
point-distance gate missed by 0.015 in past2 — the deposit→thru line passes
~0.25u off the site center).

### Thru-depth sweep at the MH12 site (measured 2026-12-10)

Depth 1.584 vs 2.0 past the site — IDENTICAL fire frames (bank220 f1006,
bank100 f796) and identical bank220 build (SUCCESS f1008). Depth past ~1.4u
buys nothing: the past driver is ALONG-gated (fires ≤ ~1.4 frames before
closest approach) and both depths leave the worker at cruise 0.176 through the
fire frame. What depth changes is the run LINE: the leg starts at the worker's
ACTUAL deposit landing, not the G point the thru is aimed from, so deeper
thrus rotate the line slightly — 2.0 puts the site 0.314u off (0.3 gate missed,
book stalled, worker idle f1025+), 1.584 puts it 0.253u off. Perp corridor
widened 0.3 → 0.35 (safe: only the run leg passes within 0.35u of the site).
Redirect leg travels ~0.39u ≈ 2 frames; spd stays 0.176 on the redirect frame.
bank100 observed a 4-frame-early bank gate at 2.0 (build f976 vs f980) — almost
certainly worker-repulsion noise from the microscopically different f684+ path,
not depth; bank220 (the champion gate) is frame-identical.

## 2026-12-10 — RAW GATHER KEEPS THE CARGO: a carrying worker SMART-ed onto a mineral walks to the MINERAL holding its load (measured, brs_pool13_mh12_s2ta fix1 trace)

CORRECTS the "deposit law" note written an hour earlier — that inference was
wrong. The first run's f830 1184->16->1183 churn coincided with carrying=FALSE
in the instruction trace (the seed latched S2 AFTER its SB load was deposited);
no forced deposit ever happened there.

The fix1 trace is unambiguous: S2 seeded CARRYING at the SB pickup edge (f908),
[0] SMART-ed M42 — and the mineral buff stayed ON continuously from f908 to
f2619. S2 walked the full ~110u to M42 STILL CARRYING (1183 the whole way,
one 8f 1184 blip at the start), could not harvest on arrival (engine re-planned
a return only ~5f later, f1786), walked all the way back, and deposited at the
hatchery at f2620. A raw HARVEST_GATHER/SMART order on a mineral target does
NOT force a deposit the way a UI right-click does — the worker keeps its cargo
and walks to the target.

Consequences, all measured:
1. The mineral-walk-while-carrying mechanic the owner's 16-T4G books rely on
   is engine-real: the walk to M42 holding cargo is exactly what happens.
2. A RequireCargo return row behind a mineral-walk row FIRES when the release
   gate passes while the worker still carries — the east-of-returners release
   at ~(17,13.5) works as the owner designed it.
3. The S2TA runaway (f903->f1819, first run) was NOT a deposit-law artifact:
   the walk simply fired EMPTY because the seed latched S2 post-deposit, and
   the RequireCargo return row then held (the brs_pool388c law) until the
   worker picked up at M42. The fix is the seed, not the book shape: latch
   the worker's OWN pickup edge (carrying buff + near the mineral).
4. Failure mode to avoid: a carrying worker mineral-walked to a far mineral
   that it is then RELEASED at cannot harvest — it stands holding cargo until
   the engine re-plans a return (~5f at the mineral, then a full walk back).
   Never release a carrying walk at a far mineral; release mid-path (the
   east-gate) so the return leg starts from the crowd's edge.

## 2026-12-10 — A queued walk chained behind the book's OWN q=false return can die; re-issue q=false at the deposit edge (measured, brs_pool13_mh12_s2ta fix2)

fix2 book: [2] Return SMART q=false and [3] TA walk SMART q=true issued the
SAME frame (the east-gate release). The return executed (deposit f1037), but
the queued TA walk never manifested — S2 was framework-reassigned to SB and
mined the SB face f1175+ (stable SB cycles with ZERO further book commands;
the parked hfWait held at idx=5 because TA was solo — no active-harvester
count). TA was SOLO at the time (T1 alone; T2 had left as the MH builder at
f830), so an engine occupancy bounce did not apply — the queue simply did not
survive/activate behind the book-issued return.

The fix1-proven alternative: fire the harvest leg q=FALSE at the deposit
frame — a plain non-gated Wait passes on the cargo-handoff edge
(CargoReturned), and the q=false gather in the same pass replaces whatever
the framework assigned (fix1: f2620 deposit-frame q=false TA walk -> TA
mining f2738+, clean 107-112f cycles).

Also measured (fix2): the east-of-returners release can overshoot — the gate
needs a CARRYING worker assigned to the mineral, and the departed MH builder
(T2, still in TA's assigned set) was the only carrier for ~70f, so S2 walked
~8u past the base (released f999 at (24.4,16.5)) before the gate passed. The
return leg still completed from there (~40f back to the hatchery). If the
overshoot matters, gate on the mineral's CURRENT pair (exclude departed
builders) or cap the walk with a position term.

## 2026-12-10 — OCCUPIED-FACE BOUNCE: a gather arrival while the mineral's active harvester is at the face gets engine-re-targeted to a free mineral (measured, brs_pool13_mh12_s2ta fix3)

fix3 WorkerObservation records: S2's TA walk (q=false, issued f1037 at the
deposit) walked ORDER-TARGET TA the whole way — and 1-3f after reaching the TA
face (f~1098, T1 mid-harvest, pickup due f1115) the engine re-targeted the
order to SB. S2 walked west to the SB face and mined SB f1176+. Zero bot
commands at the retarget frame — pure engine behavior. Fix1's landing worked
only because T1 happened to be MID-RETURN at S2's arrival (T1 pickup f2692,
S2 arrived ~f2700): a free-window arrival parks as the second worker and the
pair forms.

Laws:
1. Arrival timing is the lever: the face is free during the partner's return
   window (~62f of T1's ~105f solo cycle on TA). Gate the transfer walk on
   the partner's active-harvester count (hf20: fires ~22f before the flip;
   the ~58f walk then lands ~37f into the 62f free window, parked ~25f
   before the partner resumes).
2. A QUEUED walk chained behind the book's own q=false return can die
   (fix2); re-issue q=false at the deposit edge.
3. The framework reassigns a book-parked worker whose order died (S2's
   steady SB cycles with zero book commands) — a parked book is not a
   parked worker; if a leg's order fails, the framework takes the worker
   back within ~140f.

---
## 2026-12-10 brss2ta fix5/fix6: the S2->TA transfer (verified) + the hf43 rotation stall

CORRECTION to the fix3/fix4 laws above: the "~62f free window / hf20 fires
~22f before the flip / solo harvest 0->43" figures were WRONG (fix4
misread a short first cycle). fix6 trace (worker_commands_BabyShark_
20261210192115) measured T1's true solo TA cycle: harvest ~65f (f1069->
f1115), FREE window (flip -> walk-back arrival) only ~35f (f1115->f1150),
cycle ~105-107f. An occupied-face arrival bounces (fix3 f1098, fix4 f1165,
both re-targeted to SB by the ENGINE, zero bot commands at the retarget
frame); a free-window arrival parks as the second worker (fix1 f2700 =
flip+8).

fix6 transfer chain (all verified in the trace):
f908 S2 latched carrying on the SB pickup edge -> M42 walk (raw gather
keeps the cargo, transparent) -> east-of-returners gate released f1000
(carrying) -> return fired -> deposit f1037 -> stage MOVE f1038 -> stage
position hold passed f1080 -> TA-FREE gate passed f1116 (the frame after
T1's f1115 flip) -> pounce SMART (q=false) -> S2 parked on TA, first
pickup f1173, steady ~105-111f TA cycles in rotation with T1 (pickups
f1284/1389/1494...). T1 unchanged on TA (f1222/1330/1435...). Production
ladder unaffected: MH f1006, drone f1034, overlord f1230, zergling f1339.

New laws:
4. A NoCondition MOVE is FIRE-AND-FORGET: the book consumes it and keeps
   cascading in the SAME frame (fix5: rows [4][5][6] all consumed on the
   deposit frame — the gate's pass was spent before the worker's body was
   in position). Any timing gate after a NoCondition MOVE must be
   separated by a gated POSITION hold.
5. Position-hold recipe (the anchor pattern): Wait with LiteralX/Y +
   PositionTolerance>0 + RequireHarvestFrames=0 + TargetId=0. TargetId=0
   keeps the harvest-frames clause inert (it requires TargetId != 0), and
   RequireHarvestFrames=0 makes it a gated wait so the deposit-frame
   cargo-handoff edge cannot leak it. Position is the ONLY pass.
6. A plain MOVE leg can DIE against a transparent partner: fix5's west
   stage path crossed the TA->hatchery corridor, T1 resumed at the face in
   S2's path, and the move ended 1.2u short at f1088 (order gone, ability
   -1). Stage points must stay on the SAME side as the leg's origin (the
   fix6 stage point is EAST of the corridor, deposit-landing side). A raw
   gather SMART walk is transparent and collision-immune (the f916 M42
   law) — prefer SMART legs over MOVE legs through traffic.
7. The HarvestReleaseGate's DEFAULT 32-frame accumulated clause fires
   ~33f before the flip — inside the owner's >15-frames-remaining
   SMART=wander ban (2026-12-07 13:43). For flip-release use
   HarvestReleaseFreeOnly=true (passes ONLY when the mineral has no active
   harvester = the flip / mid-return).
8. ** hf43 STALLS UNDER 2-WORKER ROTATION ** (the big one, measured with
   a gate diagnostic): with two workers sharing a mineral, each turn is
   ~50-60f and the ACTIVE HARVESTER'S COUNT PEAKS AT ~24 — the returning
   partner's repulsion bump (pin&burst physics) plus harvest-position
   jitter resets the tracker's 0.05u stationary count. Solo turns (~65f)
   still reach 43, so a RequireHarvestFrames=43 loop gate is ONLY VALID
   FOR SOLO OCCUPANCY. In fix6 BOTH books (S2's transfer loop AND T1's
   champion loop) parked at their hf43 rows from ~f1238 to endgame and the
   workers ran engine-default cycles (~105-111f) with near-zero book
   commands. T1's champion book was NOT changed (owner's established
   profile); S2's book rows after the anchor are the champion loop
   verbatim and inherit the same stall. Fix direction for rotation books:
   gate the loop on the worker's OWN pickup edge (PreviousAbilityId=1183 /
   TargetAbilityId=1184 flip-wait) instead of the mineral's harvest count.
9. B1'S ACTUAL MINERAL (brs_mh12_b1, 2026-12-11): in the Pool13-MH12
   profile B1 (W7, tag 4353949697) mines 3-SA at (14.00,10.50) tag
   4307288065 and flips carrying f895 — the owner's "B1 Flips f900". B1 is
   NOT on BA (10.00,14.50) despite the older rotation-plan notes. Any
   B1 choreography must resolve the mineral live from B1's runtime book,
   never from a label assumption. Full mineral layout (seed=2 start 0,
   hatchery 16.5,16.5): 1-TA (17,10.5), 2-TB (16,9.5), 3-SA (14,10.5),
   4-SB (11,11.5), 5-BB (10,12.5), 6-BA (10,14.5), 7-YB (9,15.5),
   8-YA (10,16.5).
10. OWNER'S B1 GEOMETRY, LITERAL (brs_mh12_b1; corrected 2026-12-11
    08:28 — the owner rejected the tangent substitution): the aim is
    hatch+(0,aimn) — "Move to 5u North off the Hatchery" — NOT a computed
    tangent. The return gate is the pool deposit-circle law (2.75 +
    --brspoolretdist) around the hatchery center and fires wherever the
    worker's ACTUAL route crests the circle ("at the apex next to the
    Hatchery") — on a line that crosses the building the engine routes
    around the footprint and the gate fires at the route's crest. The
    straight-line dMin is telemetry only, never a reject: the owner's line
    is the test. (The earlier tangent construction ran clean — latch f892
    -> deposit f936 -> build f1095 — but it was my geometry, not the
    owner's, and was removed.)
11. NO FIXED HATCHERY AVOIDANCE RADIUS (brs_mh12_b1 runs 2-3): run 2's
    worker was pushed up to 1.25u off a line passing 3.125 from the
    hatchery center — first read as an avoidance radius ~3.6-3.7. Run 3's
    exit leg tracked a line passing 2.8-3.1 from the center at full cruise
    0.176 with zero push. Conclusion: the push was a TRANSIENT WORKER
    COLLISION in the west corridor, not terrain. Position gates on
    center-distance circles must tolerate transient deflection (the run-2
    gate at r+0.12 never fired after the push; the f980 aim1 stop + engine
    walk-back cost ~90 frames before the fallback completed at f1157 vs
    the clean run 3's f1095).
12. B1 RUN-3 TIMING (brs_mh12_b1 run 3, tangent build — superseded by the
    literal-geometry book): latch f892 -> deposit f936 -> MH f1095.
    Frame budget: 8f order latency at the pickup + 18f standstill ramp +
    5f cruise to the gate + 11f SMART return (matches the owner's 8-10f
    hatchery smart) + 15f SECOND ramp on the exit leg (the deposit ends at
    a standstill; a move issued on the deposit edge ramps from 0) + 30f
    exit cruise + 2f hold/thru chain + 106f east run (18.8u at 0.176) + 2f
    snap/build. Standing lessons regardless of the aim shape: seed the
    builder book so the carry move chains BEHIND the champion loop's own
    flip move (kills the standstill ramp), and expect a full re-ramp after
    any standstill deposit (issue the next leg SMART-gather-style or
    accept the ramp).

13. THE LABEL SERVICE MUST SAY WHAT THE SCREEN SAYS (owner 2026-12-11
    09:05, "The label service better say the same thing as what my screen
    says" — after the owner's "NO!" at the run-4 replay): under
    --brslabeltest the DISPLAY map (BabySharkMiningManager flip68
    override) showed 4-B2/5-S1/7-B1/8-S3, but the FINAL-label registration
    (TeamLabelRegistrationHelper Blackrock SW canon) still assigned the
    old seats (W8="B1", W7="B2"). GetTag("B1") therefore returned W8's
    tag, and the MH12-B1 builder book drove the worker the screen calls
    8-S3 (latched at 3-SA f892) while the real 7-B1 (W7, whose book mines
    BA tgt=4300734465) kept mining BA untouched. The registration now
    applies the same swap as the display map (W4=B2, W5=S1, W7=B1,
    W8=S3) so service and screen agree. RULE: any label rename the owner
    asks for must land in BOTH maps — a display-only swap is a false
    label to every GetTag consumer. Verified side effect scope: the only
    GetTag consumers for the swapped labels are the MH12-B1 latch ("B1")
    and its Y3 lookup (unchanged); all books are keyed by start label.
14. B1 IS THE BA MINER (brs_mh12_b1_run4 instruction-list evidence): the
    labeltest 7-B1 book (W7) is f0 2u north, f7 to the B1 stand +0.2E
    +0.1N, f15 SMART on BA (4300734465), then the BA speed loop
    (holdReturnForCargo, waitForFree) — B1 flips BA in the f900 area
    (owner: "B1 Flips f900"), sharing BA with 12-B3 as the partner. Any
    "B1" choreography latches B1's pickup edge CARRYING (buff 271/272) at
    >= --brsmh12b1from (890) — never a label assumption about which
    mineral, and now never the wrong worker.
15. STEP-BY-STEP BOOK BUILDING (owner 2026-12-11 08:51 "do 1, Only 1...
    let ME step thru it. DO NOT RUN A TEST, PUT IT IN THE PROFILE"):
    when the owner asks for one leg of a choreography, seed EXACTLY that
    leg — the MH12-B1 book is ONE row (Move to hatch + --brsmh12b1aimn
    north, RequireCargo, NoCondition) and TERMINATES; no return gate, no
    exit leg, no thru, no Y3 M42 walk (all step-2+ material, removed).
    The owner steps through in VS and issues the next leg only after
    verifying the current one. Do not append "obvious next rows".

16. Y3 ANCHOR DOUBLE-SMART (owner 2026-12-11 09:26): during the B1 MH12
    builder test, Y3 is parked on YA by BUILD-LEVEL SMARTs at ABSOLUTE
    f912 and f922 ("so that it stays on YA") — the SMART makes it an 1183
    waiter (transparent for passes) and the f922 re-issue re-anchors it
    after the engine's ~15f waiter re-path (the 12-07 wander law). Same
    mechanism as the earlier Y3 M42 walk (raw action, fired once per
    scheduled frame, log line per fire). YA tag resolved from Y3's OWN
    runtime book TargetIds (worker-knowledge law — the label service's
    mineral map can hold another start's "YA").

17. FRAME-GATED RETURN CONSTRUCTION (owner 2026-12-11 09:35 "f932 return
    Cargo and then issue a move to 3E 6N of the Hatchery"): a return that
    must fire on an ABSOLUTE frame from an arbitrary position (B1 mid-
    flight on the north line at f932) is a Return row with
    NoCondition=true + RequireFrame=N + RequireCargo=true — the
    NoCondition bypass clears the position gates (executor law line ~2988:
    NoCondition + RelativeFrame<0 => positionSatisfied=true), the
    absolute RequireFrame floor (line ~2932) holds the row until N, and
    the RequireCargo mirror re-vetoes it if empty. A distance-gated
    return (DistanceReturnRow*) CANNOT do this — its gate closes on
    proximity to the mineral/townhall and would never fire 5u out at the
    apex. The follow-up move goes behind a gateless Wait release row (the
    deposit-edge pattern from the old 8-row book) so it fires the frame
    the deposit hands off. Sweep flags: --brsmh12b1retframe=N,
    --brsmh12b1exite=X, --brsmh12b1exitn=Y (defaults 932 / 3 / 6).

18. BOOK-EXHAUSTED WORKERS GET RECLAIMED BY STEADY-STATE JIT (owner's
    09:46 stepped trace, worker_commands_20261211094607): with the step-1
    book (single north move), B1 latched carrying f893 at BA, walked the
    north line — and at f933 the steady-state mining manager issued an
    UBOOKED 1184 return and sent B1 back to BA, because the book had
    already terminated. The owner's f932 return-cargo leg exists precisely
    to make that return intentional. RULE: a step-by-step book must keep
    at least one unconsumed row ahead of the worker for the whole window
    being choreographed, or the JIT will repossess the worker. Verified
    trace timeline (label fix confirmed live): B1 = tag 4353425409,
    label "B1", flip/pickup f893 at BA face (11.35,14.72), north-line
    cruise ~0.11-0.16 u/f, unbooked JIT return f933, deposit at the NW
    rim f934-935, walk continued empty toward the aim.

19. THE S3 BUILDER TEST IS THE B1 TEST'S MIRROR (owner 2026-12-11
    10:23): after the B1 champion was verified (MH observed ~f1051,
    profile saved as "Blackrock SW Teal B1 1051 MH (step)"), the B1 test
    was rolled back to test 8-S3: "When S3 flips on f900 give it a move
    to 8 East of the Hatchery" — one row, MoveRow(hatch+(8,0))
    NoCondition + RequireCargo, latched carrying at >=
    --brsmh12s3from (890; --brsmh12s3 / --brsmh12s3east=N). ROLLBACK LAW:
    "B1 and Y3 return to the previous assignments they had before the B1
    test" — the B1 latch and the build-level Y3 SMARTs live entirely in
    the --brsmh12b1 branch, so rolling back is REMOVING THE FLAG: B1 (W7)
    keeps its labeltest BA book, Y3 (W9) keeps its labeltest NW-hug/pin
    book, no build-level SMARTs. S3 = the SCREEN label 8-S3 = W8 (the
    labeltest registration maps W8="S3"; GetTag("S3") agrees) — it mines
    SB (tag ...585, first-mineral evidence: its own book + f0 trace
    [1183] on SB). The S3 latch resolves S3's mineral from S3's own
    runtime book for the log only (the step-1 move targets no mineral).
    Profile: "Blackrock SW Teal MH12 S3 champion (step)".

20. S3 STEP-2 (owner 2026-12-11 10:41): the S3 book's aim moved off the
    pure-east line to hatch+(8E, 1.5N) = (24.5, 18.0) and gained the
    frame-gated SMART return at ABSOLUTE f933 (--brsmh12s3north=Y,
    --brsmh12s3retframe=N; the 10:37 "1u N" intermediate default was
    corrected before it was ever wired into the book — the north offset
    shipped dead in that turn, a miss). The return row targets S3's own
    mineral (resolved from S3's runtime book by the latch, passed into
    TryBuildMh12S3Book; the book build FAILS without it — same contract
    as the B1 return). Same NoCondition + RequireFrame construction as
    the B1 f932 return (law 17).

21. S3 LAST-LEG CALC FROM RETURN TELEMETRY (owner 2026-12-11 11:13/11:19):
    the 11:11 trace gave: return issued f933 from (18.10,13.78), deposit
    f936 at (17.93,14.06) — only 3f because S3 was already inside the
    deposit circle (the 8-10f smart law is for longer approaches; a
    return SMART deposits the frame the worker is in range). Deposit ->
    site (32.5,22.5) = 16.84u = 96f at 0.176 + 18f standstill ramp ->
    site pass ~f1050 = B1's 1051. The booked last leg mirrors B1: exit
    move on the deposit edge (the exit aim REUSES the 1.5N/8E point — it
    lies ~on the deposit->site line, slopes 0.579 vs 0.562) + absolute
    thru at f955 (ramp end) -> (33.87,23.30) = site + 1.584u on the
    exit-aim->site line. The S3 latch sets _stayMh12BuilderTag so the
    --brsmh12past driver snaps MOVE+BUILD for S3 like it did for B1.
    Sweep: --brsmh12s3thrframe=N (default 955).

22. POOL-START DRONE IN THE MH12 PROFILE (owner 2026-12-11 13:02 "As
    soon as the Pool Starts Morph a drone because we have 55 after S3
    starts MH so we would have 5 with a drone on the way"): the MH12
    profile suppresses ALL post-pool morphs (the stay-drone-first and
    overlord beats carry an explicit !Mh12 term from the 12-10 13:07
    "no Overlord or Drones" spec), so the bank sat at 55 after the MH's
    300 spend. The new --brsmh12pooldrone beat commits 50 to a drone at
    the FIRST bank>=50 after _stayPoolObserved — gated on the pool latch
    so it can NEVER fire before the pool (a pre-pool morph would steal
    the pool's 200; "as soon as the pool starts" therefore lands at the
    first 50-bank frame after the spend, ~f490 in the champion).
    Larva-addressed TRAIN_DRONE (the f0-morph law). Stops at
    _stayMh12Logged (the MH-observed latch) so it can not double with
    the post-MH s2ta ladder drone (separate _stayMhPoolDroneIssued
    state; that ladder is S2Ta-gated anyway). Arithmetic: champion
    income f388->f1051 ~355, minus this 50 = 305 >= 300 at the build —
    MH build frames unchanged, bank lands at ~5 with the drone on the
    way. No label/rally on this egg (owner asked for the morph only);
    the kept f0 egg remains 13-T4, rallied TB.

23. POOL-START DRONE RE-GATE (owner 2026-12-11 13:08 "That Broke S3
    Building the MH"): law 22's gate (_stayPoolObserved, drone at the
    first bank>=50 after the pool spend ~f490) BROKE the MH build. The
    13:06:47 telemetry shows the mechanism end to end: S3 hit its f892
    SA pickup edge, but the latch needed bank>=220 (--brsmh12bank) AT
    THE EDGE — the drone's 50 spend (morph ~f490) dropped bank under
    220 exactly there, so the latch missed the champion edge and fired
    ~f1007 at a late SA edge. The book's ABSOLUTE frame floors (return
    f933, thru f955, NoCondition+RequireFrame) had ALREADY PASSED, so
    the rows fired instantly out of position: S3 walked to the aim
    (24.5,18.0) and STOOD THERE CARRYING at f1090, never made a clean
    pass at the site, and the MH never got built. LAW: a fixed-bank
    seed gate and an early economy spend are COMPETING CONSUMERS of the
    same bank — any spend scheduled between the pool and the seed edge
    can push the bank under the gate and delay the latch past the
    book's absolute floors. Two repairs were possible: (a) lower
    --brsmh12bank to 170, which changes the owner's early/late probe
    semantics — REJECTED, not our call; (b) re-gate the drone on
    _stayMh12Seeded (fires the frame AFTER the builder book seeds,
    ~f894 with bank ~270) — ADOPTED: champion latch timing untouched,
    drone still ~400 frames before the MH, arithmetic unchanged
    (income ~355 minus 50 = 305 >= 300 at the build, bank lands ~5
    with the drone on the way). RULE: in a build with absolute-frame
    books, economy spends must be sequenced AFTER the latch they fund,
    never before it.

24. POOL-DRONE EARLY VARIANT (owner 2026-12-11 13:29 "put that in a
    profile" — stepping the 13:08-rejected alternative): law 23 rejected
    lowering --brsmh12bank to 170 as "not our call"; the owner called it.
    New flag --brsmh12pooldroneearly switches the pool-drone beat's gate
    BACK to _stayPoolObserved (drone at the first bank>=50 after the pool
    spend, ~f490 — the owner's original "as soon as the Pool Starts"
    timing) and is safe ONLY paired with --brsmh12bank=170: the 50 spend
    leaves ~220 at S3's f893 SA pickup edge, clearing 170 with ~50 margin,
    so the latch keeps the champion edge and the book's absolute f933/f955
    floors stay live. Profile "Blackrock SW Teal MH12 S3 pooldrone early
    (step)" = the champion flags with bank 170 + pooldroneearly; the
    champion profile keeps the law-23 seeded gate at bank 220. Same payoff
    both ways: bank lands at ~5 with the drone on the way. RULE: the
    early gate without the bank-170 pairing IS the 13:06:47 break — never
    run pooldroneearly at bank 220.

25. POOL-DRONE ASSIGNED TO TB (owner 2026-12-11 13:48 "The new drone that
    we just morphed assign it to TB"): the --brsmh12pooldrone egg is
    latched (first egg that isn't 13-T4's — the f0-morph law), labeled
    14-T4, and rallied to the live TB mineral via RALLY_MORPHING_UNIT —
    the hatched drone auto-mines TB (the 13-T4 keep-egg precedent, same
    map-data TB resolution, tag never hardcoded). Timing per variant:
    early profile egg ~f490 -> hatches ~f870 (BEFORE the f893 latch —
    the owner steps it to watch for choreography collisions);
    champion profile egg ~f894 -> hatches ~f1290, past the f1100
    suicide, invisible in the current window. The label "14-T4" was my
    pick for telemetry symmetry with 13-T4 — rename on request.

26. RALLY REJECTED — THE HATCHED DRONE NEEDS A BOOK (owner 2026-12-11
    14:06 "do Not rally It takes the next available mineral no matter
    where you assign it. It needs a Mineral Walk to SA to move thru T2
    and angle around TA then a move to TB in order to avoid other
    workers and fit in the pocket. First try f788 Mineral Walk to SA
    then move to TB harvest point f806. Smart on TB f830"): law 25's
    RALLY_MORPHING_UNIT assignment was deleted — the owner's stepped
    evidence is that a rallied hatchling takes the NEXT AVAILABLE
    mineral regardless. The 14-T4 assignment is now a three-leg book on
    the HATCHED drone: (1) the hatchling is latched the frame the egg
    leaves the raw units with a drone within 2.5u of the egg's recorded
    spot (the T4-GAS latch verbatim) — the label service is a plain
    tag<->label map and does NOT follow egg->drone morphs, so the
    14-T4 label is re-recorded to the hatchling; (2) the book seeds
    ONLY once Settings.RuntimeWorkers has the hatchling's assigned
    entry (the executor walks ASSIGNED workers only — the T4-GAS law),
    only while the runtime book isn't already ours and the drone isn't
    carrying (a re-seed can never reset an in-progress trip); (3) the
    book = GatherRow(SA) NoCondition+RequireFrame=788 (mineral-walk
    transparency thru T2 / angled around TA), MoveRow(TB map-data spot)
    NoCondition+RequireFrame=806, GatherRow(TB) NoCondition+
    RequireFrame=830 (the SMART lands the pocket harvest — parks on T2
    if TB is busy, the normal busy-mineral arrival rule). All rows
    absolute floors that have already passed fire in order on the next
    pass, so a late onboard seed is harmless. Sweep:
    --brs14t4walkframe=N (788), --brs14t4movframe=N (806),
    --brs14t4smartframe=N (830). f788 presumes the EARLY profile
    (pool388 is frame-triggered: morph ~f390, hatch ~f780); the
    champion profile's egg hatches ~f1280, past the f1100 suicide —
    sweep the frames for it when the window extends. LAW: zerg rally
    points do NOT pin a hatchling to a mineral — a hatched drone's
    assignment is choreography (mineral-walk + move + SMART), not a
    rally.

27. THE HATCHLING WAS NEVER ASSIGNED — SELF-ONBOARD (owner 2026-12-11
    14:22 "It did not work, I think the id changed and it got no book it
    went to SB"): the 14:17 telemetry shows the hatchling (tag
    4363124737, label 14-T4 — the egg->drone label re-record DID work;
    the id change was handled) walking to SB under ONE raw 1183 from
    f785-823, never a book row. Root cause: the book executor walks
    ASSIGNED workers only (BabySharkMiningManager's loop iterates
    _mapData.AssignedWorkers[startIndex]; a RuntimeWorkers entry alone
    is never walked), and the hatchling NEVER GETS an assigned entry:
    OnboardNewTempDrones (BabySharkBuildManager, IsMagannatha5x5Rotation
    defaults true) skips it — W-B3/W-S3 of the canonical twelve
    pre-inflate onboardedCount to 2, 13-T4's hatchling (new drone #1)
    takes the B4 spec slot, and the pool-drone is [TEMP DRONE SKIP]
    beyond the specs, left unseeded to the engine's default mining.
    LAW 26's "wait for the assigned entry" gate could therefore never
    pass — a wait with no satisfier. FIX: TryOnboard14T4 mirrors
    OnboardTempDrone (private build-manager machinery, unreachable
    from the build): the team assignment entry (role T4 — not an
    onboarded temp role, never shifts the spec count) + the
    AssignedWorkerDto record (one CLONED TB template target) + the TB
    book via SeedBook, all resolved from this game's map/assignment
    data (false + the concrete missing data when the TB template/team
    is absent — no invented target). After the self-onboard the tag is
    in `assigned`, so the temp onboard's known-tag check stops the
    [TEMP DRONE SKIP] log. Unchanged: no re-seed while carrying (a
    re-seed can never reset an in-progress trip); the B1/S3 books; the
    champion latch.

28. 14-T4 = S3'S REPLACEMENT ON SA (owner 2026-12-11 16:43 "14-T4 Should
    replace S3 as the mining pair on SA. We can retire all Blackrock
    Profiles except this one. 14-T4 should probably Start as an 'S'
    worker. It seems like a different Larva also had 14-T4, 15-B4 should
    have been a T4 instead. I don't think we have control over which
    larva morph. We may need to see what observation shows at the
    morphing egg."):
    (a) PROFILES: retired every Blackrock profile in launchSettings
    except "Blackrock SW Teal MH12 S3 pooldrone early (step)" (27
    deleted; the 12 Magannatha profiles stay — the order named only
    Blackrock).
    (b) THE BOOK: TryBuild14T4Book is no longer the three-leg TB
    assignment — it is the SA partner speed loop (AppendSpeedLoopTail's
    exact SA row shapes: hf43 wait on SA's active harvester = S1's
    count -> queued flip -> distance return with RequireCargo TRUE (the
    stay7 walking-in-pair hold — 14-T4 arrives empty, the bare return
    would early-consume on S1's count) -> queued chain -> partner-
    trigger gather -> jump), prefixed by the owner's f788 mineral-walk
    transit to SA. --brs14t4movframe/--brs14t4smartframe are retired
    (wired, unread). S3's own book is UNTOUCHED — the owner did not say
    where S3 goes; until then S3 still mines SA until its f893 MH12
    builder latch, so SA runs a third parked worker for ~f788-893.
    (c) S WORKER: the self-onboard registers role/FinalLabel "S4" (an
    onboarded-temp-role NO — never shifts the spec count) with the SA
    template target; the label-service label stays "14-T4".
    (d) 15-B4 -> 13-T4: the temp onboard relabels 13-T4's hatched drone
    "15-B4" (the B4 spec slot — W-B3/W-S3 of the twelve pre-inflate the
    count to 2 and 13-T4's hatchling takes slot 3). A new latch
    re-records the label to "13-T4" the frame the kept egg leaves the
    raw units (drone within 2.5u of the egg's spot). The assigned Role
    stays "B4" — renaming it would de-inflate the temp count and risk
    a re-onboard race on the next new drone.
    (e) MORPH OBSERVATION: the pool-drone TRAIN_DRONE log now carries
    the eggs list (tag/pos/buildProgress) at issue, a 14-T4-MORPH trace
    logs every egg for the 6 frames after (the f0-morph law is
    visible: which larva the game actually picked), and the 14-T4 egg
    latch logs buildProgress + all eggs.

## 2026-12-12 00:27 — LAW 29: NO FAKE LABELS EVER (owner: "THIS NEEDS TO BE THE LAST TIME")

Owner rule, verbatim core: "NEW RULE, no fake labels ever. Do not label larva or
eggs. When build sees a worker from observation without a label then it can give
the next role."

Why (the 15-B4 -> 13-T4 corruption, measured across 2026-12-11): the build
manager's third temp spec labeled Blackrock's 13-T4 hatchling "15-B4"; the build
then re-labeled the same drone "13-T4" on hatch — one drone, two names, two
assignment systems disagreeing, and a label service that is a plain tag map (it
does NOT follow egg->drone morphs — a label on an egg rots on a dead unit the
frame the tag dies).

The law:
1. NEVER SetLabel on a ZERG_EGG or ZERG_LARVA. The tag dies at morph/hatch.
2. The ONLY labeling path: a WORKER seen in observation WITHOUT a label gets the
   next role (`{N}-T4` series in the Blackrock stay block, scan gated on the S1
   probe so the canonical twelve can never be re-labeled during f0 seeding, and
   on AssignedWorkers so a canon worker whose label hasn't landed yet is skipped).
3. The rule sits at the top of the stay block, exactly where the fake labels
   used to be placed, with the comment header quoting the owner — read it BEFORE
   adding any SetLabel.
4. Egg latches may still record an egg's TAG/spot (the TB rally needs a live tag
   to address) — recording is not labeling.

Cleanup executed with this law (all grep-verified, build 0 errors):
- BabySharkBuildManager.OnboardNewTempDrones: the B4 temp spec DELETED
  (tempSpecs is now 13-B3/BB, 14-S3/SB). Consequence: Magannatha's third temp
  drone (the old 15-B4) is now [TEMP DRONE SKIP] — it morphs but carries no
  book (default-mines); the TwelvePool staging counts were left unchanged.
- BlackrockSwTealBuild: all five egg/hatchling SetLabel sites removed
  (pool-drone egg, 14-T4 hatchling re-record, 13-T4 kept-egg, the 15-B4 -> 13-T4
  bandage block — whole block deleted with its fields _stayT4EggX/_stayT4EggY/
  _stayT4HatchlingRelabeled — and the legacy drone-#2 "T4" egg label, which had
  zero readers). The unlabeled-worker scan is the only SetLabel left in the file.
- KNOWN DORMANT RISK reported, not silently fixed: --brst4gas + --brs13t4keep
  would now hand the T4G spec to the FIRST new drone (the kept egg's hatchling)
  instead of the gas drone. Untested, unprofiled.

## 2026-12-12 01:16 — LAW 29 AMENDED: the no-15-B4 rule is scoped BY BUILD ORDER

Owner correction: "Magannatha better not be a consequence, Nor should this
maps NE Start location. NE will have different worker assignments, so does a
different map. Magannatha is a different build order. Worker assignment is by
Build Order."

The 00:27 "NO WHERE IN ANY PIECE OF CODE SHOULD THERE EXIST A 15-B4 YET"
applies to the BLACKROCK SW TEAL BUILD ORDER — not globally. Implementation:
OnboardNewTempDrones restores the full three-spec chain (13-B3/BB, 14-S3/SB,
15-B4/TB-or-YB-by-start) for every build order, and SKIPS the B4 spec only
when Settings.BlackrockSwTealBuildMode is set. Per-start variation inside a
build order stays data-driven (the b4MineralLabel startIndex branch); a
different map/start has its own assignments through its own build order.

LAW 29 (no fake labels: never label a larva or egg; label only a worker seen
from observation without a label) is UNCHANGED and remains global — it is
about the label service mechanics (tags die at morph), not about which roles
a build order assigns.

## 2026-12-12 — LAW 30: the SIMPLE BOOK build-order model (owner 02:05/02:19)

Owner: "A build order has ONE STARTING LIST of commands for workers to follow
which the mining manager executes. A new test or idea is a new build order.
Every profile should be a separate build order list of commands that the build
manager loads on frame zero." Conditions: Frame, Position, Bank. For the first
30 seconds of a game the enemy cannot reach our base (672 frames at most if
they sent their workers on frame 0) — the opening book is EXACT FRAMES.

Implementation: BlackrockSwTealOpeningBuild (Builds/BlackrockSwTealOpeningBuild.cs)
— the frame-0 state of the champion profile "Blackrock SW Teal 14-T4 SA (step)"
with the 42-flag pile collapsed into inline constants. NO flags, NO per-frame
state latches, NO flag-gated branches. Profile: "Blackrock SW Teal Opening
(step)" = --blackrockswteal --brsopening --brslabeltest --brs13morph
--brs13t4keep --stepfrom=0. --brsopening implies BlackrockSwTealBuildMode +
Flip68BuildMode (manager gates, the 13-T4 egg drawing at MiningManager:746,
and the canon role labels in TeamLabelRegistrationHelper:518 all key on them).

Scope = the OPENING ONLY: the f0 13-T4 morph (kept egg, latched from
observation, rallied to TB), the 12 workers' books (labeltest seat
composition), T3's bank-200 Spawning Pool build row, the NO-FAKE-LABELS
unlabeled-WORKER scan (13-T4 onward). NOT included (the NEXT build orders,
never layers on this one): Macro Hatchery, 14-T4 onboarding, the production
ladder, the rotations.

The old BlackrockSwTealBuild keeps its flags and stays untouched for the old
profiles. Changing a constant in the opening class IS a new build order per
the owner — edit deliberately.

## 2026-12-12 — LAW 31: the flip-leg move-thru MUST be calculated when the worker is off-line (owner 19:44)

Owner: "Do not do Stupid Stuff. The Worker MUST GET A SMART BEFORE THE MINERAL
IS FREE. The collection of the Mineral, where it collected is not the problem.
THE PROBLEM IS THAT YOU DID NOT GIVE IT A PROPER MOVE COMMAND WHEN IT FLIP.
Give it the right move thru point that MUST be calculated if the worker is not
on the right spot when it began harvesting."

The champion flip row pins the move-thru LITERAL computed from the MINERAL
CENTER (HatcheryReturnPoint: ray mineral-center -> hatchery, slab entry +
0.528). That literal is only the right line for a worker that harvested ON the
mineral-center line. A worker that harvested OFF the line (round mineral
footprint standoff, transparent overlap pickup — 13-T4 flipped at (15.73,10.31),
0.85u off TB's center line, run 20261212183154) gets a move that DECELERATES at
an off-line literal: the queued SMART return and chain move then fire late on a
stopped worker, and the uncommanded window in between drifts across the
partner's corridor (13-T4 drifted f708-f725 and clipped T1's TA pocket).

Two rejected readings, both owner-corrected:
- The gather LOCATION is NOT the problem — do not tighten the gather gate to
  force face contact. Where the worker collects is acceptable dynamics.
- The SMART must be issued BEFORE the mineral frees (owner law: transparent in
  the last 15 harvest frames, takes over at the flip). Do NOT "stand solid and
  SMART after free" — that strands the pair.

Implementation: WorkerInstructionPoint.FlipThru (WorkerInstructionRuntime.cs) +
ResolveFlipThruPoint (BabySharkMiningManager.cs) — the SAME slab-entry + 0.528
math seeded from the worker's LIVE position -> own town hall (TownHallUnitID ->
CurrentTownHalls -> StartingTownHall fallback chain). A Move row carrying
Point=FlipThru resolves live every execution; the executor waits silently on a
null (worker inside the hatchery slab — never a flip state, no fail-open
invented). AppendSpeedLoopTail gained calcFlipThru (default FALSE — every
existing caller byte-identical); 13-T4's TB tail in SeedWorkerOpeningBook
passes calcFlipThru: true. NOTE: the row's LiteralX/LiteralY must be CLEARED
when setting Point=FlipThru — the executor's literal-wins check runs before
enum resolution and a kept literal would shadow the resolver forever.

## 2026-12-12 — the S3-MH build order (owner 21:14 report + 21:24 "build it")

Owner report 21:14: "Around f900 S3 is failing to do the MH return and build."
Verified against run 20261212211233: NOT a failure — an absence. That run was
the new simple book (S3's target "TA-SA.HarvestA" = the W8 RewriteTargets
{ta,sa}); S3's book is TA-walk -> pin -> SA speed loop, and the new build
family has ZERO MH references (LAW 30 scope excluded Macro Hatchery:
"the NEXT build orders, never layers on this one"). The whole MH choreography
(--brsmh12s3 chain) survived only in the retired BlackrockSwTealBuild.

Port (owner 21:24 "build it"), per the new-build-order law:
BlackrockSwTealOpeningS3MhBuild — derives from BlackrockSwTealOpeningBuild,
flips TWO virtuals (S3BuildsMacroHatchery + SecondDroneAfterPool), --brsopenings3mh.
Base-class (e) block (default OFF — champions byte-identical):
- ARM: pool observed AND bank >= 170 (the champion's --brsmh12bank=170 — post-pool
  that is the climb toward the 300 hatchery cost, never the pre-pool bank).
- LATCH: S3 CARRYING on its SA pickup edge (cargo-buff edge = the physical flip;
  _s3MhPrevCarrying starts true so the arm frame mid-return can never fake an
  edge), then SeedBook REPLACES the speed loop (the old phase-A law).
- BOOK (8 rows, the 12-11 champion spec): [0] carry MOVE to hatch+8E/1.5N
  (NoCondition+RequireCargo, fires on the pickup edge) -> [1] SMART return at
  seed+33 (owner f933-f900) -> [2] deposit-edge release (bare Wait = the
  CargoReturned pass) -> [3] exit MOVE to the same aim (the ramp runs) -> [4]
  move-thru past the site at seed+55 (aim->site line, 1.584u = 3x0.528 past,
  owner 15:15) -> [5] the run-in MOVE to the site, CONDITION-gated tol 0.35 +
  RequireNoCargo (the past4 lesson: 0.25 missed by 0.005) — the old phase-B
  driver snap expressed as a book row; fires ~1 frame before the pass and
  interrupts the thru at cruise -> [6] bank Wait 300 -> [7] queued
  BUILD_HATCHERY Point=MacroHatcherySite (manager resolves the latched
  zergling-gap snap live).
- 14-S4's book (TB once -> SA) backfills S3's SA seat (owner 12-11 16:43).
- Profile: "Blackrock SW Teal Opening S3 MH (step)".
- UNVERIFIED until the owner's step-through: the +33/+55 offsets came from the
  old cadence's f900 flip anchor (same SA/hatchery geometry); the new cadence's
  S3 flips ~every 109f, so the seed frame is dynamic and the offsets are the
  first thing to check in telemetry.

## 2026-12-13 — LAW 32: the SMART return is a LAST-FRAME return, never in the deceleration zone (owner 08:27)

Owner: "Workers do not do Smart Returns. They are given a move thru point and a
Last frame return. They SHALL NOT BE RETURNING CARGO UNDER SMART CONTROL UNTIL
THEY ARE PAST THE DECELERATION ZONE."

Measured violation (run 20261213075744, the owner's f402 screenshot): every
speed-loop return row was DistanceReturnRow(mineral, ReturnDist=1.0) — an enum
Point=Return gate that fired ~1.0u before the hatchery face (TA: worker at
(16.96,12.79), gate point TA measured SmReturnPoint = the face (16.728,13.759),
D=0.987). The worker then walked its final ~1-2.5u under 1184: decelerating
into the hatchery AND steering onto the hatchery-center lane early — which put
T1's return lane 0.59u from T4's TB gather lane (worker diameter 0.75) for
f402-407; T4 measured 0.115 u/f vs 0.176 cruise. Structural compounding facts:
the one HatcheryReturnPoint formula lands every north mineral's door on the
same 0.528-inside line (TA door (16.685,14.276) vs TB door (16.212,14.274) —
0.47u apart, violating the owner's "TA and TB never share a return door" law);
the V/C/Y return-circle spread machinery sets T = 0 degrees deliberately
(2026-10-19 measurement: spreading T costs ~9 frames/trip); the 1184 walk
targets hatchery center, so all T workers converge on the center lane.

Fix (BlackrockSwTealOpeningBuild.cs): all 13 DistanceReturnRow(tag, ReturnDist)
call sites + the shared AppendSpeedLoopTail return row are now
DistanceReturnRowAt(tag, <the SAME door literal the flip move targets>,
LastFrameReturnDist=0.2) — the literal wins gate resolution (executor law,
verified by the pool deposit-circle row), the Return action still targets the
resolved townhall. ReturnDist=1.0 constant removed. The T3 pool-run
deposit-circle gate (2.75+PoolReturnDist around hatch center) is untouched —
different mechanism (burst -> deposit next frame). The S3-MH port's seed+33
frame-gated return untouched (old f933 spec).

UNVERIFIED: 0.2u is the law's literal "last frame" (~1 frame at cruise 0.176);
the 12-01 sweep only measured down to D=0.3 (bank f99 unchanged). First
telemetry check on the owner's step-through: the SMART return's fire frame vs
the worker's arrival at the door literal (expect ~1 frame before), and that
bank/deposit frames hold (f99-class).

AMENDMENT (owner 2026-12-13 08:58): "Move the Smart Return to 2 frames away" —
LastFrameReturnDist is 0.35f (2 frames at 0.176 cruise), replacing the literal
one-frame 0.2f. The 12-01 sweep's D=0.3 measured bank f99 unchanged, so 0.35
sits inside the measured-no-cost band.

## 2026-12-13 — the EGG RETURN for TA/TB (owner 09:31)

Owner: "Create an Egg Return for TB and TA that move the TB return 0.2 West and
TA return 0.2 East until the Egg has Completed then the Return goes back to
normal. Frame 0 to 277 use Egg Return for TB and TA, after F277 use the SMR of
TB and TA."

Implementation (LAW 31 pattern): WorkerInstructionPoint.EggReturn
(WorkerInstructionRuntime.cs) + ResolveEggReturnPoint
(BabySharkMiningManager.cs, next to ResolveFlipThruPoint). The resolver
reproduces the build's HatcheryReturnPoint door (ray MINERAL CENTER — live via
Globals.CurrentObservation.Minerals[TargetId] — to own town hall, slab entry +
0.528) and, while _currentFrame <= 277, shifts the door 0.2u in world x away
from the hatchery center line: 0.2 * sign(mineral.X - hatchery.X) — TA (east)
+0.2, TB (west) -0.2 on the SW spawn, mirrors on any spawn where the pair
straddles the hatchery. From f278 the unshifted door (the normal LAW-32 SMR
return, 2-frame gate). No invented fallback: missing mineral/hatchery -> null,
the row waits.

Book wiring: the LAW-32 LastFrameReturnRow helper (BlackrockSwTealOpeningBuild)
wraps all 12 return sites — TA/TB minerals (FinalLabel "TA"/"TB": T1 row 5,
T2 rows 5/11/17, T3 rows 6/11/16, T4 row 5, and the shared tail for T4) get
Point=EggReturn with literals CLEARED; every other mineral keeps the literal
DistanceReturnRowAt gate. The T3 pool-run deposit-circle gate untouched.

EXPECTED DYNAMICS (unverified): during the egg window the worker's return path
(the mineral-center ray) passes 0.2u inside the shifted gate point, so the
2-frame SMART return fires ~1-2 frames earlier and 0.2u to the side, routing
the deposit walk around the egg. First telemetry check: the SMART-return fire
frame/position for T1 and T2/T4 cycles before vs after f277.

## 2026-12-13 — LAW-32 gate depth = SLAB-ENTRY face point, NOT the +0.528-inside door (owner 13:52)

Owner 13:52 approved moving the SMART-return distance gate from the
+0.528-inside door to the slab-entry face point, for both the normal LAW-32
gates and the egg-window shift.

WHY (telemetry, runs 20261213092841 pre-egg / 20261213112505 post-egg):
T1 SMART return fired f102 at (16.807, 13.750), T2 f119 at (16.194, 13.750) —
y=13.75 is exactly the hatchery north face (hatchery (16.5,16.5), half-extent
2.75), identical pre/post egg shift. A MOVE cannot enter the footprint, so the
worker wedges on the rim ~0.53u short of any +0.528-inside gate point; the
distance gate never engaged by distance, only fired on the move-completion
cascade. Deposit still landed f105 (no bank regression). The +0.528-inside
point remains correct ONLY as the flip MOVE's thru target (top speed is never
reached on that leg, so 0.528 defeats deceleration there).

RULE (permanent):
- SMART-return gate (LastFrameReturnRow, LastFrameReturnDist = 0.35u = 2
  frames at top speed) = HatcheryReturnGatePoint = slab-entry face crossing on
  the ray mineral-center -> own town hall (same math as HatcheryReturnPoint,
  t = s, no +0.528).
- EggReturn resolver (ResolveEggReturnPoint) gates at the same face depth
  (doorX/Y = slab * d), then applies the f0-277 x-shift (TA +0.2 / TB -0.2).
- Flip-move thru points keep +0.528 INSIDE the footprint.
- T3's pool-run deposit-circle gate (2.75 + PoolReturnDist around hatchery
  center) untouched — it is a SMART circle, not a rim gate.

Expected: SMART return now fires ~2 frames before rim contact, mid-flight
(was: press the rim ~3 frames at y=13.75, fire on completion f102; expect
fire ~f99-100 in flight, position short of the face). Verify in the next
run's telemetry: T1/T2 SMART fire frame earlier and fire position NOT pressed
on the rim; bank/deposit frames hold.

## 2026-12-13 — 15-S5 on SB, the f1083 worker + absolute-frame stay row (owner 16:28/16:43)

Owner specs: 16:28 "around frame 1083 at 50 bank add a worker, morph a new
egg" (screenshot: f1083, bank 50, supply 12/14) — one-shot TRAIN_DRONE at the
first frame >= f1083 with bank >= 50. 16:43 "Start That Worker out as 15-S5
with Speed Mining instruction for SB, f1386 make it stay and wait for SB to
flip, it will take turns with 6-S2 on SB."

Build order: BlackrockSwTealOpeningS3MhWorker1083Build (derives S3 MH, flips
three virtuals: WorkerAt1083, ExtraPendingRole="15-S5", S2SbPartnerTrigger).

15-S5 BOOK (seeded at label, rows relative except where noted):
[0] +6 mineral walk SB (the initial order, 5-7f-after-label law);
[1] +12 MOVE to SB x,y (the stay);
[2] DistanceGatherRow pounce on SB, RequireHarvestFrames=32,
    RequireFrame=1386 — the stay-and-wait. REQUIREFRAME IS ABSOLUTE (the
    manager's absolute-window law: a row carrying RequireFrame holds until
    the game reaches that frame, whatever the book's InstructionStartFrame),
    so f1386 pins the stay regardless of hatch timing. hf32 + the
    gather-send gate hold the SMART while S2's cycle is busy (park law
    2026-12-02 11:26);
[3+] AppendSpeedLoopTail(SB, TbThruChainDepth) — the standard champion tail;
    its gather carries the hf43 partner trigger.

TAKE-TURNS MECHANICS (the T1/T3 TA alternation law): BOTH sides of the pair
must carry the hf43 partner trigger on their loop gather. S5's tail has it by
default; S2's SB loop gather is SOLO in the base champion book, so this build
order flips S2SbPartnerTrigger -> S2's row-6 gather gets
RequireHarvestFrames=GatherHarvestFrames(43). The trigger is an OR-term (can
only fire earlier, never later), so S2's solo behavior is unchanged when S5
is absent; with S5 mining, S2's SMART mineral-walks in on S5's hf43 instead
of barging onto busy SB. The gather-send gate still holds either side while
the mineral is busy beyond the release lead.

First telemetry check: S5 labeled at hatch, parks at SB, the SMART lands no
earlier than f1386 exactly when S2's cycle is releasing; S5/S2 cycles then
alternate with no double-occupancy and no wandering.

## 2026-12-13 — NEVER DEFAULT law: a book must never END a worker (owner 16:57)

Owner: "at no point ever do workers go back to default engine behavior."
Complements the NEVER-UNASSIGNED law (2026-12-12 14:14).

MEASURED VIOLATIONS (run 20261213165505): 3-T3's book ended on the queued
BuildSpawningPool (last command f490; the manager dropped it from tracking
f491 — observations stop = the drop — and the engine default-mined it for
700+ frames). 8-S3's MH run book ended on the queued BUILD_HATCHERY (last
command f1054; dropped f1054, engine-default after the build completed).

RULE (permanent): NO book's last row may be a build/morph row (or any row
that leaves the worker bookless). Every builder book ends with a HOLD —
a Wait row with RequireFrame=9999999 (the S1-egg-trap idiom; gated Waits
hold until the frame gate, bare Waits pass — the gate is what makes it a
hold). The worker stands where the build left it, under book control,
counted as booked, until the owner assigns the next seat (then the hold is
replaced by the speed-mining tail).


## 2026-12-15 — The phantom-bounce jam and the 32-frame nudge-disarm bar (owner law: never engine control)

MEASURED VIOLATION (run 20261215061405, worker_commands + heartbeats): 2-T2
froze at TA (16.9, 11.4) from f1740 to f2834 (~1100 frames, ~49 seconds) —
engine order head alternating 1184/1183 with NO cargo, NO movement, NO
pickup, and ZERO book commands. Every other worker kept its commanded
cadence; only T2 was stranded. The jam recurred f2893-4301 (~1400 frames).
Heartbeat during the freeze: book parked at its hf43 wait,
ParkedRequireHarvestFrames=43, ParkedActiveHarvestFrames resetting at
~24-25 because the tracker's ACTIVE-HARVESTER identity alternated between
T1 (4354736129) and T2 (4355260417) with each phantom detach.

ROOT CAUSE (two gates fail together):
1. The wait-nudge disarm (`IssueWaitNudges`, "harvest genuinely ours") used
   `activeHarvesterTag == me && activeHF > 0`. Inside the bounce jam the
   phantom 1184 detach PROMOTES the bouncer to active harvester, its count
   climbs to ~24 (>0), the disarm fires, and the 14-frame re-Smart net dies
   for the whole jam. T2's nudge fired once (f1727) and never again.
2. The hf43 book wait cannot pass: activeHF resets at ~24 < 43 and
   IsCarrying stays false (no pickup ever lands while jammed).

RULE (permanent): the nudge disarm requires the active harvester to have
accumulated StagedReleaseHarvestFrames (32) — the owner's own staging bar
(2026-10-20 20:09 "All Workers needs to stage until the active mineral has
32 Harvest frames"). A genuine ~46-frame harvest sails past 32 and disarms
mid-harvest as before; the ~24-frame phantom-bounce episode never reaches
it, so the re-Smart net now lives through the jam (LAW-31 nudge standard:
re-issue every 14 frames until the harvest genuinely engages). The pickup
edge (IsCarrying OR-term on the hf gate, 2026-12-14 21:34) then passes the
book's wait the frame the real harvest lands.

STILL OPEN (reported, not silently changed): T2's row-8 bank-200 gate
(w2Book, `--brspool388stay`, owner spec 2026-12-08 13:32) parks the book
with no mineral wait f142-431 while the engine auto-mines TB — a
commanded-silence window that conflicts with the 2026-12-14 never-engine-
control law. Proposed: a bank-gated jump back to the TB loop start (stay
under book control until minerals >= 200), preserving the 12-08 switch
timing. Awaiting owner confirmation.


## 2026-12-15 (2nd entry) — Never SMART-gather a carrying worker; T2's bank-200 gate rides the TB loop

MEASURED VIOLATIONS (run 20261215071026, owner flags T2 f231 / B3 f244 /
Y1 f898 / S2 f1053):

1. Y1 f898: at Y1's flip (f890) the book issued SMART YA + MOVE same frame.
   The waitForFree tail's freeWait passes on the worker's OWN flip frame
   (the mineral just freed) and the same-frame cascade fired the
   position-gated GATHER row while the worker carried — queue
   [1184,1183,16], 24 frames of carry under a gather head. The
   forbidden "1184,1183" the owner reads as auto-mining.
2. S2 f1053: same signature from a second door — the MH steady rebook's
   row-0 send (GatherRow NoCondition, "must fire from ANYWHERE on its
   frame") hit S2 mid-return at the seed frame (f1048).
3. T2 f231: the bank-200 gate (w2Book row 8, the 12-08 pool-switch hold)
   parked the book f143-429 while the engine auto-mined T2 onto a
   different mineral — the owner flagged the deposit inside that silence.

RULE (permanent): a Gather row must NEVER fire on a carrying worker.
Every gather fire path now blocks cargo — the partner trigger (!IsCarrying),
the self-heal cargo veto, the wait-nudge's carrying suspension (earlier
entries), and the position/frame path (the last hole, fixed today):
conditional rows SKIP-CONSUME so the cascade still reaches the cargo-gated
flip move ON the pickup frame (the loop top revisits the gather every
cycle; it fires on the post-deposit chain leg as designed); NoCondition
rows (f0 mineral walks, the MH-rebook send) HOLD — their RelativeFrame is
a floor and they must still fire once the deposit lands.

T2 BANK GATE (12-08 spec preserved, silence removed): the bare bank-200
Wait became a GATED JUMP (GateBankMinerals=200) over an unconditional
loop-back Jump to the TB loop start. While bank < 200 the gate skip passes
through to the loop-back — T2 rides the TB champion loop under full book
control (every flip keeps its move). The frame minerals reach 200 the
latch fires the gate jump ONCE into the TA switch — the 2026-12-08
switch timing unchanged.

B3 f244 VERDICT: compliant — flip f236 with CMD MOVE same frame; f244 is
the pickup+8 manifest (the documented engine pickup lock), the required
1183,1184,16 signature. No change.

## 2026-12-15 (third entry) — run 20261215093740 flags S2 f1053 + 15-S5 f1630

S2 f1053 ROOT CAUSE (fixed, needs owner verification): the MH steady
rebook itself was clean — the violation came from SeedBook
(BlackrockSwTealOpeningBuild.cs): it replaced Settings.RuntimeWorkers[tag]
with a BRAND-NEW RuntimeWorkerState, so every runtime field defaulted
(IsCarrying=false). S2 flipped at f1045 (obs carry=True continuously
f1045–1075), the latch reseeded its book at f1049 (heartbeat idx=0
start=1049 carry=False = the fresh-state dump), and the first executor
pass saw "not carrying" — so the gather-while-carrying guard could not
hold row 0, the NoCondition send gather SMART fired onto the carrying
worker (f1049 trace=621), and the engine queued [1184,1183] (f1050 CHG),
head collapsing to 1183 at f1053. FIX: SeedBook now preserves the live
runtime snapshot (IsCarrying/WasCarrying/CurrentAbilityId/
PreviousAbilityId/Position) across the book swap; detour state is
deliberately not copied. This is also what makes the design contract
true ("a carrying worker's return leg is never touched — it completes
naturally, the deposit lifts the cargo veto, and the pounce fires").

15-S5 f1630 ROOT CAUSE (fixed, needs owner verification): 15-S5 was
SKIPPED at the MH latch (no live tag yet — it hatches late) and the old
latch was one-shot, so it was permanently abandoned to its opening tail.
Measured consequence: S5's opening book parked at its row-7 loop gather
from f1490 to the END of the run (heartbeat idx=7 start=1457 never
advanced again); every CMD after f1490 is the 14-frame wait-nudge
re-Smart cadence; S5 flipped at f1585 and deposited f1625 with no
commanded move either side (owner's flagged window: CHG -> [1183] tgt=SB
at f1625, head order stuck [16,0,...] at dSB=0.00 f1660–1700+). FIX:
the steady latch no longer fires while any seat is unseeded — skipped
seats are retried every frame until their tag resolves and their steady
book seeds then (already-seeded seats are tracked in _steadySeededTags
and never reseeded). Conflict note: the class doc used to claim the
skipped seat "runs its own tail" by design — the measured deadlock
(row-7 gather never re-firing under post-MH SB contention) contradicts
that; the doc comment is updated.

Not fully root-caused (reported, not fixed): WHICH gate held S5's
opening-tail row-7 gather forever (gate evidence: idx parked, no
non-nudge CMD, S2 away-windows existed). Moot for S5 once the steady
rebook retry lands, but if any other worker ever runs an opening tail
post-MH the same deadlock shape can reappear.

T2 bank-200 gate (unverified until next run): the 09:37 run shows T2
cycling TB with flip moves and return SMARTs through f588 (SMART TA =
the gated jump firing); no owner flag on T2 this run.

## 2026-12-15 (fourth entry) — run 20261215122455 "stuck at hatchery with cargo f1071"

SYMPTOM: after the MH latch (f1049), S2/Y2/B2/13-T4 reached the hatchery
carrying and FROZE at the rim (S2 (14.14,14.35), B2 (14.12,15.01), 13-T4
(15.96,13.75), Y2 (13.75,16.2x)) — orderless while carrying (CHG -> [])
f1087/1079/1082/1057 respectively, still stuck f1210+. Screenshot f1071.

MECHANISM (two stacked facts):
1. The engine's 1184 return dies at the hatchery rim WITHOUT depositing —
   all game, 27 orderless-while-carrying events (T1 f1773, Y1 f1958,
   later clusters f3676/f5327...). Normally harmless: the book is parked
   at/near its LastFrameReturn row and re-issues the SMART return THE SAME
   FRAME (T1 f1773: CHG -> [] and CMD SMART hatchery + CMD MOVE q=True
   same frame; deposit next frame). WHY the engine 1184 dies at the rim is
   NOT root-caused — flagged for a future run.
2. The latch four were deadlocked instead: rebooked CARRYING, their steady
   book's row 0 is the NoCondition send gather, held by the
   gather-while-carrying guard (NoCondition break) — which blocks every
   row behind it, including the LastFrameReturn that would have deposited
   them. The earlier SeedBook runtime-preservation fix made the guard
   actually hold (correct per law) and thereby exposed the deadlock: the
   design comment's premise "a carrying worker's return leg completes
   naturally" is false in this run (fact 1).

FIX (deployed, needs owner verification): SeedSteadyStateBooks omits the
row-0 send gather for a worker carrying AT SEED TIME (buff 271/272 read
from the latch-frame observation). Its book then starts at the
cargo-gated flip move: fires queued immediately, the return row fires at
the face, the deposit lands, and the loop gather (which arms the
wait-nudge net like any blackrockswteal gather send) sustains the loop
post-deposit. Non-carrying seats keep the send (the takeover mechanism
for engine-auto-mining workers is unchanged). The SeedBook
runtime-preservation fix from the third entry stays — it is what makes
the flip move's RequireCargo gate see the cargo on the seed frame.

OPEN: (a) why the engine 1184 dies at the hatchery rim without
depositing — worth one instrumented run logging the 1184's target unit
tag at flip time vs at death time; (b) whether the f3676/f5327 clusters
have any other contributing shape (they recovered same-frame via the
return row, so likely the same fact-1 transient).

## 2026-12-15 (fifth entry) — run 20261215151242 flag "f2863 15-S5"

VERDICT: real violation, root-caused, fix deployed (needs owner
verification). S5's steady book (6 rows, WITH the send: 0 send gather /
1 flip move / 2 LastFrameReturn / 3 chain move / 4 loop gather / 5
jump->1) cycled HEALTHILY ten times (seeds 1361..2622, each cycle:
SMART SB at the loop gather -> flip move with pickup -> SMART hatchery +
chain move -> back to the loop gather). In the flagged cycle the return
fired f2724, and then a WAIT-NUDGE re-Smart (f2738, 14-frame cadence
from the return) hit S5 at the hatchery and engaged the engine's
persistent gather BEFORE the book's loop gather could fire on the chain
leg. From that frame the book was parked at row 4 with no satisfaction
path: the loop gather's Point is None, so ResolveInstructionPoint
returns null and its ONLY gate is the harvest-frames trigger, which
requires a MOVE head + empty cargo — the engine's engaged 1183 head made
that impossible forever. Consequence: no commanded flip move at the
f2819 flip, no commanded return; the deposit at f2863 showed the
forbidden engine 1184->1183 (owner's flagged frame). Heartbeat: idx=4
from f2725 to the end of the run. The all-unsatisfied block ends in a
hard break (manager line ~3423), so the parked row also sealed the flip
move and return rows behind it.

FIX (deployed): inside the all-unsatisfied block, before the heals, a
parked Gather row whose TargetId mineral has THIS worker as its ACTIVE
HARVESTER (HarvestFrameTracker.GetActiveHarvesterTag == worker) is
consumed (index advance + re-anchor, cascade continues). Substance over
form: the engine's persistent loop is already doing the row's exact job
(the "pattern rides the harvest loop" design), and consuming reaches the
cargo-gated flip move so the commanded flip/return pacing resumes. A
waiter is never the active harvester (the tracker promotes on the
previous harvester's 1184), so the busy-mineral wait and the 14-frame
nudge net are untouched. This should also heal the 09:37 run's opening-
tail row-7 deadlock shape (same parked-gather mechanism).

OPEN: the wait-nudge net firing onto a worker AT THE HATCHERY (its
re-Smart is position-blind) is what triggered this instance; with the
consume fix the resulting state self-heals, but the nudge's reach may
deserve its own look if a future flag points at it.

## 2026-12-15 (sixth entry) — new build: overlord at 100 bank ~f1286

Owner spec 2026-12-15 16:38: "at 100 bank, around f1286 morph an
overlord". New build order class per the owner law (new idea = new
class): BlackrockSwTealOpeningS3MhSteadyOvlBuild derives from
BlackrockSwTealOpeningS3MhSteadyBuild, overrides exactly OnFrame (base
first), adds one driver: first frame >= f1286 (GameLoop, same frame
basis as the owner's telemetry) with bank >= 100 and a live larva ->
TRAIN_OVERLORD (1344) addressed to the first observed larva, one-shot,
the exact (a5) f1083 worker-morph gate shape (the GAME selects the
actual larva). Enable with --brsopenings3mhsteadyovl (implies
--brsopenings3mhsteady + the full chain). Build 0 errors, deployed
16:41. Untested in a live run.
