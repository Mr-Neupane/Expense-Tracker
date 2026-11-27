using ExpenseTracker.Dtos;

namespace ExpenseTracker.ViewModels;

public class LedgerStatementPageVm
{
    public DateTime DateFrom { get; set; }
    public DateTime DateTo { get; set; }
    public int LedgerId { get; set; }

    public List<LedgerstatementVm> Statements { get; set; }
}

public class LedgerstatementVm
{
    // public DateTime DateFrom { get; set; }
    // public DateTime DateTo { get; set; }
    // public int LedgerId { get; set; }
    public List<int> ReportLedgerId { get; set; }

    public decimal ClosingBalance { get; set; }
    public decimal OpeningBalance { get; set; }

    public List<LedgerStatement> LedgerStatements { get; set; }
}

