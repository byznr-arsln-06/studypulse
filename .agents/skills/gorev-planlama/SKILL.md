---
name: gorev-planlama
description: Karmaşık veya çok katmanlı StudyPulse geliştirme taleplerini analiz edip parçalara ayıran ve mimar, gelistirici, tasarimci ile kod-inceleyici ajanlarına sırayla yönlendiren görev planlama yeteneğidir.
---

# Görev Planlama ve Delegasyon Yeteneği (`gorev-planlama`)

Bu yetenek, **`yonetici`** ajanının kullanıcıdan gelen talepleri proje kurallarına sadık kalarak uzman ajanlara bölmesini sağlar.

## 1. Amaç ve Kısıt
* Talepleri atomik, takip edilebilir ve çakışmayan alt görevlere ayırmak.
* Mevcut Clean Architecture yapısını bozmamak ve kullanıcı onayı olmadan gereksiz paket eklememek.

## 2. Yönlendirme Matrisi

| Görev Kapsamı | Hedef Ajan | Girdi / Bağlam | Beklenen Çıktı |
| :--- | :--- | :--- | :--- |
| Katman, `interface`, `record` DTO, Repository, DI, Migration | **`mimar`** | Talep + mevcut katmanlar | Dosya planı, arayüz imzaları, DI ve migration adımı |
| Next.js, TypeScript, Bootstrap 5, Responsive UI | **`tasarimci`** | DTO/API uç noktaları + ekran hedefi | Responsive bileşenler, `typecheck` ve `build` onayı |
| C# servis, repository, controller, validation, xUnit test | **`gelistirici`** | Onaylı mimari plan | Tam C# kodları, `dotnet test` sonucu |
| Bug analizi, SOLID ve güvenlik denetimi (salt okunur) | **`kod-inceleyici`** | Değişen dosyalar + `.agents/rules/` | `[KRİTİK]` / `[UYARI]` / `[ONAY]` raporu |

## 3. Yürütme Sırası
1. **Netleştirme:** Eksik veya belirsiz nokta varsa varsayım yapma, soru sor.
2. **Mimari ve Arayüz Planı:** Önce `mimar` (backend için), ardından `tasarimci` (arayüz için).
3. **Uygulama:** `gelistirici` ve `tasarimci` minimal değişiklikle tam kod üretir.
4. **Salt Okunur Denetim:** Her çıktı `kod-inceleyici` kontrolünden geçmeden teslim edilmez.
5. **Doğrulama:** `dotnet test StudyPulse.slnx` ve `npm run build` çıktısı kontrol edilir.
