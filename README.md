# Veteriner Kliniği Randevu ve Hasta Takip Sistemi

* **Öğrenci Numarası:** G231210555
* **Adı Soyadı:** Rügeyya Bayramova
* **Ders Grubu:** 2.A
* **GitHub Bağlantısı:** (https://github.com/Rugeyya/VetClinic)

# Proje Hakkında
ASP.NET Core MVC (.NET 10 LTS) ile geliştirilen Veteriner Kliniği Randevu ve Hasta Takip Sistemi; klinik hizmetlerini, hekim uzmanlık ve müsaitlik saatlerini, evcil hayvan aşı/muayene kayıtlarını, randevu onay sürecini, LINQ filtrelemeli REST API uçlarını ve yapay zekâ asistanlarıyla entegre çalışan MCP sunucusunu kapsar.

# Katmanlar ve Mimari
- **Domain ve Veri Katmanı (`Models/`, `Data/`):** `Klinik`, `Hizmet`, `Veteriner`, `VeterinerHizmet`, `EvcilHayvan`, `AsiKaydi`, `Randevu`, `RandevuDurumu`, `ApplicationUser`, `AppDbContext` ve `DbInitializer`.
- **Ortak Servis Katmanı (`Services/`):** `IKlinikHizmetService`, `IHayvanAsiService`, `IRandevuService` ve `IslemSonucu<T>`. Randevu çakışma denetimi, hizmet süresi, klinik/hekim çalışma saatleri ve sahiplik kuralları tek merkezde yönetilir.
- **MVC Katmanı (`Controllers/`, `Views/`):** `Account`, `Admin`, `Veteriner`, `Hayvan` ve `Randevu` ekranları; fotoğraf yükleme (`wwwroot/uploads/pets`) ve aşı takibi.
- **REST API (`Controllers/Api/RaporApiController.cs`, `Dtos/`):** DTO tabanlı LINQ filtreleme ve raporlama uç noktaları.
- **MCP Sunucusu (`Mcp/VeterinerMcpTools.cs`):** `/mcp` üzerinden hizmet veren okuma ve yazma MCP araçları.

## Demo / Test Hesapları
Uygulama ilk çalıştırıldığında `DbInitializer.SeedAsync` ile oluşturulan değerlendirme amaçlı seed hesaplarıdır (üretim ortamı bilgisi değildir):

| Rol | E-posta | Parola | Erişim Paneli |
| :--- | :--- | :--- | :--- |
| **Admin** | `admin@sakarya.edu.tr` | `Blabla123!` | `/Admin` |
| **Veteriner** | `vet@sakarya.edu.tr` | `Vet123!` | `/Veteriner/Randevularim` |
| **Üye** | Kayıt ekranından oluşturulur | Kullanıcı belirler | `/Hayvan`, `/Randevu` |

## Veritabanı Modeli (ER Diyagramı)
![Veritabanı ER Diyagramı](docs/ERdiagram.png)

## Ekran Görüntüleri
### Ana Sayfa
![Ana Sayfa](docs/Home.png)

### Evcil Hayvanlarım
![Evcil Hayvanlarım](docs/pets.png)

### Randevularım
![Randevularım](docs/appointments.png)

### Yönetim Paneli
![Yönetim Paneli](docs/admin.png)

### Hekim Paneli
![Hekim Paneli](docs/Veteriner.png)

## MCP Araçları ve İstemci Kullanımı
![MCP Inspector Ekran Görüntüsü](docs/mcp_inspector.png)