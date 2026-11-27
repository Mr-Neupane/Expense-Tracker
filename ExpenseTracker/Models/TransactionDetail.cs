using System.ComponentModel.DataAnnotations.Schema;
using ExpenseTracker.Enums;

namespace ExpenseTracker.Models

{
    [Table("transaction_details", Schema = "accounting")]
    public class TransactionDetail : BaseEntity
    {
        [ForeignKey(nameof(TransactionId))]
        public virtual AccTransaction AccTransaction { get; set; }
        public int TransactionId { get; set; }
        public int LedgerId { get; set; }
        public decimal DrAmount { get; set; }
        public decimal CrAmount { get; set; }
        public DrCrEnum DrCr { get; set; }
    }
}