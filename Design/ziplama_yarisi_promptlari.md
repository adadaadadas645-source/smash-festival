# Zıplama Yarışı / Festival Sıçraması — Özgün Smash Festival Görsel Promptları (231–243)

Rakip oyundaki "kırmızı-beyaz can simidi + ahşap halatlı ada" temasını birebir kopyalamak yerine, tamamen **Smash Festival** dünyasına (gün batımı/yaz sahil karnavalı, kraliyet mavisi, turkuaz, sıcak altın, mercan kırmızısı, festival ampulleri ve flamaları) özel tasarlanmış 4K HD görsel seti.

## Özgün Konsept Farklarımız
- **Can simidi yerine Yüzen Festival Trambolini (`jump_pad`):** Kraliyet mavisi-krem çizgili, kalın altın çerçeveli, ortasında mercan yıldızlı yaylı festival platformları. Oyuncu seviye geçtikçe avatarlar yaylanıp zıplayarak bir sonraki tramboline atlar.
- **Halatlı ahşap ada yerine Yüzen Altın Festival Sahnesi (`jump_prize_stage`):** Kenarlarında sıcak karnaval ampulleri, arkasında mavi-krem festival kemeri ve bayrakları olan görkemli ödül sahnesi.
- **Deniz kabuklu sandık yerine Yıldız Kilitli Festival Sandıkları:** 3 aşamaya özel (Zümrüt Yeşil `1500`, Okyanus Mavisi `3000`, Kraliyet Moru `3000`) kapalı ve altın taşan açık sandıklar.
- **Festival Koyu Parkuru (`jump_track_bg`):** Uzakta dönme dolap & deniz feneri silüeti, yanlarda festival bayrakları ve parıltılı turkuaz koy.

> [!NOTE]
> Projede zaten mevcut olan `icon_heart_broken`, `info_arrow`, `coins_small/medium/large`, `ui_popup_title`, `ui_timer`, `ui_avatar_frame` ve `ui_avatar_selected` görselleri yeniden kullanılacak. Tüm yazılar ve sayılar (**1500 / 3000 / 3000**, **Aşama 1–3**, **100/100**, **0/7**) Unity UI ile net olarak basılacak; görsellerde **hiçbir yazı veya sayı** olmamalı.

---

## A. Ana Sayfa & Arka Planlar

### 231. Ana sayfa sol buton rozeti: `badge_jump` (1024 × 1024, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png` *(madalyon uyumu için `Assets/BoomSmash/Resources/UI/Festival/badge_balloon.png`)*

```text
Round game event badge for the home screen of my casual mobile game "Smash Festival", a sunny seaside carnival festival. Follow the attached image's exact 4K HD glossy 3D cartoon style: rounded chunky toy-like shapes, soft highlight from the upper left, rich clean colours (royal blue, bright turquoise, warm polished gold, cream, coral red accents), crisp edges, readable when very small. Inside a circular medallion with a thick shiny polished golden rim and a bright turquoise-to-royal-blue ocean background: a cute chunky royal-blue-and-cream striped round floating festival trampoline pad on splashing turquoise water with a gleaming golden star treasure chest bouncing joyfully upward above it with a little curved trail of golden sparkles and star coins. The top of the bouncing treasure chest slightly overlaps the top of the golden rim. Single object, centred, fully visible with a small even margin, front view. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 232. Başlangıç modalı arka plan sahnesi: `jump_modal_bg` (1536 × 2048, dolu arka plan, 4K HD)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
Vertical 3:4 mobile game event popup illustration, 1536x2048, full-bleed opaque, ultra sharp 4K HD glossy 3D cartoon art matching the attached "Smash Festival" seaside summer carnival style: rounded chunky toy-like shapes, vibrant clean colours (royal blue, sparkling turquoise bay, warm polished gold, cream, coral red accents), soft lighting from the upper left.

Upper 20% of the picture: sunny golden-hour summer sky blending from bright turquoise-blue to soft warm peach near the horizon, with fluffy rounded white clouds, a tiny distant Ferris wheel and lighthouse silhouette far on the edges, and cheerful strings of colourful festival bunting flags framing only the far upper left and upper right corners (keep the top centre completely clear for a title banner).

Centre-upper area (from 20% to 54% height): a grand circular floating Seaside Festival Prize Stage rising from sparkling turquoise water, flanked by lush palm fronds and red hibiscus flowers on the far sides. The stage is a chunky royal-blue and polished-gold round carnival platform rimmed with small warm glowing festival light bulbs, wooden front steps dipping into the water, and a festive blue-and-cream striped carnival arch with golden stars behind it. Sitting proudly in the centre of the stage is an open royal-blue-and-gold festival treasure chest with a gold star emblem, overflowing generously with a glistening mountain of chunky gold star coins spilling across the stage.

Lower 46% of the picture (from 54% to 100% height): calm, clean, sparkling turquoise-to-royal-blue festival bay water with soft sunlit caustic ripples, low-contrast and completely uncluttered so 3 stage chests, an info box, and a green button sit cleanly on top of it.

No signs, no banners, no characters, no animals, no people, no UI frames, no buttons, no text, no letters, no numbers, no watermark.
```

---

### 233. Yarış parkuru tam ekran arka planı: `jump_track_bg` (1206 × 2622, dolu arka plan, 4K HD)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
Full-screen vertical mobile game background, 1206x2622, full-bleed opaque, ultra sharp 4K HD glossy 3D cartoon art matching the attached "Smash Festival" seaside carnival style. A top-down angled bird's-eye view looking across a sparkling turquoise-and-royal-blue seaside festival bay from the bottom toward a sunny horizon near the top.

Top 18% of the picture: calm bright turquoise-and-peach festival sky with soft fluffy clouds, tiny distant tropical palm islands, and far-away silhouettes of the festival lighthouse and Ferris wheel on the far left and right edges (leave the top centre calm and clean for the header UI).

Middle and lower 82% of the picture: wide, open, glistening turquoise-blue ocean bay water with gentle sunlit caustic wave patterns and subtle depth gradient (slightly deeper royal blue toward the bottom), completely EMPTY in the middle so 7 floating stepping pads and a prize stage can be placed on top in-game. Only at the very far left and right edges, tiny decorative touches of colourful festival bunting and palm leaves peeking slightly in.

No islands in the middle, no buoys, no pads, no chests, no boats, no characters, no animals, no UI, no text, no letters, no numbers, no watermark.
```

---

## B. Parkur ve Sahne Parçaları

### 234. Yüzen Festival Trambolini (7 adım platformu): `jump_pad` (1024 × 1024, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A chunky round floating festival trampoline pad seen from a 45-degree front-top angle, for a seaside carnival jump-race board in my casual mobile game "Smash Festival". Follow the attached image's exact 4K HD glossy 3D cartoon style: rounded chunky toy-like shapes, glossy finish, soft highlight from the upper left. Design: a thick inflatable/cushioned circular bumper ring in alternating royal blue and cream stripes with a shiny polished golden outer trim ring and tiny golden star studs around the edge; the flat bouncy centre surface is bright sunny turquoise with a bold glossy coral-red-and-gold five-pointed star emblem in the middle; a neat thin ring of bright white frothy water ripples hugs the very bottom edge where it floats on water. Single object, centred, filling about 82% of the frame with even margin on all sides. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No drop shadow, no characters, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 235. Alt başlangıç iskelesi (100 oyuncu kalkış noktası): `jump_start_pier` (1200 × 700, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A small festive wooden seaside launch pier platform seen from a 45-degree front-top angle, for the bottom of a jump-race screen in my casual mobile game "Smash Festival". Follow the attached image's exact 4K HD glossy 3D cartoon style. Warm glossy rounded wooden planks with a royal-blue-and-gold front trim, two short golden corner posts on the front corners topped with tiny coral-red and yellow triangular festival pennant flags, and a flat EMPTY wooden deck surface on top where player avatars will stand. Wide 1200x700, centred, filling about 85% of the frame. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no water around it, no characters, no text, no numbers, no watermark, no checkerboard.
```

---

### 236. Yüzen Altın Festival Ödül Sahnesi (boş kaide — eşleşme & bitiş): `jump_prize_stage` (1536 × 1024, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A grand round floating Seaside Festival Prize Stage seen from a 45-degree front-top angle, for my casual mobile game "Smash Festival". Follow the attached image's exact 4K HD glossy 3D cartoon style: royal blue, warm polished gold, cream, coral red accents, rounded chunky toy-like shapes. Design: a large circular royal-blue-and-turquoise festival stage platform with a thick shiny golden rim lined with tiny warm glowing carnival light bulbs, four short golden posts with cream festival ropes around the sides, three warm wooden steps at the front dipping down into a neat ring of bright white water foam, and a decorative blue-and-cream striped mini carnival arch with small colourful pennant flags at the back edge. The centre top of the stage is completely FLAT and EMPTY (no chest, no coins, no sign, no characters) so different stage treasure chests can be placed on top in-game. Wide 1536x1024, centred, filling about 85% of the frame. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 237. Boş "Büyük Ödül" festival tabelası: `jump_sign_grand` (1024 × 768, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A small slightly tilted festival prize signpost board for my casual mobile game "Smash Festival", matching the attached 4K HD glossy 3D cartoon style. A chunky rounded rectangular sign board with a thick shiny polished golden frame, a tiny golden star ornament on the top corner, and a smooth, completely EMPTY glossy coral-red face (no text, no icons, no symbols on the board), mounted on a short sturdy warm wooden post. Single object, centred, filling about 80% of the frame, front view. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

## C. 3 Aşama Sandıkları — Kapalı (Modal & Bilgi Ekranı)

### 238. Aşama 1 kapalı sandık (1500 altın — Zümrüt Yeşil): `jump_chest_1` (1024 × 1024, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A closed seaside festival treasure chest for Stage 1 of my casual mobile game "Smash Festival". Follow the attached image's exact 4K HD glossy 3D cartoon style: rounded chunky toy-like shapes, polished lacquer finish, soft highlight from the upper left, crisp edges, readable when small. Front view (very slight front-top angle), symmetrical and chunky: glossy emerald-green lacquered wooden body, thick rounded shiny polished gold metal bands, straps and corner rivets, and a chunky glossy pearl-cream five-pointed star emblem lock centred on the front clasp. Single object, centred, filling about 82% of the frame with even margin on all sides. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no glow outside the chest, no sparkles, no coins, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 239. Aşama 2 kapalı sandık (3000 altın — Okyanus Mavisi): `jump_chest_2` (1024 × 1024, şeffaf PNG)
**Ek:** `jump_chest_1.png` *(238'in çıktısı)*

```text
The EXACT same closed seaside festival treasure chest as in the attached picture: identical silhouette, identical chunky proportions, identical front camera angle, identical size, identical position and identical top-left glossy lighting, but with a rich vibrant royal-sky BLUE glossy lacquered body instead of green, thick polished shiny gold bands and corners, and a glossy coral-red five-pointed star emblem lock centred on the front clasp. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no glow outside the chest, no sparkles, no coins, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 240. Aşama 3 kapalı sandık (3000 altın — Kraliyet Moru): `jump_chest_3` (1024 × 1024, şeffaf PNG)
**Ek:** `jump_chest_1.png` *(238'in çıktısı)*

```text
The EXACT same closed seaside festival treasure chest as in the attached picture: identical silhouette, identical chunky proportions, identical front camera angle, identical size, identical position and identical top-left glossy lighting, but styled as the premium final-stage chest: rich glossy ROYAL PURPLE lacquered body, extra-shiny thick polished gold bands and corners, and a shimmering iridescent turquoise-and-gold five-pointed star emblem lock centred on the front clasp. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no glow outside the chest, no sparkles, no coins, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

## D. 3 Aşama Sandıkları — Açık & Altın Taşan (Ödül Sahnesinin Üstü)

### 241. Aşama 1 açık sandık + altın yığını (Yeşil): `jump_chest_1_open` (1024 × 1024, şeffaf PNG)
**Ek:** `jump_chest_1.png` *(238'in çıktısı)*

```text
The SAME emerald-green and polished-gold festival treasure chest as in the attached picture, same 4K HD glossy 3D cartoon style and front-top angle, but WIDE OPEN and overflowing with treasure: the lid swung open backward revealing a rich gleaming mound of chunky shiny gold star coins heaped high inside and spilling in neat little piles around the left and right base of the chest. Keep the chunky pearl-cream star clasp on the front. Centred, filling about 86% of the frame with even margin on all sides. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no platform under it, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 242. Aşama 2 açık sandık + altın yığını (Mavi): `jump_chest_2_open` (1024 × 1024, şeffaf PNG)
**Ek:** `jump_chest_1_open.png` *(241'in çıktısı)*

```text
The EXACT same wide-open overflowing festival treasure chest and gold coin piles as in the attached picture: identical shape, identical coin piles, identical camera angle, size and lighting, but with a rich vibrant royal-sky BLUE glossy lacquered chest body instead of green and a glossy coral-red five-pointed star clasp on the front. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no platform under it, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 243. Aşama 3 açık sandık + altın yığını (Mor): `jump_chest_3_open` (1024 × 1024, şeffaf PNG)
**Ek:** `jump_chest_1_open.png` *(241'in çıktısı)*

```text
The EXACT same wide-open overflowing festival treasure chest and gold coin piles as in the attached picture: identical shape, identical coin piles, identical camera angle, size and lighting, but with a rich glossy ROYAL PURPLE lacquered chest body instead of green and a shimmering iridescent turquoise-and-gold five-pointed star clasp on the front, with an extra-rich sheen on the gold coins. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no platform under it, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

## E. Modal Çerçevesi, Aşama Paneli ve Önizleme Balonu (244–247)

Düz kod çizimi yerine tamamen **Smash Festival** 4K HD kalitesinde modal kenarlığı, aşama mavi paneli, aktif aşama çerçevesi ve ödül konuşma balonu.

### 244. Modal altın dış çerçevesi (ortası boş/şeffaf): `jump_modal_frame` (1024 × 1536, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A vertical rounded rectangular mobile game popup frame border, 1024x1536, for my casual mobile game "Smash Festival". Follow the attached image's exact 4K HD glossy 3D cartoon style: chunky polished shiny warm gold bevelled outer rim with rich yellow-orange metallic highlights, a thin royal-blue inner accent groove along the inside edge, smooth heavily rounded corners, and subtle small glossy gold star rivets near the four corners. The ENTIRE inside of the frame (about 90% of the area) is COMPLETELY EMPTY AND TRANSPARENT so a scene illustration sits behind it. Even margin around the outside edge, perfectly symmetrical, front view. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No background inside the frame, no drop shadow, no title banner, no buttons, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 245. Aşama ve açıklama mavi paneli: `jump_info_panel` (1400 × 620, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A wide glossy 3D cartoon UI info panel for a mobile game event popup in "Smash Festival", 1400x620, matching the attached image's exact 4K HD style. A chunky rounded rectangular deep royal-blue lacquered panel with a thick glossy light-blue bevelled inner rim, subtle polished golden thin outer trim, and a soft glossy top sheen. The upper horizontal strip of the panel (top 38%) is slightly darker rich navy-blue divided cleanly by a subtle horizontal glossy groove from the main lower royal-blue text area (bottom 62%), leaving completely smooth, clean, EMPTY spaces for 3 stage tabs along the top and description text below. Perfectly symmetrical, front view, centred with small even margin. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no icons, no chests, no buttons, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 246. Aktif aşama seçim kartı (altın çerçeveli): `jump_stage_active` (512 × 384, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A single glossy 3D cartoon UI selected tab card for a mobile game popup in "Smash Festival", 512x384, matching the attached image's exact 4K HD style. A chunky rounded rectangular bright royal-blue glossy button card with a thick shiny polished golden outer rim, warm golden specular highlights on the top edge, and a smooth completely EMPTY bright cobalt-blue centre so a chest icon and stage label sit cleanly on top of it. Perfectly symmetrical, front view, centred with small even margin. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no icons, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

### 247. Sandık ödül önizleme konuşma balonu (aşağı oklu): `jump_peek_bubble` (512 × 512, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A cute glossy 3D cartoon UI tooltip speech bubble pointing straight DOWN at the bottom centre, 512x512, for my casual mobile game "Smash Festival", matching the attached image's exact 4K HD style. A chunky rounded square warm cream-white glossy card with a thick royal-blue-and-gold bevelled outer border and a neat rounded triangular pointer tail centred at the bottom edge. The cream-white interior is completely smooth and EMPTY so a coin pile icon and number sit cleanly inside. Perfectly symmetrical, front view, centred with small even margin. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no coins, no icons, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

## F. Duck Race Gibi Canlı Deniz + Yüzen Ödül Adası (248–249)

Duck Race ekranındaki gibi denizin Unity `PondWater` shader'ı ile canlı dalgalanması, üzerindeki ödül adasının, sandığın ve tabelanın dalgalarla birlikte hafifçe sallanıp yüzmesi için arka plan (boş deniz + gökyüzü) ve ödül adası ayrı katman olarak üretilir.

### 248. Boş güneşli deniz ve gökyüzü arka planı: `jump_modal_sea` (1086 × 1448, dolu arka plan)
**Ek:** `Assets/BoomSmash/Resources/UI/Festival/cup_bg_water.png`

```text
Vertical 3:4 portrait background for a mobile game event popup in "Smash Festival", 1086x1448, full-bleed opaque. Follow the attached image's exact 4K HD glossy 3D cartoon seaside carnival style, bright sunny daytime lighting, vivid clean colours. Top 36% of the picture is a bright sunny azure-blue sky with soft fluffy white clouds, leaving plenty of clean open sky in the upper centre for a popup title banner. Right along the horizon line (at 36% from the top) sit two small sunlit tropical sandy islets ONLY at the far left edge and far right edge, each with 2–3 cute swaying green palm trees and warm coral rocks (leaving the entire centre horizon completely open ocean). The ENTIRE bottom 64% of the picture (from 36% down to the very bottom edge) is a COMPLETELY EMPTY, smooth, even, bright turquoise-to-cerulean tropical sea with a gentle sunlit gradient and NO waves, NO islands, NO boats, NO chests, NO platforms, NO objects in the water — because a live animated water shader and floating island will be placed on top in the game. Ultra sharp 4K HD render, full-bleed opaque, no frame, no border, no text, no letters, no numbers, no people, no animals, no watermark.
```

---

### 249. Yüzen altın ödül adası (şeffaf PNG, dalgada sallanacak): `jump_prize_island` (1024 × 1024, şeffaf PNG)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A single compact floating tropical carnival prize island platform seen from the front and slightly above, 1024x1024, for my casual mobile game "Smash Festival". Follow the attached image's exact 4K HD glossy 3D cartoon style: chunky rounded toy-like shapes, rich clean colours (royal blue, warm polished gold, bright emerald turquoise, warm wood, cream), soft sunlight from the upper left. A round teal-and-gold floating wooden carnival island deck with short chunky wooden front steps descending to the waterline, two short wooden mooring bollards wrapped with cream rope on the front left and front right corners, a gleaming royal-blue-and-gold open treasure chest in the centre overflowing with a big sparkling mountain of shiny golden star coins spilling across the deck, and two cute small sunny palm trees tucked behind the left and right sides of the chest. Compact, cleanly silhouette-framed, NO water around it, NO sky, NO sign, NO tent. Single object, centred, fully visible with a small even margin, front view. Ultra sharp 4K HD render, transparent background PNG with alpha (if transparency is impossible, plain flat #FF00FF background). No water reflection, no ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

---

## C. Canlı deniz sürümü için yeni görseller (250–258, isteğe bağlı)

Kod bu adları arar; dosya yoksa eskisini (`jump_track_bg`, `jump_pad`, `jump_start_pier`, `jump_prize_stage`) kullanır. Üretince
`Assets/BoomSmash/Resources/UI/Festival/` içine bu adla koy; Unity otomatik sprite yapar, kod değişikliği gerekmez.

Önemli kural: şamandıranın, iskelenin ve sahnenin görselinde **su olmasın** (halka, köpük, sıçrama, parıltı yok). Su, köpük ve
dalgaları oyun canlı çiziyor; görselde su olursa denizin üstüne yapıştırılmış gibi duruyor.

### 250. Yarış denizi arka planı: `jump_sea_bg` (1080 × 2340, dolu arka plan)
**Ek:** `Design/Referans/ana_sayfa.png`

```text
A bright tropical festival sea seen from a high three-quarter angle, portrait mobile game background. The horizon line is a perfectly straight line exactly one quarter from the top of the image. Above the horizon: clear blue sky with a few soft rounded white clouds, a warm golden sun glow low on the horizon, and at the far left and far right small distant festival islands on the horizon (a tiny lighthouse, a tiny ferris wheel, palm trees, striped tents), all small and far away. Below the horizon: open calm water only, smooth turquoise near the horizon getting deeper and richer royal blue toward the bottom, gentle painted light reflections and a soft sparkling sun path under the sun. Nothing at all on the water: no boats, no floats, no rocks, no foam rings, no plants, and nothing hanging over the water (no palm leaves or flags in the corners). Style: polished stylised casual mobile game art, clean rich colours: turquoise, royal blue, cream, warm gold. No text, no letters, no numbers, no watermark.
```

### 251. Zıplama şamandırası: `jump_float_pad` (1536 × 1024, şeffaf PNG)
**Ek:** `Assets/BoomSmash/Resources/UI/Festival/jump_pad.png`

```text
A round inflatable festival trampoline float in the same style as the reference, seen from a high three-quarter angle: a thick glossy inflatable ring with wide royal blue and cream stripes, small golden stars on the blue stripes, a shiny golden rope trim around the top edge, little golden posts and a coral red pennant scallop around the side, and a taut turquoise trampoline surface in the middle with a big glossy red star. Centred, about 85% of the image width. Its bottom edge is clean and dry: absolutely no water, no splash, no ripples, no foam, no glow and no reflection under it. Style: polished stylised 3D-rendered casual mobile game art, rounded chunky toy-like shapes, glossy finish, soft light from the upper left, rich clean colours: royal blue, cream, warm gold, small coral red accents. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

### 252. Başlangıç iskelesi: `jump_float_pier` (1640 × 960, şeffaf PNG)
**Ek:** `Assets/BoomSmash/Resources/UI/Festival/jump_start_pier.png`

```text
A small floating wooden start dock in the same style as the reference, seen from a high three-quarter angle: warm honey wooden planks, a royal blue and cream striped skirt with golden scallops along the front, thick golden corner posts with round golden caps and two small coral red flags at the back corners, a thick cream rope looping along the front edge. Centred, about 85% of the image width. Its bottom edge is clean and dry: absolutely no water, no splash, no ripples, no foam, no glow under it. Style: polished stylised 3D-rendered casual mobile game art, rounded chunky toy-like shapes, glossy finish, soft light from the upper left, rich clean colours: royal blue, cream, warm gold, small coral red accents. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

### 253. Ödül sahnesi: `jump_float_stage` (1536 × 1024, şeffaf PNG)
**Ek:** `Assets/BoomSmash/Resources/UI/Festival/jump_prize_stage.png`

```text
A round floating golden festival prize stage in the same style as the reference, seen from a high three-quarter angle: a wide round wooden stage floor, a glossy royal blue and cream striped base with golden trim and tiny warm light bulbs, short wooden steps coming down toward the viewer at the front, golden railing posts around the edge, and at the back a curved golden arch with a big shiny golden star on top, small red hibiscus flowers and colourful pennants. The middle of the floor is EMPTY (a treasure chest will be placed there). Centred, about 85% of the image width. Its bottom edge is clean and dry: absolutely no water, no splash, no ripples, no foam, no glow under it. Style: polished stylised 3D-rendered casual mobile game art, rounded chunky toy-like shapes, glossy finish, soft light from the upper left, rich clean colours: royal blue, cream, warm gold, small coral red accents. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

### 254. Suya sert düşme sıçraması: `jump_fx_splash` (1024 × 1024, şeffaf PNG)

```text
A big cartoon water splash seen from the side, as when someone falls hard into the sea: a wide crown of water shooting up and outward, chunky curling sheets of white and light turquoise water, many round droplets flying out, bright white foam at the base. The base of the splash sits at 10% from the bottom of the image, flat and wide; the splash rises to about 85% of the image height. Bright, clean, glossy, slightly translucent water. Style: polished stylised casual mobile game effect art, crisp edges, soft light from the upper left. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). Only the splash, nothing else. No text, no watermark, no checkerboard.
```

### 255–258. Denizde yüzen süsler: `jump_float_deco_1` … `jump_float_deco_4` (512 × 512, şeffaf PNG)

Aynı promptu kullan, sadece `[NESNE]` kısmını değiştir:
- `jump_float_deco_1`: A glossy inflatable beach ball with royal blue, cream, coral red and gold panels
- `jump_float_deco_2`: A cute yellow rubber duck wearing a tiny royal blue sailor hat
- `jump_float_deco_3`: A small pink inflatable flamingo float
- `jump_float_deco_4`: A small inflatable donut ring with cream icing and coral sprinkles

```text
[NESNE], floating, seen from a high three-quarter angle, centred and taking about 70% of the image. Its bottom edge is clean and dry: absolutely no water, no splash, no ripples, no foam, no glow under it. Style: polished stylised 3D-rendered casual mobile game art, rounded chunky toy-like shapes, glossy finish, soft light from the upper left, rich clean colours. Transparent background PNG (if transparency is impossible, plain flat #FF00FF background). No ground shadow, no text, no letters, no numbers, no watermark, no checkerboard.
```

### Ses: `splash.wav`
Kısa (0,5–0,8 sn), çizgi film tarzı suya sert düşme sesi. Bir ses kütüphanesinden al, `Assets/BoomSmash/Resources/Audio/splash.wav`
olarak koy. Yoksa oyun mevcut `fallJelly` sesini kullanır.
