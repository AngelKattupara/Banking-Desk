using Banking.Core.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Banking.Presentation.ViewModels;

/// <summary>
/// A bindable projection of a domain account. Domain objects remain independent of UI notifications.
/// </summary>
public sealed class AccountItemViewModel : ObservableObject
{
    private decimal _balance;
    private int _transactionCount;

    public AccountItemViewModel(Account account, Customer customer)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(customer);

        AccountNumber = account.AccountNumber;
        CustomerId = account.CustomerId;
        CustomerName = customer.Name;
        CustomerPhone = customer.Phone;
        CustomerType = customer.Type;
        Type = account.Type;
        TransactionLimit = account.TransactionLimit;
        OverdraftLimit = account.OverdraftLimit;
        Refresh(account);
    }

    public int AccountNumber { get; }
    public int CustomerId { get; }
    public string CustomerName { get; }
    public string CustomerPhone { get; }
    public CustomerType CustomerType { get; }
    public AccountType Type { get; }
    public int TransactionLimit { get; }
    public decimal OverdraftLimit { get; }

    public decimal Balance
    {
        get => _balance;
        private set
        {
            if (SetProperty(ref _balance, value))
                OnPropertyChanged(nameof(AvailableFunds));
        }
    }

    public int TransactionCount
    {
        get => _transactionCount;
        private set => SetProperty(ref _transactionCount, value);
    }

    // Inputs cannot represent amounts beyond decimal.MaxValue, even when overdraft is available.
    public decimal AvailableFunds => Balance > decimal.MaxValue - OverdraftLimit
        ? decimal.MaxValue
        : Balance + OverdraftLimit;

    internal void Refresh(Account account)
    {
        Balance = account.Balance;
        TransactionCount = account.TransactionCount;
    }
}
