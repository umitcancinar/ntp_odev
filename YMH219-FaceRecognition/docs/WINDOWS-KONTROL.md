# Windows gerçek çalışma kontrolü

12 Aralık 2026 Windows x64 doğrulamasında yüz algılama, üç sentetik portreyle tek etiketli LBPH eğitimi ve eğitime katılmayan dördüncü portrenin etiketi ve uzaklığı arayüzde doğrulandı. Kamera bulunmadığında uyarı gösterildi ve uygulama tekrar hazır duruma döndü. Görüntüler kurgusal sentetik portrelerdir. [Windows çalışma kaydı](https://github.com/umitcancinar/ntp_odev/actions/runs/48953808022/job/150566993885) Fiziksel kamera videosu, gönüllü kişiyle deneme ve yüksek DPI bu çalıştırmada uygulanmadı.

- [x] .NET 10 SDK ve Windows x64 doğrulandı; Release derleme ve 18 çekirdek testi geçti.
- [x] Kamera yokken açıklayıcı uyarı ve uyarı kapatılınca arayüze dönüş.
- [ ] Kamera başlat/durdur/yeniden başlat ve kamera aktifken pencereyi kapatma.
- [ ] Görüntü seçme ve iptal; bozuk dosya; Türkçe dosya yolu.
- [ ] Tek ve çoklu yüz üzerinde kutular; yüz yokken açık durum bilgisi.
- [ ] Eksik XML için kullanıcı hatası (orijinali geri koymayı unutma).
- [x] Onay verilmeden örnek kaydetme düğmesi kapalı.
- [ ] Her biri en az üç örnekli iki gönüllü etiket veya kendi yüzüm seçeneğinde tek etiket; yeterli veri olmadan eğitim uyarısı.
- [ ] Eğitimde olmayan dosya ve kamerada tahmin/uzaklık gösterimi.
- [ ] Eşik düşürülünce uygun durumda `Bilinmeyen`; ekranda yüzde iddiası yok.
- [ ] Eğitim aktifken kapatma; yeniden açınca örnek sayıları korunuyor ve tekrar eğitilebiliyor.
- [ ] 100%, 150%, 200% Windows ölçeği, minimum pencere boyutu ve klavye Tab sırası.
- [ ] İki gerçek PNG eklendi ve README'ye gömüldü; paylaşım için kişisel veriler kontrol edildi.
- [ ] Öğrenci adı/numarası dolduruldu ve repo public olarak yüklendi.
