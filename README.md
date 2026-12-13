# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** G231210555
* **Adı Soyadı:** Rügeyya Bayramova
* **Ders Grubu:** 2.A
* **GitHub Bağlantısı:** (https://github.com/Rugeyya/VetClinic)

## Proje Hakkında
ASP.NET Core MVC (.NET 10 LTS) ile geliştirilen Veteriner Kliniği Randevu ve Hasta Takip Sistemi; klinik hizmetlerini, hekim uzmanlık ve müsaitlik saatlerini, evcil hayvan aşı/muayene kayıtlarını, randevu onay sürecini, LINQ filtrelemeli REST API uçlarını ve yapay zekâ asistanlarıyla entegre çalışan MCP sunucusunu kapsar.

## Geliştirme Ortamı

- .NET 10 SDK kurulumu gereklidir.
- SDK sürümünü `dotnet --version` komutuyla kontrol edebilirsiniz.
- Proje veya çözüm dosyasının bulunduğu dizinde `dotnet restore` ile bağımlılıkları yükleyin ve `dotnet build` ile derlemeyi kontrol edin.
- Yerel veritabanı bağlantı bilgilerini ve gizli anahtarları GitHub'a yüklemeyin; geliştirme ortamında User Secrets veya ortam değişkenlerini kullanın.

## Manuel Kontrol Listesi

Randevu akışında yapılan değişikliklerden sonra aşağıdaki senaryoları test edin:

- Geçerli hasta, hekim ve müsait saat ile randevu oluşturma.
- Aynı hekime çakışan saatlerde ikinci randevu oluşturma girişimi.
- Randevu onayından sonra güncel durumun görüntülenmesi.
- Yetkisiz kullanıcının yönetim işlemlerine erişim girişimi.

Beklenmeyen sonuçlarda ilgili adımları ve hata mesajını kaydedin.
