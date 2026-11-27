using ExpenseTracker.Dtos;
using ExpenseTracker.Models;

namespace ExpenseTracker.ViewModels.Interface;

public interface IVoucherService
{
    Task<AccTransaction> RecordTransactionAsync(AccTransactionDto dto);
    Task<List<AccountingTransactionReportDto>> AccountingTransactionReportAsync( TransactionReportDto dto);
    Task ReverseTransactionAsync(int transactionId, User cu);
    
    Task<List<VoucherDetailDto>> VoucherDetailAsync(int transactionId);
}

