using System.Collections.ObjectModel;
using System.Globalization;
using Banking.Core.Models;
using Banking.Core.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Banking.Presentation.ViewModels;

/// <summary>
/// Owns form state and commands; banking rules are delegated to the injected application service.
/// </summary>
public sealed class BankingViewModel : ObservableObject
{
    private readonly IBankingService _bankingService;
    private string _customerIdInput = string.Empty;
    private string _customerNameInput = string.Empty;
    private string _customerPhoneInput = string.Empty;
    private string _accountNumberInput = string.Empty;
    private string _depositAmountInput = string.Empty;
    private string _withdrawAmountInput = string.Empty;
    private string _transferAmountInput = string.Empty;
    private CustomerType _selectedCustomerType = CustomerType.Regular;
    private AccountType _selectedAccountType = AccountType.Savings;
    private Customer? _selectedCustomer;
    private AccountItemViewModel? _depositAccount;
    private AccountItemViewModel? _withdrawAccount;
    private AccountItemViewModel? _transferFromAccount;
    private AccountItemViewModel? _transferToAccount;
    private AccountItemViewModel? _selectedAccount;
    private string _statusMessage = "Welcome. Add a customer to get started.";
    private bool _isError;

    public BankingViewModel(IBankingService bankingService)
    {
        ArgumentNullException.ThrowIfNull(bankingService);
        _bankingService = bankingService;

        AddCustomerCommand = new RelayCommand(AddCustomer);
        AddAccountCommand = new RelayCommand(AddAccount, () => SelectedCustomer is not null);
        DepositCommand = new RelayCommand(Deposit, () => DepositAccount is not null);
        WithdrawCommand = new RelayCommand(Withdraw, () => WithdrawAccount is not null);
        TransferCommand = new RelayCommand(Transfer, CanTransfer);
        RefreshData();
    }

    public ObservableCollection<Customer> Customers { get; } = [];
    public ObservableCollection<AccountItemViewModel> Accounts { get; } = [];
    public IReadOnlyList<CustomerType> CustomerTypes { get; } = Array.AsReadOnly(Enum.GetValues<CustomerType>());
    public IReadOnlyList<AccountType> AccountTypes { get; } = Array.AsReadOnly(Enum.GetValues<AccountType>());

    public IRelayCommand AddCustomerCommand { get; }
    public IRelayCommand AddAccountCommand { get; }
    public IRelayCommand DepositCommand { get; }
    public IRelayCommand WithdrawCommand { get; }
    public IRelayCommand TransferCommand { get; }

    public string CustomerIdInput
    {
        get => _customerIdInput;
        set => SetProperty(ref _customerIdInput, value ?? string.Empty);
    }

    public string CustomerNameInput
    {
        get => _customerNameInput;
        set => SetProperty(ref _customerNameInput, value ?? string.Empty);
    }

    public string CustomerPhoneInput
    {
        get => _customerPhoneInput;
        set => SetProperty(ref _customerPhoneInput, value ?? string.Empty);
    }

    public string AccountNumberInput
    {
        get => _accountNumberInput;
        set => SetProperty(ref _accountNumberInput, value ?? string.Empty);
    }

    public string DepositAmountInput
    {
        get => _depositAmountInput;
        set => SetProperty(ref _depositAmountInput, value ?? string.Empty);
    }

    public string WithdrawAmountInput
    {
        get => _withdrawAmountInput;
        set => SetProperty(ref _withdrawAmountInput, value ?? string.Empty);
    }

    public string TransferAmountInput
    {
        get => _transferAmountInput;
        set => SetProperty(ref _transferAmountInput, value ?? string.Empty);
    }

    public CustomerType SelectedCustomerType
    {
        get => _selectedCustomerType;
        set => SetProperty(ref _selectedCustomerType, value);
    }

    public AccountType SelectedAccountType
    {
        get => _selectedAccountType;
        set => SetProperty(ref _selectedAccountType, value);
    }

    public Customer? SelectedCustomer
    {
        get => _selectedCustomer;
        set
        {
            if (SetProperty(ref _selectedCustomer, value))
                AddAccountCommand.NotifyCanExecuteChanged();
        }
    }

    public AccountItemViewModel? DepositAccount
    {
        get => _depositAccount;
        set
        {
            if (SetProperty(ref _depositAccount, value))
                DepositCommand.NotifyCanExecuteChanged();
        }
    }

    public AccountItemViewModel? WithdrawAccount
    {
        get => _withdrawAccount;
        set
        {
            if (SetProperty(ref _withdrawAccount, value))
                WithdrawCommand.NotifyCanExecuteChanged();
        }
    }

    public AccountItemViewModel? TransferFromAccount
    {
        get => _transferFromAccount;
        set
        {
            if (SetProperty(ref _transferFromAccount, value))
                TransferCommand.NotifyCanExecuteChanged();
        }
    }

    public AccountItemViewModel? TransferToAccount
    {
        get => _transferToAccount;
        set
        {
            if (SetProperty(ref _transferToAccount, value))
                TransferCommand.NotifyCanExecuteChanged();
        }
    }

    public AccountItemViewModel? SelectedAccount
    {
        get => _selectedAccount;
        set => SetProperty(ref _selectedAccount, value);
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public bool IsError
    {
        get => _isError;
        private set => SetProperty(ref _isError, value);
    }

    private void AddCustomer()
    {
        if (!TryReadId(CustomerIdInput, "Customer ID", out var customerId))
            return;

        var result = _bankingService.AddCustomer(customerId, CustomerNameInput, CustomerPhoneInput, SelectedCustomerType);
        ShowResult(result);
        if (!result.Success)
            return;

        RefreshData();
        SelectedCustomer = Customers.First(customer => customer.Id == customerId);
        CustomerIdInput = string.Empty;
        CustomerNameInput = string.Empty;
        CustomerPhoneInput = string.Empty;
        SelectedCustomerType = CustomerType.Regular;
    }

    private void AddAccount()
    {
        if (SelectedCustomer is null)
        {
            ShowError("Select a customer before opening an account.");
            return;
        }

        if (!TryReadId(AccountNumberInput, "Account number", out var accountNumber))
            return;

        var result = _bankingService.AddAccount(SelectedCustomer.Id, accountNumber, SelectedAccountType);
        ShowResult(result);
        if (!result.Success)
            return;

        RefreshData();
        var account = Accounts.First(item => item.AccountNumber == accountNumber);
        SelectedAccount = account;
        DepositAccount ??= account;
        WithdrawAccount ??= account;
        TransferFromAccount ??= account;
        AccountNumberInput = string.Empty;
    }

    private void Deposit()
    {
        if (DepositAccount is null)
        {
            ShowError("Select an account for the deposit.");
            return;
        }

        if (!TryReadAmount(DepositAmountInput, out var amount))
            return;

        var result = _bankingService.Deposit(DepositAccount.AccountNumber, amount);
        ShowResult(result);
        if (result.Success)
        {
            RefreshData();
            DepositAmountInput = string.Empty;
        }
    }

    private void Withdraw()
    {
        if (WithdrawAccount is null)
        {
            ShowError("Select an account for the withdrawal.");
            return;
        }

        if (!TryReadAmount(WithdrawAmountInput, out var amount))
            return;

        var result = _bankingService.Withdraw(WithdrawAccount.AccountNumber, amount);
        ShowResult(result);
        if (result.Success)
        {
            RefreshData();
            WithdrawAmountInput = string.Empty;
        }
    }

    private bool CanTransfer() => TransferFromAccount is not null
        && TransferToAccount is not null
        && TransferFromAccount.AccountNumber != TransferToAccount.AccountNumber;

    private void Transfer()
    {
        if (TransferFromAccount is null || TransferToAccount is null)
        {
            ShowError("Select both the sending and receiving accounts.");
            return;
        }

        if (TransferFromAccount.AccountNumber == TransferToAccount.AccountNumber)
        {
            ShowError("Select two different accounts for a transfer.");
            return;
        }

        if (!TryReadAmount(TransferAmountInput, out var amount))
            return;

        var result = _bankingService.Transfer(TransferFromAccount.AccountNumber, TransferToAccount.AccountNumber, amount);
        ShowResult(result);
        if (result.Success)
        {
            RefreshData();
            TransferAmountInput = string.Empty;
        }
    }

    private bool TryReadId(string input, string label, out int id)
    {
        if (int.TryParse(input, NumberStyles.Integer, CultureInfo.CurrentCulture, out id) && id > 0)
            return true;

        ShowError($"{label} must be a positive whole number.");
        return false;
    }

    private bool TryReadAmount(string input, out decimal amount)
    {
        if (TryParseExactAmount(input, CultureInfo.CurrentCulture, out amount))
            return true;

        var example = 12.50m.ToString("0.00", CultureInfo.CurrentCulture);
        ShowError($"Enter a positive amount with no more than two decimal places and no thousands separators (for example, {example}).");
        return false;
    }

    private static bool TryParseExactAmount(string input, CultureInfo culture, out decimal amount)
    {
        amount = 0m;
        if (input.Length > 128)
            return false;

        var text = input.Trim();
        var numberFormat = culture.NumberFormat;
        if (!string.IsNullOrEmpty(numberFormat.PositiveSign)
            && text.StartsWith(numberFormat.PositiveSign, StringComparison.Ordinal))
            text = text[numberFormat.PositiveSign.Length..];

        var parts = text.Split(numberFormat.NumberDecimalSeparator, StringSplitOptions.None);
        if (parts.Length > 2)
            return false;

        var whole = parts[0];
        var fraction = parts.Length == 2 ? parts[1] : string.Empty;
        if (whole.Length + fraction.Length == 0
            || !whole.All(char.IsAsciiDigit)
            || !fraction.All(char.IsAsciiDigit))
            return false;

        // Check the text first: decimal.TryParse can round very long fractional input.
        fraction = fraction.TrimEnd('0');
        if (fraction.Length > 2)
            return false;

        const NumberStyles styles = NumberStyles.AllowLeadingWhite | NumberStyles.AllowTrailingWhite
            | NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        if (!decimal.TryParse(input, styles, culture, out amount) || amount <= 0)
            return false;

        whole = whole.TrimStart('0');
        var canonicalText = $"{(whole.Length == 0 ? "0" : whole)}.{fraction.PadRight(2, '0')}";

        // Also reject values whose cents cannot be represented at decimal's upper range.
        return amount.ToString("0.00", CultureInfo.InvariantCulture) == canonicalText;
    }

    private void ShowResult(OperationResult result)
    {
        IsError = !result.Success;
        StatusMessage = result.Message;
    }

    private void ShowError(string message)
    {
        IsError = true;
        StatusMessage = message;
    }

    private void RefreshData()
    {
        var customers = _bankingService.GetCustomers();
        foreach (var customer in customers)
        {
            if (!Customers.Any(existing => existing.Id == customer.Id))
                Customers.Add(customer);
        }

        // Preserve item identity so selectors and details keep their bindings after a transaction.
        foreach (var account in _bankingService.GetAccounts())
        {
            var existing = Accounts.FirstOrDefault(item => item.AccountNumber == account.AccountNumber);
            if (existing is not null)
            {
                existing.Refresh(account);
                continue;
            }

            var owner = customers.First(customer => customer.Id == account.CustomerId);
            Accounts.Add(new AccountItemViewModel(account, owner));
        }
    }
}
