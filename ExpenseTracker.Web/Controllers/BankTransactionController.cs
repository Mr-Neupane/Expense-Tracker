using ExpenseTracker.Constants;
using ExpenseTracker.Dtos;
using ExpenseTracker.Enums;
using ExpenseTracker.ExtMethods;
using ExpenseTracker.Manager;
using ExpenseTracker.Providers;
using ExpenseTracker.Providers.Interfaces;
using ExpenseTracker.Repository;
using ExpenseTracker.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NToastNotify;
using Microsoft.EntityFrameworkCore;

namespace ExpenseTracker.Controllers;

public class BankTransactionController : Controller
{
    private readonly IToastNotification _toastNotification;
    private readonly ReverseTransactionManager _reverseTransactionManager;
    private readonly IAccTransactionManager _accTransactionManager;
    private readonly IProvider _provider;
    private readonly DropdownProvider _dropdownProvider;
    private readonly IBalanceProvider _balanceProvider;
    private readonly IBankRepo _bankRepo;
    private readonly IBankTransactionRepo _bankTransactionRepo;
    private readonly ICurrentUserProvider _currentUserProvider;

    public BankTransactionController(IToastNotification toastNotification,
        ReverseTransactionManager reverseTransactionManager,
        IAccTransactionManager accTransactionManager, IProvider provider, IBalanceProvider balanceProvider,
        DropdownProvider dropdownProvider, IBankRepo bankRepo, IBankTransactionRepo bankTransactionRepo, ICurrentUserProvider currentUserProvider)
    {
        _toastNotification = toastNotification;
        _reverseTransactionManager = reverseTransactionManager;
        _accTransactionManager = accTransactionManager;
        _provider = provider;
        _balanceProvider = balanceProvider;
        _dropdownProvider = dropdownProvider;
        _bankRepo = bankRepo;
        _bankTransactionRepo = bankTransactionRepo;
        _currentUserProvider = currentUserProvider;
    }

    [HttpGet]
    public IActionResult BankDepositandWithdraw()
    {
        var banks = _dropdownProvider.GetAllBanks();
        var vm = new BankTransactionVm
        {
            BankList = new SelectList(banks, "Id", "Name"),
        };
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> BankDepositandWithdraw(BankTransactionVm vm)
    {
        try
        {
            {
                var bankLedgerId = await _provider.GetBankLedgerId(vm.BankId);
                var ledgerBalance =  _balanceProvider.GetLedgerBalance(bankLedgerId);
                var bank = await _bankRepo.FindOrThrowAsync(vm.BankId);
                

                if (bank.RemainingBalance < vm.Amount && vm.Type == "Withdraw")
                {
                    _toastNotification.AddAlertToastMessage(
                        "Insufficient balance in bank for withdraw, Remaining bank balance is " + ledgerBalance +
                        ".");
                }
                else
                {
                    var acctransaction = new AccTransactionDto
                    {
                        TxnDate = vm.TxnDate,
                        Amount = vm.Amount,
                        Type = vm.Type == "Deposit" ? "Bank Deposit" : "Bank Withdraw",
                        TypeId = 0,
                        Remarks = vm.Remarks,
                        IsJv = false,
                        Details = new List<TransactionDetailDto>
                        {
                            new()
                            {
                                LedgerID = vm.Type == "Deposit" ? bankLedgerId : LedgerConstants.Cash, DrCr = DrCrEnum.Debit, Amount = vm.Amount
                            },
                            new()
                            {
                                LedgerID = vm.Type == "Withdraw" ? bankLedgerId : LedgerConstants.Cash, DrCr = DrCrEnum.Credit, Amount = vm.Amount
                            },
                        }
                    };

                    var bankTransaction = new BankTransactionDto
                    {
                        BankId = vm.BankId,
                        LedgerId = bankLedgerId,
                        TxnDate = vm.TxnDate,
                        Amount = vm.Amount,
                        Type = vm.Type,
                        Remarks = vm.Remarks,
                    };

                    await _accTransactionManager.RecordBankTransaction(bankTransaction, acctransaction);


                    _toastNotification.AddSuccessToastMessage("Bank " + vm.Type.ToLower() +
                                                              " completed with amount Rs. " + vm.Amount);
                }

                return RedirectToAction("BankTransactionReport");
            }
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage($"Issue recording {vm.Type.ToLower()}." + e.Message);
            return RedirectToAction(nameof(BankDepositandWithdraw));
        }
    }

    [HttpGet]
    public async Task<IActionResult> BankTransactionReport()
    {
        var report = await _bankTransactionRepo.BankTransactionReportAsync();
        if (report != null && report.Any())
        {
            return View(report.ToList());
        }

        return RedirectToAction("BankDepositandWithdraw");
    }


    [HttpGet]
    public async Task<IActionResult> ReverseBankTransaction(int transactionid, string type, int bankId, decimal amount,
        int id)
    {
        try
        {
            var bank = await _bankRepo.FindOrThrowAsync(bankId);
            if (bank.RemainingBalance - amount < 0)
            {
                _toastNotification.AddErrorToastMessage("Not enough balance in bank to reverse transaction.");
            }
            else
            {
                var cu = await _currentUserProvider.GetCurrentUser();
                await _reverseTransactionManager.ReverseBankTransaction(id, transactionid, bankId,cu);
                _toastNotification.AddSuccessToastMessage("Bank " + type.ToLower() +
                                                          " reverse transaction completed");
            }

            return RedirectToAction("BankTransactionReport");
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage("Issue reversing bank transaction: " + e.Message);
            return RedirectToAction("BankTransactionReport");
        }
    }
}

