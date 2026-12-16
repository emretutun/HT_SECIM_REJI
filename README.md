# HT SEÇİM — Reji Uygulaması

Seçim gecesi Vizrt grafiklerini süren reji kontrol uygulaması. Operatör sahneyi
seçer, verisini kontrol eder, yayına verir; uygulama Viz Engine'e gereken
komutları üretip gönderir.

C# / WinForms, .NET Framework 4.7.2.

---

## Ne yapar

- 21 hazır grafik sahnesi (bar grafik, pasta, harita, meclis, karşılaştırma)
- Her sahne için ayrı kontrol paneli: il, seçim, parti/aday seçimi ve elle düzeltme
- Veriyi **HT SEÇİM API**'den ya da yerel `veri.json` dosyasından okur
- Viz Engine'e TCP 6100 üzerinden komut gönderir
- Besleme takılırsa (bir il ya da seçim uzun süredir güncellenmiyorsa) ekranın
  üstünde turuncu **BESLEME UYARISI** şeridi gösterir
- Yaptığı her işi `LOG` klasörüne yazar

### Veri zinciri

```
Kaynak DB (webnews_secim, salt okunur)
   -> HT_SECIM_BESLEME   kaynagi okur, API'ye yazar
   -> HT_SECIM_API       hesaplar (oran, TURKIYE, vekil), surum tutar
   -> HT_SECIM (bu uygulama) ve HT_SECIM_C_EKRAN
   -> Viz Engine
```

Reji kaynak veritabanını hiç görmez; yalnızca API'yi tanır.

## Sahne akışı

| Düğme | Ne olur |
|---|---|
| **HAZIRLA** | Sahne engine'e yüklenir, kök container'ın gözü kapatılır, veriler yazılır — ekranda hiçbir şey görünmez |
| **VER** | Göz açılır, `IN` director oynar. Sahne zaten yayındaysa `IN` yerine alt director'ler oynatılır, böylece ekran göz kırpmaz |
| **AL** | Göz kapatılır, sahne engine'den düşürülür |

Aynı anda tek sahne yayında olabilir: yeni bir sahne yüklenince diğer kartların
durumu boşa döner.

### Komut engine'e gitmezse

Viz Engine bağlı değilken ya da komut gönderilemediğinde **kartın durumu
değişmez**: HAZIRLA gitmediyse kart "hazır" olmaz, VER gitmediyse "yayında"
olmaz, AL gitmediyse kart yayında kalır. Sayfanın üstünde kırmızı
**YAYINA GİTMEDİ** şeridi çıkar ve uyarı sesi çalar; bir sonraki başarılı
işlemde ya da şeride tıklayınca kalkar. Kart, ekranda gerçekte olanı gösterir.
Bağlantı tam komut gönderilirken koparsa da aynı şekilde yakalanır.

### Viz komutu reddederse

Komutun engine'e gitmesi, Viz'in onu **uyguladığı** anlamına gelmez: sahne yolu
yanlışsa ya da Viz On Air modunda değilse (Artist açık) `ERROR ...` döner ve
ekranda hiçbir şey değişmez.

- **HAZIRLA / VER / AL** komutlarının cevabı beklenir (en fazla 8 sn; normalde
  100 ms'nin altında). Viz reddettiyse işlem başarısız sayılır: kartın durumu
  değişmez, kırmızı **VIZ KOMUTU REDDETTİ** şeridi Viz'in verdiği sebeple
  birlikte çıkar. Cevap hiç gelmezse (zaman aşımı) sonuç bilinmediği için işlem
  eskisi gibi sürer, `error` loguna `KOMUT CEVAPSIZ KALDI` yazılır.
- **Veri komutları** (metin, bar, renk; meclis sahnesinde 600'den fazla) tek tek
  beklenmez, VER'i yavaşlatırdı. Viz bunlardan birini reddederse kırmızı
  **VIZ KOMUTLARI REDDETTİ — N komut işlenmedi** şeridi çıkar ve uyarı sesi
  çalar. Şerit tıklayınca ya da bir sonraki HAZIRLA / VER denemesinde kalkar.
- Yayındaki sahnenin **GÜNCELLE**'si tek pakette ve cevapsız gider (ekran göz
  kırpmasın diye); oradaki ret yalnızca Viz konsolunda görünür.

- Karttaki VER'e kart seçilmeden basılırsa **önce kart seçilir**: sayfası açılır,
  kutuları veriden dolar, sonra yayına gider. Uyarı şeritleri seçili karta göre
  gösterildiği için bir işlem gitmediğinde de o kart seçilir.
- Bağlantı yokken VER'e basılırsa hiçbir komut denenmez; log'a tek satır yazılır.
- HAZIRLA gitmezse diğer kartlara dokunulmaz: motorda hâlâ önceki sahne durur,
  onun kartı "yayında / hazır" görünmeye devam eder.

### Değerler sahneye yazılamazsa

HAZIRLA'da sahne yüklendikten sonra animasyon kanalları motordan okunur
(`STAGE GET ALL`). Barlar ve sayaçlar bu kanallara yazılır.

- **Okuma başarısız olursa** (3 kez denenir) sahne hazırlanmış sayılmaz: kart
  boş kalır, kırmızı **SAHNE OKUNAMADI** şeridi çıkar. Tekrar HAZIRLA / VER'e
  basılır. Yoksa sahne tasarım değerleriyle yayına girerdi. Kart daha önce
  "hazır" idiyse de boşa döner.
- **Tek tek değerler yazılamazsa** (sahnede o kanal ya da container yok) kart
  durumu değişmez ama turuncu **VERİ EKSİK YAZILDI** şeridi hangi değerlerin
  yazılamadığını söyler; ekranda onlar eski olabilir. Şeride tıklayınca kapanır
  ve aynı liste için bir daha çıkmaz; liste değişirse yeniden çıkar. Kalıcı
  çözüm Artist'te o satırı açıp sahneyi kaydetmektir (`error` logunda
  `STAGE SATIRI KAPALI`).

### Viz bağlantısı kopup geri gelirse

Motorda sahne varken bağlantı koparsa, geri geldiğinde uygulama katmanda sahne
olup olmadığını motora sorar (`<LAYER> GET_OBJECT`):

| Durum | Ne olur |
|---|---|
| Katman boş (Viz yeniden başlamış) | Bütün kartlar **boş** duruma çekilir. Kırmızı şerit: **VIZ YENİDEN BAŞLADI** — VER'e basınca sahne baştan yüklenip yayına girer |
| Sahne duruyor ya da öğrenilemedi | Kartlara dokunulmaz. Kırmızı şerit: **VIZ BAĞLANTISI YENİDEN KURULDU** — ekranı kontrol edin; grafik yoksa AL, sonra VER |

Her iki durumda uyarı sesi çalar ve sayfaların "sahneye yazdım" kayıtları
silinir: sonraki VER bütün değerleri baştan yazar. Şerit tıklayınca ya da
başarılı bir VER'den sonra kalkar. `BAGLANINCA_HAZIRLA = 1` ise ve kartlar
boşaltıldıysa seçili sahne kendiliğinden yeniden HAZIRLANIR (yayına verilmez).

### Uygulama yayın sırasında kapanıp açılırsa

Yeniden açılan uygulamada bütün kartlar boş görünür, ama motorda yayındaki
sahne durur. `BAGLANINCA_HAZIRLA = 1` olsa bile **katman doluysa otomatik
HAZIRLA yapılmaz** — yapılsaydı yayındaki grafik ekrandan düşerdi. Kırmızı
**MOTORDA YÜKLÜ SAHNE VAR** şeridi çıkar; operatör ekrana bakıp HAZIRLA / VER
ile kendisi devam eder. Katman sorulamadıysa da dolu sayılır.

## Klavye

| Tuş | İş |
|---|---|
| F1 | HAZIRLA |
| F2 | VER |
| F3 | AL |
| Ctrl + F | Arama kutusu |
| Esc | Aramayı temizle |
| Arama kutusunda Enter | Görünen ilk sahneyi seç |

Arama kutusuna sahne numarası yazıp Enter en hızlı yol: `13` + Enter.

---

## Yapılandırma

Ayarlar **exe'nin yanındaki düz metin dosyalarındadır**. Değiştirmek için
derleme gerekmez; dosyayı düzenleyip uygulamayı yeniden başlatmak yeterlidir.
Satırlar `=` ile bölünür, `//` ile başlayan satırlar yorumdur.

| Dosya | İçerik |
|---|---|
| `scenes` | Sahne listesi: numara, ekran adı, Viz yolu, önizleme resmi, director ve kök container adları. `GRUP =` satırı kart listesindeki başlıkları belirler |
| `commands` | Viz komut şablonları (HAZIRLA/VER/AL/GÜNCELLE), bar sınırları, renkler, sahneye özel ayarlar |
| `iplist` | Viz Engine adresleri |
| `api` | Veri kaynağı: `KAYNAK`, `ADRES`, `ANAHTAR`, `ARALIK`, `YENIDEN_DENE` |
| `thumbs/` | Kart önizleme resimleri (`01.png` … `21.png`) |
| `veri.json` | Yerel veri — API yokken kullanılır |

### Veri kaynağı

`api` dosyasındaki `KAYNAK` satırı belirler:

```
KAYNAK = API     -> ADRES'teki API'den cekilir
KAYNAK = JSON    -> yanindaki veri.json okunur, aga hic cikilmaz
```

`KAYNAK = JSON` **acil çıkış kapısıdır**: API yayın gecesi sorun çıkarırsa tek
satırla eski düzene dönülür.

API modunda uygulama her `ARALIK` saniyede bir sürüm numarasını sorar; numara
değişmediyse hiçbir şey indirmez. Değiştiğinde tam paketi çeker ve
`veri_cache.json` dosyasına yazar. Açılışta önce bu önbellek okunur — API
kapalıyken açılsa bile uygulama son bilinen veriyle başlar, boş ekran gelmez.

API'ye ulaşılamazsa gösterge **API YOK · DENENİYOR** olur ve uygulama
`YENIDEN_DENE` saniyede bir (varsayılan 5) yeniden bağlanmaya çalışır; API geri
gelince normal `ARALIK`'a döner. Göstergeye tıklamak beklemeden hemen dener.

### Yeni veri geldiğinde

Üst şeritteki gösterge **YENİ VERİ** diye sarıya döner ve açık sayfaların
kutuları yeni veriyle **kendiliğinden dolar**. Yayındaki grafik ise
**VER'e basılana kadar değişmez**: ekran operatörün haberi olmadan oynamamalı.
Sayfanın üstünde *"VERİ GÜNCELLENDİ — Yeni verileri yayına basmak için tekrar
VER'e basınız"* şeridi çıkar; VER'e basınca ya da şeride tıklayınca kalkar.

### Besleme uyarısı

API her sürüm cevabında besleme servisinin durumunu da gönderir: karantinadaki
iller, API'nin beklettiği iller (sandığı sıfıra inen ya da çok düşen),
uzun süredir güncellenemeyen seçimler, sessiz kalan ya da API açıldıktan sonra
hiç ses vermeyen besleme. Sorun varsa
sayfanın üstünde turuncu **BESLEME UYARISI** şeridi görünür ve `error` loguna
yazılır; sorun geçince şerit kendiliğinden kalkar. Rakamlar dakikalarca
değişmediğinde "sayım sakin" ile "besleme takıldı" ancak böyle ayırt edilir.

### İttifaklar seçime göre

Bir partinin ittifakı seçimden seçime değişir (2018'de İYİ Millet'teydi, 2015'te
ittifak yoktu). API her seçim için kendi üyeliğini (`ittifakUyeleri`) gönderir;
ittifak toplamları, pasta ve meclis sahneleri o seçimin üyeliğiyle hesaplanır.
Seçimde üyelik bilgisi yoksa partinin genel ittifakı kullanılır.

### Meclis koltukları (sahne 13 ve 14)

600 koltuk partilerin / ittifakların vekil sayısına göre boyanır. Uygulama her
koltuğa en son hangi rengi yazdığını tutar ve **her VER'de yalnızca rengi
değişen koltukları gönderir**: seçim gecesi vekil sayıları değiştikçe tekrar
VER'e basmak koltukları da günceller, 600 komutun tamamı yeniden gitmez.

- Sahne HAZIRLA ile baştan yüklenince ya da bağlantı yüzünden bir gönderim
  başarısız olunca bu kayıt sıfırlanır; sonraki VER bütün koltukları baştan
  boyar.
- Bir koltuk komutu çözülemediği için gitmezse (sahnede o koltuğun container'ı
  bulunamadı) yalnızca **o koltuk** unutulur ve sonraki VER'de yeniden denenir;
  diğer koltuklar baştan gönderilmez.
- Meclis rengi tanımsız bir parti (ya da rengi tanımsız ittifak) vekil alırsa
  koltukları **nötr griye** boyanır ve `error` loguna `MECLIS RENGI YOK` /
  `ITTIFAK RENGI YOK` yazılır; önceki sahibinin renginde kalmaz.
- Toplam vekil **azalırsa** (düzeltme, ajans bir ilin vekilini geri çekti) boşalan
  sondaki koltuklar **nötr griye** boyanır; önceki partinin renginde kalmaz. `error`
  loguna `KOLTUK BOSALDI` yazılır. AL → HAZIRLA sahneyi tasarım rengine döndürür.
  Viz bağlantısı kopup geri gelse de geçerli: hangi koltukların boyandığı sahne
  yeniden yüklenene kadar unutulmaz.

### Parti listeleri

Hiçbir seçimde oyu olmayan, Viz görseli olmayan ve ittifakı olmayan partiler
(kaynaktan tanım olarak gelip hiç yarışmamış olanlar) seçim kutularında
gösterilmez. Log'a `PARTI LISTESI` satırıyla kaç tanesinin ayıklandığı yazılır.

---

## Çalıştırma

1. Visual Studio ile `HT_SECIM.slnx` açılır, derlenir
2. Üstteki listeden Viz Engine seçilip **CONNECT**
3. Soldaki karttan sahne seçilir, sağdaki panelden veriler kontrol edilir
4. **HAZIRLA** → **VER**

### Geliştirici modu

`Form1.cs` içindeki `GELISTIRICI_MODU` bayrağı `false` iken ham komut satırı ve
log konsolu gizlidir — yayın makinesinde rejinin engine'e elle komut yazması
istenmez. `true` yapılırsa ikisi de geri gelir. **Dosyaya loglama bundan
bağımsızdır, her zaman çalışır.**

`RESIM_DUZENLEME` bayrağı kart önizleme resimlerini sağ tıkla değiştirmeyi açar.

---

## Sahne ekleme

1. `scenes` dosyasına bir satır eklenir
2. `thumbs/` klasörüne önizleme resmi konur
3. `UI/PageNN_Ad.cs` yazılır (`IScenePage` uygular)
4. `UI/ScenePageFactory.cs` içine `case NN:` eklenir
5. Yeni dosyalar `HT_SECIM.csproj` içine elle eklenir — eski usul proje dosyası,
   klasördeki dosyaları kendiliğinden almaz

Sahne numarası kontrol paneli olmadan da listeye eklenebilir; o zaman sağ panelde
"kontrol paneli henüz hazırlanmadı" yazar ama HAZIRLA/VER/AL çalışır.

---

## Viz Engine notları

Bu maddeler deneyerek bulundu; yeni sahne eklerken zaman kazandırır.

**Protokol.** TCP 6100, komut `"<id> <komut>"`, sonunda tek `0x00`. Cevap
`"<id> <sonuç>"`. `id` yerine `-1` yazılırsa engine cevap üretmez — toplu
gönderimde bu kullanılıyor.

**Viz Artist açıkken hiçbir SET komutu geçmez.** Engine
`the command is not allowed in this mode` döner. Sahne üzerinde çalışırken
Artist kapatılmalıdır.

**Uygulama sahneye yazdıktan sonra sahneyi Artist'te KAYDETME.** `SCENE*` ile
yüklü sahne ile katmandaki sahne aynı nesnedir; kaydedersen uygulamanın yazdığı
veriler sahneye gömülür.

**Renk aralığı ikiye bölünmüş.** `GEOM*Color SET` (PieChart) **0-255** ister,
`MATERIAL*COLOR SET` **0-1** ister. GET her zaman 0-1 döner. Materyale 0-255
gönderilirse her şey beyaza kırpılır. `commands` dosyasında renkler okunabilirlik
için 0-255 yazılır, uygulama gönderirken çevirir.

**Görsel adları havuz genelinde çözülüyor.**
`TEXTURE*IMAGE SET IMAGE*<tam yol>` komutu bile dosya adını **havuzun tamamında**
arar; aynı adlı başka klasördeki görseli verebilir. Uygulama her yolu
`IMAGE*<yol>*UUID GET` ile UUID'ye çevirip öyle gönderir.

**Dikey/yatay tuzağı.** Aynı ada sahip görsellerin bir kısmı yatay şerit
(337×90), bir kısmı dikey bar (136×562). Hangisi olduğunu anlamanın tek yolu
`IMAGE*<yol>*SIZE GET`.

**Stage keyframe'leri dışarıdan yazılan değeri ezer.** Bir sayaç ya da bar
keyframe'liyse yalnızca anlık değeri yazmak yetmez, bitiş keyframe'i de
yazılmalıdır. Uygulama ikisini birden gönderir.

**Keyframe adı sahneden okunur.** Tasarımcılar aynı sahnede birden fazla
animasyon olunca keyframe'leri numaralandırıyor (`End1`, `End2`…). Motorda
keyframe listeleyen komut yok; uygulama adayları tek tek sorup ilk cevap vereni
kullanır ve sonucu önbelleğe alır. Yeni sahnede ad ne olursa olsun çalışır.

**`STAGE GET ALL` yalnızca açık satırların altını döker.** Director satırları
`#<id>*OPEN SET 1` ile açılabilir, **CONTAINER satırları açılamaz** — o `OPEN`
sahne ağacının katlanmasıdır, `OPEN GET` 1 döner ama dopesheet satırı kapalı
kalır. Kapalı container satırının altındaki kanal id'si okunamaz, keyframe
yazılamaz. Çözüm: **Artist'te o satırları açıp sahneyi kaydetmek.** Uygulama
kapalı satırları log'a isim isim yazar.

**İç içe director'lere düz adla erişilir.**
`{layer}*STAGE*DIRECTOR*74 START` komutu `ILLER_GELIS/74`'e ulaşır.

**Aynı sahnede aynı adlı iki container/director olabiliyor.** `$ad` ile
çağrılınca Viz ağaçta önce geleni verir, diğeri hiç yazılmaz. Bu durumda
`{YOL:üst:çocuk}` yer tutucusu kullanılır; uygulama onu sayısal yola
(`2/4/5`) çevirir.

**Performans.** Boş komutun gidiş-dönüşü ~16 ms (bir render karesi). 204 komut
tek pakette 52 ms, 1000 komut 221 ms. Sahne başına 20-30 komut gönderiliyor,
engine tarafında sıkıntı yok.

---

## Loglar

`bin\Debug\LOG\` altında günlük dosyalar:

| Dosya | İçerik |
|---|---|
| `actions_YYYY_MM_DD.log` | Operatörün yaptığı her işlem ve gönderilen her komut |
| `error_YYYY_MM_DD.log` | Engine hataları, eksik görseller, kapalı stage satırları |
| `debug_YYYY_MM_DD.log` | Ayrıntılı iz kayıtları |

Bir sahne beklendiği gibi çalışmıyorsa ilk bakılacak yer `error` dosyasıdır;
eksik görsel, bulunamayan kanal ve kapalı stage satırları oraya isim isim yazılır.

---

## Gereksinimler

- .NET Framework 4.7.2
- Viz Engine (TCP 6100 erişilebilir)
- Newtonsoft.Json 13 (`packages/` içinde)
- API modunda: HT SEÇİM API

### Pasta sahneleri (3, 4, 5, 6)

Pasta dilimleri değerini parametreden değil sahnenin paylaşımlı belleğinden
(`MyData`) okur. Sahne gizliyken yazılan değer pastaya yansımıyor: ilk VER'de
dilimler tasarımdaki haliyle geliyor, GÜNCELLE'de düzeliyordu. Bu yüzden ilk
VER'de sahne görünür olduktan hemen sonra dilim değerleri ve renkleri **bir kez
daha** gönderilir (`debug` logunda `GORUNURKEN YAZILDI`).

## Provada denenecekler

Aşağıdakiler kodda var ama gerçek Viz Engine üzerinde henüz denenmedi:

- [ ] Viz bağlı değilken HAZIRLA / VER / AL: kart durumu değişmiyor, kırmızı
      **YAYINA GİTMEDİ** şeridi çıkıyor
- [ ] Viz Artist açıkken (ya da `scenes` dosyasında yolu bilerek bozulmuş bir
      sahneyle) HAZIRLA / VER: kart durumu değişmiyor, **VIZ KOMUTU REDDETTİ**
      şeridi çıkıyor
- [ ] Sahne yayındayken uygulama kapatılıp açılıyor: grafik ekranda kalıyor,
      **MOTORDA YÜKLÜ SAHNE VAR** şeridi çıkıyor; motor boşken açılışta
      otomatik HAZIRLA eskisi gibi çalışıyor
- [ ] Normal HAZIRLA / VER / AL'de **VIZ KOMUTLARI REDDETTİ** şeridi hiç
      çıkmıyor (çıkarsa `error` logundaki `ENGINE HATASI` satırlarına bakın)
- [ ] Sahne yayındayken Viz Engine kapatılıp açılıyor: **VIZ YENİDEN BAŞLADI**
      şeridi çıkıyor ve kartlar boşalıyor (çıkmazsa `debug` logundaki
      `SAHNE SORGUSU` satırındaki cevaba bakın)
- [ ] Ağ kablosu çekilip takılıyor: **VIZ BAĞLANTISI YENİDEN KURULDU** şeridi
- [ ] Hiç açılmamış bir kartın VER'ine basılıyor: kart seçiliyor, sayfası
      dolu olarak yayına giriyor
- [ ] Sahne 13 / 14: vekil sayıları değişince VER koltukları güncelliyor
- [ ] Turuncu **VERİ EKSİK YAZILDI** şeridi hangi sahnelerde çıkıyor; adı geçen
      kanallar Artist'te açılıp sahne kaydedilmeli
- [ ] 24–48 saat açık kalıyor, veri geldikçe kutular tazeleniyor

## Klasörler

```
Core/    Viz iletisimi, config okuyuculari, tema, veri kaynagi
Data/    Veri modeli ve sorgular
UI/      Sahne kontrol sayfalari, il secici, sahne karti
```
