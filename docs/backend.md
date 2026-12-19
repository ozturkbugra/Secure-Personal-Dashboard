# BugraLife — Veritabanı, İş Kuralları, Güvenlik ve Backend Desenleri

## 1. Veritabanı Yapısı

### Adlandırma Kuralı
Kolonlar `tabloadı_alan` snake_case (ör. `expense_amount`), PK `<tablo>_id`.
FK'ler `[ForeignKey]` attribute + `virtual` navigation ile tanımlı.

### Finansal Çekirdek Tablolar
| Entity | Tablo amacı | Önemli alanlar |
|---|---|---|
| `PaymentType` | Hesaplar (Kasa/Banka/Kredi Kartı) | `paymenttype_balance` (cache'lenen bakiye), `is_bank`, `is_creditcard`, `statement_day` (kredi kartı hesap kesim günü, nullable), `paymenttype_order` |
| `Income` | Gelir hareketi | `incometype_id`, `paymenttype_id`, `person_id`, `income_amount`, `income_date`, `is_bankmovement` |
| `Expense` | Gider hareketi | `expensetype_id`, `paymenttype_id`, `person_id`, `expense_amount`, `expense_date`, `is_bankmovement` |
| `IncomeType` | Gelir kategorisi | `incometype_order`, `is_bank` |
| `ExpenseType` | Gider kategorisi | `expensetype_order` (**string!**), `is_bank`, `is_home`, `is_commission`, `description` |
| `Person` | Gelir/gider işlemini yapan kişi | `person_order`, `is_bank` |
| `FixedExpense` | Sabit/periyodik gider tanımı | `expensetype_id`, `paymenttype_id` (ödeme hesabı, nullable FK), `payment_day` (ayın günü 1-31), `frequency_count`, `is_active` |

### Portföy & Cari
| Entity | Amaç | Notlar |
|---|---|---|
| `Ingredient` | Varlık türü (altın, dolar…) | Portföyün "birim"i |
| `Asset` | Portföy hareketi | `ingredient_id`, `person_id`, `asset_amount` (miktar), `asset_date` |
| `Debtor` | Borçlu/alacaklı cari | |
| `Movement` | Cari hareketi | `debtor_id`, `ingredient_id`, `person_id`, `movement_amount` (± işaretli) |

### Yaşam / Planlama
| Entity | Amaç |
|---|---|
| `PlannedToDo` | Tarihli yapılacaklar (`plannedtodo_done`) |
| `UnPlannedToDo` | Tarihsiz/anlık işler |
| `ActivityDefinition` | Alışkanlık tanımı (`color`, `is_active`) |
| `ActivityLog` | Alışkanlığın yapıldığı gün (`log_date`) |
| `Daily` | Günlük not + ruh hali `DailyStatus` enum (1 Kötü … 4 Süper) |
| `Location` | Kayıtlı konum (ad, adres, link) |
| `PracticalNote` | Pratik not/kod/çözüm arşivi |

### Fitness
| Entity | Amaç | Notlar |
|---|---|---|
| `FitnessExercise` | Tekil hareket | `fitnessexercise_name/description/image` (foto `wwwroot/fitness/` altında, göreli yol DB'de) |
| `FitnessDay` | Antrenman günü/split | `fitnessday_name`, `fitnessday_order`, `fitnessday_active` (pasifse antrenman ekranında gizli) |
| `FitnessGroup` | Gün içi egzersiz slotu | `fitnessday_id` FK, `fitnessgroup_order`, opsiyonel `fitnessgroup_name` + `fitnessgroup_note` |
| `FitnessGroupExercise` | Slot↔hareket bağı | `is_primary` (ana hareket) vs alternatif; `fitnessgroupexercise_order` |

### Alışveriş Sepeti
| Entity | Amaç | Notlar |
|---|---|---|
| `ShoppingList` | Alışveriş listesi/sepet | `shoppinglist_name/order/active`, `shoppinglist_date` (opsiyonel plan tarihi), `shoppinglist_created`; pill sekme **son eklenen başta** (`created` desc); tarih pill'de ve export'ta gösterilir |
| `ShoppingItem` | Listedeki ürün | `shoppinglist_id` FK, `shoppingitem_name`, `shoppingitem_amount` (`decimal(18,3)`, miktar), `shoppingitem_unit` (birim: lt/kg/adet), `shoppingitem_description`, `shoppingitem_price` (`decimal(18,2)` **nullable** — toplam fiyat), `shoppingitem_isbought`, `shoppingitem_historylogged`, `shoppingitem_order`. (`shoppingitem_quantity` legacy, artık kullanılmıyor) |
| `ShoppingPriceHistory` | Ürün+birim bazında fiyat geçmişi | `product_name`, `price` (ödenen toplam), `unit`, `unit_price` (birim fiyat), `date` — ürün **alındığında** (`price` var + `historylogged=false`) yazılır; liste temizlense de kalır. Karşılaştırma **birim fiyat** üzerinden, **aynı birimde** (1 lt 25₺ ↔ 2 lt 50₺ = eşit). Anahtar `ShoppingCalc.Key(name, unit)` |

### Araçlar / Güvenlik
| Entity | Amaç |
|---|---|
| `LoginUser` | Kullanıcı; parola SHA256+Base64, `IsTwoFactorEnabled`, `TwoFactorSecretKey` |
| `WebSite` | Şifre kasasındaki site tanımı |
| `WebSitePassword` | Site kullanıcı adı/parola (⚠️ **düz metin** saklanıyor) |
| `FileShared` | Public dosya paylaşım linki (`Token`, `FilePath`, `IsActive`) |

---

## 2. Kritik İş Kuralları & Algoritmalar

### 2.1 Hesap Bakiyesi — İki Ayrı Doğruluk Kaynağı (DİKKAT)
Bakiye iki farklı yerde tutuluyor ve tutarsızlık riski var:
1. **`PaymentType.paymenttype_balance`** — her gelir/gider ekle/düzenle/sil işleminde controller içinde elle `+=` / `-=` yapılır (cache alan).
2. **Hesaplanan bakiye** — `HomeController.Index` ve raporlarda bu alan **kullanılmaz**; bakiye anlık olarak `SUM(Income) - SUM(Expense)` (o hesap için) ile bulunur. Dashboard yalnızca `income_date/expense_date <= bugün` olan hareketleri sayar (gelecek tarihli hariç).

`PaymentType/Edit` bu ikisini **eşitler**: hedef bakiye ile gerçek (SUM) bakiye arasındaki farkı, `is_bank` sistem kayıtları adına bir "Bakiye Düzeltme Fişi" (`Income` veya `Expense`) yazarak kapatır. Yeni hesap açılışında bakiye ≠ 0 ise aynı şekilde "Hesap Açılış Bakiyesi" fişi üretilir.

### 2.2 Kredi Kartı
Kredi kartı da bir `PaymentType`'tır (`is_creditcard=true`). Kartla yapılan harcama giderdir (bakiye eksiye gider = borç).
- **CreditCardPayment** işlemi tek transaction'da: kaynak hesaptan `Expense` (para çıkışı) + kredi kartına `Income` (borç azalışı) yazar; ikisi de `is_bankmovement=true`.
- `GetBalancesAsOf` ile seçilen işlem tarihine kadarki kart borcu veya kaynak hesap bakiyesi hesaplanır. Hem `/CreditCardPayment` hem `/Home` kredi kartı modalında kullanılır.

### 2.3 Para Transferi / Virman (`MoneyTransfer`)
Tek DB transaction'da: kaynaktan `Expense`, hedefe `Income` (ana tutar, `is_bankmovement=true`), komisyon varsa kaynaktan ayrı bir `Expense` (`is_commission` gider türü, `is_bankmovement=false` — yani normal gider raporlarında görünür). Kaynak = hedef olamaz.

### 2.4 `is_bankmovement` Bayrağının Anlamı
`true` = sistemin ürettiği iç hesap-hareketi (virman, kk ödeme, açılış/düzeltme fişi). Bu kayıtlar `Income`/`Expense` liste ekranlarında `Where(is_bankmovement == false)` ile **gizlenir**, ama bakiye `SUM`'larına dahildir. Yeni finansal işlem eklerken bu bayrağı doğru set etmek şart.

### 2.5 Taksitli Gider (`Expense/Create`)
`is_installment=true` ise `InstallmentAmounts/Dates/Descriptions` listeleri döngüyle her taksit için ayrı `Expense` kaydına açılır; her biri hesabın `paymenttype_balance`'ını düşer.

### 2.6 Sabit Gider Durumu (Dashboard)
Her aktif `FixedExpense` için: bu ayın son ödeme günü `payment_day` (ay gün sayısını aşarsa ayın son gününe çekilir), o ay o `expensetype_id` ile herhangi bir `Expense` var mı → `IsPaid`. `DaysDiff = dueDate - bugün` (pozitif: kaldı, negatif: gecikti). Liste önce ödenmemişler, sonra tarihe göre sıralı.

### 2.7 Cari & Portföy Bakiyeleri
- **Cari:** `Movement` kayıtları `debtor + ingredient` bazında `SUM(movement_amount)`; ± işaret borç/alacak. **İşaret kuralı:** `movement_amount > 0` = **Alacak** (karşı taraf bize borçlu, alacağımız artar), `< 0` = **Borç** (biz borçluyuz). Tutar DB'ye işaretli yazılır (ön yüzde artı girilip JS ile işaretlenir).
- **Portföy:** `Asset` kayıtları `ingredient` bazında `SUM(asset_amount)`.

### 2.8 Para/Tarih Parse'ı & ModelState
Tutarlar formdan **string** alınıp `decimal.Parse(x, CultureInfo("tr-TR"))` ile çevrilir (`1.000,50` → `1000.50`). Yeni finansal aksiyon eklerken bu deseni koru; `ModelState.Remove(...)` ile navigation property doğrulamaları devre dışı bırakılır (aksi halde 500).

### 2.9 Performans Notları (Dashboard)
`HomeController.Index` optimize edildi:
- Sabit gider durumu artık **N+1 sorgu yerine** tek `Distinct()` sorgusuyla "bu ay ödenmiş gider türü ID'leri" bir `HashSet`'e çekilir ve bellekte kontrol edilir.
- Tarih filtreleri `.Month/.Year` ve `.Date` yerine **sargable aralık** biçimine çevrildi (`>= ayBaşı && < gelecekAyBaşı`, `< yarınBaşı`) → index kullanılabilir.
- Salt-okunur sorgulara `AsNoTracking()` eklendi.
- Yeni dashboard sorgusu eklerken bu desenlere uy; döngü içinde `await ...Async()` çağırma.

---

## 3. Güvenlik
- **Kimlik:** Tek `LoginUser`; parola **SHA256 (salt yok)** → zayıf, ama kişisel tek-kullanıcı bağlamı.
- **2FA:** `GoogleAuthenticator` TOTP. Girişte parola doğruysa 2FA açıksa `Verify2FA`'ya `TempData` ile geçilir. Ayrıca **Şifre Kasası** (`PasswordsController`) 2FA açıkken her erişimde ayrı doğrulama ister; yetki `TempData["CanAccessPasswords"]` ile taşınır (`TempData.Keep` ile korunur, başka sayfaya gidip dönünce düşer).
- ⚠️ **Şifre kasasındaki parolalar düz metin** saklanıyor (`WebSitePassword.websitepassword_password`).
- **Rate-limit / kademeli kilit:** `Services/LoginAttemptTracker.cs` (singleton, IP bazlı, bellekte).
  - Kural: 5. hatalı denemede **2 dk** kilit; sonra her **3 hatada** bir kademe artar (8→10 dk, 11→20 dk, 14→30 dk...). Başarılı girişte sayaç sıfırlanır. Hem parola (`Login/Index`) hem 2FA kod adımı (`Login/Verify2FA`) aynı sayaçla korunur. `Program.cs`'te DI'a kayıtlı.
  - ⚠️ Bellekte tutulduğu için app restart'ta sıfırlanır ve proxy arkasında `X-Forwarded-For` okunmadığı sürece gerçek IP yerine proxy IP'si görülebilir.
- **Public uçlar:** `TransferController` (dosya listeleme/indirme/paylaşım) `[AllowAnonymous]`. Yüklemeler `wwwroot/transfer/` altında; misafirler erişebilir.
- **Path traversal koruması:** `FileManagerController` ve `TransferController` dosya yollarını `IsInsideRoot()` (kökü normalize eder + ayraç ekler) ve `IsSafeLeafName()` (`..` / yol ayracı reddi) yardımcılarıyla doğrular. Daha önce zayıf `filePath.StartsWith(rootPath)` kontrolü vardı; özellikle **anonim `Transfer/Download`** `../` ile disk genelinde dosya okumaya açıktı — kapatıldı. Yeni dosya işleme aksiyonu eklerken bu iki yardımcıyı **MUTLAKA** kullan.
- **Antiforgery tutarsızlığı (açık iş):** Çoğu POST `[ValidateAntiForgeryToken]` taşır ama `FileManager`, `Activity`, `PracticalNote`, `Settings`, `Transfer` controller'larında yok. `SameSite=Lax` cross-site POST'u büyük ölçüde engellediği için risk sınırlı; yine de eklenmeli (özellikle parola değiştiren `Settings`).

---

## 4. Raporlama, Export & Modül Backend Desenleri

### `ReportController` & `Helpers/ReportExport.cs`
- **Alt raporlar:** Hesap Bakiyeleri, Hesap Hareketleri, Gelir/Gider, Gelir Türü, Gider Türü, Borç/Alacak, Portföy, Aylık Kategori Giderleri (`MonthlyCategoryExpenses`), Tahmini Aylık Ödeme (`EstimatedMonthlyPayment` — kredi kartı kesim dönemi + ortalama sabit giderler + isteğe bağlı filtrelenebilir kategori ortalamaları), Taksitli İşlemler (`Installments` - Kalan Taksitler & `InstallmentsHistory` - Geçmiş Taksitler).
- **Üçlü (Builder + View + Export) Deseni:** Her raporun veri üretimi `Build...(...)` private metoduna taşındı; view aksiyonu (`X`), Excel ve PDF export aksiyonu (`XExport(format, ...)`) **aynı builder'ı** paylaşır (`fillViewBag` bayrağı: export'ta `ViewBag` doldurulmaz). Yeni rapor eklerken bu üçlü deseni koru.
- **Export altyapısı (`Helpers/ReportExport.cs`):** Excel = ClosedXML, PDF = QuestPDF, tema rengi `#667eea`, tr-TR para/tarih; tüm hücreler controller'da string'e çevrilip gönderilir.
  - **Önemli Not:** Excel'de formül/toplam çalışabilmesi için `ReportExport.cs`, `"₺"` ile biten string değerleri ve tarihleri otomatik olarak tespit edip native `decimal` ve `DateTime` formatında hücreye işler, üzerine Excel `NumberFormat` uygular.

### Alışveriş & Fitness Backend
- **Shopping:** `ShoppingCalc` (ortak hesap: controller + VM + view; birim fiyat = fiyat ÷ miktar). `ExportExcel` / `ExportPdf` (`listId`) gerçek `.xlsx` (ClosedXML) / `.pdf` (QuestPDF) dosyası indirir.
- **Fitness:** Hareket CRUD foto yüklemeli (AJAX + `FormData`, `wwwroot/fitness/`). Günler sayfası `SaveGroupOrder` ile grup sırasını kaydeder.

### Yaygın CRUD / Liste Desenleri
- **Liste ekranları:** `Index` GET, view'e `List<Entity>` + `ViewBag` ile dropdown verileri.
- **CRUD:** `[HttpPost][ValidateAntiForgeryToken]`, `Json(new { success, message, data })` döner. Detay için `GetXDetails(id)` yardımcı metodu `tr-TR` formatlı obje döner.
- **Sıralama:** `SaveOrder(List<int> itemIds)` deseni — sürükle-bırak sonrası `_order` alanı 1'den yeniden yazılır (`PaymentType`, `IncomeType`, `ExpenseType`, `Person`'da mevcut).
- **Sistem kayıt filtresi:** Sistem (`is_bank`) kayıtları normal listelerde `Where(is_bank == false)` ile filtrelenir.

---

## 5. Bilinen Backend Kırılganlıkları
- `paymenttype_balance` (cache) ile `SUM`-tabanlı bakiye tutarsız kalabilir; `PaymentType/Edit` eşitler.
- `ExpenseType.expensetype_order` **string** (diğerlerinde `int`); sıralamada string karşılaştırmasına dikkat.
- Parola hash'i saltsız SHA256; kasa parolaları düz metin — güvenlik iyileştirmesi yapılırsa buradan başla.
