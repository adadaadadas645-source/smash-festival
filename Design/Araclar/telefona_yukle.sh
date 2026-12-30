#!/bin/bash
# Oyunun son halini kabloyla bagli iPhone'a kurar ve acar. Reklamlar simulatordeki gibi sahte (test) reklam: gercek reklam yok.
# Unity kapali olmali, telefon kabloyla bagli ve kilidi acik olmali. Kullanim: bash Design/Araclar/telefona_yukle.sh
set -e
cd "$(dirname "$0")/../.."
UNITY="/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity"
TEAM=$(grep '^  appleDeveloperTeamID:' ProjectSettings/ProjectSettings.asset | awk '{print $2}')

echo "1/4 Telefon araniyor..."
xcrun devicectl list devices --json-output /tmp/sf_devices.json > /dev/null
DEVICE=$(python3 - <<'PY'
import json
d=json.load(open('/tmp/sf_devices.json')).get('result',{}).get('devices',[])
ok=[x for x in d if x.get('hardwareProperties',{}).get('platform')=='iOS' and x.get('connectionProperties',{}).get('transportType')=='wired']
ok.sort(key=lambda x: '15' not in (x.get('deviceProperties',{}).get('name','')+x.get('hardwareProperties',{}).get('marketingName','')))
print(ok[0]['identifier'] if ok else '')
PY
)
[ -n "$DEVICE" ] || { echo "Kabloyla bagli iPhone bulunamadi. Kabloyu tak, telefonun kilidini ac, 'Bu bilgisayara guven' de."; exit 1; }
echo "   Telefon: $DEVICE"

echo "2/4 Unity projeyi cikariyor (test reklamli, birkac dakika)..."
"$UNITY" -batchmode -projectPath "$PWD" -buildTarget iOS -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSDeviceNoAds -logFile Logs/telefon_build.log \
  || { echo "Unity hata verdi:"; grep -E "error CS|Error building|BuildFailed|another Unity instance" Logs/telefon_build.log | sort -u | head -20; exit 1; }
# Unity'nin pod install'u internet takilirsa yarim kalir (xcworkspace yok): burada uc kez daha denenir.
if [ ! -d Builds/iOS-device/Unity-iPhone.xcworkspace ] && [ -f Builds/iOS-device/Podfile ]; then
  for TRY in 1 2 3; do
    echo "   Kutuphaneler indiriliyor (pod install, deneme $TRY)..."
    (cd Builds/iOS-device && pod install > ../../Logs/telefon_pod.log 2>&1) && break
    sleep 5
  done
  [ -d Builds/iOS-device/Unity-iPhone.xcworkspace ] || { echo "Kutuphaneler inmedi (internet?). Ayrinti: Logs/telefon_pod.log"; tail -5 Logs/telefon_pod.log; exit 1; }
fi
PROJ=(-workspace Builds/iOS-device/Unity-iPhone.xcworkspace)
[ -d Builds/iOS-device/Unity-iPhone.xcworkspace ] || PROJ=(-project Builds/iOS-device/Unity-iPhone.xcodeproj)

echo "3/4 Xcode derleyip imzaliyor..."
xcodebuild "${PROJ[@]}" -scheme Unity-iPhone -configuration Release -destination "generic/platform=iOS" \
  -derivedDataPath Builds/iOS-phone-dd -allowProvisioningUpdates DEVELOPMENT_TEAM="$TEAM" CODE_SIGN_STYLE=Automatic build > Logs/telefon_xcode.log 2>&1 \
  || { echo "Xcode hata verdi:"; grep -E "error:" Logs/telefon_xcode.log | sort -u | head -20; exit 1; }
APP=$(ls -d Builds/iOS-phone-dd/Build/Products/Release-iphoneos/*.app | head -1)

echo "4/4 Telefona kuruluyor ve aciliyor..."
xcrun devicectl device install app --device "$DEVICE" "$APP" > /dev/null
xcrun devicectl device process launch --device "$DEVICE" com.blocks.boom > /dev/null || echo "Kuruldu; telefonda kendin ac."
echo "Hazir. Reklamlar test reklami olarak gelir."
