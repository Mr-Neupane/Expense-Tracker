using ExpenseTracker.Dtos;
using ExpenseTracker.Models;

namespace ExpenseTracker.Services.Interface;

public interface IIncomeService
{
    Task<Income> RecordIncomeAsync(IncomeDto dto);
    Task ReverseIncomeAsync(int id);
}