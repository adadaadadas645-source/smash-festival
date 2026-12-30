#!/bin/bash
# App Store surumu: All Levels butonu yok (SF_STORE). Unity projeyi cikarir, sonra Xcode acilir; oradan Product > Archive.
# Unity kapali olmali. Kullanim: bash Design/Araclar/app_store_hazirla.sh
set -e
cd "$(dirname "$0")/../.."
# GitHub'daki 698f798 degisikligi dosyalara islendi: yalniz git'in kaydi ilerler, dosyalara dokunulmaz.
if [ "$(git rev-parse HEAD)" = "$(git rev-parse 698f798^)" ]; then git reset -q 698f798; fi
V=$(grep '^  bundleVersion:' ProjectSettings/ProjectSettings.asset | awk '{print $2}')
echo "Surum $V. 1/2 Unity projeyi cikariyor (ilk seferde uzun surer)..."
"/Applications/Unity/Hub/Editor/6000.5.6f1/Unity.app/Contents/MacOS/Unity" -batchmode -projectPath "$PWD" -buildTarget iOS \
  -executeMethod BoomSmash.EditorTools.BSProjectSetup.BuildIOSStore -logFile Logs/store_build.log \
  || { echo "Unity hata verdi:"; grep -E "error CS|Error building|BuildFailed|another Unity instance" Logs/store_build.log | sort -u | head -20; exit 1; }
if grep -q "pod install failed" Logs/store_build.log; then echo "pod install olmadi, Logs/store_build.log dosyasina bak."; exit 1; fi
[ -d Builds/iOS-device/Unity-iPhone.xcworkspace ] || { echo "xcworkspace yok: pod install olmamis."; exit 1; }
echo "2/2 Xcode aciliyor. Ustte cihaz olarak 'Any iOS Device (arm64)' sec, sonra Product > Archive."
open -a Xcode Builds/iOS-device/Unity-iPhone.xcworkspace
