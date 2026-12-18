using Banking.Core.Services;

namespace Banking.Core.Models;

/// <summary>
/// Owns monetary invariants. All checks finish before balances or counters change.
/// The in-memory application invokes these operations on its single UI thread.
/// </summary>
public abstract class Account
{
    protected Account(int accountNumber, int customerId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(accountNumber);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(customerId);
        AccountNumber = accountNumber;
        CustomerId = customerId;
    }

    public int AccountNumber { get; }
    public int CustomerId { get; }
    public decimal Balance { get; private set; }
    public int TransactionCount { get; private set; }
    public abstract AccountType Type { get; }
    public abstract int TransactionLimit { get; }
    public abstract decimal OverdraftLimit { get; }
    protected abstract bool CountsDeposits { get; }

    public OperationResult Deposit(decimal amount)
    {
        var error = ValidateAmount(amount);
        if (error is not null)
        {
            return OperationResult.Fail(error);
        }

        if (CountsDeposits && TransactionCount >= TransactionLimit)
        {
            return OperationResult.Fail("Transaction limit reached for this session.");
        }

        decimal updatedBalance;
        try
        {
            updatedBalance = checked(Balance + amount);
            if (checked(updatedBalance - Balance) != amount || checked(updatedBalance - amount) != Balance)
            {
                return OperationResult.Fail("This deposit cannot be represented exactly at the current balance.");
            }
        }
        catch (OverflowException)
        {
            return OperationResult.Fail("This deposit would exceed the supported balance.");
        }

        Balance = updatedBalance;
        if (CountsDeposits)
        {
            TransactionCount++;
        }

        return OperationResult.Ok("Deposit successful.");
    }

    public OperationResult Withdraw(decimal amount)
    {
        var validation = ValidateDebit(amount, out var updatedBalance);
        if (!validation.Success)
        {
            return validation;
        }

        Balance = updatedBalance;
        TransactionCount++;
        return OperationResult.Ok("Withdrawal successful.");
    }

    public OperationResult Transfer(Account target, decimal amount)
    {
        if (target is null)
        {
            return OperationResult.Fail("Select a receiving account.");
        }

        if (AccountNumber == target.AccountNumber)
        {
            return OperationResult.Fail("Sender and receiver accounts must be different.");
        }

        var validation = ValidateDebit(amount, out var senderBalance);
        if (!validation.Success)
        {
            return validation;
        }

        decimal receiverBalance;
        try
        {
            receiverBalance = checked(target.Balance + amount);
            if (checked(receiverBalance - target.Balance) != amount || checked(receiverBalance - amount) != target.Balance)
            {
                return OperationResult.Fail("This transfer cannot be represented exactly at the receiver's balance.");
            }
        }
        catch (OverflowException)
        {
            return OperationResult.Fail("This transfer would exceed the receiver's supported balance.");
        }

        // Receiving a transfer does not use the receiver's operation allowance.
        // Neither account is changed until both resulting balances are valid.
        Balance = senderBalance;
        target.Balance = receiverBalance;
        TransactionCount++;
        return OperationResult.Ok("Transfer successful.");
    }

    private OperationResult ValidateDebit(decimal amount, out decimal updatedBalance)
    {
        updatedBalance = Balance;
        var error = ValidateAmount(amount);
        if (error is not null)
        {
            return OperationResult.Fail(error);
        }

        if (TransactionCount >= TransactionLimit)
        {
            return OperationResult.Fail("Transaction limit reached for this session.");
        }

        try
        {
            updatedBalance = checked(Balance - amount);
            if (checked(Balance - updatedBalance) != amount || checked(updatedBalance + amount) != Balance)
            {
                return OperationResult.Fail("This amount cannot be represented exactly at the current balance.");
            }
        }
        catch (OverflowException)
        {
            return OperationResult.Fail("Insufficient available balance.");
        }

        if (updatedBalance < -OverdraftLimit)
        {
            return OperationResult.Fail("Insufficient available balance.");
        }

        return OperationResult.Ok(string.Empty);
    }

    private static string? ValidateAmount(decimal amount)
    {
        if (amount <= 0)
        {
            return "Amount must be greater than zero.";
        }

        return decimal.Round(amount, 2) != amount
            ? "Amount must have no more than two decimal places."
            : null;
    }
}
