using BugraLife.Models;
using Microsoft.EntityFrameworkCore;

namespace BugraLife.DBContext
{
    public class BugraLifeDBContext:DbContext
    {
        public BugraLifeDBContext(DbContextOptions<BugraLifeDBContext> options) : base(options)
        {

        }

        public DbSet<WebSitePassword> WebSitePasswords { get; set; }
        public DbSet<WebSite> WebSites { get; set; }

        public DbSet<Asset> Assets { get; set; }
        public DbSet<Daily> Dailies { get; set; }
        public DbSet<Debtor> Debtors { get; set; }
        public DbSet<Expense> Expenses { get; set; }
        public DbSet<ExpenseType> ExpenseTypes { get; set; }
        public DbSet<Ingredient> Ingredients { get; set; }
        public DbSet<Person> Persons { get; set; }
        public DbSet<PaymentType> PaymentTypes { get; set; }
        public DbSet<Income> Incomes { get; set; }
        public DbSet<IncomeType> IncomeTypes { get; set; }
        public DbSet<LoginUser> LoginUser { get; set; }
        public DbSet<PlannedToDo> PlannedToDos { get; set; }
        public DbSet<UnPlannedToDo> UnPlannedToDos { get; set; }
        public DbSet<Location> Locations { get; set; }
        public DbSet<Movement> Movements { get; set; }
        public DbSet<FixedExpense> FixedExpenses { get; set; }
        public DbSet<ActivityDefinition> ActivityDefinitions { get; set; }
        public DbSet<ActivityLog> ActivityLogs { get; set; }
        public DbSet<PracticalNote> PracticalNotes { get; set; }
        public DbSet<FileShared> FileShareds { get; set; }

        public DbSet<FitnessExercise> FitnessExercises { get; set; }
        public DbSet<FitnessDay> FitnessDays { get; set; }
        public DbSet<FitnessGroup> FitnessGroups { get; set; }
        public DbSet<FitnessGroupExercise> FitnessGroupExercises { get; set; }

        public DbSet<ShoppingList> ShoppingLists { get; set; }
        public DbSet<ShoppingItem> ShoppingItems { get; set; }
        public DbSet<ShoppingPriceHistory> ShoppingPriceHistories { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Expense>(entity =>
            {
                entity.HasIndex(e => e.expense_date);
                entity.HasIndex(e => new { e.is_bankmovement, e.expense_date });
            });

            modelBuilder.Entity<Income>(entity =>
            {
                entity.HasIndex(i => i.income_date);
                entity.HasIndex(i => new { i.is_bankmovement, i.income_date });
            });

            modelBuilder.Entity<PlannedToDo>(entity =>
            {
                entity.HasIndex(t => new { t.plannedtodo_done, t.plannedtodo_date });
            });
        }

    }
}
