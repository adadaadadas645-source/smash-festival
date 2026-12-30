#!/bin/bash
# Google'in izin formunu simulatorde dener: once Avrupa'daymis gibi (form cikmali), sonra oldugu yerden (form cikmamali).
# Reklamlar ve Meta kapalidir. Unity kapali olmali. Kullanim: bash Design/Araclar/izin_testi.sh
set -e
cd "$(dirname "$0")/../.."
UNITY="/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity"
OUT=Logs/izin_testi; mkdir -p "$OUT"
echo "basladi $(date)" > "$OUT/durum.txt"
echo "1/4 Unity projeyi cikariyor (birkac dakika)..."
"$UNITY" -batchmode -projectPath "$PWD" -buildTarget iOS -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSSimulatorConsent -logFile Logs/izin_build.log \
  || { echo "unity hata" >> "$OUT/durum.txt"; echo "Unity hata verdi:"; grep -E "error CS|Error building|BuildFailed|another Unity instance" Logs/izin_build.log | sort -u | head -20; exit 1; }
if grep -q "pod install failed" Logs/izin_build.log; then echo "pod hata" >> "$OUT/durum.txt"; echo "pod install olmadi, Logs/izin_build.log dosyasina bak."; exit 1; fi
echo "2/4 Xcode derliyor..."
xcodebuild -workspace Builds/iOS-sim/Unity-iPhone.xcworkspace -scheme Unity-iPhone -configuration Release -sdk iphonesimulator -arch arm64 \
  -derivedDataPath Builds/iOS-sim-dd CODE_SIGNING_ALLOWED=NO build > Logs/izin_xcode.log 2>&1 \
  || { echo "xcode hata" >> "$OUT/durum.txt"; echo "Xcode hata verdi:"; grep -E "error:" Logs/izin_xcode.log | head -20; exit 1; }
open -a Simulator
xcrun simctl bootstatus "iPhone 17" -b > /dev/null
xcrun simctl install "iPhone 17" Builds/iOS-sim-dd/Build/Products/Release-iphonesimulator/SmashFestival.app
DATA=$(xcrun simctl get_app_container "iPhone 17" com.blocks.boom data)
# Oyunun yazdigi son dosya: sonuc satiri "CONSENT ..." orada.
son() { ls -t "$DATA"/Documents/perf/perf_*.log 2>/dev/null | head -1; }
ac() { xcrun simctl terminate "iPhone 17" com.blocks.boom 2>/dev/null || true; sleep 1; SIMCTL_CHILD_BS_EUROPE=$1 xcrun simctl launch "iPhone 17" com.blocks.boom > /dev/null; }
resim() { xcrun simctl io "iPhone 17" screenshot "$OUT/$1.png" > /dev/null 2>&1 || true; }

echo "3/4 Avrupa'daymis gibi aciliyor. Form cikinca birini sec (Claude da secebilir)."
echo "avrupa acildi" >> "$OUT/durum.txt"
ac 1; sleep 25; resim avrupa_form
for i in $(seq 1 120); do
  if grep -qE "CONSENT (4|8|24|40|56):" "$(son)" 2>/dev/null; then break; fi
  sleep 3
done
sleep 5; resim avrupa_cevaptan_sonra
cp "$(son)" "$OUT/avrupa.log" 2>/dev/null || true
grep "CONSENT" "$OUT/avrupa.log" || echo "Cevap gelmedi."

echo "4/4 Oldugu yerden (Avrupa disi) aciliyor: form cikmamali."
echo "avrupa disi acildi" >> "$OUT/durum.txt"
ac 0; sleep 30; resim avrupa_disi
cp "$(son)" "$OUT/avrupa_disi.log" 2>/dev/null || true
grep "CONSENT" "$OUT/avrupa_disi.log" || echo "Cevap gelmedi."
echo "bitti" >> "$OUT/durum.txt"
echo "Test bitti."
