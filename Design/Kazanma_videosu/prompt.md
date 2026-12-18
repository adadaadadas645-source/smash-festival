# Bölüm kazanma videosu

Kingdom Smash videosunun vuruşları birebir: alevli gülle → patlama → harfler → öne fırlayıp çarpan ikinci kelime → altın patlaması → yukarıdan sertçe oturan tepe → parlama. Orada inen taç, burada **çadır tepesi**.

**Nasıl üretilecek**
1. Video aracında **ilk kare** olarak `ilk_kare.png`, **son kare** olarak `son_kare.png` ver (ikisi de bu klasörde hazır).
2. Ayar: 16:9, 1080p, en kısa süre (4 ya da 5 saniye), sessiz.
3. Aşağıdaki promptu yapıştır. Birkaç deneme yap; logosu bozulmayan ve çadırı en sert oturanı seç.

Yeşil zemini silmeyi, 2,3 saniyeye hızlandırmayı ve oyuna koymayı ben yapacağım.

### 166. Kazanma videosu: `win_film`
```text
Punchy logo-slam animation for a casual mobile game, ending exactly on the last frame image. Locked camera, one single shot, no cuts. Every move is fast and heavy: things shoot in, hit hard, squash, overshoot and snap still. Nothing floats, nothing fades in slowly.

1. Empty flat green screen. A shiny black cannonball with a roaring orange flame tail shoots in from the lower left and reaches the centre in an instant.
2. IMPACT. It explodes in a huge spiky yellow-white starburst with thick cartoon smoke puffs at both sides.
3. Out of the blast the golden letters S-M-A-S-H pop out one by one from left to right, each one punching up from tiny to too big and snapping into place in a quick wave.
4. The whole word "Festival" comes flying from right in front of the camera, enormous, filling the width of the screen, and SLAMS down under "Smash". The whole logo squashes flat from the hit and springs back.
5. On that same hit a ring of yellow spikes bursts from behind the logo, and dozens of thick gold star coins and wooden splinters blast outwards in all directions and fly off the screen. The blue ball with the gold star punches out beside the last letter of "Smash" with a small flash.
6. One beat later the striped blue and white circus tent top with its red flag drops straight down from above the screen like a heavy crown and LANDS HARD on top of the word. It crushes the letters down for a moment, a short dust ring shoots out sideways, the flag whips, the pennants under the logo jump, then everything snaps back into place.
7. A bright star glint flashes on the golden ball at the tip of the tent, and one wide white diagonal shine sweeps quickly across the letters from left to right, leaving a few tiny gold sparkles round the edge that go out one after another.
8. The finished logo stands perfectly still, sharp and centred, identical to the last frame image.

Timing: steps 1 to 6 all happen in the first half of the clip, steps 7 and 8 in the second half.

Style: glossy 3D cartoon, thick rounded shapes, saturated colours, crisp edges, strong squash and stretch. The spelling is always "Smash Festival", the letters never melt, change or swap. The background is one flat pure green #00FF00 from the first frame to the last, with no shadow, glow, smoke tint or gradient on it. No green on any object. No extra text, no characters, no scenery.
```

**Araç negatif prompt alıyorsa**
```text
slow motion, floating, gentle fade in, camera move, zoom, cut, misspelled text, warped letters, morphing letters, extra words, extra logo, shadow on background, gradient background, green objects, blurry ending
```
