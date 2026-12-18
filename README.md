\# Sakarya Veteriner Kliniği



\- \*\*Öğrenci No:\*\* G221210386

\- \*\*Adı Soyadı:\*\* Doğukan Samet SEVİNDİK

\- \*\*Ders Grubu:\*\* 2-A

\- \*\*GitHub Bağlantısı:\*\* https://github.com/Dogukancs/VetKlinikApp



\---



\## 1. Proje Hakkında

\*\*VetKlinikApp\*\*, ASP.NET Core MVC (.NET 10), Entity Framework Core ve SQL Server LocalDB kullanılarak geliştirilmiş bir veteriner kliniği randevu, hasta takip ve raporlama sistemidir. Uygulama rol tabanlı yetkilendirme (\*\*Admin\*\*, \*\*Veteriner\*\*, \*\*Üye\*\*), \*\*REST API\*\* ve \*\*Model Context Protocol (MCP)\*\* sunucusu ile entegre çalışmaktadır.



\### Temel Özellikler

\- \*\*Klinik Vitrini :\*\* Hizmetler, ücretler, hekim kartları , sıkça sorulan sorular ve iletişim bilgileri.

\- \*\*Kimlik ve Rol Yönetimi:\*\* ASP.NET Core Identity ile `Admin`, `Veteriner` ve `Uye` rolleri; rol bazlı menü ve erişim denetimi.

\- \*\*Evcil Hayvan ve Aşı Takibi:\*\* Evcil hayvan CRUD işlemleri, fotoğraf yükleme, geçmiş ve yaklaşan aşı takibi.

\- \*\*Admin Paneli ve Raporlama:\*\* Klinik bilgileri, hizmet CRUD, veteriner yönetimi, KPI özeti, ciro ve hekim performans raporları.

\- \*\*REST API ve MCP Sunucusu:\*\* Dış istemciler ve yapay zekâ asistanları için DTO tabanlı REST API uçları ve Bearer token korumalı `/mcp` sunucusu.



\---



\## 2. Kullanılan Teknolojiler

\- \*\*Backend:\*\* ASP.NET Core MVC (.NET 10 LTS), C#

\- \*\*Veritabanı / ORM:\*\* SQL Server Express LocalDB, Entity Framework Core

\- \*\*Kimlik Doğrulama:\*\* ASP.NET Core Identity \& JWT Bearer Token

\- \*\*Frontend:\*\* Razor Views, Bootstrap 5

\- \*\*Entegrasyon:\*\* REST API, Model Context Protocol

\- \*\*Test Araçları:\*\* PowerShell, MCP Inspector



\---



\## 3. Veritabanı Modeli (ER Diyagramı)



```mermaid

erDiagram

&#x20;   Klinik {

&#x20;       int Id PK

&#x20;       string Ad

&#x20;       TimeSpan AcilisSaati

&#x20;       TimeSpan KapanisSaati

&#x20;   }



&#x20;   Veteriner {

&#x20;       int Id PK

&#x20;       string AdSoyad

&#x20;       string UzmanlikAlani

&#x20;       string KullaniciId FK

&#x20;   }



&#x20;   Hizmet {

&#x20;       int Id PK

&#x20;       string Ad

&#x20;       string Aciklama

&#x20;       int SureDakika

&#x20;       decimal Ucret

&#x20;   }



&#x20;   CalismaSaati {

&#x20;       int Id PK

&#x20;       int VeterinerId FK

&#x20;       int Gun

&#x20;       TimeSpan Baslangic

&#x20;       TimeSpan Bitis

&#x20;   }



&#x20;   EvcilHayvan {

&#x20;       int Id PK

&#x20;       string Ad

&#x20;       string Tur

&#x20;       string SahipKullaniciId FK

&#x20;   }



&#x20;   AsiKaydi {

&#x20;       int Id PK

&#x20;       int EvcilHayvanId FK

&#x20;       string AsiAdi

&#x20;       datetime YapildigiTarih

&#x20;       datetime SonrakiDozTarihi

&#x20;       string Notlar

&#x20;   }



&#x20;   Randevu {

&#x20;       int Id PK

&#x20;       int EvcilHayvanId FK

&#x20;       int VeterinerId FK

&#x20;       int HizmetId FK

&#x20;       datetime Tarih

&#x20;       TimeSpan BaslangicSaati

&#x20;       string Durum

&#x20;       string MuayeneNotu

&#x20;   }



&#x20;   Veteriner ||--o{ CalismaSaati : "calisma saatleri"

&#x20;   Veteriner }o--o{ Hizmet : "verilen hizmetler"

&#x20;   EvcilHayvan ||--o{ AsiKaydi : "asi gecmisi"

&#x20;   EvcilHayvan ||--o{ Randevu : "randevular"

&#x20;   Veteriner ||--o{ Randevu : "muayeneler"

&#x20;   Hizmet ||--o{ Randevu : "islem turu"

## 4.EKRAN GÖRÜNTÜLERİ


\### Ana Sayfa

!\[Ana Sayfa](screenshots/anasayfa.png)



\### Giriş Ekranı

!\[Giriş Ekranı](screenshots/giris.png)



\### Randevu Al

!\[Randevu Al](screenshots/randevu-al.png)



\### Üye Randevularım Ekranı

!\[Randevular](screenshots/randevular.png)



\### Admin Paneli ve Raporlar

!\[Admin Paneli](screenshots/admin-panel.png)



\### REST API Test Çıktıları

!(screenshots/rest-api1.png)

!(screenshots/rest-api2.png)

!(screenshots/rest-api3.png)



\### MCP Inspector Test Ekran Görüntüleri



!(screenshots/mcp1.png)

!(screenshots/mcp2.png)

!(screenshots/mcp3.png)

!(screenshots/mcp4.png)

!\[(screenshots/mcp5.png)





