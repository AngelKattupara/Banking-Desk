using Banking.Core.Models;
using Banking.Core.Repositories;
using Banking.Core.Services;

namespace Banking.Tests;

internal static class BankingTestFactory
{
    public static BankingService CreateService()
    {
        var service = new BankingService(new InMemoryCustomerRepository(), new InMemoryAccountRepository());
        Assert.True(service.AddCustomer(1, "Demo Customer", "9876543210", CustomerType.Regular).Success);
        return service;
    }

    public static Account AddAccount(BankingService service, int number, AccountType type)
    {
        Assert.True(service.AddAccount(1, number, type).Success);
        return service.GetAccounts().Single(account => account.AccountNumber == number);
    }
}
