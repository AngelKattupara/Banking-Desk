using Banking.Core.Models;
using Banking.Core.Repositories;

namespace Banking.Core.Services;

public sealed class BankingService : IBankingService
{
    private readonly ICustomerRepository _customers;
    private readonly IAccountRepository _accounts;

    public BankingService(ICustomerRepository customers, IAccountRepository accounts)
    {
        ArgumentNullException.ThrowIfNull(customers);
        ArgumentNullException.ThrowIfNull(accounts);
        _customers = customers;
        _accounts = accounts;
    }

    public IReadOnlyList<Customer> GetCustomers() => _customers.GetAll();
    public IReadOnlyList<Account> GetAccounts() => _accounts.GetAll();

    public OperationResult AddCustomer(int id, string name, string phone, CustomerType type)
    {
        var error = CustomerInput.Validate(id, name, phone, type, out var normalizedName, out var normalizedPhone);
        if (error is not null)
        {
            return OperationResult.Fail(error);
        }

        var customer = new Customer(id, normalizedName, normalizedPhone, type);
        return _customers.Add(customer)
            ? OperationResult.Ok("Customer added successfully.")
            : OperationResult.Fail("A customer with this ID already exists.");
    }

    public OperationResult AddAccount(int customerId, int accountNumber, AccountType type)
    {
        if (accountNumber <= 0)
        {
            return OperationResult.Fail("Account number must be a positive number.");
        }

        if (_customers.GetById(customerId) is null)
        {
            return OperationResult.Fail("Select an existing customer for this account.");
        }

        if (!Enum.IsDefined(type))
        {
            return OperationResult.Fail("Select a valid account type.");
        }

        Account account = type switch
        {
            AccountType.Savings => new SavingsAccount(accountNumber, customerId),
            AccountType.Current => new CurrentAccount(accountNumber, customerId),
            _ => throw new InvalidOperationException("Unsupported account type.")
        };

        return _accounts.Add(account)
            ? OperationResult.Ok("Account opened successfully.")
            : OperationResult.Fail("An account with this number already exists.");
    }

    public OperationResult Deposit(int accountNumber, decimal amount) =>
        _accounts.GetByNumber(accountNumber)?.Deposit(amount)
        ?? OperationResult.Fail("Select an existing account for the deposit.");

    public OperationResult Withdraw(int accountNumber, decimal amount) =>
        _accounts.GetByNumber(accountNumber)?.Withdraw(amount)
        ?? OperationResult.Fail("Select an existing account for the withdrawal.");

    public OperationResult Transfer(int senderAccountNumber, int receiverAccountNumber, decimal amount)
    {
        var sender = _accounts.GetByNumber(senderAccountNumber);
        var receiver = _accounts.GetByNumber(receiverAccountNumber);
        if (sender is null || receiver is null)
        {
            return OperationResult.Fail("Select existing sender and receiver accounts.");
        }

        return sender.Transfer(receiver, amount);
    }
}
