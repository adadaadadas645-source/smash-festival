# Sıralama ekranı promptları (106–125), özgün tasarım

Eski 106–122 promptlarının yerine geçer. Diğer uygulamanın karelerini ChatGPT'ye ekleme; tek ek `Referans/ana_sayfa.png`.

Hazır olanlar: alt menü, kupa, avatarlar, avatar çerçevesi, başlık plakası, altın kurdele, krem etiket, saat, X ve yeşil buton.

## A. Üç ekranın tasarımı

### 106. Aylık sıralama ekranı: `mock_rank_monthly`
Ek: ana_sayfa.png
```text
Design a leaderboard screen for my casual mobile game "Smash Festival", a sunny beach festival. The attached image is my own home page: follow its exact style for colors, gold borders, gloss, lettering and the bottom navigation bar. Tall phone screen, 1206x2622. From top to bottom:
1. The title "Sıralama" on a blue plaque with gold ribbon ends, centered at the top. A round info button on the right. On the left, a round button with a globe, for switching between world and country.
2. An evening festival stage fills the upper part: purple and orange sunset sky over the sea, strings of warm light bulbs, a wooden beach deck as the floor. Three small festival booths stand on the deck, seen straight from the front: the tallest in the middle with a gold and white striped awning, one on the left with a silver-blue and white awning, one on the right with a copper-coral and white awning. Inside each booth, under the awning, is a square avatar in a gold frame. The booth counter carries the player's name and, under it, a score with a small gold star.
3. A cream pill under the stage with a small clock and "16g 18s".
4. A large royal blue panel with a thick gold border and rounded top corners covers the lower part. Two tabs stand on its top edge like folder tabs: "Bu Ay" (selected, purple with gold border) and "Şampiyonlar" (dark navy).
5. Inside the panel, a list of bright blue rows with a thin light blue edge, starting from rank 4: a round dark navy badge with the rank number, a square avatar, the name in white, and at the right a dark navy pill with a small gold star and the score.
6. The player's own row is purple with a gold border, a little larger than the others, fixed just above the navigation bar.
7. The bottom navigation bar of my home page, with the trophy tab selected.
Thick rounded white lettering with a navy outline. Clean, cheerful, polished, easy to read.
```

### 107. Şampiyonlar ekranı: `mock_rank_champions`
106 ile aynı sohbette
```text
Using exactly the same style, title, round buttons, tabs and navigation bar as the leaderboard screen you just made, design its second tab. "Şampiyonlar" is now the selected tab. There is no stage here: the royal blue panel with the gold border is taller and fills almost the whole page, over the same sunset sky. Inside it, months are stacked one under another as wide cards. Each card has a gold ribbon on its top edge with the month, such as "Kasım 2026". On the left half of the card, the champion: a large square avatar in a gold frame with a small gold crown on its upper corner, the name and the score with a gold star under it. On the right half, two smaller rows one above the other: second place with a silver-blue star badge and third place with a copper star badge, each with a small avatar, name and score. Show two full cards and the top of a third one, "Kasım 2026", "Ekim 2026" and "Eylül 2026". Same size, 1206x2622.
```

### 108. Info penceresi: `mock_rank_info`
106 ile aynı sohbette
```text
Using the same style, design the "how it works" window of the leaderboard screen. The leaderboard screen stays behind, softly darkened with navy at 60%. In the center, one tall royal blue window with a thick gold border, the title plaque "Nasıl Oynanır?" over its top edge and a red round close button at the upper right corner. Inside, three wide cream cards are stacked one under another, all the same size. Each card has a round purple badge with a gold rim and the number 1, 2 or 3 on its upper left corner, an illustration on the left and a short navy text on the right. Card 1: a pyramid of festival tin cans being knocked over by a blue ball, text "Seviyeleri geç". Card 2: a glass jar full of shining gold stars, text "Yıldız puanı topla". Card 3: the gold striped festival booth with a trophy on its counter, text "Ay sonunda zirvede ol". Under the cards, a wide green button with a gold border: "Anladım". No arrows. Same size, 1206x2622.
```

## B. Parçalar (106 ile aynı sohbette)

### 109. Sahne arkası: `rank_bg_stage`
```text
Using the same art style, draw only the background of the festival stage. Image ratio 1:1, 1600x1600. Purple to orange sunset sky over a calm sea, soft glowing clouds, two strings of warm light bulbs hanging across the top, dark palm silhouettes at the far left and right edges, and a wide wooden beach deck across the lower third, seen from the front. The center must stay empty and calm, because three booths will be placed there. Slightly soft focus. No booths, no people, no interface, no text. Opaque image, filled edge to edge.
```

### 110. Altın stant (1.): `rank_booth_gold`
```text
Using the same style, draw only the first-place festival booth, seen straight from the front, perfectly symmetrical and centered, portrait 3:4 canvas. A scalloped striped awning in warm gold and cream at the top, with a small gold crown on its middle and tiny warm light bulbs along its edge. Two short wooden posts. Below, a wide counter with a smooth plain royal blue front and a gold rim, left empty for a name and a score. Between the awning and the counter the opening must be completely empty and transparent, as wide as it is tall, because a square avatar goes there. Glossy, rounded, chunky, premium casual mobile game look. No avatar, no plants, no text, no number, no shadow on the ground. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background and the same #FF00FF inside the opening.
```

### 111. Gümüş stant (2.): `rank_booth_silver`
```text
Using the exact first-place booth you made, remove the crown and change only the metal color: the gold stripes of the awning and the gold rim of the counter become light silver with a soft sky blue tint. Keep the same shape, angle, size, position, canvas, plain royal blue counter front and empty transparent opening. No text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background and the same #FF00FF inside the opening.
```

### 112. Bronz stant (3.): `rank_booth_bronze`
```text
Using the exact first-place booth you made, remove the crown and change only the metal color: the gold stripes of the awning and the gold rim of the counter become warm copper with a coral tint, clearly different from gold. Keep the same shape, angle, size, position, canvas, plain royal blue counter front and empty transparent opening. No text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background and the same #FF00FF inside the opening.
```

### 113. Yıldız rozetler: `rank_star_badges`
```text
Using the same style, draw three chunky rounded star badges in one row on a wide 3:1 canvas, all the same size and shape, with a wide empty gap between them: gold on the left, silver-blue in the middle, copper-coral on the right. Each has a thick raised rim and a smooth blank center, because the game writes the numbers. No numbers, no ribbons, no text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 114. Liste paneli: `rank_panel`
```text
Using the same style, draw one large empty panel, portrait 3:4. Deep royal blue surface, a little lighter at the top, a thick glossy gold border with a thin navy inner line, large rounded corners. Completely plain inside, with even straight borders, because the game stretches it. No tabs, no title, no text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 115. Liste satırı: `rank_row`
```text
Using the same style, draw one empty leaderboard row: a very wide rounded rectangle, ratio 6:1, bright azure blue, with a thin light blue edge and a slightly darker lower part. Completely plain and even from left to right, because the game stretches it and places the badge, avatar, name and score on it. No icons, no text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 116. Oyuncunun kendi satırı: `rank_row_me`
```text
Using the same style, draw the player's own leaderboard row: the same very wide rounded rectangle, ratio 6:1, but rich festival purple with a soft gloss along the top and a thick polished gold border. Completely plain inside and even from left to right. No icons, no text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #00FF00 background.
```

### 117. Seçili sekme: `rank_tab_on`
```text
Using the same style, draw one empty selected folder tab: ratio 3:1, the two upper corners rounded, the bottom edge straight and flat, rich festival purple with a soft gloss and a gold border on the top, left and right sides only. The bottom has no border, because it joins the panel below. Plain and even from left to right. No icon, no text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #00FF00 background.
```

### 118. Seçili olmayan sekme: `rank_tab_off`
```text
Using the exact tab you just made, change only its colors: dark navy blue surface without gloss and a thin royal blue border on the top, left and right sides instead of gold, so it clearly looks not selected. Same shape, size, position and canvas. No icon, no text. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 119. Dünya butonu: `btn_rank_world`
```text
Using the same style, draw one round button: thick polished gold ring, glossy royal blue center, and a cute simple globe in the middle with turquoise sea and bright green land. Straight from the front, perfectly round, square canvas. No text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 120. Türkiye butonu: `btn_rank_turkey`
```text
Using the exact round button you just made, replace only the globe with the flag of Turkey as a round badge: red, with the white crescent and star in their correct shape and proportions. Same gold ring, size, position and canvas. No text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 121. Info butonu: `btn_info`
```text
Using the exact round button you made, replace only the picture in the middle with a bold rounded white letter "i" with a thin navy outline on the glossy royal blue center. Same gold ring, size, position and canvas. No shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 122. Puan yıldızı: `icon_score_star`
```text
Using the same style, draw one small chunky five-pointed star with soft rounded points, glossy warm gold with a lighter upper left side and a thin darker orange outline. It must stay clear at a very small size. Square canvas. No face, no text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 123. Info 1. adım: `info_step_cans`
```text
Using the same style, draw one small illustration for the info window: a small pyramid of red and white festival tin cans with gold stars, being knocked over by one glossy royal blue ball with a gold star, two cans flying to the side, a small burst of confetti. Compact group, square canvas, centered, simple shapes that are clear at a small size on a cream background. No text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 124. Info 2. adım: `info_step_stars`
```text
Using the same style, draw one small illustration for the info window: a round glass jar with a gold lid lying open beside it, full of shining gold stars, two stars jumping out of the top, a few small sparkles. Compact group, square canvas, centered, simple shapes that are clear at a small size on a cream background. No text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```

### 125. Info 3. adım: `info_step_winner`
```text
Using the same style, draw one small illustration for the info window: the gold and cream striped festival booth you made, with a large golden trophy standing on its counter and colorful confetti around it. Compact group, square canvas, centered, simple shapes that are clear at a small size on a cream background. No text, no shadow. Transparent PNG background; if that is impossible, use a flat solid #FF00FF background.
```
