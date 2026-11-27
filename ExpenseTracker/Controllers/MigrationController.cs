using System.Transactions;
using ExpenseTracker.Constants;
using ExpenseTracker.ExtMethods;
using ExpenseTracker.Models;
using ExpenseTracker.Repository;
using ExpenseTracker.UnitOfWork.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NToastNotify;
using Microsoft.AspNetCore.Authorization;

namespace ExpenseTracker.Controllers;

public class MigrationController : Controller
{
    private readonly IUserRepo _userRepo;
    private readonly IPasswordHasher<User> _passwordHasher;
    private readonly ICoaLedgerRepo _coaGenericRepo;
    private readonly ILedgerRepo _ledgerGenericRepo;
    private readonly IUow _uow;
    private readonly IToastNotification _toastNotification;

    public MigrationController(IUserRepo userRepo, IPasswordHasher<User> passwordHasher,
        ICoaLedgerRepo coaGenericRepo, ILedgerRepo ledgerGenericRepo, IUow uow,
        IToastNotification toastNotification)
    {
        _userRepo = userRepo;
        _passwordHasher = passwordHasher;
        _coaGenericRepo = coaGenericRepo;
        _ledgerGenericRepo = ledgerGenericRepo;
        _uow = uow;
        _toastNotification = toastNotification;
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Index()
    {
        return View();
    }

    [AllowAnonymous]
    public async Task<IActionResult> ApplyMigration()
    {
        try
        {
            using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
            var existingUser = await _userRepo.SingleOrDefaultAsync(u => u.Id == IdConstants.AdminUser);
            if (existingUser == null)
            {
                var adminUser = new User
                {
                    Id = IdConstants.AdminUser,
                    UserName = "Admin User",
                    Email = "admin@gmail.com",
                    PasswordHash = _passwordHasher.HashPassword(new User(), "Admin@123")
                };
                _uow.Create(adminUser);
                await _uow.SaveChangesAsync();
                if (adminUser.RecById == null)
                {
                    adminUser.RecById = adminUser.Id;
                    await _uow.SaveChangesAsync();
                }
            }

            var existingCoaLedger = await _coaGenericRepo.GetBaseQueryable().FilterActiveStatus()
                .CountAsync(x => x.RecStatus == RecordStatusConstants.Active);
            if (existingCoaLedger == 0)
            {
                var initialCoa = new List<Coa>
                {
                    new() { Id = CoaConstants.Assets, Name = "Assets", RecById = IdConstants.AdminUser },
                    new() { Id = CoaConstants.Liabilities, Name = "Liabilities", RecById = IdConstants.AdminUser },
                    new() { Id = CoaConstants.Income, Name = "Income", RecById = IdConstants.AdminUser },
                    new() { Id = CoaConstants.Expenses, Name = "Expenses", RecById = IdConstants.AdminUser }
                };
                await _uow.BulkInsertAsync(initialCoa);
            }

            var defaultParentLedger =
                await _ledgerGenericRepo.SingleOrDefaultAsync(x => x.Id == LedgerConstants.CashAccount);
            if (defaultParentLedger == null)
            {
                var parentLedgers = new List<Ledger>
                {
                    new()
                    {
                        Id = LedgerConstants.CashAccount,
                        ParentId = CoaConstants.Assets,
                        LedgerName = "Cash Account",
                        Code = "80",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.BankAccount,
                        ParentId = CoaConstants.Assets,
                        LedgerName = "Bank Account",
                        Code = "90",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.CurrentLiabilities,
                        ParentId = CoaConstants.Liabilities,
                        LedgerName = "Current Liabilities",
                        Code = "60",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.OtherLiabilities,
                        ParentId = CoaConstants.Liabilities,
                        LedgerName = "Other Liabilities",
                        Code = "70",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.OtherIncome,
                        ParentId = CoaConstants.Income,
                        LedgerName = "Other Income",
                        Code = "160.1",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.InvestmentInterest,
                        ParentId = CoaConstants.Income,
                        LedgerName = "Investment Interest",
                        Code = "160.2",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.OtherExpenses,
                        ParentId = CoaConstants.Expenses,
                        LedgerName = "Other Expenses",
                        Code = "150.1",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.InterestExpenses,
                        ParentId = CoaConstants.Expenses,
                        LedgerName = "Interest Expenses",
                        Code = "150.2",
                        SubParentId = null, RecById = IdConstants.AdminUser
                    },
                    new()
                    {
                        Id = LedgerConstants.Cash,
                        ParentId = null,
                        LedgerName = "Cash",
                        Code = "80.1",
                        SubParentId = LedgerConstants.CashAccount, RecById = IdConstants.AdminUser
                    }
                };
                await _uow.BulkInsertAsync(parentLedgers);
            }

            scope.Complete();
            _toastNotification.AddSuccessToastMessage("Migration applied successfully.");
            return Redirect("/");
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage(e.Message);
            return RedirectToAction("Index");
        }
    }
}