# Sakarya Veteriner Kliniği

- **Öğrenci No:** G221210386
- **Adı Soyadı:** Doğukan Samet SEVİNDİK
- **Ders Grubu:** 2-A
- **GitHub Bağlantısı:** [https://github.com/Dogukancs/VetKlinikApp](https://github.com/Dogukancs/VetKlinikApp)

---

## 1. Proje Hakkında

**VetKlinikApp**, ASP.NET Core MVC (.NET 10), Entity Framework Core ve SQL Server LocalDB kullanılarak geliştirilmiş bir veteriner kliniği randevu, hasta takip ve raporlama sistemidir. Uygulama rol tabanlı yetkilendirme (**Admin**, **Veteriner**, **Üye**), **REST API** ve **Model Context Protocol (MCP)** sunucusu ile entegre çalışmaktadır.

### Temel Özellikler
- **Klinik Vitrini:** Hizmetler, ücretler, hekim kartları, sıkça sorulan sorular ve iletişim bilgileri.
- **Kimlik ve Rol Yönetimi:** ASP.NET Core Identity ile `Admin`, `Veteriner` ve `Uye` rolleri; rol bazlı menü ve erişim denetimi.
- **Evcil Hayvan ve Aşı Takibi:** Evcil hayvan CRUD işlemleri, fotoğraf yükleme, geçmiş ve yaklaşan aşı takibi.
- **Admin Paneli ve Raporlama:** Klinik bilgileri, hizmet CRUD, veteriner yönetimi, KPI özeti, ciro ve hekim performans raporları.
- **REST API ve MCP Sunucusu:** Dış istemciler ve yapay zekâ asistanları için DTO tabanlı REST API uçları ve Bearer token korumalı `/mcp` sunucusu.

---

## 2. Kullanılan Teknolojiler

- **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#
- **Veritabanı / ORM:** SQL Server Express LocalDB, Entity Framework Core
- **Kimlik Doğrulama:** ASP.NET Core Identity & JWT Bearer Token
- **Frontend:** Razor Views, Bootstrap 5
- **Entegrasyon:** REST API, Model Context Protocol
- **Test Araçları:** PowerShell, MCP Inspector

---

## 3. Veritabanı Modeli (ER Diyagramı)

```mermaid
erDiagram
    Klinik {
        int Id PK
        string Ad
        TimeSpan AcilisSaati
        TimeSpan KapanisSaati
    }

    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string KullaniciId FK
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }

    CalismaSaati {
        int Id PK
        int VeterinerId FK
        int Gun
        TimeSpan Baslangic
        TimeSpan Bitis
    }

    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string SahipKullaniciId FK
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
        string Notlar
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime Tarih
        TimeSpan BaslangicSaati
        string Durum
        string MuayeneNotu
    }

    Veteriner ||--o{ CalismaSaati : "calisma saatleri"
    Veteriner }o--o{ Hizmet : "verilen hizmetler"
    EvcilHayvan ||--o{ AsiKaydi : "asi gecmisi"
    EvcilHayvan ||--o{ Randevu : "randevular"
    Veteriner ||--o{ Randevu : "muayeneler"
    Hizmet ||--o{ Randevu : "islem turu"
```

---

## 4. Ekran Görüntüleri

![Ana Sayfa](screenshots/anasayfa.png)
![Giriş Ekranı](screenshots/giris.png)
![Randevu Al](screenshots/randevu-al.png)
![Randevular](screenshots/randevular.png)
![Admin Paneli](screenshots/admin-panel.png)

### REST API Test Çıktıları
![REST API Test 1](screenshots/rest-api1.png)
![REST API Test 2](screenshots/rest-api2.png)
![REST API Test 3](screenshots/rest-api3.png)

### MCP Inspector Test Ekran Görüntüleri
![MCP 1](screenshots/mcp1.png)
![MCP 2](screenshots/mcp2.png)
![MCP 3](screenshots/mcp3.png)
![MCP 4](screenshots/mcp4.png)
![MCP 5](screenshots/mcp5.png)