MediStock — Nesne Yönelimli Programlama Projesi (Part 2–7)
========================================================

MediStock, .NET 8 ve Windows Forms ile geliştirilmiş bir ilaç stok takip uygulamasıdır.
Giriş, Ana Panel, İlaç Yönetimi ve Yönetici Paneli ekranları bulunur.
Toz pembe açık tema ile koyu tema arasında sağ üstteki düğmeden geçiş yapılabilir.

Kurulum ve çalıştırma
---------------------

1. MediStock_Eski ve MediStock.Siniflar klasörlerini aynı üst klasörde tutun.
   MediStock_Eski uygulamayı, MediStock.Siniflar sınıf kütüphanesini içerir.
2. Windows'ta .NET 8 SDK ve Visual Studio'nun ".NET masaüstü geliştirme" iş yüküyle
   MediStock_Eski\MediStock.sln dosyasını açın.
3. NuGet paketlerini geri yükleyin ve F5 ile uygulamayı başlatın.
4. İlk açılışta "Yönetici Hesabı Oluştur" düğmesine basın. Kullanıcı adınızı
   ve 5–10 karakterlik bir şifre belirleyin. Ekranda gösterilen kurtarma
   kodunu güvenli bir yerde saklayın.
5. Kullanıcı adınızı ve şifrenizi girip "Giriş Yap" düğmesine basın.
6. Sol menüden "İlaç Yönetimi" veya "Yönetici Paneli" ekranını açın. Ana ekrana
   dönmek için "Ana panele dön" düğmesini kullanın.

Şifreyi yenileme
----------------

Giriş ekranında "Şifremi Unuttum" düğmesine basın. Kullanıcı adınızı,
kurtarma kodunuzu ve 5–10 karakterlik yeni şifrenizi girin. Sıfırlama tamamlandığında
kullanılan kod geçersiz olur. Ekranda gösterilen yeni kodu saklayın.
Yeni şifrenizle giriş ekranından oturum açabilirsiniz.

SQLite kayıtları
----------------

Veritabanı uygulama ilk açıldığında otomatik hazırlanır.
Dosya konumu %LOCALAPPDATA%\MediStock\medistock.db şeklindedir.
İlaç ve çalışan kayıtlarıyla güncel stok miktarları bu dosyada saklanır.
Hesabın şifresi ve kurtarma kodu bu dosyada güvenli özetler olarak tutulur.
Ana Panel, 10 adet ve altındaki ilaçları düşük stok olarak gösterir.

Stok giriş ve çıkış demosu
-------------------------

1. İlaç Yönetimi'nde "Demo İlacı" adında 20 adetlik yeni bir kayıt oluşturun.
2. Tabloda oluşturduğunuz satırı seçip "Stok Girişi" ile 5 adet ekleyin.
   Tablodaki miktar 25 olur.
3. "Stok Çıkışı" ile 7 adet çıkarın. Tablodaki miktar 18 olur.
4. 19 adet çıkış yapmayı deneyin. Uyarı gösterilir ve stok 18 adet kalır.
5. Uygulamayı kapatıp yeniden açın. İlaç Yönetimi'nde miktarın hâlâ 18 olduğunu
   kontrol edin.

Nesne yönelimli programlama örnekleri
------------------------------------

- Part 2–3 — Dört ekran ile Ilac ve Kullanici gibi sınıflar bulunur. Ilac sınıfı
  miktarı özel bir alanda saklar, bir özellik üzerinden denetler ve kurucu
  metotlarla nesne oluşturmayı gösterir.
- Part 4–5 — MediStock.Siniflar ayrı bir Class Library projesidir.
  StokGirisIslemi ve StokCikisIslemi, soyut StokIslemi sınıfından türetilir.
  İki sınıf da abstract YeniMiktariHesapla ve virtual AciklamaOlustur
  metotlarını override eder.
- Part 6–7 — Form3, iki işlemi IStokIslemi üzerinden çalıştırır. Aynı metot
  çağrısı seçilen işleme göre stoğu artırır veya azaltır. Uygulama sonucu
  SQLite'a yazar ve güncel miktarı tabloda gösterir.

## Sınıf diyagramı

[Mermaid diyagramı](docs/Sinif-Diyagrami.md) · [PNG sürümü](docs/MediStock-Sinif-Diyagrami.png)
