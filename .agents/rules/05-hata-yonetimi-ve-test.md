---
trigger: always_on
description: Merkezi hata yönetimi, Structured Logging, birim/entegrasyon testleri ve responsive UI doğrulama kuralları.
---

# Kural 5: Hata Yönetimi, Loglama, Test ve Arayüz Kalitesi

1. **Hata Yönetimi (Kırmızı Çizgi):**
   * Boş `catch (Exception) { }` blokları ile hata gizlemek kesinlikle yasaktır.
   * Tüm beklenmeyen veya iş kuralı hataları `AppException` türevleri fırlatılarak merkezi `GlobalExceptionHandler` (`ProblemDetails`) üzerinden yönetilir.
2. **Structured Logging:**
   * Loglarda string interpolation (`$"..."`) yerine parametreli şablonlar kullanılır (`_logger.LogInformation("İşlem tamamlandı: {Id}", id);`).
   * Şifre, refresh token, JWT veya connection string hiçbir log seviyesinde yazdırılmaz.
3. **Test ve API Dokümantasyonu:**
   * İş mantığı ve kritik akışlar için xUnit birim ve entegrasyon testleri (`tests/`) güncel tutulur; değişiklik sonrası `dotnet test StudyPulse.slnx` sıfır hatayla geçmelidir.
   * Tüm API uç noktaları OpenAPI / Swagger UI (`/swagger`) ile canlı ortamda da belgelenir.
4. **Responsive UI ve Depo Hijyeni:**
   * Frontend hem masaüstü hem mobil genişlikte taşma olmadan çalışmalı; `npm run typecheck` ve `npm run build` hatasız geçmelidir.
   * Kullanıcı onayı olmadan gereksiz paket eklenmez; geçici derleme çıktıları (`bin/`, `obj/`, `node_modules/`, `.next/`, `*.db`) repoya yüklenmez.
