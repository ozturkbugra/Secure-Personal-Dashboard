# BugraLife — Secure Personal Dashboard

> Bu dosya projenin **ana giriş noktası ve yönlendirme haritasıdır**. Token tasarrufu için
> detaylı dokümantasyon `docs/` altına bölünmüştür. Bir göreve başlamadan önce **yalnızca ilgili
> alt dosyayı oku**; her değişiklikten sonra ilgili dokümanı güncel tut.

## 1. Hızlı Özet & Çalıştırma
Tek kullanıcılık (kişisel) **ASP.NET Core 8.0 MVC** uygulaması (`BugraLife.sln` / `BugraLife/BugraLife.csproj`, `net8.0`, `tr-TR`, Bootstrap 5.3 + jQuery + AJAX/JSON).

```bash
dotnet run --project BugraLife
dotnet ef migrations add <ad> --project BugraLife
dotnet ef database update --project BugraLife
```
*(Eski `EnsureCreated` DB'lerde `Migrate()` öncesi bir kez `Scripts/DB_MigrationHistory_Fix.sql` çalıştırılmalıdır.)*

## 2. Alt Doküman Yönlendirmesi (Hangi iş için nereyi oku?)

| Görev / Alan | Okunacak Dosya | İçerik Özeti |
|---|---|---|
| **Mimari, Kurulum, Modüller** | [docs/mimari.md](docs/mimari.md) | Genel bakış, NuGet bağımlılıkları, konfigürasyon (Cookie, DataProtection, DB), MVC iskeleti, `Program.cs` seed mantığı, Modül → Controller haritası |
| **DB, İş Kuralları, Güvenlik, API/Export** | [docs/backend.md](docs/backend.md) | Tüm DB tabloları, bakiye/kredi kartı/virman/taksit/cari/portföy algoritmaları, `is_bankmovement`, `tr-TR` parse, dashboard sorgu performansı, güvenlik (`LoginAttemptTracker`, 2FA, path traversal, antiforgery), `ReportController` & `ReportExport.cs`, CRUD/sıralama desenleri |
| **Tema, Renk & Stil Kuralları** | [docs/design.md](docs/design.md) | Dark/Light mode **KESİN** renk kuralları, yasak Bootstrap sınıfları, zorunlu CSS değişkenleri, Fitness (`.fit-*`) ve dashboard/rapor görsel vurguları |
| **Dashboard, Razor View & JS/AJAX** | [docs/frontend.md](docs/frontend.md) | `Home/Index` kartları ve modalları, `CreditCardPayment` / `MoneyTransfer` / `Movement` / `Shopping` (`_CartRow` ↔ `buildRow` senkronu) / `Fitness` (`localStorage`, SortableJS) / `Report` (collapse, export form butonları) ön yüz kuralları, `LayoutScript.cshtml` |

## 3. Her Zaman Geçerli Kırmızı Çizgiler
1. **Kültür & Parse:** Her yerde `tr-TR` (`1.000,50`). Tutarlar formdan string alınıp `decimal.Parse(x, CultureInfo("tr-TR"))` ile çevrilir; navigation property doğrulamaları için `ModelState.Remove(...)` kullanılır.
2. **İç Sistem Hareketleri:** Otomatik üretilen virman, kredi kartı ödemesi ve bakiye düzeltme fişlerinde `is_bankmovement = true` set edilir; normal listelerde `Where(is_bankmovement == false)` ve `Where(is_bank == false)` ile gizlenir.
3. **Dark / Light Mode Kuralı:** `text-light`, `text-dark`, `bg-dark`, `bg-light`, `text-muted` ve hardcoded hex renkler **KULLANMA**; her zaman `var(--text-color)`, `.text-theme`, `var(--border-color)`, `var(--card-bg)` vb. tema-duyarlı sınıfları kullan (detay: [docs/design.md](docs/design.md)).
4. **Dosya Güvenliği:** Yeni dosya/indirme aksiyonlarında mutlaka `IsInsideRoot()` ve `IsSafeLeafName()` kullan.
5. **Senkron Kuralı:** Alışveriş sepetinde `_CartRow` partial ile JS `buildRow` birebir aynı yapıda tutulmalıdır.
6. **Dokümantasyon Senkronu:** Önemli yapısal, davranışsal veya tasarımsal bir değişiklik yapıldığında ilgili `docs/*.md` dosyasını (`mimari.md`, `backend.md`, `design.md`, `frontend.md`) **her seferinde** güncelle.
