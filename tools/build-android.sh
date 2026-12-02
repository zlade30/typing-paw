#!/bin/bash
# Builds the signed Android App Bundle (.aab) for Google Play.
#
#   tools/build-android.sh
#
# It asks for the upload key's password and passes it straight to the build; the password
# is not saved anywhere. Close the Unity editor on this project first.
#
# Defaults, each of which can be set in the environment instead:
#   PAW_KEYSTORE   ~/keys/typingpaw-upload.jks
#   PAW_KEY_ALIAS  typingpaw
#   UNITY          the editor version in ProjectSettings/ProjectVersion.txt, from Unity Hub
#
# Before each upload to Google Play, raise the build number (Player Settings > Android >
# Bundle Version Code): Google refuses a number it has seen before.
set -euo pipefail

ROOT="${PAW_PROJECT:-$(cd "$(dirname "$0")/.." && pwd)}"
KEYSTORE="${PAW_KEYSTORE:-$HOME/keys/typingpaw-upload.jks}"
ALIAS="${PAW_KEY_ALIAS:-typingpaw}"
VERSION_FILE="$ROOT/ProjectSettings/ProjectVersion.txt"
EDITOR_VERSION="$(sed -n 's/^m_EditorVersion: //p' "$VERSION_FILE")"
UNITY="${UNITY:-/Applications/Unity/Hub/Editor/$EDITOR_VERSION/Unity.app/Contents/MacOS/Unity}"

fail() { echo "error: $*" >&2; exit 1; }

[ -x "$UNITY" ] || fail "Unity $EDITOR_VERSION not found at $UNITY (set UNITY to its path)."
[ -f "$KEYSTORE" ] || fail "no keystore at $KEYSTORE (set PAW_KEYSTORE to its path)."
# Only a running editor counts: Unity leaves Temp/UnityLockfile behind when it crashes.
if ps ax -o command | grep -i "[U]nity.app/Contents/MacOS/Unity" | grep -iqF -- "-projectpath $ROOT"; then
  fail "this project is open in the Unity editor. Close it and run again."
fi

if [ -z "${PAW_KEYSTORE_PASS:-}" ]; then
  read -r -s -p "Password for $(basename "$KEYSTORE"): " PAW_KEYSTORE_PASS
  echo
fi
export PAW_KEYSTORE_PASS
keytool -list -keystore "$KEYSTORE" -alias "$ALIAS" -storepass:env PAW_KEYSTORE_PASS >/dev/null 2>&1 \
  || fail "that password does not open the keystore, or it has no key called '$ALIAS'."

SETTINGS="$ROOT/ProjectSettings/ProjectSettings.asset"
VERSION="$(sed -n 's/^  bundleVersion: //p' "$SETTINGS")"
CODE="$(sed -n 's/^  AndroidBundleVersionCode: //p' "$SETTINGS")"
OUT_DIR="$ROOT/Builds"
OUT="$OUT_DIR/TypingPaw-$VERSION-$CODE.aab"
LOG="$OUT_DIR/android-build.log"
mkdir -p "$OUT_DIR"
rm -f "$OUT"

# Unity rewrites the keystore fields in ProjectSettings as it builds. Put the file back
# exactly as it was afterwards, so a build never leaves a change to commit.
KEEP="$(mktemp)"
cp "$SETTINGS" "$KEEP"
trap 'cp "$KEEP" "$SETTINGS"; rm -f "$KEEP"' EXIT

echo "Building Typing Paw $VERSION (build $CODE). This takes several minutes..."
set +e
PAW_KEYSTORE="$KEYSTORE" PAW_KEY_ALIAS="$ALIAS" PAW_OUT="$OUT" \
  "$UNITY" -batchmode -projectPath "$ROOT" -buildTarget Android \
  -executeMethod PawType.EditorTools.ReleaseBuild.AndroidBundle -logFile "$LOG" >/dev/null 2>&1
STATUS=$?
set -e
grep "\[ReleaseBuild\]" "$LOG" || true
[ "$STATUS" -eq 0 ] && [ -f "$OUT" ] || fail "the build failed. See $LOG"

echo
echo "Signed by:"
keytool -printcert -jarfile "$OUT" | grep -E "Owner:|SHA256:" | sed 's/^/  /'
echo "Built $OUT ($(du -h "$OUT" | cut -f1 | tr -d ' '))"
