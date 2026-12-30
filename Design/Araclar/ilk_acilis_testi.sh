#!/bin/bash
# Oyunu ilk kez yuklenmis gibi acar: ayri bir simulator telefonu kullanir, senin simulatorundeki oyuna ve bolumune dokunmaz.
# Unity kapali olmali. Kullanim: bash Design/Araclar/ilk_acilis_testi.sh   (derlemeden yeniden acmak: ... --tekrar)
set -e
cd "$(dirname "$0")/../.."
UNITY="/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity"
APP=Builds/iOS-sim-dd/Build/Products/Release-iphonesimulator/SmashFestival.app
OUT=Logs/ilk_acilis; mkdir -p "$OUT"
echo "basladi $(date)" > "$OUT/durum.txt"
if [ "$1" != "--tekrar" ]; then
  echo "1/3 Unity projeyi cikariyor (birkac dakika)..."
  "$UNITY" -batchmode -projectPath "$PWD" -buildTarget iOS -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSSimulator -logFile Logs/ilk_build.log \
    || { echo "unity hata" >> "$OUT/durum.txt"; echo "Unity hata verdi:"; grep -E "error CS|Error building|BuildFailed|another Unity instance" Logs/ilk_build.log | sort -u | head -20; exit 1; }
  echo "2/3 Xcode derliyor..."
  xcodebuild -project Builds/iOS-sim/Unity-iPhone.xcodeproj -scheme Unity-iPhone -configuration Release -sdk iphonesimulator -arch arm64 \
    -derivedDataPath Builds/iOS-sim-dd CODE_SIGNING_ALLOWED=NO build > Logs/ilk_xcode.log 2>&1 \
    || { echo "xcode hata" >> "$OUT/durum.txt"; echo "Xcode hata verdi:"; grep -E "error:" Logs/ilk_xcode.log | head -20; exit 1; }
fi
echo "3/3 Ilk kez yuklenmis gibi aciliyor..."
AD="Smash Ilk Acilis"
xcrun simctl list devices available | grep -q "$AD (" || xcrun simctl create "$AD" "iPhone 17" > /dev/null
open -a Simulator
xcrun simctl bootstatus "$AD" -b > /dev/null
xcrun simctl uninstall "$AD" com.blocks.boom 2>/dev/null || true
xcrun simctl install "$AD" "$APP"
xcrun simctl launch "$AD" com.blocks.boom > /dev/null
echo "acildi" >> "$OUT/durum.txt"
sleep 9; xcrun simctl io "$AD" screenshot "$OUT/1_acilis.png" > /dev/null 2>&1 || true
echo "Accept & Play'e bas, sonra 1-2 dakika oyna (Claude da basabilir)."
echo "bekliyor" >> "$OUT/durum.txt"
DATA=$(xcrun simctl get_app_container "$AD" com.blocks.boom data)
son() { ls -t "$DATA"/Documents/perf/perf_*.log 2>/dev/null | head -1; }
for i in $(seq 1 100); do grep -q "FIRST shot shown" "$(son)" 2>/dev/null && break; sleep 2; done
sleep 2; xcrun simctl io "$AD" screenshot "$OUT/2_anlatim.png" > /dev/null 2>&1 || true
echo "anlatim" >> "$OUT/durum.txt"
for i in $(seq 1 100); do grep -q "FIRST shot over" "$(son)" 2>/dev/null && break; sleep 2; done
sleep 1; xcrun simctl io "$AD" screenshot "$OUT/3_atistan_sonra.png" > /dev/null 2>&1 || true
cp "$(son)" "$OUT/oyun.log" 2>/dev/null || true
echo "bitti" >> "$OUT/durum.txt"
echo "Test bitti."
