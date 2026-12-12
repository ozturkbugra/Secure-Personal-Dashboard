using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BugraLife.Models;
using BugraLife.DBContext;
using Microsoft.AspNetCore.Authorization;
using System.Globalization; // Bunu eklemeyi unutma (Kültür ayarı için)

namespace BugraLife.Controllers
{
    [Authorize]
    public class CreditCardPaymentController : Controller
    {
        private readonly BugraLifeDBContext _context;

        public CreditCardPaymentController(BugraLifeDBContext context)
        {
            _context = context;
        }

        // YARDIMCI: asOfDate verilirse o tarihe kadarki (gelecek taksitler hariç), null verilirse tüm zamanlar (gelecek taksitler dahil total) SUM bakiyeleri
        private async Task<Dictionary<int, decimal>> GetAccountBalancesAsOfAsync(DateTime? asOfDate)
        {
            var incomesQuery = _context.Incomes.AsNoTracking().AsQueryable();
            var expensesQuery = _context.Expenses.AsNoTracking().AsQueryable();

            if (asOfDate.HasValue)
            {
                var startOfNextDay = asOfDate.Value.Date.AddDays(1);
                incomesQuery = incomesQuery.Where(x => x.income_date < startOfNextDay);
                expensesQuery = expensesQuery.Where(x => x.expense_date < startOfNextDay);
            }

            var incomes = await incomesQuery
                .GroupBy(x => x.paymenttype_id)
                .Select(g => new { Id = g.Key, Total = g.Sum(x => x.income_amount) })
                .ToListAsync();

            var expenses = await expensesQuery
                .GroupBy(x => x.paymenttype_id)
                .Select(g => new { Id = g.Key, Total = g.Sum(x => x.expense_amount) })
                .ToListAsync();

            var map = new Dictionary<int, decimal>();
            foreach (var inc in incomes)
            {
                map[inc.Id] = inc.Total;
            }
            foreach (var exp in expenses)
            {
                map[exp.Id] = (map.TryGetValue(exp.Id, out var cur) ? cur : 0m) - exp.Total;
            }

            return map;
        }

        // AJAX: İşlem tarihi değiştiğinde o tarihe kadarki ve total kart borcu ile hesap bakiyelerini döner
        [HttpGet]
        public async Task<IActionResult> GetBalancesAsOf(DateTime? date)
        {
            var targetDate = date ?? DateTime.Today;
            var balances = await GetAccountBalancesAsOfAsync(targetDate);
            var totalBalances = await GetAccountBalancesAsOfAsync(null);
            var trCulture = new CultureInfo("tr-TR");

            var accounts = await _context.PaymentTypes
                .Where(x => x.is_bank == false)
                .AsNoTracking()
                .ToListAsync();

            decimal allCardsAsOfDebt = 0m;
            decimal allCardsTotalDebt = 0m;

            var result = accounts.Select(pt =>
            {
                decimal bal = balances.TryGetValue(pt.paymenttype_id, out var b) ? b : 0m;
                decimal debt = bal < 0 ? Math.Abs(bal) : 0m;
                decimal avail = bal > 0 ? bal : 0m;

                decimal totBal = totalBalances.TryGetValue(pt.paymenttype_id, out var tb) ? tb : 0m;
                decimal totDebt = totBal < 0 ? Math.Abs(totBal) : 0m;

                if (pt.is_creditcard)
                {
                    allCardsAsOfDebt += debt;
                    allCardsTotalDebt += totDebt;
                }

                return new
                {
                    id = pt.paymenttype_id,
                    name = pt.paymenttype_name,
                    isCreditCard = pt.is_creditcard,
                    balance = bal,
                    balanceFormatted = bal.ToString("N2", trCulture),
                    debt = debt,
                    debtFormatted = debt.ToString("N2", trCulture),
                    totalBalance = totBal,
                    totalBalanceFormatted = totBal.ToString("N2", trCulture),
                    totalDebt = totDebt,
                    totalDebtFormatted = totDebt.ToString("N2", trCulture),
                    available = avail,
                    availableFormatted = avail.ToString("N2", trCulture)
                };
            }).ToList();

            return Json(new
            {
                success = true,
                dateStr = targetDate.ToString("dd.MM.yyyy"),
                allCardsAsOfDebtFormatted = allCardsAsOfDebt.ToString("N2", trCulture),
                allCardsTotalDebtFormatted = allCardsTotalDebt.ToString("N2", trCulture),
                accounts = result
            });
        }

        // SAYFA: Ödeme Formu
        public async Task<IActionResult> Index()
        {
            // 1. ÖDENECEK KARTLAR (Sadece Kredi Kartları)
            ViewBag.CreditCards = await _context.PaymentTypes
                .Where(x => x.is_creditcard == true && x.is_bank == false)
                .OrderBy(x => x.paymenttype_order)
                .AsNoTracking()
                .ToListAsync();

            // 2. KAYNAK HESAPLAR (Kredi Kartı Olmayanlar: Nakit, Banka Hesabı vb.)
            ViewBag.SourceAccounts = await _context.PaymentTypes
                .Where(x => x.is_creditcard == false && x.is_bank == false)
                .OrderBy(x => x.paymenttype_order)
                .AsNoTracking()
                .ToListAsync();

            // 3. BUGÜNE KADARKİ GERÇEK BAKİYELER (Gelecek taksitler hariç) & TOTAL BAKİYELER (Gelecek taksitler dahil)
            ViewBag.Balances = await GetAccountBalancesAsOfAsync(DateTime.Today);
            ViewBag.TotalBalances = await GetAccountBalancesAsOfAsync(null);

            return View();
        }

        // İŞLEM: Ödemeyi Gerçekleştir
        [HttpPost]
        [ValidateAntiForgeryToken]
        // DİKKAT: amount parametresini 'string' olarak alıyoruz.
        public async Task<IActionResult> MakePayment(int targetCardId, int sourceAccountId, string amount, DateTime date, string description)
        {
            using (var transaction = _context.Database.BeginTransaction())
            {
                try
                {
                    // --- PARA BİRİMİ DÖNÜŞTÜRME (String -> Decimal) ---
                    decimal parsedAmount = 0;
                    try
                    {
                        if (string.IsNullOrEmpty(amount)) amount = "0";

                        // Türkçe kültüründe (tr-TR): Nokta binlik ayraçtır, Virgül kuruş ayraçtır.
                        // "20.134,06" -> 20134.06 olarak çevrilir.
                        parsedAmount = decimal.Parse(amount, new CultureInfo("tr-TR"));
                    }
                    catch
                    {
                        return Json(new { success = false, message = "Lütfen geçerli bir tutar giriniz." });
                    }

                    if (parsedAmount <= 0)
                    {
                        return Json(new { success = false, message = "Tutar 0'dan büyük olmalıdır." });
                    }
                    // ----------------------------------------------------

                    // Hesapları Bul
                    var targetCard = await _context.PaymentTypes.FindAsync(targetCardId); // Borcu ödenecek kart
                    var sourceAccount = await _context.PaymentTypes.FindAsync(sourceAccountId); // Para çıkacak hesap

                    // Sabit ID'leri çekiyoruz (Null kontrolü yapmanı öneririm)
                    var personid = await _context.Persons.Where(x => x.is_bank == true).Select(x => x.person_id).FirstOrDefaultAsync();
                    var expensetypeid = await _context.ExpenseTypes.Where(x => x.is_bank == true).Select(x => x.expensetype_id).FirstOrDefaultAsync();
                    var incometypeid = await _context.IncomeTypes.Where(x => x.is_bank == true).Select(x => x.incometype_id).FirstOrDefaultAsync();

                    if (targetCard == null || sourceAccount == null)
                    {
                        return Json(new { success = false, message = "Hesap bilgileri bulunamadı." });
                    }

                    // ADIM 1: KAYNAK HESAPTAN PARA ÇIKIŞI (GİDER)
                    var expense = new Expense
                    {
                        paymenttype_id = sourceAccountId,
                        expense_amount = parsedAmount, // Çevirdiğimiz tutarı kullanıyoruz
                        expense_date = date,
                        expense_description = string.IsNullOrEmpty(description) ? $"{targetCard.paymenttype_name} Borç Ödemesi" : description,
                        is_bankmovement = true,
                        expensetype_id = expensetypeid,
                        person_id = personid
                    };

                    sourceAccount.paymenttype_balance -= parsedAmount;
                    _context.Expenses.Add(expense);

                    // ADIM 2: KREDİ KARTINA PARA GİRİŞİ (GELİR / BORÇ DÜŞME)
                    var income = new Income
                    {
                        paymenttype_id = targetCardId,
                        income_amount = parsedAmount, // Çevirdiğimiz tutarı kullanıyoruz
                        income_date = date,
                        income_description = string.IsNullOrEmpty(description) ? $"{sourceAccount.paymenttype_name} Hesabından Ödeme" : description,
                        is_bankmovement = true,
                        incometype_id = incometypeid,
                        person_id = personid
                    };

                    targetCard.paymenttype_balance += parsedAmount;
                    _context.Incomes.Add(income);

                    // KAYDET
                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return Json(new { success = true, message = "Kredi kartı borcu başarıyla ödendi." });
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    return Json(new { success = false, message = "Hata oluştu: " + ex.Message });
                }
            }
        }
    }
}