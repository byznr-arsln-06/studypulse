---
trigger: always_on
description: Clean Architecture katman sınırları, Generic Repository deseni, Dependency Injection ve UI ayrımı kuralları.
---

# Kural 2: Mimari, Katman Sınırları ve DI

1. **Clean Architecture Bağımlılık Yönü:**
   * `Domain` katmanı hiçbir dış pakete veya üst katmana bağımlı olamaz.
   * `Application` katmanı yalnızca `Domain` katmanına ve kendi soyutlamalarına (`IAppDbContext`, `IGenericRepository<T>`) bağımlıdır.
   * `Infrastructure` somut veri erişimi, kimlik altyapısı, migration ve dış servisleri barındırır.
   * `Api` katmanı yalnızca HTTP yönlendirmesi, kimlik doğrulama ve Swagger/OpenAPI belgelerinden sorumludur.
2. **İş Mantığı İzolasyonu (Kırmızı Çizgi):**
   * Controller veya Next.js UI bileşenleri içine iş mantığı (hesaplama, kural kontrolü) ya da doğrudan veritabanı sorgusu yazılması yasaktır.
   * Web ve mobil arayüz yalnızca RESTful API üzerinden iletişim kurar; veritabanına doğrudan bağlanamaz.
3. **Dependency Injection ve Repository Deseni:**
   * Servisler ve repository'ler `new` anahtar kelimesiyle oluşturulmaz; constructor injection ve arayüzler (`IPascalCase`, `IGenericRepository<T>`) üzerinden alınır.
   * `HttpClient` doğrudan `new HttpClient()` ile açılmaz; gerekirse `IHttpClientFactory` kullanılır.
