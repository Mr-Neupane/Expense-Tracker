using System.ComponentModel.DataAnnotations.Schema;

namespace ExpenseTracker.Models;

[Table("income", Schema = "accounting")]
public class Income : BaseEntity
{
    public int LedgerId { get; set; }
    public decimal DrAmount { get; set; }
    public decimal CrAmount { get; set; }
    public DateTime TxnDate { get; set; }
}