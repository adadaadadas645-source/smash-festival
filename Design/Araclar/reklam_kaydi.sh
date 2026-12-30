#!/bin/bash
# Simulatorun ekranini reklam videosu icin kaydeder. Simulator acik ve oyun calisiyor olmali.
# Kullanim: bash Design/Araclar/reklam_kaydi.sh 1   -> Design/reklam/ham/kayit1.mp4
# Oyna, bitince Terminal'de Ctrl+C'ye bas: kayit kapanir ve dosya hazir olur.
cd "$(dirname "$0")/../.."
mkdir -p Design/reklam/ham
OUT="Design/reklam/ham/kayit${1:-1}.mp4"
echo "Kayit basladi: $OUT  (bitirmek icin Ctrl+C)"
xcrun simctl io booted recordVideo --codec=h264 --force "$OUT"
echo "Kaydedildi: $OUT"
