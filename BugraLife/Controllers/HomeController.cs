using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BugraLife.DBContext;
using BugraLife.Models;
using Microsoft.AspNetCore.Authorization;

namespace BugraLife.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly BugraLifeDBContext _context;

      
        public HomeController(BugraLifeDBContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var today = DateTime.Today;

            // 1. Aktif Sabit Giderleri Çek (salt-okunur, tracking gereksiz)
            var fixedExpenses = await _context.FixedExpenses
                .Include(x => x.ExpenseType)
                .Include(x => x.PaymentType)
                .Where(x => x.is_active)
                .AsNoTracking()
                .ToListAsync();

            var fixedExpenseTypeIds = fixedExpenses.Select(x => x.expensetype_id).Distinct().ToList();

            // PERFORMANS: N+1 sorgu yerine, bu ay ödeme yapılmış gider türlerinin
            // ID'lerini ve bu ay ödenen tutarları TEK sorguda çekiyoruz.
            var startOfMonth = new DateTime(today.Year, today.Month, 1);
            var startOfNextMonth = startOfMonth.AddMonths(1);
            var thisMonthPayments = await _context.Expenses
                .Where(x => x.expense_date >= startOfMonth && x.expense_date < startOfNextMonth && fixedExpenseTypeIds.Contains(x.expensetype_id))
                .GroupBy(x => x.expensetype_id)
                .Select(g => new { ExpenseTypeId = g.Key, TotalAmount = g.Sum(x => x.expense_amount) })
                .AsNoTracking()
                .ToDictionaryAsync(x => x.ExpenseTypeId, x => x.TotalAmount);

            // Her bir sabit gider türü için yapılmış en son ödeme (tarihe göre azalan)
            var lastPayments = (await _context.Expenses
                .Where(x => fixedExpenseTypeIds.Contains(x.expensetype_id))
                .GroupBy(x => x.expensetype_id)
                .Select(g => new
                {
                    ExpenseTypeId = g.Key,
                    LastExpense = g.OrderByDescending(x => x.expense_date).ThenByDescending(x => x.expense_id).FirstOrDefault()
                })
                .AsNoTracking()
                .ToListAsync())
                .ToDictionary(x => x.ExpenseTypeId, x => x.LastExpense);

            var statusList = new List<FixedExpenseStatus>();

            // 2. Her Bir Sabit Gider İçin Durum Kontrolü (artık DB'ye gitmeden, bellekte)
            foreach (var item in fixedExpenses)
            {
                // Bu ayın son ödeme tarihini oluştur (Şubat ayı 28/29 çektiği için gün kontrolü yapıyoruz)
                int daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
                int dueDay = item.payment_day > daysInMonth ? daysInMonth : item.payment_day;

                var dueDate = new DateTime(today.Year, today.Month, dueDay);

                // Bu ay bu gider türünde bir ödeme yapılmış mı?
                bool isPaid = thisMonthPayments.ContainsKey(item.expensetype_id);

                decimal? lastPaidAmount = null;
                DateTime? lastPaymentDate = null;

                lastPayments.TryGetValue(item.expensetype_id, out var lp);

                if (isPaid)
                {
                    lastPaidAmount = thisMonthPayments[item.expensetype_id];
                    if (lp != null)
                    {
                        lastPaymentDate = lp.expense_date;
                    }
                }
                else
                {
                    if (lp != null)
                    {
                        lastPaidAmount = lp.expense_amount;
                        lastPaymentDate = lp.expense_date;
                    }
                }

                // Gün Farkını Hesapla (Bugün - Son Ödeme Tarihi)
                TimeSpan diff = dueDate - today;
                int daysRemaining = (int)diff.TotalDays;
                // daysRemaining > 0 : Gün var
                // daysRemaining < 0 : Gün geçti

                // Ödeme türü: önce sabit giderde tanımlı ödeme hesabı, yoksa son harcamadaki ödeme hesabı
                int? paymentTypeId = item.paymenttype_id ?? lp?.paymenttype_id;
                int? lastPersonId = lp?.person_id;
                string? lastDesc = lp?.expense_description;

                statusList.Add(new FixedExpenseStatus
                {
                    FixedExpenseId = item.fixedexpense_id,
                    ExpenseTypeId = item.expensetype_id,
                    ExpenseName = item.ExpenseType?.expensetype_name ?? "Bilinmiyor",
                    PaymentDay = item.payment_day,
                    IsPaid = isPaid,
                    DueDate = dueDate,
                    DaysDiff = daysRemaining,
                    PaymentTypeId = paymentTypeId,
                    PaymentAccountName = item.PaymentType?.paymenttype_name,
                    PaymentIsCreditCard = item.PaymentType?.is_creditcard ?? false,
                    LastPaidAmount = lastPaidAmount,
                    LastPaymentDate = lastPaymentDate,
                    LastPersonId = lastPersonId,
                    LastDescription = lastDesc
                });
            }

          

            // Önce kredi kartları, sonra normal hesaplar; her grup kendi sırasına göre.
            var paymentTypes = await _context.PaymentTypes.Where(x=> x.is_bank == false)
                .OrderByDescending(x => x.is_creditcard)
                .ThenBy(x => x.paymenttype_order)
                .AsNoTracking().ToListAsync();

            // Yarının başlangıcı: "bugün ve öncesi" için sargable (index dostu) sınır.
            // x.income_date.Date <= today yerine x.income_date < startOfTomorrow kullanıyoruz.
            var startOfTomorrow = today.AddDays(1);

            // Bugüne kadar olan Gelirleri çekip grupla
            var incomes = await _context.Incomes
                .AsNoTracking()
                .Where(x => x.income_date < startOfTomorrow) // GELECEK DAHİL DEĞİL
                .GroupBy(x => x.paymenttype_id)
                .Select(g => new { Id = g.Key, Total = g.Sum(x => x.income_amount) })
                .ToListAsync();

            // Bugüne kadar olan Giderleri çekip grupla
            var expenses = await _context.Expenses
                .AsNoTracking()
                .Where(x => x.expense_date < startOfTomorrow) // GELECEK DAHİL DEĞİL
                .GroupBy(x => x.paymenttype_id)
                .Select(g => new { Id = g.Key, Total = g.Sum(x => x.expense_amount) })
                .ToListAsync();

            var accountStatuses = new List<AccountStatus>();

            foreach (var pt in paymentTypes)
            {
                // Hesaplama: (Toplam Gelir) - (Toplam Gider)
                // paymenttype_balance (başlangıç bakiyesi) sütununu kullanmıyoruz, sen istemiştin.

                decimal totalInc = incomes.FirstOrDefault(x => x.Id == pt.paymenttype_id)?.Total ?? 0;
                decimal totalExp = expenses.FirstOrDefault(x => x.Id == pt.paymenttype_id)?.Total ?? 0;
                decimal currentBalance = totalInc - totalExp;

                string typeName = "Kasa (Nakit)";
                if (pt.is_creditcard) typeName = "Kredi Kartı";
                else if (pt.is_bank) typeName = "Banka Hesabı";

                accountStatuses.Add(new AccountStatus
                {
                    PaymentTypeId = pt.paymenttype_id,
                    AccountName = pt.paymenttype_name,
                    Balance = currentBalance,
                    Type = typeName,
                    IsCreditCard = pt.is_creditcard,
                    StatementDay = pt.statement_day
                });
            }



            // --- PlannedToDo: Yapılmamış VE önümüzdeki 7 günü (ve gecikmişleri) kapsayanlar ---
            // futureLimit'in ertesi günü sınır: date.Date <= today+7 yerine date < today+8 (sargable).
            var toDoUpperBound = today.AddDays(8);

            var toDos = await _context.PlannedToDos
                .Where(x => x.plannedtodo_done == false && x.plannedtodo_date < toDoUpperBound)
                .OrderBy(x => x.plannedtodo_date) // Eskiler en üste, yeniler aşağıya
                .AsNoTracking()
                .ToListAsync();

            // --- GENEL BAKİYE ÖZETİ ---
            // Nakit/banka toplamı (kredi kartı hariç)
            decimal totalCash = accountStatuses.Where(a => !a.IsCreditCard).Sum(a => a.Balance);
            // Kredi kartı borçları (negatif bakiyeler); pozitif olarak gösterilecek
            decimal totalCcDebt = accountStatuses.Where(a => a.IsCreditCard && a.Balance < 0).Sum(a => a.Balance);
            // Net = tüm hesapların (kart dahil) toplamı
            decimal netBalance = accountStatuses.Sum(a => a.Balance);

            // ViewModel'i Doldur
            var model = new DashboardViewModel
            {
                FixedExpenseStatuses = statusList.OrderBy(x => x.IsPaid).ThenBy(x => x.DaysDiff).ToList(),
                Accounts = accountStatuses,
                PendingToDos = toDos,
                TotalCash = totalCash,
                TotalCreditCardDebt = Math.Abs(totalCcDebt),
                NetBalance = netBalance
            };


            model.DebtorBalances = await _context.Movements
                .AsNoTracking()
                .Include(x => x.Debtor)
                .Include(x => x.Ingredient)
                .GroupBy(x => new { x.debtor_id, x.Debtor.debtor_name, x.ingredient_id, x.Ingredient.ingredient_name })
                .Select(g => new DebtorBalanceViewModel
                {
                    DebtorId = g.Key.debtor_id,
                    IngredientId = g.Key.ingredient_id,
                    Name = g.Key.debtor_name,
                    IngredientName = g.Key.ingredient_name,
                    Balance = g.Sum(x => x.movement_amount)
                })
                .Where(x => x.Balance != 0)
                .OrderBy(x => x.Name)
                .ToListAsync();


            var portfolioBalances = await _context.Assets
                .AsNoTracking()
                .Include(x => x.Ingredient)
                .GroupBy(x => new { x.ingredient_id, x.Ingredient.ingredient_name })
                .Select(g => new PortfolioGroupedItem
                {
                    IngredientId = g.Key.ingredient_id,
                    IngredientName = g.Key.ingredient_name,
                    TotalAmount = g.Sum(x => x.asset_amount)
                })
                .Where(x => x.TotalAmount != 0)
                .OrderByDescending(x => x.TotalAmount)
                .ToListAsync();

            model.PortfolioBalances = portfolioBalances;

            // Hızlı Gider Kaydet modalı için PaymentTypes ve Persons
            ViewBag.PaymentTypes = paymentTypes;
            ViewBag.Persons = await _context.Persons
                .Where(x => x.is_bank == false)
                .OrderBy(x => x.person_order)
                .AsNoTracking()
                .ToListAsync();

            return View(model);
            
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatementDay(int paymenttype_id, int? statement_day)
        {
            var card = await _context.PaymentTypes
                .FirstOrDefaultAsync(x => x.paymenttype_id == paymenttype_id && x.is_bank == false);

            if (card == null)
            {
                return Json(new { success = false, message = "Hesap bulunamadı." });
            }

            if (!card.is_creditcard)
            {
                return Json(new { success = false, message = "Bu hesap bir kredi kartı değil." });
            }

            if (statement_day.HasValue && (statement_day.Value < 1 || statement_day.Value > 31))
            {
                return Json(new { success = false, message = "Hesap kesim günü 1 ile 31 arasında olmalıdır." });
            }

            card.statement_day = statement_day;
            await _context.SaveChangesAsync();

            return Json(new
            {
                success = true,
                message = statement_day.HasValue
                    ? $"{card.paymenttype_name} hesap kesim günü ayın {statement_day.Value}'i olarak güncellendi."
                    : $"{card.paymenttype_name} hesap kesim günü kaldırıldı.",
                statement_day = card.statement_day
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateFixedExpenseDueDay(int fixedexpense_id, DateTime selected_date)
        {
            var fixedExp = await _context.FixedExpenses
                .Include(x => x.ExpenseType)
                .FirstOrDefaultAsync(x => x.fixedexpense_id == fixedexpense_id && x.is_active);

            if (fixedExp == null)
            {
                return Json(new { success = false, message = "Sabit gider kaydı bulunamadı." });
            }

            fixedExp.payment_day = selected_date.Day;
            await _context.SaveChangesAsync();

            var expName = fixedExp.ExpenseType?.expensetype_name ?? "Sabit gider";
            return Json(new
            {
                success = true,
                message = $"{expName} son ödeme günü her ayın {fixedExp.payment_day}'i olarak güncellendi.",
                payment_day = fixedExp.payment_day
            });
        }
    }
}