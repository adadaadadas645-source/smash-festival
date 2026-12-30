#!/bin/bash
# Oyunu simulatorde istenen levelden acar (oyuncu o levelde gibi). Unity kapali olmali.
# Kullanim: bash Design/Araclar/level_ac.sh 15          (son kodu derler, kurar, level 15'ten acar)
#           bash Design/Araclar/level_ac.sh 15 --tekrar (derlemeden, kurulu oyunu level 15'ten acar)
set -e
cd "$(dirname "$0")/../.."
LEVEL="${1:-15}"
UNITY="/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity"
APP=Builds/iOS-sim-dd/Build/Products/Release-iphonesimulator/SmashFestival.app
if [ "$2" != "--tekrar" ]; then
  echo "1/3 Unity projeyi cikariyor (birkac dakika)..."
  "$UNITY" -batchmode -projectPath "$PWD" -buildTarget iOS -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSSimulator -logFile Logs/sim_build.log \
    || { echo "Unity hata verdi:"; grep -E "error CS|Error building|BuildFailed" Logs/sim_build.log | sort -u | head -20; exit 1; }
  echo "2/3 Xcode derliyor..."
  xcodebuild -project Builds/iOS-sim/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -sdk iphonesimulator -arch arm64 \
    -derivedDataPath Builds/iOS-sim-dd CODE_SIGNING_ALLOWED=NO build > Logs/sim_xcode.log 2>&1 \
    || { echo "Xcode hata verdi:"; grep -E "error:" Logs/sim_xcode.log | head -20; exit 1; }
fi
echo "3/3 Simulatore kuruluyor, level $LEVEL..."
open -a Simulator
xcrun simctl bootstatus "iPhone 17" -b > /dev/null
xcrun simctl terminate booted com.blocks.boom 2>/dev/null || true
[ "$2" != "--tekrar" ] && xcrun simctl install booted "$APP"
# Oyunun kendi kaydi (PlayerPrefs): bulundugu level, kosullar kabul, bol can.
xcrun simctl spawn booted defaults write com.blocks.boom bs_level -int "$LEVEL"
xcrun simctl spawn booted defaults write com.blocks.boom bs_lives -int 5
xcrun simctl spawn booted defaults write com.blocks.boom bs_terms_accepted -int 1
xcrun simctl spawn booted defaults delete com.blocks.boom bs_try_level 2>/dev/null || true
xcrun simctl spawn booted defaults delete com.blocks.boom bs_tries 2>/dev/null || true
xcrun simctl launch booted com.blocks.boom > /dev/null
echo "Hazir: ana sayfada 'Level $LEVEL' butonuna bas."
