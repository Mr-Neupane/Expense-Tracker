using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ExpenseTracker.Constants;
using ExpenseTracker.Enums;

namespace ExpenseTracker.Models
{
    [Table("users", Schema = "public")]
    public class User : BaseEntity
    {
        [Key] public int Id { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string PasswordHash { get; set; }
        public char RecStatus { get; set; } = RecordStatusConstants.Active;
        public Status Status { get; set; } = Status.Active;
        public int? RecById { get; set; } 
    
        public DateTime RecDate { get; set; } = DateTime.Now.ToUniversalTime();
    }
}
