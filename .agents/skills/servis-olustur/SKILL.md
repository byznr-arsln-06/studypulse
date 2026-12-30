---
name: servis-olustur
description: StudyPulse Application ve Api katmanlarında iş mantığı servislerini, interface sözleşmelerini, Data Annotations doğrulamalı record DTO modellerini ve DI kayıtlarını kurallara uygun oluşturma yeteneğidir.
---

# C# Servis Oluşturma Yeteneği (`servis-olustur`)

Bu yetenek, **`gelistirici`** ajanının yeni veya güncellenen iş mantığı servislerini temiz, asenkron, güvenli ve test edilebilir şekilde oluşturmasını sağlar.

## 1. Servis Tasarım Standartları
* **Arayüz ve DI:** Her servis `IPascalCase` arayüzüyle tanımlanır ve constructor injection ile `IAppDbContext` / `IGenericRepository<T>`, `IDateTimeProvider`, `ILogger<T>` bağımlılıklarını alır.
* **Modern C#:** `file-scoped namespace`, nullable tipler (`?`), `record` DTO'lar ve metot başında **Early Return (Guard Clauses)** kullanılır.
* **Asenkron & CancellationToken:** Tüm I/O metotları `Async` ile biter ve `CancellationToken cancellationToken = default` parametresini EF Core çağrılarına iletir.
* **EF Core Performansı:** Okuma sorgularında `.AsNoTracking()` zorunludur; döngü içinde sorgu (N+1) yazılmaz.
* **Loglama ve Hata:** Anlamlı özel exception'lar (`ValidationAppException`, `NotFoundException`, `ForbiddenException`) fırlatılır; Structured Logging kullanılır, şifre/token asla loglanmaz.

## 2. Uygulama Adımları
1. `Modules/<Modul>/DTOs/` altında `record` DTO'ları ve Data Annotations kurallarını tanımla.
2. `Modules/<Modul>/Interfaces/` altında asenkron servis arayüzünü yaz.
3. `Modules/<Modul>/Services/` altında iş mantığını guard clause'larla uygula.
4. `ApplicationServiceCollectionExtensions.cs` içine `AddScoped` kaydını ekle.
5. En az 1 birim test ile yeni iş mantığını doğrula.
