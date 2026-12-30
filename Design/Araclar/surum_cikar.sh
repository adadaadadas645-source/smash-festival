#!/bin/bash
# Magazalar icin yeni surum: iPhone surumunu ve build numarasini bir artirir, Google Play AAB'yi cikarir, sonra
# App Store icin Xcode projesini hazirlayip Xcode'u acar (oradan Product > Archive > Distribute).
# Unity KAPALI olmali. Kullanim: bash Design/Araclar/surum_cikar.sh
set -e
cd "$(dirname "$0")/../.."
UNITY="/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity"
PS=ProjectSettings/ProjectSettings.asset
pgrep -f "Unity.app/Contents/MacOS/Unity" > /dev/null && { echo "Unity acik: once kapat."; exit 1; }

# iPhone: 1.11 -> 1.12, build 63 -> 64 (Android'in numarasini Unity kendisi artirir: 60 -> 61).
OLDV=$(grep '^  bundleVersion:' $PS | awk '{print $2}')
OLDB=$(awk '/^  buildNumber:/{f=1} f&&/iPhone:/{print $2; exit}' $PS)
NEWV=$(python3 -c "v='$OLDV'.split('.'); v[-1]=str(int(v[-1])+1); print('.'.join(v))")
NEWB=$((OLDB+1))
python3 - "$PS" "$OLDV" "$NEWV" "$NEWB" <<'PY'
import sys,re
p,old,new,b=sys.argv[1:]
s=open(p).read()
s=s.replace('  bundleVersion: '+old+'\n','  bundleVersion: '+new+'\n',1)
s=re.sub(r'(  buildNumber:\n(?:    .*\n)*?    iPhone: )\d+', r'\g<1>'+b, s, count=1)
open(p,'w').write(s)
PY
echo "iPhone surumu $OLDV ($OLDB) -> $NEWV ($NEWB)"

echo "1/3 Google Play AAB cikiyor (birkac dakika)..."
"$UNITY" -batchmode -projectPath "$PWD" -buildTarget Android -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildAndroidStore -logFile Logs/aab_build.log \
  || { echo "Unity (Android) hata verdi:"; grep -E "error CS|Error building|BuildFailed|another Unity instance|Exception" Logs/aab_build.log | sort -u | head -20; exit 1; }
AAB=$(ls -t Builds/Android/SmashFestival-*.aab | grep -v signed | head -1)
echo "   $AAB"

echo "2/3 App Store icin Xcode projesi cikiyor..."
"$UNITY" -batchmode -projectPath "$PWD" -buildTarget iOS -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSStore -logFile Logs/store_build.log \
  || { echo "Unity (iOS) hata verdi:"; grep -E "error CS|Error building|BuildFailed|another Unity instance" Logs/store_build.log | sort -u | head -20; exit 1; }
if [ ! -d Builds/iOS-device/Unity-iPhone.xcworkspace ]; then
  for TRY in 1 2 3; do
    echo "   Kutuphaneler indiriliyor (pod install, deneme $TRY)..."
    (cd Builds/iOS-device && pod install > ../../Logs/store_pod.log 2>&1) && break
    sleep 5
  done
  [ -d Builds/iOS-device/Unity-iPhone.xcworkspace ] || { echo "Kutuphaneler inmedi (internet?). Logs/store_pod.log"; exit 1; }
fi

echo "3/3 Xcode aciliyor."
open -a Xcode Builds/iOS-device/Unity-iPhone.xcworkspace
open -R "$AAB"
echo ""
echo "Hazir:"
echo " - Android: $AAB (her zamanki gibi imzalayip Play Console'a yukle)."
echo " - iPhone $NEWV ($NEWB): Xcode'da ustten 'Any iOS Device (arm64)' sec, Product > Archive, sonra Distribute App."
