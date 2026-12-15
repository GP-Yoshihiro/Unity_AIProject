#!/usr/bin/env bash
# MemoryMatch の EditMode テストを unity-cli で実行し、結果を要約する。
set -u
cd "$(dirname "$0")/../../.."
until unity-cli tool call get_compilation_state 2>/dev/null | grep -q '"isCompiling": false'; do sleep 2; done
start=$(unity-cli tool call run_tests --json '{"testMode":"EditMode","filter":"MemoryMatch.Tests"}' 2>&1)
if ! echo "$start" | grep -q '"status": "running"'; then echo "$start"; exit 1; fi
while :; do
  out=$(unity-cli --output json tool call get_test_status --json '{"includeTestResults":true}' 2>&1)
  echo "$out" | grep -q '"status":"running"' || break
  sleep 2
done
echo "$out" | python -c '
import json,sys
d=json.load(sys.stdin)["data"]
tests=[t for t in d.get("tests",[]) if t["fullName"].startswith("MemoryMatch.")]
fails=[t for t in tests if t["status"]!="Passed"]
print("MemoryMatch tests: %d passed, %d failed" % (len(tests)-len(fails), len(fails)))
for t in fails: print("FAIL", t["fullName"], "::", (t.get("message") or "")[:300])
'
