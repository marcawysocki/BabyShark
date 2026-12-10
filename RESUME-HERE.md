# RESUME HERE — BabyShark worker-mining optimization (updated 2026-12-02 ~15:30)

This file exists so the work survives a lost chat session. If you are an agent
(possibly a fresh session) resuming this task: read the latest dated entries at
the END of `Worker Mining Knowledge.md` (append-only, most recent first from the
bottom), then the pending items below.

## 2026-12-02 — 13 POOL MORPH DONE (owner spec 15:07, brs_13morph2 VERIFIED)

New profile **Blackrock SW Teal 13 Pool Morph (step)** = 13 Pool args +
`--brs13morph`. Full canon seats now in both label tables (W6=S2, W7=B2,
W8=B1, W9=Y3, W10=Y1, W11=Y2, W12=B3; those six stay on the suicide
squad — "W12 and W7 may need to decide who can win the race to BB" is
FUTURE work). S3 (W5) back on the squad; S1 (W4) solos SA with the new
MOVE-THRU opener: f7 move to 0.528 inside SA's rim on the approach
line (0.222 from center, approach side — past-CENTER aims route around
the mineral, brs_13morph1 negative), distance-gated SMART at 0.928
fired f25, settled the hatchery-side rim f26, first SA deposit f105
(4f ahead of the center-move opener). MORPH VERDICT: the most-west
larva (15.354,13.659) took TRAIN_DRONE at f0 (bank 50->0 f1) and the
egg is TRANSPARENT — S1's f0-f16 track is identical to the no-morph
run to 3 decimals. T1 parked at P f348. Owner's next thread: toggling
the morphing drone's transparency via waypoint type (mineral vs point)
— his example: larva default, mineral walk to SB, then a non-mineral
waypoint at f6 to burst S1 to SA.

## 2026-12-02 — 13 POOL DONE (owner spec 13:22, brs_13pool2 VERIFIED)

New profile **Blackrock SW Teal 13 Pool (step)** = Pool 340 args +
`--brs13pool --brsw4walk=YA`. W4 (S1) + W5 (S3) leave the suicide squad
and pair-mine SA: W4 runs T1's whole champion book on SA (f0 walk knob
`--brsw4walk=BA|YB|YA`, f7 move, f18 SMART, hf43 loop); W5 f0 MOVE
straight to the hatchery CENTER hug, f17 park-grind on SA, waits, then
W3's partner loop on SA. Canon seats re-corrected (owner: "W4 should
be S1 and W5 should be S3") in BOTH label tables —
TeamLabelRegistrationHelper (the [Mining Command] Label= source) and
FormatWorkerDisplayLabel. VERIFIED: labels canon; S1 engaged ~f25 off
the YA walk, first SA deposit f109; S3 parked (14.000,11.250)
orders=[], engaged at W4's flip ~f76 (5f waiter, anti-wander rule
held), first deposit f155; SA pair alternates ~46-52f; T1 parked at
exactly P f350 (+6f vs 3-worker f344). OPEN (owner decision): S3's
loop return misfired once at f69 (lost-tread self-heal on an
idle-body waiter, superseded next frame, no wander); S1's return row
re-fires at the SA dock (dock within D=1.0 of SA's dat ReturnPoint —
cosmetic).

## 2026-12-02 — POOL 340 DONE (owner spec 10:57, brs_pool11 VERIFIED)

New profile **Blackrock SW Teal Pool 340 (step)** = Pool 292 args with
`--brspool340` (knob: `--brspool340pinret=25`). Third rung of the pool
ladder: **T1 builds at its THIRD flip, T3 pins WITH CARGO** (5 pair
sets: T1 x3 + T3 x2). T3's release chain: hf43 (set 2) -> queued pin
move -> free-only HarvestReleaseGate (passes at T3's own flip) -> hf43
(reads T1's set-3 count) -> ReturnRow rf=25 (~kick+7) -> re-gather
SMART on TA with cargo -> solo loop. T1: opener, loop-champion cycle,
swing-chain cycle (hf=-1, set 3 lands on the line), then pool8 pool
legs verbatim. VERIFIED `brs_pool11.log`: T1 set-3 engage f227 on the
line (17.279,11.351); T3 parked with cargo at the pin (17.125,11.250);
KICK f288 (T1 cruise by f290; T3 shoved W 17.125->16.754); deposit
f313 (2f after the f311 smart — deposit-circle law holds); snap f342;
**parked at exactly P (21.550,12.310) f344** (label "340" ~ f344
measured) — the next available pool timing after Pool 292's f292.
Kick->pool 56f. Deposits: f99/f120/f147/f204/f231/f313 (T1 set 3 at
the dock)/f330 (T3 pin cargo after release f300)/f346 (T2). T2
essentially untouched (120,231,346,462). The feared hf43-ordering
deadlock did NOT occur.

## 2026-12-02 — T3 as pool builder DONE (owner spec 04:36, brs_pool10 VERIFIED)

Profile renamed: **Blackrock SW Teal Pool 244 (step)** (args unchanged =
the pool8 T1-builder geometry). New profile **Blackrock SW Teal Pool 292
(step)** (owner rename 10:52) = same args with `--brspool3` (knobs:
`--brst3pooldelay=40`, `--brspool3pingather=28`). Roles swapped: T3
mines set 2 on the burst line (swing chain, hf=-1), bursts off T1's
orange-point pin, runs the pool8 pool legs; T1 collects its second set
(loop champion legs), pins, then solo-loops TA. VERIFIED `brs_pool10.log`:
T3 flip f227, 8f pickup stall, pin parked f229 (6f pre-manifest), KICK
f236 (0.322u first step, instant cruise; T1's body slid W 17.125->16.837
= the pool8 pin slide swapped), gate f258 at 2.99 from center, deposit
f260 = 2f after the smart, snap f289, **parked at exactly P f292** — the
next available pool timing after Pool 244's f246. flip->pool 65f. Pair
deposits: f99/f120/f147/f204/f231/f260 (T3's set 2 banks on the way to
the pool). T2 untouched (120,231,342,453). NEW LAW (brs_pool9 negative
result): the pin body must NOT be harvest-state (1183/1184) at the
burst manifest — harvest-state = collision-free = the burst passes
through (pool9: re-gather f231, manifest f235, no kick, 17f ramp, parked
f298). Pool8's pin was orders=[] idle at its kick and re-gathered at
kick+6 — hence `--brspool3pingather=28` (the hf43 release wait passes
~9f before the flip, so 28 ~= flip+19). Also measured: the
`--brst3pooldelay` row clock anchors to the flip-move row's fire frame
(f112+40=f152 = deposit+4), not the return row's — knob works, anchors
~28f earlier than its comment implies.

## 2026-12-02 — Pool line THRU the deposit circle DONE (owner spec 02:47, brs_pool8 VERIFIED)

`--brspool` + NEW `--brspoolretd=D` (default 0.25) — in the VS profile
**Blackrock SW Teal pool telemetry (step)** (no flag changes; geometry
is in the build). Owner spec 02:47: T1's line aims THRU the point on
the hatchery footprint closest to the pool; T1 mines ON the burst line
(yellow point); T3 pins ON the line (orange point); the smart deposits
the very next frame, not 8-10f. Geometry: G = H + 2.75·unit(P−H) =
(18.617,14.735) = the deposit-circle point nearest the pool; burst
move-thru B = G + 4.0·ld (far enough that decel into B never starts
before the gate); return gate = DistanceReturnRowAt vs the hatchery
CENTER at 2.75 + brspoolretd (= 3.00). T1's cycle-1 chain move-thru =
TA + (0.75+0.528)·ld with the hf trigger DISABLED
(RequireHarvestFrames = -1 — it fired during the N-face approach) and
gate = thru depth + 0.1: swings NE of TA so the engine's rim contact
lands ON the line (17.289,11.367). T3's pin hug = TA + 0.35·ld
(interior grind; body parks on the rim ON the line, SW of T1).
TWO MEASURED LAWS: (1) deposit-circle — the engine deposits at
2.76-2.77u from the hatchery CENTER on the worker's own radial when
the Smart Return fires; deposit leg = (fire distance) − 2.76, so a
next-frame deposit means firing ~0.2u outside the circle. (2)
corner-bow — a move target past the hatchery SE corner makes the
engine BOW the path around it; a tight literal point-gate on such a
line is fragile (pool7 missed a 0.25 gate by 0.45u) — gate on
distance-to-center instead.
Verified `brs_pool8.log`: burst kick f188 (T3's body slid 17.125→
16.763 from the contact), cruise 0.176 by f194; return fired f210 at
2.993 from center AT CRUISE; deposit f212 = 2 FRAMES after the smart
at (19.05,15.06) E rim (was 8-10f); thru from the dock; snap f241;
parked at exactly P (21.550,12.310) f246. flip→deposit 33f,
flip→pool 67f (pool4's shape was 64f — the 8f deposit saving is eaten
by a longer stall + the steeper line). T2 untouched (120,231,342,453);
T3 solo-loops TA from f236. RESIDUAL (owner decision): the pickup
stall ran ~16f (manifest f170 → kick f188) vs pool4's 8f — T3 parked
f174, AFTER the manifest; in pool4 the pin was parked 2f BEFORE the
manifest (4f pickup). Levers proposed NOT built: delay T1's cycle-2
swing gather ~6f so the manifest lands after the pin parks, or shift
T3's pin earlier. `--brspoolclear` is still parsed but UNAPPLIED under
the new geometry (was the rejected corner-line knob). Discarded
geometries pool4-pool7 are documented in the knowledge log tail.
Cosmetic trace-label swap unchanged (W1 prints T3, W3 prints T2;
books are the correct seats). Next run name: brs_pool9.

## 2026-12-01 — T3 partners T1 on TA DONE (owner spec 16:58)

`--brst3` + `--brst3move=N` (default 17) in the profile. W3: f0 hug
(bursts untouched), f17 move onto TA, rim park (no gather order), hf43
SMART entry ("just before T1 flips"), then T1's steady loop. VERIFIED
twice bit-identical: T1 flips 67,184,286,388,513,623,725 banks
99,215,318,419,547,655,756; T3 flips 113,236,341,445,549,695 banks
138,270,373,478,581,737. 19 deposits by f756 vs 13 solo (+46%). Waits:
T3 entry 3f by design; later T3 21f/42f and T1 25f when an arrival
lands mid-harvest. MEASURED LAW: an 1183 waiter >~15f gets re-pathed
to another mineral (T3 walked off to BB at f621 mid-42f-wait, +49f
late re-engage). T2 untouched (111f period) except one +4f return when
T3's flip move crossed its hatchery return path. Open: kill the
>15f waits (the travel-vs-harvest phase drift), margin sweep, A/B
switch gating.


## 2026-12-01 — Steady-cycle LOOP DONE: every flip gets its move (owner report 15:00)

`--brsloop` (new, IN THE PROFILE): the one-shot book ended after cycle 1,
so cycles 2+ auto-looped with no flip move. Now each miner's tail is a
Jump-looped steady cycle: hf43 Wait -> queued flip Move -> distance
Return (D=1.0) -> queued chain move-thru -> center-gated gather -> Jump.
No absolute frames; the hf gate reads 0 through the return leg because
the tracker clears the active harvester at the 1184 flip. VERIFIED twice
(bit-identical): T1 99,201,302,403,506,607,710 (~102f, was ~105); T2
120,231,342,453,564,675,786 (exactly 111f, was 115-123). Cycle-2 legs
match the champion cycle-1 legs frame-for-frame (T1 23f gather leg, T2
28f). Miners no longer attack — W3 + park squad still end the game
(hatchery dies ~f786, so 14 bank events / bank 120). Open: gate-margin
sweep, T3 rejoin, cross-mineral A/B switch would need the hf gate
re-aimed.


## 2026-12-01 — No-deceleration law implemented + VERIFIED (owner law 14:23)

`--brsnodecel` in the profile: every mid-cycle move leg (T2 corridor,
both chain move-thrus) is interrupted mid-flight by a center-distance-
gated SMART (`DistanceGatherRow`, D = natural gate distance + 0.4
margin) — no move ever decelerates into a stand point. Beats both the
queued chain and the auto baseline: 13 banks / 115 by f727-728; T1
99,203,308,413,518,623,727; T2 120,235,359,482,604,727. Lesson logged:
gate on mineral-center distance circles, never path points. Open:
margin sweep, one-shot book (cycles 2+ auto), T3 rejoin.


## 2026-12-01 — Queued facing probe DONE: net loss, mechanics logged

`--brstbface`/`--brstaface`/`--brsfacehf`/`--brsfacedist` built per
owner spec 13:48 (hf43 queued face + queued flip move; return-side
queued face). Measured net loss (T1 +5f, T2 detours). WHY: the ~7f
pickup stall freezes facing (untouchable), turn rate is ~50°/f (full
flip turn = 3f), and East/West lie exactly ON the natural rotation
paths so pre-facing only splits the same rotation. Knobs OFF, not in
profile. Residual idea: interrupt-style face at hf44/45 (risks pickup).
Profile unchanged: chains on, TA depth 0.75 / TB 0.6, 13 banks/115.


## 2026-12-01 — Gather-leg chains on both miners DONE (owner spec 13:24)

`--brstachain` (new, TA mirror) + `--brstbchain`: queued move-thru +
SMART gather behind each distance Return. TA chain depth champion 0.75
(rim, at −30° — on-line wedges; 0.222 grinds INTO the footprint, +59f);
TB stays 0.6 (rim depth on-line never completes, +23f stall). Both
chains now in the profile: T1 99,206,313,418,523,628,733; T2 121,242,
364,486,609,732 — 13 banks / 115 minerals. Open: chain rows are
one-shot; commanding every cycle needs the book to loop.


## 2026-12-01 — Distance-triggered Smart Return DONE (owner spec 13:02)

Smart Return now fires off DISTANCE to the hatchery, not frames:
DistanceReturnRow + `--brsretdist=D` (both miners). Champion D=1.0
(T1 banks f99, Return fires f93; D>=1.5 fires too early, re-path
+ decel). T2: flip Move@83 -> distance Return f115 -> bank f121;
cycles 2+ self-complete, unstick pair RETIRED. Move-thru chain
(`--brstbchain`) verified mechanically but nets 0 frames vs auto -
not in profile. Profile verified: 13 banks / 115 minerals by f749.
Open: T3 rejoin shifts return frames - distance triggers need no
re-tuning; possible separate T2 D sweep.

## 2026-11-30 — Corridor-slide sweep DONE (owner spec 19:21)

New knob `--brst2t=T` (0 = TB-SA midpoint → 1 = TA center). Swept
t = 0→0.75 for both f14 and f15: **max clear t=0.60** (corridor target
0.81u off the TA→hatchery center line); **trap cliff at t=0.625**
(0.76u) — W1 parks flat on TA's north rim (y=11.25), never reaches TB.
Burst unaffected by slide at every t; f14/f15 corridor behavior
identical; f15 stays champion. Config: `--brst2=15 [--brst2t=0..0.6]`.## 2026-11-30 — TB second-approach angle sweep DONE (owner go 22:55)

`--brstbthruang=DEG` swept ±45° (depth 0.6, probe f80): angle buys NO
speed (29-31f at every working angle); contact always the +22.5° rim
spot except +40/+45 (+31.7°, longer return — no benefit). DEAD BAND
+10..+35°: follow-up aims from the 0.528-inside return point wedge on
the hatchery south rim (16.154,13.750) and never arrive. A/B aims must
stay on-line, east, or past +40°. On-line 0° stays champion.## 2026-12-01 — Flip champions wired as defaults + end-to-end VERIFIED

TA thru default angle = −30° (both branches), TB stays on-line.
`brs_endtoend.log`: W2/TA settles f88 at rTA=0.792 (exact sweep
champion contact), W1/TB settles f110 at rTB=0.791; T1 burst 0.176 f17,
T2 contact burst 0.176 f15, T3 hug on schedule. Champion config:
`--seed=2 --blackrockswteal --brswalk=BA --brsmove=7 --brst2=15
--brst2t=0.25 --brsflip` (+ probe knobs for extended window).## 2026-12-01 — Suicide contract f762 live (owner spec 12:35)

Default suicide 200→762 (Settings.BlackrockSwTealSuicideFrame;
--brssuicide overrides), telemetry ceiling 800. Verified
`brs_bank762.log`: 13 banks by f749 (50→115); T1 period 105f
(auto-loop clean), T2 ~121f after the one-time unstick pair. NEW:
T2's "stall" looks like a ~30f slow gather trigger from 0.92u, not a
hard stall — cycles 3+ self-complete unpushed. Open: no-push control
run to confirm.

## 2026-12-01 — Suicide moved to f200 ("bank 200")

SuicideFrame 80→200 (all books); probe holds unified; TELEMETRY76
ceiling 130→200 + per-frame `BANK minerals=` line. Verified
(`brs_bank200.log`): speed-mining champion banks +5 at f124, second
cycle in flight (delivery ~f214, just past window). ~90f cycle.

## 2026-11-30 — TA second-approach angle sweep DONE (owner go 23:23)

New knobs `--brsathru=D --brsathruang=DEG --brsathruframe=N` (W2 probe
mirror). TA dead band **−20..+10° — the on-line aim WEDGES** (TB's was
+10..+35°; NOT a mirror). TA contact TRACKS the aim (steerable, unlike
TB's pinned +22.5° spot). Legs 28-31f; champion aim −25/−30 (28f, 5°
margin). All in knowledge log tail.

## 2026-11-30 — TB harvest probes DONE (owner spec 19:46)

New knobs: `--brstbstand=R` (0 removes stand), `--brstbang=DEG`,
`--brstbsmart=N`, `--brstbthru=D`, `--brstbthruframe=N`. Laws:
game gathers at rim contact wherever it is (no preferred slot);
R>0.75 only costs walk-in (+5f @1.0, +12f @1.5, +20f @2.0); rows that
miss their frame while a MOVE runs are SKIPPED; SMART off the corridor
(no stand, smart@34) delivers first cargo f124 — 4f faster than the
best stand route; move-thru depth is irrelevant (rim wall, parks
0.730 at any commanded depth); second-approach leg 29-30f. Next open
lever: `--brstbang` angle sweep. Window ends f130.

## 2026-11-30 — T2 move frame CHAMPION f15 (owner spec 19:14)

Swept --brst2 one frame at a time f12→f16: burst window f14–f15,
champion f15 — the BA walk carries W1 into T3's hug arc, contact burst
0.176 (f16 falls to 95%). Full champion config:
`--seed=2 --blackrockswteal --brswalk=BA --brsmove=7 --brst2=15 --brsflip`
TB stand parks ~f42, return f77 (fits f80), T1 full burst f17.
Code default still --brst2=11 — awaiting owner word to retune.

## 2026-11-30 — W1-as-T2 Frame-0 BA walk VERIFIED WORKING (owner spec 19:07)

Canon seats: W1=T2, W2=T1, W3=T3, W4=S3. W1 book row 0 = BA mineral walk;
corridor f11 → midpoint (15,10); flip f34 TB rim stand / f46 return.
Run: `brst2w1_walk.log` (--brswalk=BA --brsmove=7 --brsflip) —
corridor clears TA (min 1.25u), no pocket trap, TB stand parked
(15.75,10.25) by ~f42, return leg lands f77 (fits f80). NO burst off T3
(sep 0.978 at f11 — W1 east spawn can't reach the hug arc). T1 full
0.176 burst, TA face f17, unchanged. Awaiting owner decision on any
corridor retune / burst alternative. Details: knowledge log tail.

## 2026-11-30 — 2027 Season 1 port: Blackrock SW Teal T1/T2/T3 sweeps DONE

The port to the 2027 Season 1 rotation has started (seed doc `2027-Map.MD`,
owner spec `2027 Season 1 ladder map rotation.MD`). Program.cs selects
`BlackrockAIE.SC2Map`. The dat `BlackrockAIE.SC2Map.Version0.15.dat` has BOTH
spawns (NE plain no-seed run; SW plain `--seed=2` run — seed 2 rolls SW).
Details and measurements: the 2026-11-30 entries at the bottom of
`Worker Mining Knowledge.md`.

Current test (BlackRockAIE-SW-Teal): `BlackrockSwTealBuild`. CANON SEATS
(owner spec 2026-11-30 18:58): **W1 = T2, W2 = T1, W3 = T3, W4 = S3**
(parked with the squad). Books: W1 (T2) f0 MOVEs to the 2u-east hug
point then MOVEs to the TB-SA midpoint (15,10) on `--brst2=N`; W2 (T1)
mineral-walks `--brswalk` (champion BA) then MOVEs to TA x,y (or the
`--brsaim=DEG` rim point) on `--brsmove=N` (champion f7 — FULL 0.176
burst, TA face f17); W3 (T3) f0 MOVEs to hatchery center +2u east
(deterministic south-rim hug wall); W4 (S3) + W5-W12 park 2u north of
W12; all 12 suicide the own hatchery at f80.
`--brsflip` (owner spec 18:20 "learn the fastest flip for TA and TB"):
appends flip legs — W2: f32 return to the 0.528-inside-hatchery point,
f60 move-thru probe 0.528 inside TA; W1: f34 TB rim stand, f46 return.
MEASURED (logs brsflip3_*, W4-era): TA return leg 3.04u = 23-24f (TA
flip ~= 47-48f with the f7 burst); TB return leg 4.03u = 30-32f;
move-thru 0.528 inside a ROUND mineral = NOT possible (engine parks
near-rim, no backside mining); leg-time law: ~0.16u/f from rest incl.
~10f accel ramp.
MEASURED (brst2w1_base, W1 as T2): the spec'd route FAILS from W1's
east spawn — no hug stack (1.857u from T3 at f11, no burst), corridor
passes TA at 1.181u then dead-ends into the impassable TA-TB pocket;
W1 parks (16.10,11.25) from f38, never reaches TB. Return leg f46->f70
completes. OPEN for the owner: W1's route to TB (east-side waypoint?
different T2 opening? owner specs — nothing invented).

- VS profile: **Blackrock SW Teal f80 (step)**
  (`--seed=2 --blackrockswteal --nocolavoid --stepwindow=450`)
- CLI: `cd BabySharkBot\bin\Debug\net9.0 && dotnet BabySharkBot.dll --seed=2 --blackrockswteal --brswalk=BA --brsmove=7 --brst2=18 > ..\..\..\test-runs\<name>.log 2>&1`
  (watch out: from `bin\Debug\net9.0` the repo test-runs dir is THREE levels up)
- Analyzer: `test-runs\analyze_brsweep2.py` (kick/minsep/TA-face/TA-clearance).
- Before EVERY run: `tasklist //FI "IMAGENAME eq SC2_x64.exe"` — kill any
  leftover; a stale SC2 fogs the game (RawUnitsCount=30 instead of 199).
- OPEN for the owner: champions locked (T1=W2 BA/f7 full burst, T2=W3 hug,
  T3=W4 midpoint) but the T3 FRAME is a trade-off — f18 = full burst, lands
  ~f42; f10 = 61% burst, parks the corridor endpoint at f33 (~1.06u from TB).
  Pick the mining point in later testing, then adjust. Then repeat the
  measurement pattern for the other teams (rotation doc: "repeated for the
  other teams").
- Round-footprint approach learning (owner direction 2026-11-30 18:03):
  `--brsaim=DEG` rotates T1's TA aim around TA's center at the 0.75u rim
  radius. Sweep measured (logs brsaim_*): burst is aim-heading-robust
  (full 0.176 at all 7 angles); the "round" north rim parks FLAT at
  y=11.25 with x tracking the aim (saturates ~+-33/38deg); all return
  legs shortest at aim +15/+30deg (dRp 2.509@+15, dSmr 4.253@+30 vs
  2.518/4.268 baseline — the owner's "aim off center so the next leg is
  optimal" confirmed, small effect on this geometry). OPEN: take +15 as
  T1 champion aim? Remap the rim on a B-side mineral where the hatchery
  line isn't near-vertical?
- Blackrock has its OWN canon display table (owner spec 2026-11-30 18:49
  "Each Map has it's own Cannon"; seats corrected 18:58):
  `FormatWorkerDisplayLabel` checks `BlackrockSwTealBuildMode` first —
  W1=T2, W2=T1, W3=T3 (hug), W4=S3 (parked); other seats fall through
  until the owner canonizes them. Magannatha tables untouched.
- The Magannatha stay-build thread below (pjitstay52, next pjitstay53) is
  unchanged and still live.

---

## Magannatha thread (pre-2027-port) — unchanged below this line

This file exists so the work survives a lost chat session. If you are an agent
(possibly a fresh session) resuming this task: read the latest dated entries at
the END of `Worker Mining Knowledge.md` (append-only, most recent first from the
bottom), then the pending items below. All run evidence is in
`BabySharkBot/test-runs/pjitstayNN.log`.

## How to run the current test

NEW (2026-11-29 16:32): owner CONFIRMED LIVE ("please put that live S2 and
B2 mining twice") — the 15:20 double-trip variant is the standing behavior:
6-S2 speed-mines SB twice, then pairs with 3-T2 on TB; 8-B2 speed-mines BB
twice, then pairs with 9-Y2 on YB (AppendStayPairUpTail extraHomeCycles: 1
at both call sites; pjitstay37 is the live verification). Bank profile vs
the single-trip run: faster early (165@-21, 225@-15), slower late
(375@+26, 405@+41). KNOWN OPEN ITEM (not yet owner-approved for work):
B3 bounced to BB at f647 in pjitstay37 (SMART on busy BA inside the ~15f
engine re-path window; wait-nudge didn't recover) — fix candidate is the
park-and-pounce treatment on B3's BA loop. Prior verified state: PIN &
BURST full speed (pjitstay36); cargoHandedOff leak fixed;
RequireFramesSinceCycleEnd gate added. Run: `dotnet run --no-build --
--seed=3 --patternjitstay --nocolavoid --stepwindow=450 --wpos` from
BabySharkBot/. Next run number: pjitstay53 (latest entries at the bottom
of this file).
CSV mining_test_166_SE_20261129152313.csv (copied to bin output dir).

---


This file exists so the work survives a lost chat session. If you are an agent
(possibly a fresh session) resuming this task: read the latest dated entries at
the END of `Worker Mining Knowledge.md` (append-only, most recent first from the
bottom), then the pending items below. All run evidence is in
`BabySharkBot/test-runs/pjitstayNN.log`.

## How to run the current test

NEW (2026-11-27 22:30): owner 21:19 spec in and verified (pjitstay20) —
S1/S2 + S2/T2 first-return crossing choreography. S2's NW-walk-cancel
Return moved f102 -> f100 (first deposit 110D -> 109D). On each worker's
deposit edge the outbound leg now STARTS as a NoCondition SMART mineral
walk (phases through traffic; a condition-gated Gather would be held by
the gather-send gate because the partner mineral is busy) held by a new
WorkerCrossOutGate invert-jump (WorkerInstruction.CrossPartnerTag carries
the inbound partner — NOT GateWorkerTag): resolves once the walker is
closer to the mineral than the partner AND the partner is closer to the
hatchery than the walker. S1: f103 SMART walk to SA, gate flip f107 ->
park MOVE (was ability-16 MOVEs). S2: f109 SMART walk "thru T2" to TB,
gate flip f114 -> MOVE to the TB stand. T2's first deposit improved
135D -> 115D (no more body-block). Two pitfalls fixed en route: (1) the
gate re-runs every S1 cycle and TB/SA are adjacent — resolver passes
through when the partner is not carrying (CrossBumpGate precedent);
(2) on the suicide trip the gather and the attack shared one frame batch
and S1 default-mined forever — a duplicate bank-gate GateJump now sits
BEFORE the gather. pjitstay20: 12/12 attacks f629-776, every chain ends
at its suicide deposit, S2 6th deposit 704D (was 785D). CSV
mining_test_166_SE_20261127222520.csv copied to bin output.

NEW (2026-11-27 21:20): owner 20:43 spec in and verified (pjitstay17) —
the stay build's returns are now the SPEED-MINING RETURN (SMR) shape
(`UseSpeedMiningReturns`, stay-only): SmrThruMove x2, SmrArrivalGate jump,
SmrPointMove, queued Return. Pickup->deposit 30-35f (was ~44). S2's line
now aims at TB's SmR point (127.838,21.573); f68/f92/f102 opening rows
re-verified. FIXED en route: the SMR gate's 60f fail-open never released
(transition-frame suppression double-resolves the gate; the first call
consumed the fail-open, the second re-armed and failed distance) — S2
orbited 318f (671P->989D), B1 never deposited. One-block fix in
ResolveSmrArrivalGatePoint: fail-open keeps carryingSince until delivery.
pjitstay17: S2 671P->785D, B1 632P->727D, 12/12 attacks, 3 fail-opens
(B1 f692, B3 f727, S2 f731 — all post-suicide rim crowding, the designed
escape). CSV mining_test_166_SE_20261127211631.csv copied to bin output.

NEW (2026-11-27 19:15): owner 19:00 spec in and verified (pjitstay15) —
6-S2's first SB return now STARTS ON A LINE TO THE TB RETURN-CARGO POINT
(one MoveRow to the partner corridor point (127.50,21.38) fired on the SB
pickup edge, rf=0 so it never arrival-gates the chain); the f92 NW-TA
walk / f102 non-queued Return are unchanged and bracket the S1/S3
crossing exactly (S2-S1 closest 0.55u at f96, phase-through, S1
untouched). Line deviation 0.00 through f92. Deposit f110, first TB
pickup f182, S2 chain 68P@SB then ALL TB — S2's old f707 SB bounce is
gone. Residual pounce-collision bounces this run: T2 383@SB, B2 406@BB,
T1 635@SB, S3 691@SB (lever = StagedReleaseHarvestFrames, owner
decision). Suicide bank-350, first attack f640, all 12 attack.

PREVIOUS (2026-11-27 16:45): owner 16:06 spec in and verified (pjitstay13 ==
pjitstay14, deterministic) — ALL seven harvest-thru loop workers converted
to park-and-pounce on their home minerals (`UseStayParkPounceLoops`);
T3/T1/S3/S1/Y1/B3/Y3 zero wanders. S2NW walk exact (f92 SMART->NW TA
8813805569, f102 Return, deposit f108). Suicide bank-350 gate, first
attack f647, all 12 attack. RESIDUAL: one bounce each on the pair-up
role-2 workers (T2 384P@SB, B2 406P@BB, S2 707P@SB) — pounce collides
with the incumbent's own return re-gather; lever =
StagedReleaseHarvestFrames (owner-spec'd 32, owner decision only).
ENVIRONMENT LESSON: if S2NW resolves tag=0, check `RawUnitsCount` at
frame 0 first — 30 (not 200) = a stale SC2_x64.exe is serving fogged
games; kill leftover SC2 processes and re-run. Map data can never source
far-spawn tags (far spawn's OrderedMainMinerals is empty).

PREVIOUS (2026-11-27 16:00): owner 15:38 spec in and verified (pjitstay8 ==
pjitstay9, deterministic) — 7-B1's first re-engage is an f106 mineral walk
to BA, then the park-and-pounce loop coordinates with 11-B3 on BA forever
(`UseB1BaCoordinate`, stay build). B1 all BA (69/176/278/380/477/579/681),
B3 all BA, clean interleave. GOTCHA (third occurrence, now in the knowledge
file): an arrival-gated (rf=-1) gather resolves its Harvest point from the
worker's MiningTargets by TargetId — w7's list lacked BA, tp=null, silent
forever-hold; fixed with `RewriteTargets(w7, { ba })`. Frame-gated rows
hide missing targets; arrival-gated rows expose them.
Suicide gate exact (bank 350 f635, first attack f635, all 12 attack).
RESIDUAL: freed-SB/BB re-path bounces persist on the harvest-thru loop
workers (pjitstay9: T3 twice to SB, T2 once, Y2 once to BB). OPEN for
owner: extend park-and-pounce to the remaining loop workers (T3, T1, S3,
S1, Y1, Y3, B3) — details in the knowledge file, ~16:00 entry.
Still active from 15:17: 6-S2's first SB return = f92 NW-TA mineral walk,
f102 non-queued SMART Return, deposit f108, then TB pair-up
(`UseS2NwWalkReturn`).

Suicide gate = 350 bank (owner 2026-11-27 12:02; the rest of the flip68
family keeps 200 — `MagannathaSeFlip68Build.SuicideBankMinerals` virtual,
overridden in the stay build).
Pair-up (owner 2026-11-27 12:52): 6-S2 mines SB once then joins 3-T2 on TB;
8-B2 mines BB once then joins 9-Y2 on YB (`UseStayPairUpSwap`, stay build
only).

- VS profile: **Magannatha SE Pattern JIT stay f166 (step)**
  (`--seed=3 --patternjitstay --nocolavoid --stepwindow=450 --t1queued --t1stand=2.95`)
- All 12 workers stay on their own start minerals (2 per A, 1 per B);
  optimum legs (harvest move-thru) on; CSV = `mining_test_166_SE_*.csv` in
  `data\mining_tests` under the run cwd (`bin\Debug\net9.0\data\mining_tests`
  from VS). Details: latest entry in `Worker Mining Knowledge.md`.

Previous harness (pasplit burst work, still current for that thread):

- VS profile: **Magannatha SE Pattern A split (step)**
  (`--seed=3 --patternasplit --nocolavoid --stepwindow=450 --wpos`)
- From `BabySharkBot/`: `dotnet run --no-build -- --seed=3 --patternasplit --nocolavoid --stepwindow=450 --wpos > test-runs/pasplitNN.log 2>&1`
- Analyzers (cwd `BabySharkBot/`): `python test-runs/chain_frames.py test-runs/pasplitNN.log`;
  per-frame positions: `grep -E "^\[WPOS\] frame=N tag=<tag>" <log>`;
  commands: `grep "Mining Command" <log> | grep worker=<tag>`
- Build note: NuGet restore fails from some shells ("Value cannot be null
  (Parameter 'path1')") — use
  `& 'C:\Program Files\dotnet\dotnet.exe' build BabySharkBot\BabySharkBot.csproj --no-restore`
  (PowerShell) which works; restore outputs already exist.

## Current champion (pasplit38 book, built clean — restored and verified pasplit42)

- Orderless press kick (NO burster stop row — removed 2026-11-26 09:13,
  `AppendChainStayCell`); burster ground to halt by engine, ejected 0.174u at the
  kick, burstee first step 0.152/f.
- `launchLateral: 0f` (0.25 west TESTED pasplit39 — reverted: same path length,
  no gain, downstream -4f).
- Plant retries on T1's TB plant (f226-258, `plantRetryFrames`) — diagnostic kept.

## The metric (owner 2026-11-26 11:54)

Deposit frame is NOT the metric. The metric is **each role-1 worker's pickup on
its B mineral, ASAP**. Current (pasplit38/42): T1->TB f269, B1->BB f274, Y1->YB
f280, S1->SB f289.

## Key law (pasplit41, supersedes the pasplit40 proximity law)

There is NO incumbent-proximity admission gate. Test (c) held T2 at the TB stand
with cargo for the entire f205-270 window and T1's pickup did not move (f270 vs
f269 — reverted). The burstee's B harvest is admitted immediately on arrival at
the face; **pickup = arrival at the stand + ~46 frames (one harvest cycle)**.
The pasplit40 "f262+7" pattern was a coincidence (262+7 = 223+46 = 269). The
blocked plant retries are tracker self-blocking (the burstee's own f218 SMART
makes it the active harvester with <32 frames until f254).

## Consequence — the only lever left on the B-pickup metric

Pickup = arrival + 46, and arrival = deposit (pinned at flip+23, pasplit39 law)
+ B-leg walk (~25-30f). Attack surfaces, in order:
1. The 8f post-flip manifest stand on the return leg — the cobra-kai queued
   pre-issue lever (`AppendCycle returnLeadFrames`, proven on normal returns;
   pasplit39 law named it the next test). Applies to the burstee's kicked
   launch move in `AppendChainBursteeSwitch` (currently issued non-queued at
   flip+1).
2. The B-leg walk (~25-30f plain walking after the deposit edge).

## Also pending

- Mirror test (Y1 builds the pool instead of Y3).
- Frame-1200 pool cancel when suicide enabled (implemented 2026-11-26 12:06,
  `BabySharkMiningManager`, `[POOL-CANCEL]` log) — caveat: pool completes
  ~f1140, cancel may be a no-op; owner may want cancel-at-attack or
  attack-the-finished-pool instead.

## Session identity (in case the app chat must be found)

- Session folder: `C:\Users\marca\AppData\Roaming\kimi-desktop\daimon-share\daimon\runtime\kimi-code\home\sessions\wd_09-42-20-94388a79_a82592445c81\conv-b00e228354dadbc0eac6dc4a\`
- Workspace: `C:\Users\marca\Documents\kimi\tasks\2026-11-27\09-42-20-94388a79`

## 2026-11-29 17:08 — S2 first return is now the SMR leg (pjitstay39)

Owner screenshot: S2 circled south of the hatchery on the old TB-line return
("NO Not SMR"), SMR dock marked on the mineral-side rim. The TB-SmReturnPoint
line passed 0.36u off the hatchery center so the engine swung S2 the long way,
and the f92 NW-TA walk + f100 west-side SMART docked from the wrong side.
Fix: `UseS2NwWalkReturn => false` in `MagannathaSePatternJitStayBuild` —
S2's first SB cycle runs the standard `AppendCycle` SMR leg (same shape as
the already-accepted second cycle). Supersedes the 11-27 15:17/19:00/21:19
NW-walk return specs (S3/S1 park on SA by f68, 1.9u clear of the SMR line).
Verified pjitstay39: 6-S2 68P@SB **105D** (was 109D) 184P@SB (was 187P), TB
chain unchanged (344/468/585), 12/12 attacks, every worker on its own
minerals (B3 stayed on BA — no f647 bounce), CSV mining_test_166_SE_20261129171554.

## 2026-11-29 17:19 — S2 mines SB THREE times (pjitstay40)

Owner: "Have S2 Mine three times". S2 call site `extraHomeCycles: 2` (B2
unchanged at 2 BB sets). Verified pjitstay40: 6-S2 68P@SB 105D, 184P@SB 219D,
297P@SB 332D, then TB 460/567/689; 12/12 attacks; all workers on their own
minerals; CSV mining_test_166_SE_20261129171749.

## 2026-11-29 17:30 — S2/B1 mineral walk thru returning B2 (pjitstay41)

Owner (f221 screenshot): "S2 and B1 need to be mineral walking to allow B2
to return cargo". S2's extra SB outbounds and B1's BA-loop deposit edges
were plain MOVEs colliding with B2's inbound cargo lane. Fix: S2
`AppendStayPairUpTail(..., outboundCrossTag: w8)` — each extra-set outbound
opens walk + cross gate vs B2 before the stand move; B1
`AppendPairHomeTail(..., openingCrossTag: w8)` — every deposit edge opens
with GateJump + walk + cross gate vs B2 (bank-gate ordering preserved).
Gate passes instantly when B2 is not carrying (no-crossing clause), so no
cycle can stall. Verified pjitstay41: B2 second deposit f228 (was f249,
−21f), bank-200 f335 (was f345), S2 third SB set 299P/335D (+3f phase
cost), TB chain 463/570, 12/12 attacks, all on own minerals, CSV
mining_test_166_SE_20261129172857.

## 2026-11-29 18:59 — B1 f120 Smart for B3: NEGATIVE RESULT (pjitstay42)

Owner: "F120 give B1 a Smart on the mineral so that B3 moves thru".
Implemented as a `RequireFrame=120` GatherRow on B1's book. Verified
pjitstay42: the SMART went out via a wait-nudge at f120 (B1's f106 walk
order was still active, so the book row passed silently). B1's trajectory
was frame-identical to pjitstay41 and B3's return unchanged
(115P@BA-side 147D in both runs). B3's f124-132 crawl is the post-flip
gather wind-down, not a B1 collision — B3's 32f return already ties B1's
31 and beats every other B-mineral return (36-37f). No live gain; the
row remains inert. Offered the owner a real lever (delay B1's face
arrival past f135 via ~f112 walk, ~5f cost on B1's set 2) — owner moved
on to the S3/SB cascade instead; do NOT build unprompted.

## 2026-11-29 19:19 — S1 pins+bursts S3 into SB's return line (pjitstay43)

Owner: "When S1 returns to SA we want to pin and Burst S3 into SB's
Return line so that S3 will either return 200 bank or pin and burst S2 at
SB and S2 does the Pin and Burst of the 200 bank". "200 bank" = S2's
third SB deposit ([BANK-200] f335 in runs 41/42).
Implementation (`MagannathaSeFlip68Build`, gated by
`UseS3SbCascade => true` in the stay build):
- S1's return call now passes `pinBurst: UseS3SbCascade` (pinner=S1
  stacks the SA stand through S3's flip+manifest -> explosion launch).
- New `AppendStayS3SbCascadeTail`: S3 sets 1-2 = AppendCycle +
  AppendSaPounceOutbound (GateJump + walk + CrossOutGateJumpRow + park +
  pounce, bank-gate targets fixed up post-loop); set 3 = FlipWait +
  detour MoveRow to SB's SmHarvestPoint (tol 0.75) + Wait on
  HarvestReleaseGate+FreeOnly vs SB + Wait
  RequireFramesSinceCycleEnd=PinBurstHoldAfterFlipFrames + ReturnRow
  (Queue=false) + HandoffWait, then outbound + AppendCycle +
  AppendParkPounceLoop.
Verified pjitstay43: S3 71P@SA 103D, 176P@SA **201D** (return #2 7f
faster = burst), 281P@SA **335D** (detour deposit = the BANK-200 frame —
S3 "returned the 200 bank"); S1 slid ~13-20f/cycle (expected pin&burst
cadence cost); S2 299P@SB **331D** (was 335D, only 4f better — full-speed
S2 burst NOT confirmed); BANK-200 f335; 12/12 attacks;
RawUnitsCount=200.
REGRESSION FOUND: 1-T3 wandered to TB (673P@TB 717D). Root cause: T3's
book pass shifted 2f -> parked on T1's exact TA stand (127.066,19.350)
7f before T1's f476 flip -> T1's exit deadlocked ~30f -> T3's send gate
starved -> wait-nudges f609/f623 gave T3 an unserved gather -> engine
re-pathed T3 to TB. Fix: `pinBurst: true` on T3's AppendPairHomeTail
call (pinner=T3 stacks TA stand through T1's flip -> burst instead of
jam; mirrors the SA treatment). Verification run: pjitstay44.

## 2026-11-29 19:19 (cont.) — T3 wander regression FIXED (pjitstay44)

`pinBurst: true` added to T3's `AppendPairHomeTail` call (pinner=T3
stacks the TA stand through T1's flip+manifest -> explosion launch
instead of the 30f deadlock that starved T3's send gate and let the
engine re-path T3 to TB). Verified pjitstay44:
- 1-T3 TA-only all 6 cycles (no TB wander): 115/227/334/439/543/649P,
  last return 84f matches run 42's 86f (pre-existing late-game corridor
  crossing with T1's outbound, NOT a new stall).
- 2-T1 f476-flip cycle deposit 519D (was 541D jammed in run 43; normal
  30-32f returns throughout — the jam is gone).
- 4-S3 burst intact: 176P@SA **201D**; third-set SB detour deposit
  **338D** = [BANK-200] frame=338 (S3 returned the 200 bank again).
- 6-S2 299P@SB **329D** (was 335D pre-cascade, 331D in run 43) — but
  WPOS shows S2's exit still ramps from standstill (0.114->0.164 u/f
  over 6f after a 7f stationary wind-down): the full-speed S2 burst is
  STILL not achieved, only the phase improvement.
- 12/12 attacks, RawUnitsCount=200, every worker on its own minerals.
- CSV mining_test_166_SE_20261129195213.

## 2026-11-29 20:19 — S3 burst-EAST to SB's SMR line (pjitstay50)

Owner 19:58/20:19 spec (diagram: circle on S3 at SA, arrow NE into SB's
return corridor): "queue a Facing command on S3 to face east… S1 should be
a little West to burst S3 to SB's SMR" — run 44's dead-center stack + NW
aim had thrown S3 west ("the Burst was a total failure").
Implementation (`MagannathaSeFlip68Build`, stay build):
- `AppendStayS3SbCascadeTail` set 1 = plain `AppendCycle` SMR (NO east
  detour — no pinner exists at f71, the detour was pure cost) +
  `AppendSaPounceOutbound`; set 2 = new `AppendSaBurstEastReturn` +
  pounce outbound; set-3 detour and set-4+ loop unchanged.
- `AppendSaBurstEastReturn`: FlipWait -> MoveRow(aim) x2 ->
  `LiteralArrivalGateJumpRow(aim)` -> MoveRow(thru) x2 ->
  `LiteralArrivalGateJumpRow(sb.SmReturnPoint)` -> MoveRow(SMR) ->
  ReturnRow -> HandoffWait. aim = closest point on the SA-harvest ->
  SB-harvest segment to SB's SmReturnPoint (~(131.34,20.79)); thru = SMR
  +1u along that bearing. New `WorkerInstructionPoint`s
  `LiteralArrivalGate` (SMR-gate logic vs a literal point; the
  ResolveInstructionPoint literal early-return must EXCLUDE it or the
  gate resolves instantly) and `PinBurstPartnerLive`.
- S1's pin press is now LIVE-TRACKING: `AppendParkPounceLoop` accepts
  `pinBurstDx` (S1 passes -0.25 when `UseS3SbCascade`) and the pin row
  becomes Move to `PinBurstPartnerLive` = partner live pos + (dx,0) —
  an un-completable press that holds contact through the flip wind-down.
  Reachable FIXED offsets (0.5u/0.25u) let the pinner settle and
  separation drifted the pair apart before the manifest (runs 45/47: no
  contact, no burst). A single or queued facing Move is overridden
  same-frame by the next non-queued row (run 45) — the gate-jump loop is
  what re-issues the move after the ~8f gather wind-down.
Verified pjitstay50: 4-S3 71P@SA 103D (set 1 back to 32f plain SMR),
176P@SA 210D (burst-east works: launch ~0.14 u/f out of the manifest
toward SB's SMR line, cruised NW along it, clean dock), 284P@SA 334D
(set-3 detour; S2's third SB deposit 327D — fastest yet, S3's pin
launched it, the cascade works). BANK-200 f334; 12/12 attacks; T-chains
clean. Burst launch is ~0.14 u/f vs full cruise 0.176 — the orderless
pinner absorbs the explosion, so the full-speed burst is STILL open.
REGRESSION EXPOSED: 6-S2 mined SB a 4th time (483P@SB 528D) instead of
pairing to TB — see next entry.

## 2026-11-29 21:57 — wait-nudge per-mineral disarm FIX (pjitstay52)

Run 50 regression: S2 298P@SB 327D -> parked at the TB stand waiting out
T2's harvest -> wait-nudges f347/361/375 fired, then the net DIED (no
f389/f407) -> f393 pounce Smart->TB (gate ready on T2's 32 accumulated
frames) was instantly engine-redirected and S2 walked NE to a bogus 4th
SB set (483P@SB 528D, TB only at 602P).
Root cause (instrumented pjitstay51, new [WAIT NUDGE] disarm logs): the
TA/TB footprints OVERLAP at the stand (patch centers ~1.4u apart; the
parked waiter is within the tracker's 1.5u radius of BOTH). At ~f380 the
engine re-targeted S2's waiting gather order from busy TB to the FREE
neighbor TA; the harvest tracker promoted S2 as TA's ACTIVE HARVESTER;
IssueWaitNudges' disarm used the PER-WORKER
`_harvestFrameTracker.IsActiveHarvester(workerTag)` and killed S2's TB
entry at f380 ("done waiting" — wrong mineral!). With no re-Smarts the
engine owned S2.
Fix (one condition): the "harvest is ours" disarm is now PER MINERAL —
`_harvestFrameTracker.GetActiveHarvesterTag(mineralTag) == workerTag`.
A worker the engine re-points at a neighbor patch keeps getting
re-Smarted onto its book mineral until it truly takes THAT mineral
(owner 2026-11-29 06:57/08:03: no wandering off assigned minerals).
Kept the three rare [WAIT NUDGE] disarm log lines (net arm/disarm is
otherwise invisible in F5 step-throughs); removed the per-send ARM diag.
Verified pjitstay52: 6-S2 298P@SB 327D **460P@TB 493D** (matches the
pre-regression best, run 49's 459P) then TB 567/601, 690/796 — NO 4th
SB set; nudges f347/361/375/389/407 all fired; f408 disarm =
activeOnWaitedMineral=true (T2's flip promoted S2 on TB — correct); S3
burst intact (176P@SA 210D, 284P@SA 334D); BANK-200 f334; 12/12
attacks; every worker on its own minerals; T3 also recovered
(439P@TA vs 467P in run 51 — the phantom-TA-harvester window had
delayed T3's gate). CSV mining_test_166_SE_20261129215653 (bin output
dir). Same per-worker IsActiveHarvester pattern remains at
IsBusyWaitDiverted (~6476) and IssuePreFlipQueuedReturns (~10063) — left
as-is (no harm observed; same theoretical neighbor-patch edge).
Next run number: pjitstay53.
