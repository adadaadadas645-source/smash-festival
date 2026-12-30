#!/bin/bash
# Oyunun son halini simulatore kurar ve acar. Unity kapali olmali. Kullanim: bash Design/Araclar/simulatorde_ac.sh
set -e
cd "$(dirname "$0")/../.."
UNITY="/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity"
echo "1/3 Unity projeyi cikariyor (birkac dakika)..."
"$UNITY" -batchmode -projectPath "$PWD" -buildTarget iOS -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSSimulator -logFile Logs/sim_build.log \
  || { echo "Unity hata verdi:"; grep -E "error CS|Error building|BuildFailed" Logs/sim_build.log | sort -u | head -20; exit 1; }
echo "2/3 Xcode derliyor..."
xcodebuild -project Builds/iOS-sim/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -sdk iphonesimulator -arch arm64 \
  -derivedDataPath Builds/iOS-sim-dd CODE_SIGNING_ALLOWED=NO build > Logs/sim_xcode.log 2>&1 \
  || { echo "Xcode hata verdi:"; grep -E "error:" Logs/sim_xcode.log | head -20; exit 1; }
echo "3/3 Simulatore kuruluyor..."
open -a Simulator
xcrun simctl bootstatus "iPhone 17" -b > /dev/null
xcrun simctl install booted Builds/iOS-sim-dd/Build/Products/Release-iphonesimulator/SmashFestival.app
xcrun simctl terminate booted com.blocks.boom 2>/dev/null || true
xcrun simctl launch booted com.blocks.boom
echo "Hazir."
