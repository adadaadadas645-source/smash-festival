# Yol haritası: hareketli masalar ve engeller

Bölüm bölüm tam liste: `bolum_dagilimi.csv`

## 1. Ne, nasıl çalışacak

### Masalar
| Masa | Hareket eden | Sabit kalan |
|---|---|---|
| Kayan | Masanın üstü ve eşyalar, sağa sola | Ayak, direk ve zemin |
| Dönen | Masanın üstü ve eşyalar, kendi etrafında | Ayak ve zemin |
| Asansör | Masanın üstü ve eşyalar, yukarı aşağı. Direk iç içe borular gibi uzayıp kısalır | Zemindeki ayak |
| Vagon | Bölüm başında üstündeki eşyalarla sağdan gelir, ortada durur ve bir daha kımıldamaz | Eşyalar, dizilişleri ve top sayısı o bölümdekiyle aynı. Arkasından ikinci vagon gelmez |

Kayan masada ray: Üst kayarken havada durmuş gibi görünmesin diye direğin tepesine sabit, kısa bir altın ray konacak.

### Eşyalar
- Vurulana kadar masayla birlikte gider, yerinden hiç oynamaz.
- Vurulunca tamamen fiziğe geçer: devrilir, düşer, yuvarlanır. Masa hareket ediyor diye kendi kendine sağa sola kaymaz.
- Masa uçlarda aniden değil yavaşlayarak döner, yığın sarsılmaz.
- Ağırlık, güç, düşüş ve top gücü değişmez.

### Engeller
Top engele çarparsa seker ve boşa gider. Engeller eşyalara hiç dokunmaz.

| Engel | Hareketi |
|---|---|
| Kalkan | Yandan gelen direğin ucunda gidip gelir |
| Pervane | Yığının önünde döner |
| Çekiç | Yukarıdan sarkar, sağa sola sallanır |
| Köprü | İki zincirle asılı, hafif sallanır |
| Dişliler | İki altın dişli ters yönlere döner |
| Gülle | Zincirin ucunda geniş sallanır |

Şu anki yıldızlı turuncu tahta kalkıyor. Onun olduğu 37 bölümde aynı yerde pervane ya da kalkan olacak.

## 2. Yeniliklerin sırası
| Bölüm | İlk kez |
|---|---|
| 21 | Kayan masa |
| 35 | Kalkan |
| 51 | Dönen masa |
| 71 | Pervane |
| 92 | Asansör masa |
| 126 | Çekiç |
| 165 | Vagon |
| 205 | Köprü |
| 261 | Dişliler |
| 332 | Gülle |

Her yeni şey kolay ve tek masalı bir bölümde, tek başına çıkar.

## 3. 1000 bölüme dağılım
| Bölümler | Hareketli masa | Engel | Sakin bölüm |
|---|---|---|---|
| 1–100 | 14 | 4 | 82 |
| 101–200 | 33 | 12 | 55 |
| 201–300 | 33 | 11 | 57 |
| 301–400 | 40 | 12 | 49 |
| 401–500 | 33 | 12 | 56 |
| 501–600 | 34 | 11 | 57 |
| 601–700 | 42 | 8 | 50 |
| 701–800 | 31 | 13 | 58 |
| 801–900 | 33 | 10 | 57 |
| 901–1000 | 32 | 10 | 60 |
| **Toplam** | **325** | **103** | **581** |

Yormama kuralları:
- İlk 20 bölümde hiçbiri yok.
- Arka arkaya en çok 2 özel bölüm, sonra en az bir sakin bölüm. Yalnız 141–143 ve 330–332'de 3 tane üst üste.
- Hareketli masa ile engel aynı anda 1000 bölümün yalnız 9'unda.
- Bölüm dosyasında hareketli olan 33 masa bu yüzden sabit kalıyor.

## 4. Yapım sırası
1. **Masalar:** kayan, dönen, asansör. Eşyaların masayla gitmesi ve vurulunca serbest kalması.
2. **Engeller:** kalkan ve pervane, sonra çekiç, köprü, dişliler, gülle.
3. **Vagon:** resimler gelince.
4. **Dağılım ve deneme:** her masa ve engel türü denenir, eski güçlerle (roket, değnek, büyük top) birlikte bakılır.

## 5. Karar: fazladan top
Hareket ya da engel bizim sonradan eklediğimiz bölümlerde oyun zorlaşır. Öneri: engelde +3, eklediğimiz hareketli masada +2 top. Vagonda ek top yok. Dosyasında zaten hareketli olan bölümlerin top sayısı ona göre verilmiş, değişmez.
