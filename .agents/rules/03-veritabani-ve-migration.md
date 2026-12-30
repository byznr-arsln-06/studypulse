---
trigger: always_on
description: EF Core Code-First Migrations, Seed Data, AsNoTracking performansı ve veritabanı tutarlılığı kuralları.
---

# Kural 3: Veritabanı, Migration ve EF Core Performansı

1. **Code-First Migrations:**
   * Veritabanı şeması yalnızca EF Core Code-First Migrations ile yönetilir ve migration dosyaları depoda tutulur.
   * Entity yapılandırmaları `IEntityTypeConfiguration<T>` sınıfları üzerinden (`EntityConfigurations.cs`) tanımlanır; bulut ve yerel sağlayıcılarla uyumlu olmasına dikkat edilir.
2. **Seed Data Zorunluluğu:**
   * Uygulama ilk çalıştırıldığında test edilebilmesi için sistem şablonlarını, en az **1 Admin** hesabını, **1 demo User (Öğrenci)** hesabını ve örnek demo çalışma verilerini idempotent şekilde yüklemelidir.
3. **EF Core Performans ve Kaynak Yönetimi:**
   * Sadece okuma (read-only) yapılan tüm sorgularda `.AsNoTracking()` kullanılmalıdır.
   * Döngü içinde veritabanı sorgusu çalıştırılmamalıdır (N+1 problemi yasak).
   * `IDisposable` / `IAsyncDisposable` nesneler (örn. `FileStream`, `IServiceScope`) `using` veya `await using` ile yönetilmelidir.
   * Ham SQL birleştirme yerine parametreli EF Core LINQ sorguları kullanılmalıdır.
