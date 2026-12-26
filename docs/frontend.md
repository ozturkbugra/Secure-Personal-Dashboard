# BugraLife — Frontend, Dashboard & Modül Etkileşim Kuralları

## 1. Genel Ön Yüz Deseni
- Server-render Razor + jQuery ile sayfa yenilemeden çalışan **AJAX + JSON** işlemleri (`Create` / `Edit` / `Delete` çoğunlukla `Json(new { success, message, data })` döner; ön yüz AJAX ile tabloyu yeniler).
- Detay/düzenleme modalları için backend'deki `GetXDetails(id)` yardımcı metodundan `tr-TR` formatlı obje çekilir.
- **Sol menü aktif link (`LayoutScript.cshtml`):** Artık **en uzun/spesifik eşleşme** seçilir (eski `startsWith` birden fazla linki aktif ediyordu, ör. `/Fitness` ile `/Fitness/Days` çakışması). Yeni alt menü eklerken ayrı bir şey gerekmez.

---

## 2. Dashboard Gösterim Kuralları (`Home/Index`)
- **Genel bakiye özeti (3 kart):** Hesap kartlarının üstünde:
  1. `TotalCash` (kredi kartı hariç hesap toplamı)
  2. `TotalCreditCardDebt` (`Math.Abs`, negatif kart bakiyeleri toplamı)
  3. `NetBalance` (tüm hesapların/kartların toplamı = nakit − borç)
  *(Değerler `HomeController`'da `accountStatuses` üzerinden hesaplanır.)*
- **Hesap kartları sıralaması:** `HomeController` `paymentTypes`'ı önce kredi kartları (`OrderByDescending(is_creditcard)`), sonra `paymenttype_order` ile sıralar (kartlar üstte).
- **Kredi kartı bakiye etiketi & sekmeli modal:**
  - `Balance < 0` → `"Güncel Borç"`, `> 0` → `"Artı Bakiye"`, `== 0` → `"Borç Yok"` (sıfırda "Artı Bakiye" YAZMAZ).
  - Kesim günü `AccountStatus.StatementDay` doluysa ayrı rozetle (`"Kesim: Her ayın X'i"`) gösterilir.
  - Kredi kartına tıklandığında açılan modalda **"Hesap Kesim Tarihi"** ve **"Kredi Kartı Ödeme"** sekmeleri yer alır (kart üzerindeki **"Borç Öde"** butonu doğrudan ödeme sekmesini açar).
  - Modalın **"Kredi Kartı Ödeme"** sekmesinde seçilen işlem tarihine kadarki (`GetBalancesAsOf`) kartın borcunu veya ödeme yapılacak hesabın tüm bakiyesini tek tıkla tutar alanına dolduran hızlı seçim butonları bulunur.
- **Sabit giderler özet kartları (2 kart):** Sabit gider kartlarının hemen üstünde bu ay ödenen toplam tutar (`Ödenen Sabit Giderler`, yeşil) ve henüz ödenmemiş sabit giderlerin tahmini toplam tutarı (`Kalan / Ödenmeyen Sabit Giderler`, kırmızı) özet olarak gösterilir.
- **Sabit gider kartları:**
  - `FixedExpense.paymenttype_id` doluysa ödeme hesabı adı rozetle gösterilir.
  - Bu ay ödenmişse `Ödenen: XX,XX ₺` (yeşil), henüz ödenmemişse tahmin/öngörü için bir önceki en son ödeme `Son Ödenen: XX,XX ₺` (`.text-theme`) gösterilir.
  - **Hızlı gider kaydet modalında** isteğe bağlı **"Son ödeme tarihini de değiştir"** kutucuğu bulunur; işaretlenirse seçilen ödeme tarihinin gününe göre `FixedExpense.payment_day` güncellenir (giderle birlikte veya sadece gün güncelleme olarak).

---

## 3. Modül Bazlı Ön Yüz Davranışları

### Kredi Kartı Ödeme (`/CreditCardPayment`) & Virman (`/MoneyTransfer`)
- `/CreditCardPayment` ekranında tüm kartların ve seçili kartın hem **o tarihe kadarki güncel borcu** hem de **gelecek taksitler dahil total borcu** birlikte gösterilir; ikisi de hızlı seçimle tek tıkla tutar alanına doldurulabilir. Ayrıca ödeme yapılacak hesabın tüm bakiyesi de hızlı seçilebilir.
- `/MoneyTransfer` formunda seçilen işlem tarihine kadarki gönderen hesabın tüm bakiyesini tek tıkla doldurma butonu bulunur.

### Cari Hareketler (`Movement/Index`)
- Kullanıcı formda işareti elle yazmaz; **"Alacak (+) / Borç (−)"** seçici (`.dir-radio`) vardır. Tutar her zaman artı girilir; işaret JS ile gönderim anında konur (`> 0` Alacak, `< 0` Borç). Düzenlemede mevcut işaretten yön otomatik seçilir.

### Gelirler (`Income/Index`) & Giderler (`Expense/Index`)
- Liste varsayılan olarak yalnızca **Bu Ay** (`period=this`) kayıtlarını çeker; başlıkta **Geçen Ay** (`prev`), **Bu Ay** (`this`), **Gelecek Ay** (`next`) ve **Tümü** (`all`) dönem filtreleri bulunur (eski `showAll=true` parametresiyle geriye dönük uyumludur).

### Alışveriş Sepeti (`Shopping/Index`)
- Tek sayfa **AJAX** akışı.
- Birden fazla liste **pill sekme** olarak gösterilir (son eklenen başta, `created` desc); opsiyonel plan tarihi pill'de gösterilir.
- Hızlı ekleme: ad + opsiyonel fiyat + `"miktar/açıklama"` collapse.
- Fiyat opsiyonel, **toplam otomatik** (tahmini + alınan, `recalc()` ile client-side hesaplanır). Fiyat/miktar parse `tr-TR` (`1.000,50`).
- Her üründe fiyat geçmişinden **"geçen sefer X ₺ ▲/▼"** rozeti gösterilir.
- Alınanlar **altta ayrı bölümde** üstü çizili listelenir; `"Alınanları Temizle"` sadece işaretlileri siler (fiyat geçmişi kalır).
- ⚠️ **Kritik Senkron Kuralı:** Satır render'ı `_CartRow` partial (VM: `BugraLife.Views.CartRowVm`) + JS `buildRow` **birebir aynı yapıda** tutulmalı (biri değişince diğeri de güncellenmelidir).

### Fitness (`Fitness/Index`, `Fitness/Days`, `Fitness/Exercises`)
- **Antrenman (`Fitness/Index`):** Aktif günleri pill sekme olarak gösterir. **"Yapıldı" durumu DB'de değil `localStorage`'da** tutulur (`bugralife_fitness_done`, `{ids}`). Bu durum **kalıcıdır**: tarih değişince otomatik sıfırlanmaz, yalnızca kullanıcı her gün kartındaki **"Sıfırla"** butonuna basınca o günün grupları temizlenir. İşaretli grup üstü çizili + ilerleme çubuğu.
- **Günler & Gruplama (`Fitness/Days`):** Gün + grup (ana hareket + opsiyonel alternatifler) yönetir; grup sürükle-bırak sıralı (**SortableJS** → `SaveGroupOrder`).
- **Hareketler (`Fitness/Exercises`):** Ada göre client-side arama kutusu (`filterExercises()`) + AJAX + `FormData` ile foto yüklemeli CRUD.

### Raporlar (`Report`)
- **Filtre & Export butonları:** Her rapor view'ının filtre formunda iki ek buton bulunur: `type=submit` + `formaction=/Report/XExport` + `name="format" value="excel|pdf"` → mevcut filtre alanlarını aynen export endpoint'ine taşır.
- **Taksitli İşlemler Raporu (`Installments` & `InstallmentsHistory`):** Ay ay ve kredi kartı/hesap bazında **iki seviyeli collapse** ile gruplanır. Ay başlıkları tek tek veya üstteki **"Ayları Gizle (Sadece Tutarlar)"** butonuyla daraltılıp yalnızca aylık toplamlar görüntülenebilir; her kartın altında ilgili ayın taksitleri (vade, gider türü, açıklama, kişi, tutar) gösterilir.
