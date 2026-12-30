# StudyPulse — YKS & KPSS Akıllı Çalışma ve Takip Platformu

[![Canlı Demo](https://img.shields.io/badge/Canlı%20Demo-Vercel-black)](https://studypulse-chi-five.vercel.app)
[![Canlı API / Swagger](https://img.shields.io/badge/Canlı%20API%20%2F%20Swagger-Render-46E3B7)](https://studypulse-api-ymw1.onrender.com/swagger)

* **Canlı Demo (Frontend):** [https://studypulse-chi-five.vercel.app](https://studypulse-chi-five.vercel.app)
* **Canlı API / Swagger UI:** [https://studypulse-api-ymw1.onrender.com/swagger](https://studypulse-api-ymw1.onrender.com/swagger) *(Not: Render ücretsiz plan uykudaysa ilk istekte 20–40 sn açılış süresi alabilir)*
* **Demo GIF (60 sn):** [StudyPulse 60 Saniyelik Canlı Kullanım GIF'i](assets/demo.gif)

---

## Proje Özeti

**StudyPulse**, YKS ve KPSS sınavlarına hazırlanan öğrencilerin çalışma süreçlerini düzenli ve ölçülebilir hale getiren tam kapsamlı bir web uygulamasıdır. Sistemde web arayüzü yalnızca RESTful API üzerinden iletişim kurar; veritabanına doğrudan erişim yoktur.

### Temel Özellikler
* **Kimlik Doğrulama ve Rol Tabanlı Yetkilendirme:** JWT + Refresh Token tabanlı kayıt ol, giriş yap, çıkış yap akışları; `Student`, `Coach`, `Parent` ve `Admin` rolleri.
* **Müfredat & Konu İlerleme Takibi:** Hazır YKS/KPSS ders-konu şablonları, özel ders/konu ekleme, güven puanı ve konu özeti.
* **Haftalık Planlayıcı & Kesintisiz Odak Sayacı:** Pomodoro, özel sayaç ve kronometre modları; tamamlanmayan planları sonraki güne aktarma.
* **Soru, Deneme Net Analizi & Hata Defteri:** 4 yanlış 1 doğru kuralıyla otomatik net hesabı, grafiksel gelişim raporları, CSV dışa aktarım ve görselli hata defteri.
* **Aralıklı Tekrar (SM-2) Bilgi Kartları & Notlar:** Tekrar zamanı gelen kartlar için SM-2 algoritması ve Markdown çalışma notları.
* **Koçluk, Veli Portalı & Canlı Çalışma Odaları:** Davet koduyla öğrenci eşleştirme, görev atama, SignalR destekli ortak Pomodoro çalışma odaları ve Admin sistem yönetimi.

---

## Mimari ve Veritabanı Tasarımı

Proje **Clean Architecture** prensiplerine göre 4 katmanda yapılandırılmıştır:

* **`src/StudyPulse.Domain`**: Domain entity sınıfları (`BaseEntity` tabanlı), enum tanımları (`UserRole`, `ExamType`, `ScoreBranch` vb.).
* **`src/StudyPulse.Application`**: İş mantığı servisleri, Data Annotations doğrulamalı `record` DTO modelleri, `IAppDbContext`, `IGenericRepository<T>` ve özel exception sınıfları.
* **`src/StudyPulse.Infrastructure`**: `AppDbContext` / `PostgresAppDbContext`, `EfGenericRepository<T>`, Fluent API entity konfigürasyonları (`IEntityTypeConfiguration<T>`), Code-First migration dosyaları, `StudyPulseSeeder`, JWT/şifre servisleri ve dosya depolama.
* **`src/StudyPulse.Api`**: RESTful controller'lar, SignalR Hub (`/hubs/study-rooms`), `GlobalExceptionHandler` (`ProblemDetails`), OpenAPI & Swagger UI (`/swagger`), JWT ve CORS yapılandırması.
* **`frontend/`**: Next.js (App Router) + TypeScript + Bootstrap 5 ile geliştirilmiş masaüstü ve mobil uyumlu arayüz.
* **`tests/`**: `StudyPulse.UnitTests` (17 xUnit birim testi) ve `StudyPulse.IntegrationTests` (7 `WebApplicationFactory` uçtan uca API testi).

Detaylı katman akışı ve **ER Diyagramı** için: [docs/architecture-er.md](docs/architecture-er.md)  
Örnek **Postman API Koleksiyonu** için: [docs/api-collection.json](docs/api-collection.json)

---

## Kullanılan Teknolojiler ve AI Araçları

* **Backend:** C# / .NET 11, ASP.NET Core Web API, Entity Framework Core 11 (SQL Server & PostgreSQL / Npgsql), JWT Bearer, SignalR, Swashbuckle Swagger UI, xUnit
* **Frontend:** Next.js 15 (App Router), React 19, TypeScript, Bootstrap 5, Chart.js, SignalR Client
* **Veritabanı & Yayın:** PostgreSQL (Neon), Docker / Render (API), Vercel (Frontend)
* **Yapay Zeka & Ajan Orkestrasyonu:** Antigravity IDE (`AGENTS.md`, `.agents/agents/`, `.agents/skills/`, `.agents/rules/`, `PROMPTS.md`)

---

## Yerel Kurulum ve Çalıştırma Adımları

### 1. Yapılandırma Dosyalarını Oluşturun
* `src/StudyPulse.Api/appsettings.example.json` dosyasını referans alarak `src/StudyPulse.Api/appsettings.Development.json` dosyasını oluşturun veya `dotnet user-secrets` üzerinden `ConnectionStrings:DefaultConnection` ve en az 32 karakterlik `Jwt:SigningKey` değerlerini tanımlayın.
* Frontend için `frontend/.env.local.example` dosyasını `frontend/.env.local` olarak kopyalayın:
  ```bash
  NEXT_PUBLIC_API_URL=http://localhost:5050
  ```

### 2. Backend API'yi Başlatın
```bash
dotnet restore StudyPulse.slnx
dotnet test StudyPulse.slnx
dotnet run --project src/StudyPulse.Api --launch-profile http
```
API ayağa kalktığında otomatik olarak Code-First migration uygulanır ve `SeedAdmin` / `SeedDemo` yapılandırması tanımlıysa başlangıç verileri yüklenir.  
Swagger UI: `http://localhost:5050/swagger`

### 3. Frontend'i Başlatın
```bash
cd frontend
npm install
npm run typecheck
npm run build
npm run dev
```
Tarayıcıdan `http://localhost:3000` adresini açın.

### Demo Test Hesapları (Seed Data)
Uygulama ilk çalıştırmada (ilgili ortam değişkenleri tanımlandığında) test için aşağıdaki demo hesapları ve örnek çalışma kayıtlarını oluşturur:
* **Demo Öğrenci (`Student`):** `ogrenci@studypulse.app` / `Ogrenci123!`
* **Demo Yönetici (`Admin`):** `admin@studypulse.app` / `Admin123!`

---

## Demo GIF (60 sn) ve Ekran Görüntüleri

![StudyPulse 60 Saniyelik Canlı Demo GIF](assets/demo.gif)

| Masaüstü (Ana Sayfa) | Masaüstü (Öğrenci Paneli) |
| :---: | :---: |
| ![Masaüstü Ana Sayfa](assets/desktop-home.png) | ![Masaüstü Öğrenci Paneli](assets/desktop-dashboard.png) |

| Masaüstü (Yönetim Paneli) | Swagger / OpenAPI Dokümantasyonu |
| :---: | :---: |
| ![Masaüstü Yönetim Paneli](assets/desktop-admin.png) | ![Swagger UI](assets/swagger-api.png) |

| Mobil (Ana Sayfa • 390x844) | Mobil (Öğrenci Paneli • 390x844) |
| :---: | :---: |
| ![Mobil Ana Sayfa](assets/mobile-home.png) | ![Mobil Öğrenci Paneli](assets/mobile-dashboard.png) |

---

## Yapay Zeka Kullanım Beyanı

Bu proje, geliştirme sürecinde **Antigravity IDE** üzerinde tanımlanan çoklu ajan mimarisi (`yonetici`, `mimar`, `gelistirici`, `tasarimci`, salt okunur `kod-inceleyici`), modüler skill ve kural dosyaları eşliğinde adım adım geliştirilmiştir. Yapay zeka; katman şablonları, DTO doğrulamaları, test senaryoları ve Bootstrap arayüz taslaklarının üretilmesinde yardımcı araç olarak kullanılmış; tüm mimari kararlar, güvenlik/validation düzeltmeleri, veritabanı uyumluluk ayarları ve son test doğrulamaları tarafımdan kontrol edilip düzenlenmiştir. Sürece ait birebir promptlar ve manuel müdahaleler [PROMPTS.md](PROMPTS.md) dosyasında belgelenmiştir.

---

## Lisans

Bu proje [MIT Lisansı](LICENSE) ile lisanslanmıştır.
