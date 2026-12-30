#!/bin/bash
# Simulatorde "Tired of Ads?" kartini gosterir: reklam kaldirma alinmamis ve bugun 2 reklam izlenmis sayilir.
# Kullanim: bash Design/Araclar/tired_of_ads.sh   (yalniz simulator; gercek satin almaya dokunmaz)
set -e
APP=com.blocks.boom
xcrun simctl terminate booted $APP 2>/dev/null || true
P="$(xcrun simctl get_app_container booted $APP data)/Library/Preferences/$APP.plist"
W() { xcrun simctl spawn booted defaults write "$P" "$@"; }
W bs_no_ads -int 0
W bs_inter_day -int "$(date +%Y%m%d)"
W bs_inter_seen -int 2
W bs_noads_asked -int 0
sleep 1
xcrun simctl launch booted $APP
echo "Oyun acildi: ana ekranda birkac saniye bekle, kart kendiliginden acilir."
