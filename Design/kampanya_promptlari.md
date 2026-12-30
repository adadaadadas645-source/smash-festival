# Kampanya butonu ve mağaza etiketleri: görsel promptları

Hepsi isteğe bağlı. Görsel yokken oyun mevcut görselleri kullanıyor: kampanya rozeti için balonun sandığı (`balloon_chest`) ve arkasında parıltı, etiketler için renkli hap şekli ve üstünde beyaz yazı. Üretilen dosyaları `Assets/BoomSmash/Resources/UI/Festival/` içine bu adlarla koy, kod kendisi bulur.

Etiket görsellerinde yazı yok: yazıyı oyun koyuyor, böylece 12 dil açılınca da çevrilmiş görünüyor.

## Görseller

### 311. Kampanya rozeti: `badge_campaign` (512 × 512)

Ekle: `badge_remove_ads.png` (aynı stil ve boyut için)

```text
A festive treasure gift box as a round home-screen badge for a casual mobile game, same style, size and framing as the reference badge: a chunky golden-rimmed chest half open with glowing gold coins, a shiny red rocket and a small purple magic wand peeking out, a big red ribbon bow on top, small golden sparkles around it, sitting inside a round royal blue medallion with a thick golden rim. Centred, fully visible, front view. Style: polished stylised 3D-rendered casual mobile game art, rounded chunky toy-like shapes, glossy finish, soft light from the upper left, rich clean colours: royal blue, cream, warm gold, small coral red accents. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

### 312. Etiket kurdeleleri: `tag_red`, `tag_green`, `tag_orange`, `tag_purple` (768 × 192, her biri ayrı dosya)

Aynı promptu dört kez çalıştır, yalnızca rengi değiştir: kırmızı (Limited / Limited Time / Deal), yeşil (Best Value), turuncu (Most Popular), mor (Recommended).

```text
A wide horizontal ribbon label for a mobile game shop, empty in the middle for text: a glossy rounded banner in bright RED (#E5293A), with a thin lighter top highlight, a slightly darker bottom edge, a thin golden outline, and small folded ribbon tails on both short ends. Flat front view, perfectly horizontal and symmetric, the banner fills about 90% of the width and 70% of the height. Style: polished stylised 3D-rendered casual mobile game art, glossy finish, soft light from the upper left. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). No text, no letters, no numbers, no icons, no watermark, no checkerboard.
```

Renk satırı yerine: yeşil `bright GREEN (#33AD29)`, turuncu `bright ORANGE (#FF8C14)`, mor `bright PURPLE (#8C38DB)`.

### 398. Kampanya kartı, büyük ve net hali: `deal_card` (en az 1640 × 2856, dikey)

Ekle: `Design/Referans/welcome_deal.png`

Oyunda şu an bu görselden temizlenip kesilen kart var (`deal_card.png`, 1148 × 1999). Bu prompt yalnızca aynı kartın daha net hali için.

```text
Recreate ONLY the popup card from the reference image, in exactly the same design, proportions and positions, as one clean high-resolution empty card. Remove the darkened game screen behind it, remove the red X button, and remove every word, number, price and removable item.
Keep exactly as in the reference: the blue-and-cream striped tent dome with the big golden star on top; the two golden poles with red flags; the red hibiscus flowers with green leaves at both upper corners; the arched royal blue title plate with its thick golden rim and the folded golden ribbon tails on both sides; the thick glossy golden rounded card border with the royal blue inside; the open blue-and-gold treasure chest full of golden star coins with warm light rays; the coin stacks left and right; the round cream-and-blue striped stage with glowing bulbs; the golden rope posts with small red flags; the hibiscus flowers at both front corners; the four sparkles; the red ribbon with the small cream rays at both sides; the golden-rimmed reward box with its cream upper part and royal blue lower strip; the cream golden-rimmed timer pill at the bottom.
These areas must be completely EMPTY and smooth: the blue title plate, the blue area under the stage, the red ribbon, the whole cream part of the reward box (no coins, no heart, no rockets, no tiles, no small pills), the blue lower strip (no button), the timer pill (no clock). Where the X button was, finish the ribbon tail and the golden border as a mirror image of the left side.
Style: polished stylised 3D-rendered casual mobile game art, glossy finish, crisp clean edges, soft light from the upper left. Straight front view, perfectly symmetric frame, the whole card visible with a small margin. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). No text, no letters, no numbers, no watermark, no checkerboard.
```
