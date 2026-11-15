namespace BugraLife.Models
{
    public class EstimatedMonthlyPaymentViewModel
    {
        public int SelectedYear { get; set; }
        public int SelectedMonth { get; set; }
        public string SelectedMonthName { get; set; } = string.Empty;
        public List<int> AvailableYears { get; set; } = new();
        public int AvgMonths { get; set; } = 3; // 3 = Son 3 Ay, 6 = Son 6 Ay

        // İsteğe bağlı "Diğer Giderler" (MonthlyCategoryExpenses mantığı)
        public bool IncludeOtherExpenses { get; set; }
        public int ReferenceYear { get; set; } = -1; // -1 = Üstteki Son N Ay, 0 = Tüm Yıllar, >0 = Belirli Yıl
        public List<int> SelectedOtherTypeIds { get; set; } = new();
        public List<int> SelectedPersonIds { get; set; } = new();
        public List<int> FixedExpenseTypeIds { get; set; } = new();

        // 1. Kredi Kartları (Hesap Kesim Dönemi Giderleri)
        public List<CreditCardCycleEstimateItem> CreditCards { get; set; } = new();
        public decimal TotalCreditCardAmount { get; set; }

        // 2. Sabit Giderler (Kesin - Ortalama Tahmini Sabit Gider)
        public List<FixedExpenseEstimateItem> FixedExpenses { get; set; } = new();
        public decimal TotalFixedEstimatedAmount { get; set; }
        public decimal TotalFixedPaidAmount { get; set; }
        public decimal TotalFixedRemainingEstimate { get; set; }

        // 3. Diğer Giderler (İsteğe Bağlı - Kategori Aylık Ortalaması)
        public List<OtherCategoryEstimateItem> OtherCategories { get; set; } = new();
        public int ReferenceActiveMonthsCount { get; set; }
        public decimal TotalOtherEstimatedAmount { get; set; }

        // Genel Toplam Tahmini Aylık Ödeme
        public decimal GrandTotalEstimatedPayment =>
            TotalCreditCardAmount + TotalFixedEstimatedAmount + TotalOtherEstimatedAmount;
    }

    public class CreditCardCycleEstimateItem
    {
        public int PaymentTypeId { get; set; }
        public string CardName { get; set; } = string.Empty;
        public int? StatementDay { get; set; }
        public DateTime PeriodStart { get; set; }
        public DateTime PeriodEnd { get; set; } // Hariç üst sınır (örn. 28.10 <= d < 28.11)
        public decimal TotalAmount { get; set; }
        public int TransactionCount { get; set; }
        public List<EstimatedExpenseTxItem> Transactions { get; set; } = new();
    }

    public class EstimatedExpenseTxItem
    {
        public int ExpenseId { get; set; }
        public DateTime ExpenseDate { get; set; }
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public string PersonName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class FixedExpenseEstimateItem
    {
        public int FixedExpenseId { get; set; }
        public int ExpenseTypeId { get; set; }
        public string ExpenseName { get; set; } = string.Empty;
        public int PaymentDay { get; set; }
        public int FrequencyCount { get; set; }
        public string? PaymentAccountName { get; set; }
        public bool PaymentIsCreditCard { get; set; }
        public bool IsPaidInSelectedMonth { get; set; }
        public decimal PaidAmountInSelectedMonth { get; set; }
        public decimal AverageAmount { get; set; }
        public int SampleCount { get; set; }
        public decimal EffectiveAmount { get; set; }
        public DateTime? LastPaymentDate { get; set; }
    }

    public class OtherCategoryEstimateItem
    {
        public int CategoryId { get; set; }
        public string CategoryName { get; set; } = string.Empty;
        public decimal ReferenceTotal { get; set; }
        public decimal MonthlyAverage { get; set; }
        public decimal CreditCardCountedAmount { get; set; }
        public decimal RemainingEstimate { get; set; }
        public decimal SelectedMonthActual { get; set; }
        public int TransactionCount { get; set; }
        public bool IsFixedCategory { get; set; }
    }
}
