---
name: solid-denetimi
description: C# ve TypeScript kodlarını SOLID prensipleri, Clean Architecture sınırları, EF Core performansı ve güvenlik kuralları açısından salt okunur denetleyip iyileştirme önerileri üretme yeteneğidir.
---

# SOLID ve Kalite Denetimi Yeteneği (`solid-denetimi`)

Bu yetenek, **`kod-inceleyici`** (ve tasarım aşamasında **`mimar`**) ajanının projedeki sınıfları ve arayüzleri SOLID prensipleri ile KISS/YAGNI dengesi çerçevesinde denetlemesini sağlar.

## 1. SOLID Denetim Matrisi

| Prensip | İhlal Belirtisi | Beklenen Yaklaşım |
| :--- | :--- | :--- |
| **S — Single Responsibility** | İş mantığı, veri erişimi ve HTTP yanıtını aynı sınıfta toplayan Controller/UI kodu | HTTP yönlendirmesi Controller'da, iş mantığı Application servisinde kalır |
| **O — Open/Closed** | Yeni davranış için sürekli mevcut `if-else` / `switch` bloklarını kırmak | Strategy/interface soyutlaması veya temiz veri tablosu kullanmak |
| **L — Liskov Substitution** | Alt sınıfın `NotImplementedException` atması veya arayüz sözleşmesini bozması | Alt sınıfların temel sözleşmeye eksiksiz uyması |
| **I — Interface Segregation** | Tek bir dev arayüz içinde ilgisiz onlarca metot toplanması | Modül veya rol bazlı küçük, odaklı `IPascalCase` arayüzler |
| **D — Dependency Inversion** | Servis sınıflarını `new` ile oluşturmak, somut `AppDbContext` sınıfına sıkı bağlanmak | `IAppDbContext`, `IGenericRepository<T>` ve servis arayüzlerini DI ile almak |

## 2. Denetim İş Akışı
1. Değiştirilen dosya ve ilgili bağımlılıkları salt okunur olarak incele.
2. Yukarıdaki S-O-L-I-D matrisini ve kırmızı çizgi listesini (hardcoded secret, boş catch, `.Result`/`.Wait()`, entity sızıntısı) kontrol et.
3. KISS/YAGNI süzgecinden geçir; gereksiz soyutlama önerme.
4. Bulguları `[KRİTİK]`, `[UYARI]` ve `[ONAY]` başlıklarıyla raporla.
