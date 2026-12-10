#!/bin/bash
# S3 BA-walk starting-angle sweep (owner 2026-11-28 12:05)
cd "$(dirname "$0")/.."
RES=test-runs/sweep_s3walkba_results.txt
: > "$RES"
for N in "$@"; do
  LOG=test-runs/sweep_s3walkba_f${N}.log
  tasklist //FI "IMAGENAME eq SC2_x64.exe" 2>/dev/null | grep -i sc2 | awk '{print $2}' | xargs -r -I{} taskkill //PID {} //F >/dev/null 2>&1
  sleep 1
  EXTRA=""
  if [ "$N" != "geom" ]; then EXTRA="--s3burst=$N"; fi
  "/c/Program Files/dotnet/dotnet.exe" run --no-build -- --seed=3 --patternjitstay --nocolavoid --stepwindow=450 --wpos --s3walkba $EXTRA > "$LOG" 2>&1
  EXIT=$?
  RAW=$(grep -m1 "RawUnitsCount" "$LOG" | grep -o "=[0-9]*")
  CHAINS=$(python test-runs/pjitstay5_chains.py "$LOG" 2>/dev/null)
  S3=$(echo "$CHAINS" | grep "^4-S3" | head -1)
  S1=$(echo "$CHAINS" | grep "^5-S1" | head -1)
  T2=$(echo "$CHAINS" | grep "^3-T2" | head -1)
  SMART=$(grep "worker=4352901121" "$LOG" | grep "command=SMART targetTag=4304142337" | head -1 | grep -o "frame=[0-9]*" | head -1)
  ATK=$(grep -c "command=ATTACK" "$LOG")
  PEND=$(grep -c "PENDING" "$LOG")
  echo "N=$N exit=$EXIT raw$RAW atk=$ATK pend=$PEND smartSA=$SMART | S3: $S3 | S1: $S1 | T2: $T2" >> "$RES"
  echo "done N=$N"
done
