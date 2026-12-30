# StudyPulse — Yapay Zeka Destekli Geliştirme Süreci ve Prompt Kayıtları (`PROMPTS.md`)

Bu doküman, StudyPulse projesinin tasarım, geliştirme, hata ayıklama ve dokümantasyon aşamalarında Antigravity IDE üzerinde kullanılan kritik promptları, slash komutlarını ve her adımda tarafımdan yapılan manuel düzenlemeleri kaydeder.

---

## Kullanılan Antigravity Slash Komutları ve Orkestrasyon
* `/plan` — Katmanlı mimari (`Clean Architecture`), veritabanı şeması ve görev dağılımını netleştirmek için kullanıldı.
* `/agent` — Görevleri `.agents/agents/` altındaki uzman ajanlara (`yonetici`, `mimar`, `gelistirici`, `tasarimci`, salt okunur `kod-inceleyici`) yönlendirmek için kullanıldı.
* `/grill-me` — Eksik veya riskli noktaları (validation, migration uyumu, canlı deploy güvenliği) tek tek sorgulayıp yakalamak için kullanıldı.
* `/teamwork` — Backend API geliştirme ile Next.js + Bootstrap 5 responsive arayüz işlerini eşgüdümlü yürütmek için kullanıldı.
* `/btw` — Geliştirme akışını bölmeden hızlı kural ve hijyen kontrolleri almak için kullanıldı.

---

## 1. Mimari Planlama ve Katman Kurulumu (`/plan`)

### Birebir Prompt
> `/plan YKS ve KPSS öğrencilerinin müfredat takibi, çalışma planı, Pomodoro sayacı ve deneme netlerini takip edebileceği StudyPulse uygulaması için Clean Architecture (Domain, Application, Infrastructure, Api) yapısında bir başlangıç planı çıkar. Repository deseni ve DI kurgusunu da belirt.`

### Üretilen Çıktının Özeti
* `Domain`, `Application`, `Infrastructure` ve `Api` katman sınırları, temel entity grupları ve `IGenericRepository<T>` + servis arayüzleri için plan oluşturuldu.
* İlk `StudyPulse.slnx` çözüm yapısı ve katman bağımlılık yönleri belirlendi.

### Tarafımdan Yapılan Manuel Müdahaleler ve Düzeltmeler
* İlk planda tek bir genel `Course` tablosu önerilmişti; YKS (TYT/AYT) ve KPSS (GY-GK/Eğitim) ayrımı net olsun diye `ExamType` ve `ScoreBranch` enum'larını ekleyip sistem şablonu + öğrenci özel dersi ayrımını (`IsSystemTemplate`) kendim uyarladım.
* Proje hedef çerçevesini kurulu SDK ile eşleşecek şekilde `.NET 11` (`net11.0`) olarak sabitledim.

---

## 2. Kimlik Doğrulama, DTO Doğrulamaları ve Hata Yönetimi (`/agent`)

### Birebir Prompt
> `/agent @mimar ve @gelistirici ajanlarıyla JWT + Refresh Token tabanlı kimlik doğrulama, rol bazlı yetkilendirme (Student, Coach, Parent, Admin), DTO giriş doğrulamaları ve merkezi GlobalExceptionHandler yapısını kur. Entity sınıflarının doğrudan API'ye dönülmemesine dikkat et.`

### Üretilen Çıktının Özeti
* `AuthController`, `AuthService`, `JwtTokenService`, `PasswordHasherService` ve `GlobalExceptionHandler` (`ProblemDetails` tabanlı) oluşturuldu.
* `record` DTO'lar Data Annotations kurallarıyla (`[Required]`, `[EmailAddress]`, `[StringLength]`, `[Range]`) tanımlandı ve Controller uç noktalarına `[Authorize(Roles = ...)]` eklendi.

### Tarafımdan Yapılan Manuel Müdahaleler ve Düzeltmeler
* İlk denemede positional `record` DTO'larda `[property: Required]` kullandığım için ASP.NET Core çalışma zamanında `ThrowIfRecordTypeHasValidationOnProperties` hatası verdi; entegrasyon testini çalıştırıp hatayı gördükten sonra tüm DTO'larda `property:` önekini kaldırıp doğrudan primary constructor parametrelerine (`[Required]`) taşıdım.
* Herkese açık `/api/auth/register` üzerinden `Admin` rolü seçilebilmesini engellemek için `AuthService.ValidateRegisterRequest` içinde `ForbiddenException` kontrolünü doğruladım ve admin/demo hesap bilgilerini kod içine gömmek yerine `IConfiguration` üzerinden (`SeedAdmin` / `SeedDemo`) okunacak şekilde düzenledim.

---

## 3. Veritabanı Uyumluluğu, Swagger ve Canlı Yayın Hazırlığı (`/grill-me`)

### Birebir Prompt
> `/grill-me StudyPulse backend ve veritabanı yapısını canlı yayına (Render + PostgreSQL + Vercel) ve yönerge şartlarına göre sorgula. Eksik kalan Swagger UI, Seed Data, CORS, Connection String güvenliği ve Code-First migration noktalarını tek tek çıkar.`

### Üretilen Çıktının Özeti
* Üretim ortamında da erişilebilir `/swagger` (Swashbuckle SwaggerUI + OpenAPI v1 JSON) yapılandırması eklendi.
* İlk çalıştırmada hem Admin hem Demo Öğrenci hesabı ve örnek çalışma verilerini yükleyen `StudyPulseSeeder` güncellendi.
* Yerel şablon için `src/StudyPulse.Api/appsettings.example.json` ve canlı PostgreSQL bağlantısı için `PostgresAppDbContext` + `InitialPostgres` migration dosyaları üretildi.

### Tarafımdan Yapılan Manuel Müdahaleler ve Düzeltmeler
* `EntityConfigurations.cs` içinde `InviteCode` unique index'i SQL Server sözdizimiyle (`[InviteCode] IS NOT NULL`) yazıldığı için PostgreSQL'de çakışacaktı; `PostgresAppDbContext` içinde filtreyi `"\"InviteCode\" IS NOT NULL"` olarak override ettim.
* Render gibi reverse proxy arkasındaki canlı ortamlarda `UseHttpsRedirection()` yönlendirme döngüsü oluşturabildiği için bunu yalnızca `Development` ortamıyla sınırladım ve `Cors:AllowedOriginsCsv` okumasını ekledim.

---

## 4. Responsive Web & Mobil Arayüz ve Odak Sayacı (`/teamwork`)

### Birebir Prompt
> `/teamwork @tasarimci ile Next.js App Router ve Bootstrap 5 kullanarak masaüstü ve mobil uyumlu dashboard, müfredat, haftalık plan, deneme/net analizi ve admin yönetim ekranlarını oluştur. Sabit alt odak sayacı tüm sayfalarda çalışsın.`

### Üretilen Çıktının Özeti
* `AppShell` (masaüstü sabit yan menü + mobilde açılır çekmece menü), `FocusTimerBar`, `ChartsPanel`, `PracticeView`, `PlannerView` ve `AdminView` bileşenleri geliştirildi.
* Tüm asenkron işlemlerde `LoadingState`, `EmptyState`, `ErrorAlert` ve `SuccessAlert` geri bildirimleri bağlandı.

### Tarafımdan Yapılan Manuel Müdahaleler ve Düzeltmeler
* Alt kısımdaki sabit `FocusTimerBar` mobil ekranlarda sayfa altındaki butonların üstünü kapatıyordu; `globals.css` içindeki `.sp-content-wrap` alt boşluğunu (`padding-bottom: 6.5rem`) ayarladım.
* `AdminView` kullanıcı tablosunu mobilde yatay taşmayı engellemek için `.table-responsive` sarmalayıcısı içine aldım ve `frontend/.env.local.example` şablonunu doğruladım.

---

## 5. Salt Okunur Kod İncelemesi, Testler ve Depo Hijyeni (`/btw`)

### Birebir Prompt
> `/btw @kod-inceleyici ile tüm projeyi SOLID, .AsNoTracking(), N+1 sorgu, hardcoded secret ve test kapsamı açısından salt okunur denetle. Eksik birim/entegrasyon testlerini ve .agents klasör düzenini tamamla.`

### Üretilen Çıktının Özeti
* `EfGenericRepository<T>`, Data Annotations ve canlı Swagger/Seed akışlarını kapsayan yeni xUnit birim (`RepositoryAndValidationTests`) ve entegrasyon (`OpenApiAndSwagger_ShouldBeAccessible`, `SeededAdminAndDemoStudent_ShouldLoginSuccessfully`, `RegisterEndpoint_ShouldReturnBadRequest_WhenDataAnnotationsFail`) testleri eklendi.
* Derste eksik kalan ajan/skill/rule dosyaları `.agents/agents/`, `.agents/skills/*/SKILL.md` ve `.agents/rules/` altında YAML başlıklarıyla tamamlandı.

### Tarafımdan Yapılan Manuel Müdahaleler ve Düzeltmeler
* Derste oluşturduğum skill dosyalarının adları `SKILLS.md` şeklinde kaldığı ve `katman-tasarla` içine yanlışlıkla frontend metni kopyalandığı için bunları `SKILL.md` formatına ve doğru içeriklere kendim düzelttim.
* Kök dizinde kalan ders dışı `MAUI_Sinav_Notu_4Sayfa.pdf` dosyasını ve boş `.antigravity` klasörünü repo hijyeni için temizledim.
