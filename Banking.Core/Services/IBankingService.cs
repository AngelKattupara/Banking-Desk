using Banking.Core.Models;

namespace Banking.Core.Services;

public interface IBankingService
{
    IReadOnlyList<Customer> GetCustomers();
    IReadOnlyList<Account> GetAccounts();
    OperationResult AddCustomer(int id, string name, string phone, CustomerType type);
    OperationResult AddAccount(int customerId, int accountNumber, AccountType type);
    OperationResult Deposit(int accountNumber, decimal amount);
    OperationResult Withdraw(int accountNumber, decimal amount);
    OperationResult Transfer(int senderAccountNumber, int receiverAccountNumber, decimal amount);
}
