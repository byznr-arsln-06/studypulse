# StudyPulse — Proje Ajan ve Mimari Rehberi (`AGENTS.md`)

Bu dosya, **StudyPulse** (YKS & KPSS Akıllı Çalışma ve Takip Platformu) projesinin teknik yapısını, çalıştırma komutlarını ve Antigravity çoklu ajan düzenini özetler.

## 1. Proje Mimarisi
Proje, katmanlı **Clean Architecture** yaklaşımıyla geliştirilmiştir ve web arayüzü yalnızca RESTful API üzerinden iletişim kurar:

* `src/StudyPulse.Domain`: Domain entity sınıfları, ortak `BaseEntity` ve enum tanımları (`UserRole`, `ExamType`, `ScoreBranch` vb.). Dış katmanlara bağımlılığı yoktur.
* `src/StudyPulse.Application`: İş mantığı servisleri, `record` DTO'lar (Data Annotations doğrulamalarıyla), arayüzler (`IAppDbContext`, `IGenericRepository<T>`), exception sınıfları ve yardımcı hesaplayıcılar.
* `src/StudyPulse.Infrastructure`: EF Core `AppDbContext`, `EfGenericRepository<T>`, entity konfigürasyonları, Code-First migration dosyaları, `StudyPulseSeeder` (Admin, demo öğrenci ve örnek veriler), JWT/şifre servisleri ve yerel dosya depolama.
* `src/StudyPulse.Api`: RESTful controller'lar, SignalR Hub (`/hubs/study-rooms`), `GlobalExceptionHandler`, OpenAPI / Swagger UI (`/swagger`), JWT kimlik doğrulama ve CORS yapılandırması.
* `frontend/`: Next.js (App Router) + TypeScript + Bootstrap 5 tabanlı masaüstü ve mobil uyumlu kullanıcı arayüzü.
* `tests/`: `StudyPulse.UnitTests` (xUnit birim testleri) ve `StudyPulse.IntegrationTests` (WebApplicationFactory uçtan uca API testleri).

## 2. Derleme, Test ve Çalıştırma Komutları

### Backend (.NET 11)
```bash
dotnet restore StudyPulse.slnx
dotnet build StudyPulse.slnx
dotnet test StudyPulse.slnx
dotnet run --project src/StudyPulse.Api
```

### Frontend (Next.js)
```bash
cd frontend
npm install
npm run typecheck
npm run build
npm run dev
```

## 3. Çoklu Ajan Orkestrasyonu (`.agents/`)
Projede görevler tek bir genel sohbet yerine rol bazlı ajanlar, modüler yetenekler (`SKILL.md`) ve proje kuralları (`.agents/rules/`) ile yönetilir:

1. **`yonetici` (`.agents/agents/yonetici.md`)**: Kullanıcı talebini analiz eder, görevleri parçalar ve uygun uzman ajanlara sırayla yönlendirir.
2. **`mimar` (`.agents/agents/mimar.md`)**: Katman sınırlarını, entity/migration tasarımını, `IGenericRepository<T>` ve DI kayıtlarını planlar.
3. **`gelistirici` (`.agents/agents/gelistirici.md`)**: Onaylanan plana göre C# servis, DTO, validation ve API endpoint kodlamasını yapar.
4. **`tasarimci` (`.agents/agents/tasarimci.md`)**: Next.js ve Bootstrap 5 ile responsive masaüstü/mobil bileşenleri ve API entegrasyonunu geliştirir.
5. **`kod-inceleyici` (`.agents/agents/kod-inceleyici.md`)**: **Salt okunur (read-only)** denetim rolündedir; kod yazmaz, sadece SOLID, güvenlik, EF Core performansı ve kural uyumu açısından inceleme raporu üretir.

### Kullanılan Yetenekler (`.agents/skills/`) ve Kurallar (`.agents/rules/`)
* **Skills:** `gorev-planlama`, `katman-tasarla`, `servis-olustur`, `solid-denetimi`, `frontend-tasarim` (`SKILL.md`).
* **Rules:** `01-kodlama-standartlari.md`, `02-mimari-ve-katmanlar.md`, `03-veritabani-ve-migration.md`, `04-guvenlik-ve-dogrulama.md`, `05-hata-yonetimi-ve-test.md`.
