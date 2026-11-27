using ExpenseTracker.Constants;
using ExpenseTracker.Dtos;
using ExpenseTracker.Enums;
using ExpenseTracker.Repository;
using ExpenseTracker.Models;
using Microsoft.AspNetCore.Mvc;
using ExpenseTracker.ViewModels;
using ExpenseTracker.Providers;
using ExpenseTracker.Providers.Interfaces;
using ExpenseTracker.Services.Interface;
using Microsoft.EntityFrameworkCore;
using NToastNotify;

namespace ExpenseTracker.Controllers;

public class LedgerController : Controller
{
    private readonly ILedgerRepo _ledgerRepo;
    private readonly ICoaLedgerRepo _coaLedgerRepo;
    private readonly ILedgerService _ledgerService;
    private readonly IToastNotification _toastNotification;
    private readonly IProvider _provider;
    private readonly IParentLedgerProvider _parentLedgerProvider;

    public LedgerController(ILedgerRepo ledgerRepo, ICoaLedgerRepo coaLedgerRepo,
        IToastNotification toastNotification, ILedgerService ledgerService, IProvider provider, IParentLedgerProvider parentLedgerProvider)
    {
        _ledgerRepo = ledgerRepo;
        _coaLedgerRepo = coaLedgerRepo;
        _toastNotification = toastNotification;
        _ledgerService = ledgerService;
        _provider = provider;
        _parentLedgerProvider = parentLedgerProvider;
    }


    [HttpGet]
    public async Task<IActionResult> CreateLedger()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateLedger(LedgerVm vm)
    {
        try
        {
            var exists = await _ledgerRepo.AnyAsync(x => x.LedgerName == vm.LedgerName);
            if (!exists)
            {
                await _ledgerService.AddLedgerAsync(new LedgerDto
                {
                    Name = vm.LedgerName,
                    ParentId = vm.ParentId,
                    SubParentId = vm.SubParentId,
                });
                _toastNotification.AddSuccessToastMessage($"{vm.LedgerName} created successfully");
                return RedirectToAction("LedgerReport");
            }
            else
            {
                _toastNotification.AddErrorToastMessage($"Ledger with name {vm.LedgerName} already exists.");
                return View();
            }
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage("Error creating ledger." + e.Message);
            return View();
        }
    }


    [HttpGet]
    public async Task<IActionResult> EditLedger(int ledgerId)
    {
        var lQuery = _ledgerRepo.GetBaseQueryable();
        var cQuery = _coaLedgerRepo.GetBaseQueryable();

        var res = await (from l in lQuery
            join pl in lQuery on l.SubParentId equals pl.Id
            join c in cQuery on pl.ParentId equals c.Id
            where l.Id == ledgerId && l.Status == Status.Active && l.SubParentId != LedgerConstants.BankAccount
            select new EditLedgerVM
            {
                LedgerId = l.Id,
                Code = l.Code,
                LedgerName = l.LedgerName,
                ParentName = c.Name,
                SubParentName = pl.LedgerName
            }).FirstOrDefaultAsync();

        if (res != null)
        {
            return View(res);
        }

        else
        {
            _toastNotification.AddAlertToastMessage("Ledger not found");
            return RedirectToAction("LedgerReport");
        }
    }

    [HttpPost]
    public async Task<IActionResult> EditLedger(EditLedgerVM vm)
    {
        var existing = await _ledgerRepo.AnyAsync(x => x.Id != vm.LedgerId && x.LedgerName.Trim() == vm.LedgerName.Trim());
        if (existing)
        {
            _toastNotification.AddErrorToastMessage($"{vm.LedgerName} ledger already exists");
            return View(vm);
        }
        else
        {
            try
            {
                var edit = new EditLedgerDto
                {
                    LedgerId = vm.LedgerId,
                    LedgerName = vm.LedgerName,
                };
                await _ledgerService.EditLedgerAsync(edit);
                _toastNotification.AddSuccessToastMessage("Ledger edited successfully");
                return RedirectToAction("LedgerReport");
            }
            catch (Exception e)
            {
                _toastNotification.AddErrorToastMessage("Error editing ledger." + e.Message);
                return View(vm);
            }
        }
    }

    public async Task<IActionResult> LedgerReport()
    {
        var res = await _ledgerService.GetLedgerReportAsync();
        return View(res);
    }


    [HttpGet]
    public IActionResult CreateParentLedger()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> CreateParentLedger(ParentledgerVm vm)
    {
        var validateLedgerCode = await _provider.ValidateLedgerCode(vm.ParentCode);

        try
        {
            if (validateLedgerCode)
            {
                _toastNotification.AddInfoToastMessage("Ledger code already exists");
                return View(vm);
            }
            else
            {
                await _ledgerService.AddLedgerAsync(new LedgerDto
                {
                    Name = vm.ParentLedgerName,
                    ParentId = vm.ParentId,
                    SubParentId = vm.SubParentId,
                    IsParent = true,
                    Code = vm.ParentCode
                });
                _toastNotification.AddSuccessToastMessage("Parent ledger added successfully");
                return RedirectToAction("ParentLedgerReport");
            }
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage("Error creating parent ledger." + e.Message);
            return View();
        }
    }


    [HttpGet]
    public async Task<IActionResult> ParentLedgerReport()
    {
        var res = await _parentLedgerProvider.GetParentLedgerReport();
        return View(res);
    }

    [HttpGet]
    public IActionResult LedgerStatement()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> LedgerStatement(LedgerStatementPageVm vm)
    {
        var dto = new LedgerStatementDto
        {
            LedgerId = vm.LedgerId,
            DateFrom = vm.DateFrom,
            DateTo = vm.DateTo,
        };
        var report = await _ledgerService.GetLedgerStatementsAsync(dto);

        var res = new LedgerStatementPageVm
        {
            DateFrom = vm.DateFrom,
            DateTo = vm.DateTo,
            LedgerId = vm.LedgerId,
            Statements = report.Select(d => new LedgerstatementVm
            {
                ReportLedgerId = d.LedgerId,
                ClosingBalance = d.ClosingBalance,
                OpeningBalance = d.OpeningBalance,
                LedgerStatements = new List<LedgerStatement>()
                {
                    new()
                    {
                        TransactionID = d.TransactionID,
                        LedgerId = d.LedgerId,
                        LedgerName = d.LedgerName,
                        DrAmount = d.DrAmount,
                        VoucherNo = d.VoucherNo,
                        CrAmount = d.CrAmount,
                        TxnDate = d.TxnDate,
                    }
                }
            }).ToList()
        };
        if (res.Statements.Any())
        {
            return View(res);
        }
        else
        {
            _toastNotification.AddAlertToastMessage("No statements found");
            return View();
        }
    }

    [HttpGet]
    public async Task<RedirectToActionResult> DeactivateLedger(int ledgerId)
    {
        try
        {
            bool res = await _ledgerService.DeactivateLedgerAsync(ledgerId);
            if (res)
            {
                _toastNotification.AddSuccessToastMessage("Ledger deactivated successfully");
            }
            else
            {
                _toastNotification.AddErrorToastMessage("Error deactivating ledger. Ledger may have balance.");
            }
            return RedirectToAction("LedgerReport");
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage("Error deactivating ledger." + e.Message);
            return RedirectToAction("LedgerReport");
        }
    }

    public async Task<RedirectToActionResult> ActivateLedger(int ledgerId)
    {
        try
        {
            await _ledgerService.ActivateLedgerAsync(ledgerId);
            _toastNotification.AddSuccessToastMessage("Ledger activated successfully");
            return RedirectToAction("LedgerReport");
        }
        catch (Exception e)
        {
            _toastNotification.AddErrorToastMessage("Error activating ledger." + e.Message);
            return RedirectToAction("LedgerReport");
        }
    }

    public IActionResult GetSubParents(int parentId)
    {
        var res = _ledgerRepo.GetBaseQueryable()
            .Where(x => x.Id != LedgerConstants.BankAccount && x.ParentId == parentId)
            .ToList();
        var jsonRes = res.Select(x => new
            { ledgername = x.LedgerName, id = x.Id });
        return Json(jsonRes);
    }
}




