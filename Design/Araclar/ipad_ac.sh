#!/bin/bash
# Oyunun son halini iPad simulatorunde acar (iPad Pro 13 varsa o, yoksa bulunan ilk iPad). Unity kapali olmali.
# Kullanim: bash Design/Araclar/ipad_ac.sh            (son kodu derler, iPad'e kurar, acar)
#           bash Design/Araclar/ipad_ac.sh --tekrar   (derlemeden, son derlenmis oyunu iPad'e kurar)
#           bash Design/Araclar/ipad_ac.sh 57         (istersen bir levelden: ana sayfada o level gorunur)
set -e
cd "$(dirname "$0")/../.."
UNITY="/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity"
LEVEL=""; AGAIN=""
for a in "$@"; do [ "$a" = "--tekrar" ] && AGAIN=1 || LEVEL="$a"; done

if [ -z "$AGAIN" ]; then
  echo "1/3 Unity projeyi cikariyor (birkac dakika)..."
  "$UNITY" -batchmode -projectPath "$PWD" -buildTarget iOS -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSSimulator -logFile Logs/sim_build.log \
    || { echo "Unity hata verdi:"; grep -E "error CS|Error building|BuildFailed|another Unity instance" Logs/sim_build.log | sort -u | head -20; exit 1; }
  echo "2/3 Xcode derliyor..."
  PROJ=(-project Builds/iOS-sim/Unity-iPhone.xcodeproj)
  [ -d Builds/iOS-sim/Unity-iPhone.xcworkspace ] && PROJ=(-workspace Builds/iOS-sim/Unity-iPhone.xcworkspace)
  xcodebuild "${PROJ[@]}" -scheme Unity-iPhone -configuration Release -sdk iphonesimulator -arch arm64 \
    -derivedDataPath Builds/iOS-sim-dd CODE_SIGNING_ALLOWED=NO build > Logs/sim_xcode.log 2>&1 \
    || { echo "Xcode hata verdi:"; grep -E "error:" Logs/sim_xcode.log | sort -u | head -20; exit 1; }
fi
APP=$(ls -d Builds/iOS-sim-dd/Build/Products/Release-iphonesimulator/*.app 2>/dev/null | head -1)
[ -n "$APP" ] || { echo "Derlenmis oyun yok; --tekrar olmadan calistir."; exit 1; }

echo "3/3 iPad simulatoru aciliyor..."
xcrun simctl list devices available -j > /tmp/sf_sims.json
IPAD=$(python3 - <<'PY'
import json
d=json.load(open('/tmp/sf_sims.json'))['devices']
pads=[x for k,v in d.items() if 'iOS' in k for x in v if x.get('name','').startswith('iPad')]
pads.sort(key=lambda x:(x['state']!='Booted','Pro' not in x['name'],'13' not in x['name']))
print(pads[0]['udid']+'|'+pads[0]['name'] if pads else '')
PY
)
[ -n "$IPAD" ] || { echo "iPad simulatoru yok. Xcode > Settings > Components'ten bir iOS simulatoru indir."; exit 1; }
UDID="${IPAD%%|*}"; echo "   ${IPAD#*|}"
xcrun simctl boot "$UDID" 2>/dev/null || true
open -a Simulator --args -CurrentDeviceUDID "$UDID"
xcrun simctl bootstatus "$UDID" -b > /dev/null
xcrun simctl terminate "$UDID" com.blocks.boom 2>/dev/null || true
xcrun simctl install "$UDID" "$APP"
xcrun simctl spawn "$UDID" defaults write com.blocks.boom bs_terms_accepted -int 1
if [ -n "$LEVEL" ]; then
  xcrun simctl spawn "$UDID" defaults write com.blocks.boom bs_level -int "$LEVEL"
  xcrun simctl spawn "$UDID" defaults write com.blocks.boom bs_lives -int 5
fi
xcrun simctl launch "$UDID" com.blocks.boom > /dev/null
echo "Hazir: oyun iPad simulatorunde acik."
