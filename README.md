# Minecraft Ölüm Sayacı

Minecraft oynarken kimin kaç kere öldüğünü sayar ve yayında gösterir. OBS ve Streamlabs Desktop ile kullanılır.

![Yayındaki görünüm](docs/yayin.png)

- Kurulum istemez, tek bir küçük `.exe` dosyasıdır.
- Sunucuya mod ya da plugin kurmak gerekmez. Realms, kiralık sunucu, LAN ve tek kişilik dünyada aynı şekilde kullanılır.
- Oyunculara görünen ad ve renk verebilir, yazı tipini ve arka planı değiştirebilirsin.

## Kurulum

1. [Son sürümden](../../releases/latest) `OlumSayaci.zip` dosyasını indir ve bir klasöre çıkar.
2. `OlumSayaci.exe` dosyasını aç. Windows uyarı verirse **Ek bilgi > Yine de çalıştır** de (dosya imzasız olduğu için çıkar).
3. OBS ya da Streamlabs'te yeni bir **Tarayıcı** (Browser Source) kaynağı ekle:
   - URL: `http://localhost:5252/`
   - Genişlik: `420`, yükseklik: `500`
4. Ayarlardaki **Görünüm** sekmesinde **Ölüm efektini dene** düğmesine bas. Yayında tepki görüyorsan hazırsın.

Pencereyi kapatınca sayaç, saatin yanındaki gizli simgelerde (**^**) çalışmaya devam eder. Ayarlar için kurukafa simgesine tıkla, kapatmak için sağ tıkla.

## Ayarlar

| Oyuncular | Görünüm |
|---|---|
| ![Oyuncular sekmesi](docs/oyuncular.png) | ![Görünüm sekmesi](docs/gorunum.png) |

## Nasıl çalışır?

Biri ölünce Minecraft bunu sohbete yazar, sohbet de yayıncının bilgisayarındaki `latest.log` dosyasına kaydedilir. Sayaç bu dosyayı okur. İnternete hiçbir şey göndermez.

Bu yüzden:

- Sayaç, yayıncının Minecraft'ı ile **aynı bilgisayarda** çalışmalı.
- Yayıncı oyunda değilken olan ölümler sayılmaz, ayarlardan elle eklenir.
- Yalnızca **Java Edition** desteklenir, Bedrock desteklenmez.
- Oyun dili **Türkçe ya da İngilizce** olmalı.
- Ölüm mesajlarını kapatan ya da değiştiren sunucularda sayamaz.

## Sorun mu var?

| Sorun | Çözüm |
|---|---|
| Sayı artmıyor | **Bağlantı** sekmesinde doğru logun okunduğuna bak, gerekirse **Dosya seç** ile oyun klasöründeki `logs\latest.log` dosyasını göster. |
| Yayında görünmüyor | Sayacın açık olduğunu kontrol et, sonra tarayıcı kaynağını yenile. |
| Evcil hayvanlar da sayılıyor | **Yalnızca bu listedeki oyuncuları say** kutusunu işaretle. |

Sayılar ve ayarlar exe'nin yanındaki `veri.json` dosyasında durur.

## Kaynaktan derleme

Windows'ta `kaynak\derle.bat` dosyasını çalıştır. Windows ile gelen derleyiciyi kullanır, başka bir şey kurmak gerekmez.

---

Resmi bir Minecraft ürünü değildir; Mojang ya da Microsoft ile bağlantısı yoktur.
