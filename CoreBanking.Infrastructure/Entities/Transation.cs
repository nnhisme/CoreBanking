using System.Text.Json.Serialization;

namespace CoreBanking.Infrastructure.Entities
{
    public class Transaction
    {
        public Guid Id { get; set; }
        public decimal Amount { get; set; }
        public DateTime DateUtc { get; set; }
        public string Description { get; set; } = string.Empty;
        public Guid AccountId { get; set; }
        [JsonIgnore]
        public Account Account { get; set; } = default!;
        public TransactionType Type { get; set; }
    }

    public enum TransactionType
    {
        Deposit,
        Withdraw
    }
}