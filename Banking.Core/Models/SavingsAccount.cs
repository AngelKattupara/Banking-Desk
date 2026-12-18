namespace Banking.Core.Models;

public sealed class SavingsAccount(int accountNumber, int customerId) : Account(accountNumber, customerId)
{
    public override AccountType Type => AccountType.Savings;
    public override int TransactionLimit => 5;
    public override decimal OverdraftLimit => 0m;
    protected override bool CountsDeposits => true;
}
