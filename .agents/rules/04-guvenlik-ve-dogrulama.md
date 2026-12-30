---
trigger: always_on
description: Kimlik doğrulama, rol tabanlı yetkilendirme, DTO kullanımı, giriş doğrulamaları ve gizli bilgi güvenliği kuralları.
---

# Kural 4: Güvenlik, DTO ve Veri Doğrulama

1. **Entity Sızıntısı Yasağı:**
   * Domain entity sınıfları asla doğrudan API yanıtı olarak döndürülmez veya istek gövdesi olarak alınmaz. Tüm aktarım `record` DTO modelleriyle yapılır.
2. **Giriş Doğrulaması (Validation):**
   * İstek DTO'larında Data Annotations (`[Required]`, `[EmailAddress]`, `[StringLength]`, `[Range]`) ve servis katmanında iş kuralı kontrolleri birlikte uygulanır.
3. **Gizli Bilgi ve Yapılandırma Güvenliği (Kırmızı Çizgi):**
   * Gerçek connection string, JWT signing key, API anahtarı veya şifreler kaynak koda ya da GitHub'a gömülemez.
   * Örnek şablonlar `appsettings.example.json` ve `frontend/.env.local.example` üzerinden paylaşılır; gerçek değerler User Secrets veya ortam değişkenlerinden okunur.
4. **Kimlik Doğrulama, RBAC ve CORS:**
   * Kayıt, giriş, yenileme ve çıkış akışları JWT + Refresh Token ile güvenli çalışır; genel kayıt (`POST /api/auth/register`) üzerinden `Admin` rolü alınamaz.
   * Yönetim uç noktaları `[Authorize(Roles = nameof(UserRole.Admin))]` ile korunur; CORS yalnızca izin verilen yerel ve canlı frontend URL'lerine açılır.
