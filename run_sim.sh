#!/bin/bash
# Smash Festival'in son simulator build'ini (Builds/iOS-sim) derleyip iPhone 17 simulatorune kurar ve acar.
# Oyundaki ilerleme silinmez.
set -e
cd "$(dirname "$0")/Builds/iOS-sim"
SIM="B580BEE6-37C4-4DA4-B775-57D27F213E2F"   # iPhone 17
OUT="$PWD/build-sim"

xcrun simctl boot "$SIM" 2>/dev/null || true
open -a Simulator

xcodebuild -project Unity-iPhone.xcodeproj -scheme Unity-iPhone \
  -configuration Release -sdk iphonesimulator \
  -destination "id=$SIM" -derivedDataPath "$OUT" \
  CODE_SIGNING_ALLOWED=NO build | tail -5

APP=$(find "$OUT/Build/Products" -maxdepth 2 -name "*.app" -type d | head -1)
echo "Kuruluyor: $APP"
xcrun simctl terminate "$SIM" com.blocks.boom 2>/dev/null || true
xcrun simctl install "$SIM" "$APP"
xcrun simctl launch "$SIM" com.blocks.boom
echo "Tamam. Ana menude birkac saniye bekle, sonra All Levels > 333."
