# BugraLife — Mimari, Kurulum ve Modül Haritası

## 1. Genel Bakış
Tek kullanıcılık (kişisel) bir **ASP.NET Core 8.0 MVC** uygulaması. Kişisel finans (gelir/gider/hesap/kredi kartı/portföy/cari), planlama (yapılacaklar, alışkanlıklar, günlük), araçlar (dosya merkezi, dosya transfer, harita, şifre kasası) ve raporlamayı tek panelde toplar. Arayüz **Türkçe**, kültür `tr-TR` olarak sabitlenmiştir (para: `1.000,50`).

- **Solution:** `BugraLife.sln` (kök dizinde)
- **Proje:** `BugraLife/BugraLife.csproj`
- **Framework:** net8.0, `Nullable` + `ImplicitUsings` açık
- **UI:** Bootstrap 5.3 + Bootstrap Icons + Poppins font, jQuery. Server-render Razor + sayfa yenilemeden çalışan **AJAX + JSON** işlemleri (Create/Edit/Delete çoğunlukla `Json(...)` döner).

### Çalıştırma & Migration
```bash
dotnet run --project BugraLife
```
Migration:
```bash
dotnet ef migrations add <ad> --project BugraLife
dotnet ef database update --project BugraLife
```
> [!WARNING]
> `Program.cs` artık `context.Database.Migrate()` çağırır (eskiden `EnsureCreated`). Bekleyen migration'ları uygular / DB yoksa migration'lardan oluşturur. `EnsureCreated` ile kurulmuş **ESKİ** bir DB'de (history boş) çalıştırmadan önce bir kez `Scripts/DB_MigrationHistory_Fix.sql` ile `__EFMigrationsHistory` doldurulmalı; yoksa `Migrate()` var olan tabloları yeniden kurmaya çalışıp patlar. Yeni bir PC'ye kurulumda da önce bu script çalıştırılmalıdır.

## 2. Bağımlılıklar (NuGet)
- `Microsoft.EntityFrameworkCore` + `.SqlServer` + `.Tools` (8.0.22) — ORM, SQL Server
- `GoogleAuthenticator` (3.2.0) — TOTP tabanlı 2FA (Google Authenticator)
- `Microsoft.VisualStudio.Web.CodeGeneration.Design` — scaffolding
- `ClosedXML` — Excel (.xlsx) export (Alışveriş sepeti & Raporlar)
- `QuestPDF` — PDF export (Alışveriş sepeti & Raporlar). ⚠️ `Program.cs`'te `QuestPDF.Settings.License = LicenseType.Community` ayarlı (ücretsiz).

## 3. Konfigürasyon
- **DB bağlantısı:** `appsettings.json` → `ConnectionStrings:DefaultConnection` (SQL Server, `Database=BugraLifeDB`). ⚠️ Bağlantı dizesinde düz parola var; production'da secret'a taşınmalı.
- **Kimlik doğrulama:** Cookie auth. Cookie adı `BugraLife_Auth`, ömür **365 gün**, sliding expiration, `HttpOnly`, `SameSite=Lax`, `LoginPath=/Login/Index`.
- **DataProtection:** Anahtarlar dosya sisteminde `BugraLife/Keys/` altında saklanır, app adı `BugraLifeApp` (cookie'lerin restart sonrası geçerli kalması için). ⚠️ `Keys/` altındaki DataProtection anahtarları ve `appsettings.json`'daki düz DB parolası repoda bulunmaktadır.
- **Lokalizasyon:** Tek kültür `tr-TR` (hem tarih hem para formatı için kritik).

## 4. Mimari & İskelet
Klasik MVC katmanları:
- `Models/` — EF entity'leri + rapor/dashboard için **ViewModel**'ler (aynı klasörde).
- `DBContext/BugraLifeDBContext.cs` — tüm `DbSet`'ler burada.
- `Controllers/` — 27 controller, her modül için bir tane. Hepsi `[Authorize]` (istisna: `TransferController` public dosya paylaşımı için kısmen `[AllowAnonymous]`).
- `Views/<Controller>/Index.cshtml` — modül ekranları. Ortak `_Layout.cshtml` sol menü içerir.
- `Migrations/` — EF Core migration geçmişi.
- `wwwroot/` — statik dosyalar; `wwwroot/transfer/` public transfer klasörü (kullanıcı yüklemeleri), `wwwroot/fitness/` hareket fotoğrafları.

### `Program.cs` Seed Mantığı (İlk Açılışta)
`EnsureCreated` / ilk kurulum sonrası şu **varsayılan kayıtlar** oluşturulur (yoksa):
- Admin kullanıcı: `bugra` / parola `123456` (SHA256+Base64), 2FA kapalı.
- `is_bank == true` işaretli birer sistem kaydı: `IncomeType`, `ExpenseType`, `PaymentType`, `Person` — adı hep `"BANKA HAREKETİ"`. Bu kayıtlar **transfer/virman/kredi kartı ödemesi** gibi otomatik oluşturulan iç hareketlerin sahibidir ve normal listelerde `is_bank == false` filtresiyle gizlenir.

> [!NOTE]
> `EnsureCreated()` + migration geçmişi birlikte bulunduğu için şema değişiminde manuel senkron gerekebilir.

## 5. Modül → Controller Haritası (Sol Menü)
- **Finansal:**
  - Gelirler → `Income`
  - Giderler → `Expense`
  - Kredi Kartı Ödeme → `CreditCardPayment`
  - Para Transferi (Virman) → `MoneyTransfer`
  - Portföy → `Asset`
  - Cari → `Movement`
  - Pratik Notlar → `PracticalNote`
- **Planlama & Yaşam:**
  - Planlı İşler → `PlannedToDo`
  - Planlanmamış → `UnPlannedToDo`
  - Alışkanlıklar → `Activity`
  - Günlük → `Daily`
  - Alışveriş Sepeti → `Shopping/Index`
- **Fitness:**
  - Antrenman → `Fitness/Index`
  - Günler & Gruplama → `Fitness/Days`
  - Hareketler → `Fitness/Exercises`
- **Araçlar & Raporlar:**
  - Raporlar → `Report`
  - Dosya Merkezi → `FileManager`
  - Transfer Merkezi → `Transfer`
  - Harita → `Location/Maps`
  - Şifrelerim → `Passwords`
- **Tanımlamalar:**
  - Hesap → `PaymentType`
  - Kişi → `Person`
  - Borçlu/Alacaklı → `Debtor`
  - Gelir Kat. → `IncomeType`
  - Gider Kat. → `ExpenseType`
  - Sabit Giderler → `FixedExpense`
  - Varlık Türleri → `Ingredients`
  - Web Siteleri → `WebSite`
  - Konumlar → `Location`
- **Ayarlar:**
  - `Settings` (profil, parola değiştir, 2FA kur/kaldır)
