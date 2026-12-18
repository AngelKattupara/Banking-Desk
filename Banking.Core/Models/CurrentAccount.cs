namespace Banking.Core.Models;

public sealed class CurrentAccount(int accountNumber, int customerId) : Account(accountNumber, customerId)
{
    public override AccountType Type => AccountType.Current;
    public override int TransactionLimit => 20;
    public override decimal OverdraftLimit => 10_000m;
    protected override bool CountsDeposits => false;
}
