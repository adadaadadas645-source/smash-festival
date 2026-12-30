#!/bin/bash
# Simulatordeki oyunda siradaki deal'i hemen baslatir (18 saatlik ara beklenmez). Her calistirmada bir sonraki gelir.
# Kullanim: bash Design/Araclar/sonraki_deal.sh        ya da belli biri icin: bash Design/Araclar/sonraki_deal.sh 3   (0-9)
set -e
APP=com.blocks.boom
xcrun simctl terminate booted $APP 2>/dev/null || true
P="$(xcrun simctl get_app_container booted $APP data)/Library/Preferences/$APP.plist"
W() { xcrun simctl spawn booted defaults write "$P" "$@"; }
W bs_camp_bought -int 1
W bs_camp_next -string 0
W bs_camp_ends -string 1
W bs_camp_day -int 0
[ -n "$1" ] && W bs_camp_turn -int "$1"
sleep 1
xcrun simctl launch booted $APP
echo "Oyun acildi: ana ekranda siradaki deal var."
