using ExpenseTracker.Dtos;
using ExpenseTracker.Models;
using Transaction = ExpenseTracker.Models.Transaction;

namespace ExpenseTracker.ViewModels.Interface;

public interface IVoucherService
{
    Task<Transaction> RecordTransactionAsync(AccTransactionDto dto);
    Task<List<AccountingTransactionReportDto>> AccountingTransactionReportAsync( TransactionReportDto dto);
    Task ReverseTransactionAsync(int transactionId, User cu);
    
    Task<List<VoucherDetailDto>> VoucherDetailAsync(int transactionId);
}

