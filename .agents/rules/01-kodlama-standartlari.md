---
trigger: always_on
description: C# ve TypeScript için isimlendirme, modern dil özellikleri, early return ve asenkron programlama standartları.
---

# Kural 1: Kodlama Standartları ve Asenkron Yapı

1. **İsimlendirme Kuralları (C#):**
   * Sınıf, metot, property ve public alanlar `PascalCase` olmalıdır.
   * Yerel değişkenler ve metot parametreleri `camelCase`, private alanlar `_camelCase`, arayüzler `IPascalCase` olmalıdır.
   * Asenkron metot adları `Async` ekiyle bitmelidir (örn. `GetSubjectsAsync`).
2. **Modern C# ve Temiz Kod:**
   * `file-scoped namespace` (`namespace StudyPulse...;`) kullanılmalıdır.
   * `Nullable Reference Types` (`?`) kurallarına uyulmalı; null kontrolleri metot başında **Early Return (Guard Clauses)** ile yapılmalıdır.
   * String birleştirmede `+` yerine string interpolation (`$"..."`) tercih edilmelidir.
   * Metotlar tek sorumluluklu ve okunabilir uzunlukta kalmalıdır; **KISS** ve **YAGNI** korunmalıdır.
3. **Asenkron Programlama (Kırmızı Çizgiler):**
   * Tüm I/O işlemlerinde (EF Core, dosya, HTTP) `async/await` ve `CancellationToken cancellationToken = default` kullanılmalıdır.
   * `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` ve event handler dışında `async void` kullanımı kesinlikle yasaktır.
4. **TypeScript / Frontend Standartları:**
   * `var` kullanılmaz (`const`/`let` tercih edilir); `any` yerine `src/types/api.ts` tipleri kullanılır.
