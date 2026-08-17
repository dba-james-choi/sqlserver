#!/usr/bin/env bash
# Cloud-session SessionStart hook: reconstructs OCI CLI credentials and the
# Resource Manager apply-retry script from the environment's OCI_* variables.
# Contains no secrets itself; values come from the cloud environment's
# Environment variables at runtime. No-ops locally where those aren't set.
set -uo pipefail

if [ -z "${OCI_USER:-}" ] || [ -z "${OCI_PRIVATE_KEY_B64:-}" ]; then
  exit 0
fi

if [ ! -x "$HOME/.oci_venv/bin/oci" ]; then
  python3 -m venv "$HOME/.oci_venv" 2>/dev/null || true
  "$HOME/.oci_venv/bin/pip" install --quiet oci-cli
fi

mkdir -p "$HOME/.oci"
umask 177

# Environment variables pasted through a browser textarea can pick up stray
# \r (CRLF) or trailing whitespace, which silently corrupts OCIDs and breaks
# base64 decoding of the key. Strip that out before writing anything.
clean_var() { printf '%s' "$1" | tr -d '\r' | sed -e 's/[[:space:]]*$//' -e 's/^[[:space:]]*//'; }
OCI_USER_C=$(clean_var "$OCI_USER")
OCI_FINGERPRINT_C=$(clean_var "$OCI_FINGERPRINT")
OCI_TENANCY_C=$(clean_var "$OCI_TENANCY")
OCI_REGION_C=$(clean_var "$OCI_REGION")
OCI_PRIVATE_KEY_B64_C=$(printf '%s' "$OCI_PRIVATE_KEY_B64" | tr -d '[:space:]')

printf '%s' "$OCI_PRIVATE_KEY_B64_C" | base64 -d > "$HOME/.oci/oci_api_key.pem"
cat > "$HOME/.oci/config" <<EOF
[DEFAULT]
user=$OCI_USER_C
fingerprint=$OCI_FINGERPRINT_C
tenancy=$OCI_TENANCY_C
region=$OCI_REGION_C
key_file=$HOME/.oci/oci_api_key.pem
EOF

cat > "$HOME/retry_apply.sh" <<'SCRIPT'
#!/usr/bin/env bash
set -uo pipefail
export SUPPRESS_LABEL_WARNING=True
OCI="$HOME/.oci_venv/bin/oci"
CONFIG="$HOME/.oci/config"
STACK_ID="$OCI_STACK_ID"

if [ ! -f "$CONFIG" ]; then
  echo "STATUS:CONFIG_MISSING"
  exit 2
fi

RESULT=$("$OCI" --config-file "$CONFIG" resource-manager job create \
  --stack-id "$STACK_ID" \
  --operation APPLY \
  --apply-job-plan-resolution '{"isAutoApproved": true}' \
  --wait-for-state SUCCEEDED --wait-for-state FAILED --wait-for-state CANCELED \
  --max-wait-seconds 600 2>/dev/null)

echo "$RESULT" > "$HOME/last_job_result.json"

STATE=$(echo "$RESULT" | python3 -c "import json,sys; d=json.load(sys.stdin); print(d['data']['lifecycle-state'])" 2>/dev/null)
JOB_ID=$(echo "$RESULT" | python3 -c "import json,sys; d=json.load(sys.stdin); print(d['data']['id'])" 2>/dev/null)

if [ "$STATE" == "SUCCEEDED" ]; then
  echo "STATUS:SUCCEEDED"
  echo "JOB_ID:$JOB_ID"
  exit 0
fi

if [ -n "$JOB_ID" ]; then
  LOG=$("$OCI" --config-file "$CONFIG" resource-manager job get-job-logs-content --job-id "$JOB_ID" 2>/dev/null)
  if echo "$LOG" | grep -qi "Out of host capacity"; then
    echo "STATUS:CAPACITY_ERROR"
    exit 1
  fi
  echo "STATUS:OTHER_ERROR"
  echo "$LOG" | tail -40
  exit 3
fi

echo "STATUS:UNKNOWN_ERROR"
echo "$RESULT"
exit 4
SCRIPT
chmod +x "$HOME/retry_apply.sh"
