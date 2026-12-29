using System.ComponentModel.DataAnnotations;

namespace NexScholar.PaymentGateway.Models
{
    public class GatewayTransaction
    {
        [Key]
        public string TransactionID { get; set; } = Guid.NewGuid().ToString("N");
        public string BookingRef { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public string Currency { get; set; } = "MYR";
        public string Status { get; set; } = "Pending"; // success, declined, failed, refunded
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
