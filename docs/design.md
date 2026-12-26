# BugraLife — Tasarım, Tema ve Stil Kuralları

## 1. Genel UI Stack
- **Framework:** Bootstrap 5.3 + Bootstrap Icons + Poppins font (`_Layout.cshtml`).

## 2. Tema & Renk Kuralları (Dark Mode / Light Mode Uyumu — KESİN KURAL)
> [!CAUTION]
> **Bootstrap'in statik renk sınıflarını doğrudan kullanma!**
> Tema değişiminde (`data-theme="light"` ↔ `data-theme="dark"`) statik sınıflar renk değiştirmez, sabit kalır ve okunamaz/bozuk alanlar üretir.

### Yasak Sınıflar & Kodlar
- ❌ **`text-light` KULLANMA:** Dark modda açık renk görünür ancak Light modda beyaz kart üzerinde **tamamen görünmez/silik** olur (ör. rakamlar ve tutarlar kaybolur).
- ❌ **`text-dark` KULLANMA:** Dark modda koyu arka planda simsiyah kalır ve okunamaz *(istisna: arka planı sabit açık renkli badge'ler, ör. `badge bg-info text-dark`)*.
- ❌ **`bg-dark` / `bg-light` KULLANMA:** `bg-dark` Light modda çirkin koyu/kirli leke oluşturur; `bg-light` Dark modda göz alıcı beyaz kutu patlatır.
- ❌ **`text-muted` KULLANMA:** Dark modda ve bazı ekranlarda kontrastı düşürür.
- ❌ **Hardcoded renk kodları (`#373b3e`, `#212529` vb.) KULLANMA:** Light modda kart sınırlarında ve liste ayraçlarında sert koyu çizgiler bırakır.

### Zorunlu Tema-Duyarlı Değişken ve Sınıflar
- ✅ **Ana metin / Rakamlar:** `var(--text-color)`, `.text-theme` veya `<strong>` / `<strong class="text-theme">`.
- ✅ **İkincil / Açıklama metinleri:** `var(--text-muted)`, `.text-theme-muted` veya `.text-secondary`.
- ✅ **Kenarlıklar / Ayraçlar:** `var(--border-color)`, `.border-theme` veya `border-bottom: 1px solid var(--border-color);`.
- ✅ **Kart / Panel arka planı:** `var(--card-bg)`, `.bg-theme-card`.
- ✅ **Vurgulu / Tint arka planlar:** Sabit `bg-dark` yerine hem dark hem light'ta zarif duran opaklıklar kullanın (ör. `.upcoming-todo-header` = `rgba(13, 202, 240, 0.08)`).

---

## 3. Modül Özel Stil Kuralları

### Fitness (`site.css` Bölüm 8)
Tema-duyarlı Fitness sınıfları kullanılır:
- `.fit-card`: Kart kapsayıcısı
- `.fit-media`: Görseller `object-fit: contain` ile tam görünür (kırpılmaz)
- `.fit-sub`: Gri yerine tema değişkenli ikincil yazı
- `.day-pill`: Antrenman günü sekmesi
- `.fit-accordion`, `.fit-alt`, `.fit-chip`, `.fit-badge`
- ⚠️ Dark mode uyumu için Fitness ekranlarında `text-muted` / `text-secondary` / `bg-*-secondary` **KULLANMA** → `.fit-sub` / `.fit-chip` / `.fit-badge` kullan.

### Dashboard (`Home/Index`) Vurguları
- Sabit gider kartlarında bu ay ödenmişse `Ödenen: XX,XX ₺` **yeşil**, henüz ödenmemişse bir önceki en son ödeme `Son Ödenen: XX,XX ₺` **`.text-theme`** güçlü vurguyla gösterilir.
- Sabit giderler özet kartları: `Ödenen Sabit Giderler` (**yeşil**), `Kalan / Ödenmeyen Sabit Giderler` (**kırmızı**).

### Raporlar & Export Vurguları
- **Taksitli İşlemler Raporu:** Son taksitler (`X/X`, ör. `6/6`) **yeşil satır + `SON TAKSİT` rozeti** ile belirgin biçimde vurgulanır.
- **PDF/Excel Export (`Helpers/ReportExport.cs`):** Tema rengi `#667eea`.

### Modal & `.aga-select` Masaüstü/Mobil Davranışı (`site.css`)
- `modal-fullscreen-sm-down` + `modal-dialog-scrollable` kullanan modallarda (Gelir, Gider, Hızlı Gider) mobil (`< 576px`) tam ekran + iç kaydırma korunurken, masaüstünde (`@media (min-width: 576px)`) `.modal-content`, `form` ve `.modal-body` için `overflow: visible` uygulanır; böylece `.aga-select-dropdown` menüleri modal alt kenarında kırpılmadan tam listelenir.
