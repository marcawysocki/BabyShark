#!/bin/bash
# S3 combo sweep: burst frame x SMART tolerance
cd "$(dirname "$0")/.."
RES=test-runs/sweep_s3combo_results.txt
: > "$RES"
for COMBO in "$@"; do
  B=${COMBO%%,*}; T=${COMBO##*,}
  TAG="b${B}_t$(echo $T | tr . _)"
  LOG=test-runs/sweep_s3combo_${TAG}.log
  tasklist //FI "IMAGENAME eq SC2_x64.exe" 2>/dev/null | grep -i sc2 | awk '{print $2}' | xargs -r -I{} taskkill //PID {} //F >/dev/null 2>&1
  sleep 1
  "/c/Program Files/dotnet/dotnet.exe" run --no-build -- --seed=3 --patternjitstay --nocolavoid --stepwindow=450 --wpos --s3burst=$B --s3smarttol=$T > "$LOG" 2>&1
  EXIT=$?
  CHAINS=$(python test-runs/pjitstay5_chains.py "$LOG" 2>/dev/null)
  S3=$(echo "$CHAINS" | grep "^4-S3" | head -1)
  S1=$(echo "$CHAINS" | grep "^5-S1" | head -1)
  T2=$(echo "$CHAINS" | grep "^3-T2" | head -1)
  SMART=$(grep "worker=4352901121" "$LOG" | grep "command=SMART targetTag=4304142337" | head -1 | grep -o "frame=[0-9]*" | head -1)
  ATK=$(grep -c "command=ATTACK" "$LOG")
  echo "B=$B T=$T exit=$EXIT atk=$ATK smartSA=$SMART | S3: $S3 | S1: $S1 | T2: $T2" >> "$RES"
  echo "done $TAG"
done
