namespace CoreBanking.API.Models;

public class DepositionRequest
{
    public decimal Amount { get; set; }
}

public class WithdrawalRequest
{
    public decimal Amount { get; set; }
}

public class TransferRequest
{
    public decimal Amount { get; set; }
    public Guid TargetAccountId { get; set; }
}