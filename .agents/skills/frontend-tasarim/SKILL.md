---
name: frontend-tasarim
description: StudyPulse Next.js ve Bootstrap 5 arayüzünü masaüstü ve mobil ekranlarda taşma olmadan, erişilebilir ve yalnızca REST API üzerinden çalışacak şekilde geliştirme yeteneğidir.
---

# Frontend Geliştirme ve Responsive Tasarım Yeteneği (`frontend-tasarim`)

Bu yetenek, **`tasarimci`** ajanının Next.js (App Router), TypeScript ve Bootstrap 5 ile tutarlı, güvenli ve mobil uyumlu arayüzler geliştirmesini sağlar.

## 1. Teknoloji Standartları
* **Bootstrap 5:** Mobil öncelikli grid (`container`, `row`, `col-*`) ve responsive sınıflar (`d-none d-lg-block`, `table-responsive`) kullan; sabit `px` genişliklerle mobil taşmaya yol açma.
* **Next.js & TypeScript:** App Router bileşenlerini küçük ve odaklı tut; yalnızca etkileşim gereken bileşenlerde `'use client'` kullan; API tiplerini `src/types/api.ts` ile senkron tut.
* **Sadece API İletişimi:** Tüm veri alışverişi `src/lib/apiClient.ts` üzerinden yapılır (`NEXT_PUBLIC_API_URL` ortam değişkeniyle); frontend içine secret veya doğrudan DB bağlantısı yazılmaz.

## 2. İş Akışı
1. İlgili API uç noktasını ve DTO alanlarını doğrula.
2. Masaüstü (`>=1200px`) ve mobil (`375px`) ekranlarda taşma olmayacak Bootstrap yerleşimi kur.
3. Her asenkron çağrıda **Loading**, **Empty**, **Success** ve **Error** durumlarını (`FeedbackStates.tsx`) göster.
4. XSS riskine karşı kullanıcı metinlerini güvenli JSX ifadeleriyle render et; `innerHTML` kullanma.
5. `npm run typecheck` ve `npm run build` komutlarıyla sıfır hata doğrula.
