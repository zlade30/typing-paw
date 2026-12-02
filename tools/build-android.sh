#!/bin/bash
# Builds the signed Android App Bundle (.aab) for Google Play.
#
#   tools/build-android.sh
#
# The upload key's password is never written into the project. Save it once in the Mac's
# Keychain and the build reads it from there:
#
#   security add-generic-password -a "$USER" -s typingpaw-upload-key -w
#
# Without that, the script asks for it. Close the Unity editor on this project first.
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
KEYCHAIN_ITEM="${PAW_KEYCHAIN_ITEM:-typingpaw-upload-key}"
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

# The password comes from the Mac's Keychain if it was saved there (see the top of this
# file), and is asked for otherwise.
if [ -z "${PAW_KEYSTORE_PASS:-}" ]; then
  PAW_KEYSTORE_PASS="$(security find-generic-password -s "$KEYCHAIN_ITEM" -w 2>/dev/null || true)"
fi
if [ -z "${PAW_KEYSTORE_PASS:-}" ]; then
  [ -t 0 ] || fail "no password saved in the Keychain as '$KEYCHAIN_ITEM', and no terminal to ask in."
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

# Unity rewrites a few settings files as it builds (the keystore fields, the render
# pipeline's build-time filters). Put them back exactly as they were afterwards, so a
# build never leaves a change to commit.
KEEP="$(mktemp -d)"
TOUCHED=(ProjectSettings/ProjectSettings.asset ProjectSettings/UnityConnectSettings.asset
         Assets/Settings/DefaultVolumeProfile.asset Assets/Settings/Mobile_RPAsset.asset
         Assets/Settings/PC_RPAsset.asset Assets/Settings/UniversalRenderPipelineGlobalSettings.asset)
for f in "${TOUCHED[@]}"; do
  [ -f "$ROOT/$f" ] && { mkdir -p "$KEEP/$(dirname "$f")"; cp "$ROOT/$f" "$KEEP/$f"; }
done
put_back() {
  for f in "${TOUCHED[@]}"; do [ -f "$KEEP/$f" ] && cp "$KEEP/$f" "$ROOT/$f"; done
  rm -rf "$KEEP"
}
trap put_back EXIT

# Google's sample ad ids only ever show test ads, which earn nothing: wrong for a
# release. The real ids are in; this catches them being swapped back by mistake.
# See docs/ads-setup.md.
if grep -qs "ca-app-pub-3940256099942544" "$ROOT/Assets/Resources/Shop.asset" \
     "$ROOT/Assets/GoogleMobileAds/Resources/GoogleMobileAdsSettings.asset"; then
  echo "warning: this build still has Google's TEST ad ids. It will show test ads only."
  echo "         Put your AdMob ids in before a release (docs/ads-setup.md)."
fi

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
