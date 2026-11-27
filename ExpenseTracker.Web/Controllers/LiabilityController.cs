using ExpenseTracker.Dtos;
using ExpenseTracker.Enums;
using ExpenseTracker.Manager;
using ExpenseTracker.Providers;
using ExpenseTracker.Services.Interface;
using Microsoft.AspNetCore.Mvc;
using NToastNotify;
using ExpenseTracker.ViewModels;

namespace ExpenseTracker.Controllers;

public class LiabilityController : Controller
{
    private readonly IAccTransactionManager _accTransactionManager;
    private readonly ILiabilityService _liabilityService;
    private readonly IToastNotification _toastNotification;
    private readonly IProvider _provider;

    public LiabilityController(IAccTransactionManager accTransactionManager, IToastNotification toastNotification,
        ILiabilityService liabilityService, IProvider provider)
    {
        _accTransactionManager = accTransactionManager;
        _toastNotification = toastNotification;
        _liabilityService = liabilityService;
        _provider = provider;
    }


// GET
    public IActionResult AddLiability()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> AddLiability(LiabilityVm vm)
    {
        try
        {
            var bankIdByLedger = await _provider.GetBankIdByLedgerId(vm.LiabilityFromLedger);
            var bankid = bankIdByLedger ?? 0;
            var liability = new LiabilityDto
            {
                LedgerId = vm.LiabilityLedger,
                BankId = bankid,
                TxnDate = vm.TxnDate,
                Amount = vm.Amount,
                Remarks = vm.Remarks,
            };
            var acctxn = new AccTransactionDto
            {
                TxnDate = vm.TxnDate,
                Amount = vm.Amount,
                Type = "Liability",
                TypeId = liability.Id,
                Remarks = vm.Remarks,
                IsJv = false,
                Details = new List<TransactionDetailDto>()
                {
                    new()
                    {
                        DrCr = DrCrEnum.Debit,
                        Amount = vm.Amount,
                        LedgerID = vm.LiabilityFromLedger
                    },
                    new()
                    {
                        DrCr = DrCrEnum.Credit,
                        Amount = vm.Amount,
                        LedgerID = vm.LiabilityLedger
                    }
                },
            };
            await _accTransactionManager.RecordLiabilityTransaction(liability, acctxn);
            _toastNotification.AddSuccessToastMessage("Liability recorded successfully");

            return RedirectToAction("LiabilityReport");
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage(e.Message);
            return View();
        }
    }

    [HttpGet]
    public async Task<IActionResult> LiabilityReport()
    {
        var report = await _liabilityService.GetAllLiabilityReportAsync();
        return View(report);
    }
}



