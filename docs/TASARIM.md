# Fener Adaları 2.0 — Tasarım

## Sorunlar (oyuncu geri bildirimi)
- Kart yazıları taşıyor, her şey küçük, akış ölü.
- Tur başına 1 kart → karar yok, strateji sığ.
- Etkileşim az, rehber yok, ayarlar yok.

## Yeni çekirdek döngü (deste-kurma + taktik)
- **Yağ (enerji):** her tur 3 Yağ. Her yanan kayıp fener +1 Yağ/tur verir (en fazla 5). → Hangi feneri önce yakacağın stratejik.
- **El:** her tur 5 kart çekilir, istediğin kadar oynarsın (yağ yettiği sürece). Tur sonunda el atılır, çekme destesi bitince atılanlar karılır.
- **Tur sonu:** korsanlar kırmızı oklarla gösterdikleri hamleyi yapar. HUD'da "Tehdit" sayacı: bir sonraki korsan turunda limanın alacağı hasar.
- **Kazan:** tüm kayıp fenerleri yak. **Kaybet:** liman canı 0.
- **Yıldız:** kalan liman canı.

## Kartlar
| Kart | Yağ | Etki |
|---|---|---|
| Gözcü | 1 | Sis kenarında 1 yarıçap aç |
| Fener | 2 | Açık karaya kur; 1 yarıçap ışık, 2 yarıçap görüş; ışıktaki gemiler batar |
| Top Atışı | 1 | Işığa/limana 2 kare yakın gemiye 1 hasar |
| Yaylım Ateşi | 2 | Seçilen fener/limana 2 kare içindeki TÜM gemilere 1 hasar |
| Şamandıra | 1 | Açık suya engel koy, gemiler etrafından dolanır |
| Sis Bombası | 1 | Bir gemi bir tur hareket edemez |
| Rüzgar | 1 | Bütün gemiler 1 kare geri |
| Onarım | 2 | Liman +1 can (tükenir) |
| Yağ Varili | 0 | +2 Yağ (tükenir) |
| Seyir Defteri | 0 | 2 kart çek (tükenir) |

## Düşmanlar
- Küçük (1 can), Büyük (2 can, limana 2 hasar), Hayalet (ışığı yok sayar), **Hızlı** (2 adım), **Topçu** (2 kare menzilde durur, her tur limanı döver).

## Modlar
- **Sefer (kampanya):** 4 bölge × 15 bölüm, bölgeyle yeni kart/düşman açılır.
- **Sonsuz Sefer (rogue-lite):** her dalgadan sonra 3 karttan 1'ini desteye ekle ya da bir kartı at. Deste dalgalar boyunca seninle.
- **Günlük görev.**

## Rehber
- Bölüm 1–3 adım adım rehberli (sadece gösterilen hamle yapılabilir).
- Yeni kart/düşman ilk görüldüğünde tanıtım kartı.
- Ayarlar > "Nasıl Oynanır" her zaman açılabilir.

## Arayüz
- Büyük kartlar: maliyet balonu, başlık, tek satır özet. Seçince üstte ayrıntı paneli.
- Gemiye/kareye dokun → bilgi balonu. İki parmakla yakınlaştır, sürükle → kaydır.
- Tur afişleri, kart çekme animasyonu, uçan sayılar, sarsıntı, titreşim.
- Ayarlar: ses, müzik, titreşim, dil, rehberi sıfırla, nasıl oynanır.

## Sonraki aşamalar
Boss (Kraken), fırtına/gece, kozmetik, reklam/satın alma, analitik, Play Games.
