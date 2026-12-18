# Haftalık ve aylık hediye ekranı promptları (223–230)

Sıralama bitince açılan "Congratulations!" ekranı için. Şu anki sorunlar:
- **Aylık 1. olana altın kupa yok:** `cup_month_gold` dosyası eksik, oyun yerine genel `icon_trophy`'yi koyuyor; gümüş ve bronzla aynı aileden görünmüyor.
- **Haftalık ödül sadece altın yığını:** `coins_small/medium/large`; 1., 2., 3. ve 4–10. arasında fark yok, "kazandım" hissi zayıf.
- **Arka plan düz lacivert perde:** ekran boş ve sönük duruyor.

Ekranın yerleşimi kodda kalıyor (başlık plakası, "Congratulations!", sıra yazısı, ortada ödül, altında altın / füze / sınırsız can ikonları, "Tap to Claim"). Aşağıdaki görselleri üretip aynı adla `Assets/BoomSmash/Resources/UI/Festival/` klasörüne koyman yeterli; kodu ona göre ben bağlarım.

Her promptta ek olarak `Referans/ana_sayfa.png` koy (oyunun şu anki ana sayfası: kaptan martı, mavi-beyaz çardak, gün batımı; eski plaj resmi `ana_sayfa_eski.png` oldu). Kupada ayrıca `Assets/BoomSmash/Resources/UI/Festival/cup_month_silver.png`.

## A. Aylık şampiyon kupası (eksik olan)

### 223. Altın kupa: `cup_month_gold`
Ek: cup_month_silver.png
```text
The exact same trophy cup as in the attached picture: same shape, same two handles, same star on the front, same base, same camera angle, same size and same lighting, but made of rich polished shiny gold with warm yellow-orange reflections, and a deep royal blue band on the base. It must look clearly more precious than the silver one: a small ruby set in the centre of the star and a tiny golden laurel along the base. Polished glossy 3D cartoon icon for a casual mobile game, rounded chunky toy-like shapes. Square 1024x1024, the cup centred and filling about 90% of the picture, on a fully transparent background (PNG with alpha), no shadow on the ground, no glow, no sparkles, no text, no numbers, no letters, no watermark.
```

## B. Haftalık ödül: yere göre farklı sandık

Kupa ayın ödülü; hafta için küçük bir **festival sandığı**, sıraya göre değerli.

### 224. Haftalık 1.: `week_chest_gold`
Ek: ana_sayfa.png
```text
A small treasure chest prize for the weekly winner of my casual mobile game "Smash Festival", a sunny beach festival. Follow the attached image's exact style: glossy 3D cartoon, royal blue and gold, rounded chunky toy-like shapes. The chest is royal blue wood with thick polished gold bands and corners, a gold star lock on the front, the lid half open, gold coins and a little red-and-white rocket peeking out, a small "1" gold medal ribbon hanging from the lock. Three-quarter front view, soft top-left light. Square 1024x1024, the chest centred and filling about 85% of the picture, fully transparent background (PNG with alpha), no shadow on the ground, no glow, no sparkles, no text other than the "1" on the medal, no watermark.
```

### 225. Haftalık 2.: `week_chest_silver`
Ek: week_chest_gold.png (224'ün çıktısı)
```text
The exact same chest as in the attached picture: same shape, camera angle, size and lighting, but with polished silver bands and corners instead of gold, a light turquoise wood instead of royal blue, the lid half open with a few gold coins inside and no rocket, and a "2" silver medal ribbon on the lock. Square 1024x1024, fully transparent background (PNG with alpha), no shadow, no glow, no sparkles, no other text, no watermark.
```

### 226. Haftalık 3.: `week_chest_bronze`
Ek: week_chest_gold.png
```text
The exact same chest as in the attached picture: same shape, camera angle, size and lighting, but with warm reddish bronze bands and corners instead of gold, a coral red wood instead of royal blue, the lid half open with a few gold coins inside and no rocket, and a "3" bronze medal ribbon on the lock. Square 1024x1024, fully transparent background (PNG with alpha), no shadow, no glow, no sparkles, no other text, no watermark.
```

### 227. Haftalık 4–10.: `week_chest_plain`
Ek: week_chest_gold.png
```text
The exact same chest as in the attached picture: same shape, camera angle, size and lighting, but smaller and simpler: light natural wood with plain gold-coloured metal corners, no medal, the lid only slightly open with a soft gold light and two or three coins showing. Square 1024x1024, the chest filling about 75% of the picture, fully transparent background (PNG with alpha), no shadow, no glow, no sparkles, no text, no watermark.
```

## C. Ekranın arkası ve süsleri

### 228. Arka plan: `prize_bg_festival`
Ek: ana_sayfa.png
```text
A full-screen background for the "you won a prize" screen of my casual mobile game "Smash Festival", a sunny beach festival. Same painted glossy style and colours as the attached home page. The same seaside festival at a later hour: a warm sunset sky in pink, peach and gold turning deep royal blue at the top, soft spotlights sweeping up from both sides, strings of warm festival bulbs and colourful bunting across the top, palm leaves at the edges, the lighthouse and the Ferris wheel small and far away, a calm sea with golden reflections at the bottom. The middle of the picture (from 30% to 75% of the height) must stay calm and darker so a big prize can sit on it. Tall phone screen 1206x2622, no characters, no text, no letters, no UI, no watermark.
```

### 229. Ödülün altındaki kaide: `prize_pedestal`
Ek: ana_sayfa.png
```text
A round festival stage pedestal for a prize to stand on, in my casual mobile game "Smash Festival". Same glossy 3D cartoon style as the attached image: royal blue round platform with a thick polished gold rim, small warm bulbs all round the edge, a white-and-blue striped top, seen slightly from above. Wide 1400x600, the pedestal centred and filling the width, fully transparent background (PNG with alpha), no prize on it, no shadow, no text, no watermark.
```

### 230. Konfeti ve ışık: `prize_confetti`
```text
A burst of festive confetti and streamers for a "you won" screen of a casual mobile game: gold, royal blue, coral red, turquoise and white paper pieces, curly ribbons and a few small gold stars, spreading out from the centre towards the edges, the centre itself empty. Glossy 3D cartoon style. Square 1024x1024, fully transparent background (PNG with alpha), no text, no watermark.
```

## Hangi ödül hangi resmi alır
| Sıralama | Yer | Ödül resmi |
|---|---|---|
| Aylık | 1. | `cup_month_gold` (yeni) |
| Aylık | 2. / 3. | `cup_month_silver` / `cup_month_bronze` (var) |
| Aylık | 4–10. | `week_chest_plain` |
| Haftalık | 1. / 2. / 3. | `week_chest_gold` / `_silver` / `_bronze` |
| Haftalık | 4–10. | `week_chest_plain` |

Haftalık ve aylık ilk 3'te arka plan `prize_bg_festival`; "Congratulations!" altında balonun sandık açılma videosu oynar, ödüller sandıktan çıkar, konfeti bölüm sonundaki gibi yukarıdan yağar. `prize_confetti` kullanılmadı, `prize_pedestal` sadece ördek yarışı ve balon ödülünde. Haftalık/aylık 4–10. sıraya ödül yok.
