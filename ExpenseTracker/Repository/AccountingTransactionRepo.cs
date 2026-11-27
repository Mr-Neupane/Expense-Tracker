using ExpenseTracker.Data;

namespace ExpenseTracker.Repository;

public class AccountingTransactionRepo : GenericRepository<Models.AccTransaction>, IAccountingTransactionRepo
{
    public AccountingTransactionRepo(ApplicationDbContext context) : base(context)
    {
    }
}
