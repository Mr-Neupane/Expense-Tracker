using System.Transactions;
using ExpenseTracker.Constants;
using ExpenseTracker.Dtos;
using ExpenseTracker.Enums;
using ExpenseTracker.Interface;
using ExpenseTracker.Repository;
using ExpenseTracker.Manager;
using ExpenseTracker.Models;
using ExpenseTracker.Providers;
using ExpenseTracker.Providers.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NToastNotify;
using ExpenseTracker.ViewModels;
using ExpenseTracker.ViewModels.Interface;

namespace ExpenseTracker.Controllers;

public class VoucherController : Controller
{
    private readonly IBankRepo _bankGenericRepo;
    private readonly IVoucherService _voucherService;
    private readonly ReverseTransactionManager _reverseTransactionManager;
    private readonly IToastNotification _toastNotification;
    private readonly DropdownProvider _dropdownProvider;
    private readonly IBankService _bankService;
    private readonly ICurrentUserProvider _currentUserProvider;

    public VoucherController(IBankRepo bankGenericRepo,
        IVoucherService voucherService, ReverseTransactionManager reverseTransactionManager,
        IToastNotification toastNotification, DropdownProvider dropdownProvider, IBankService bankService,
        ICurrentUserProvider currentUserProvider)
    {
        _bankGenericRepo = bankGenericRepo;
        _voucherService = voucherService;
        _reverseTransactionManager = reverseTransactionManager;
        _toastNotification = toastNotification;
        _dropdownProvider = dropdownProvider;
        _bankService = bankService;
        _currentUserProvider = currentUserProvider;
    }

    public async Task<IActionResult> VoucherDetail(int transactionId)
    {
        var res = await _voucherService.VoucherDetailAsync(transactionId);
        return View(res);
    }

    [HttpGet]
    public async Task<IActionResult> AccountingTransaction()
    {
        var type = await _dropdownProvider.GetTransactionTypeAsync();
        var model =
            new AccountingTxnVm
            {
                TransactionsSelectList = new SelectList(type)
            };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> AccountingTransaction(AccountingTxnVm vm)
    {
        var type = await _dropdownProvider.GetTransactionTypeAsync();
        var filter = new TransactionReportDto
        {
            DateFrom = vm.DateFrom,
            DateTo = vm.DateTo,
            Type = vm.TxnType,
            Status = vm.Status,
        };
        var finalreport = await _voucherService.AccountingTransactionReportAsync(filter);
        var res = new AccountingTxnVm
        {
            DateFrom = vm.DateFrom,
            DateTo = vm.DateTo,
            TxnType = vm.TxnType,
            Status = vm.Status,
            AccountingTransactions = finalreport.Select(r => new AccountingTransactionReportDto
                {
                    TxnDate = r.TxnDate,
                    VoucherNo = r.VoucherNo,
                    Remarks = r.Remarks,
                    Type = r.Type,
                    Username = r.Username,
                    Amount = r.Amount,
                    Status = r.Status,
                    TransactionId = r.TransactionId,
                })
                .ToList(),
            TransactionsSelectList = new SelectList(type)
        };
        if (finalreport.Count <= 0)
        {
            _toastNotification.AddAlertToastMessage("No Vouchers found");
        }

        return View(res);
    }

    [HttpGet]
    public IActionResult AddJv()
    {
        var model = new JournalVoucherVm();
        model.VoucherDate = _currentUserProvider.GetLoginDate();
        model.Entries.Add(new JournalEntryVm());
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> AddJv(JournalVoucherVm vm)
    {
        try
        {
            using var scope = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
            if (vm.Entries.All(x => x is { DrAmount: 0, CrAmount: 0 }))
                throw new Exception("No transaction found to record");
            var transaction = await _voucherService.RecordTransactionAsync(
                new AccTransactionDto
                {
                    TxnDate = vm.VoucherDate,
                    Amount = vm.Entries.Sum(d => d.DrAmount),
                    Type = vm.Type,
                    TypeId = 0,
                    Remarks = vm.Remarks,
                    IsJv = true,
                    Details = vm.Entries.Select(e => new TransactionDetailDto
                    {
                        LedgerID = e.LedgerId, DrCr = e.DrAmount != 0 ? DrCrEnum.Debit : DrCrEnum.Credit,
                        Amount = e.CrAmount != 0 ? e.CrAmount : e.DrAmount,
                    }).ToList()
                });

            foreach (var d in vm.Entries)
            {
                var bank = await _bankGenericRepo.FindOrThrowAsync(x => x.LedgerId == d.LedgerId);
                    
                    
                var bankTransDto =
                    new BankTransactionDto
                    {
                        BankId = bank.Id,
                        TxnDate = vm.VoucherDate,
                        Amount = d.DrAmount == 0 ? d.CrAmount : d.DrAmount,
                        Type = d.DrAmount != 0
                            ? TransactionTypeConstants.Deposit
                            : TransactionTypeConstants.Withdraw,
                        Remarks = vm.Narration,
                    };
                var bankTxn = await _bankService.RecordBankTransactionAsync(bankTransDto);
                await _bankService.UpdateAccountingTransactionIdInBankTransactionAsync(bankTxn.Id,
                    transaction.Id);
                    
            }

            scope.Complete();

            _toastNotification.AddSuccessToastMessage("Journal voucher added successfully");
            return RedirectToAction("VoucherDetail", new { transactionid = transaction.Id });
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage(e.Message);
            return RedirectToAction(nameof(AddJv));
        }
    }

    public async Task<IActionResult> ReverseVoucher(int transactionId, int typeId, string type)
    {
        try
        {
            {
                var cu = await _currentUserProvider.GetCurrentUser();
                switch (type)
                {
                    case "Expense":
                        await _reverseTransactionManager.ReverseExpenseTransaction(typeId, transactionId,cu);

                        break;
                    case "Income":
                        await _reverseTransactionManager.ReverseIncomeTransaction(typeId, transactionId,cu);
                        break;
                    case "Liability":
                        await _reverseTransactionManager.ReverseLiabilityTransaction(typeId, transactionId,cu);
                        break;
                    case "Journal Voucher":
                        await _reverseTransactionManager.ReverseJournalTransaction(transactionId,cu);
                        break;
                }

                _toastNotification.AddAlertToastMessage("Voucher reversed successfully");
                return RedirectToAction("AccountingTransaction");
            }
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage(e.Message);
            return RedirectToAction("AccountingTransaction");
        }
    }
}