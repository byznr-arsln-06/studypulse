---
name: katman-tasarla
description: Clean Architecture katman sınırlarını, Generic Repository arayüzlerini, record DTO sözleşmelerini, EF Core entity konfigürasyonlarını ve DI kayıtlarını tasarlama yeteneğidir.
---

# Katmanlı Mimari ve Veri Modeli Tasarım Yeteneği (`katman-tasarla`)

Bu yetenek, **`mimar`** ajanının StudyPulse Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`) yapısına uygun katman, DTO, Repository ve veritabanı değişikliklerini planlamasını sağlar.

## 1. Katman Sınırları
* **`StudyPulse.Domain`:** Entity'ler (`BaseEntity` miraslı) ve enum'lar yer alır; hiçbir altyapı veya framework paketine bağımlı olamaz.
* **`StudyPulse.Application`:** İş kuralları, `record` DTO modelleri, Data Annotations doğrulamaları, servis arayüzleri (`IPascalCase`) ve `IGenericRepository<T>` sözleşmeleri burada tanımlanır.
* **`StudyPulse.Infrastructure`:** `AppDbContext`, `EfGenericRepository<T>`, `IEntityTypeConfiguration<T>`, Code-First migration dosyaları ve `StudyPulseSeeder` burada bulunur.
* **`StudyPulse.Api`:** Controller'lar yalnızca ilgili Application servisini çağırır; doğrudan `DbContext` veya iş mantığı içermez.

## 2. Tasarım Adımları
1. **Entity & İlişki Planı:** Gerekli alanları, indeksleri ve `OnDelete` davranışlarını belirle.
2. **DTO Sözleşmeleri:** Giriş/çıkış verilerini entity'den bağımsız `record` DTO olarak tanımla; giriş DTO'larına Data Annotations ekle.
3. **Repository & Servis Arayüzleri:** Ortak CRUD/sorgu ihtiyaçları için `IGenericRepository<T>`, modül iş mantığı için özel `IServisAdi` arayüzü tasarla (`Async` + `CancellationToken`).
4. **DI & Migration Planı:** `ApplicationServiceCollectionExtensions` ve `InfrastructureServiceCollectionExtensions` kayıtlarını ve `dotnet ef migrations add` adımını belirt.
