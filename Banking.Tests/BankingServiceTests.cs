using Banking.Core.Models;
using Banking.Core.Repositories;
using Banking.Core.Services;

namespace Banking.Tests;

public sealed class BankingServiceTests
{
    [Fact]
    public void NewRepositoriesStartEmpty()
    {
        var service = new BankingService(new InMemoryCustomerRepository(), new InMemoryAccountRepository());

        Assert.Empty(service.GetCustomers());
        Assert.Empty(service.GetAccounts());
    }

    [Fact]
    public void AccountCreationUsesTheRequestedSubtypeAndCustomer()
    {
        var service = BankingTestFactory.CreateService();
        Assert.True(service.AddCustomer(2, "Second Customer", "8765432109", CustomerType.Premium).Success);

        Assert.True(service.AddAccount(2, 1001, AccountType.Savings).Success);
        Assert.True(service.AddAccount(1, 1002, AccountType.Current).Success);

        var savings = Assert.IsType<SavingsAccount>(service.GetAccounts()[0]);
        var current = Assert.IsType<CurrentAccount>(service.GetAccounts()[1]);
        Assert.Equal(2, savings.CustomerId);
        Assert.Equal(1, current.CustomerId);
        Assert.Equal(5, savings.TransactionLimit);
        Assert.Equal(20, current.TransactionLimit);
        Assert.Equal(10_000m, current.OverdraftLimit);
        Assert.Equal(0m, savings.Balance);
    }

    [Fact]
    public void DuplicateCustomerDoesNotReplaceTheOriginal()
    {
        var service = BankingTestFactory.CreateService();

        var result = service.AddCustomer(1, "Replacement", "8765432109", CustomerType.Vip);

        Assert.False(result.Success);
        Assert.Equal("Demo Customer", Assert.Single(service.GetCustomers()).Name);
    }

    [Fact]
    public void DuplicateAccountDoesNotReplaceItsBalanceOrType()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        Assert.True(service.Deposit(1001, 100m).Success);

        var result = service.AddAccount(1, 1001, AccountType.Savings);

        Assert.False(result.Success);
        Assert.Same(account, Assert.Single(service.GetAccounts()));
        Assert.Equal(100m, account.Balance);
        Assert.IsType<CurrentAccount>(account);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveCustomerIdsAreRejected(int id)
    {
        var service = BankingTestFactory.CreateService();

        Assert.False(service.AddCustomer(id, "Customer", "9876543210", CustomerType.Regular).Success);
        Assert.Single(service.GetCustomers());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void NonPositiveAccountNumbersAreRejected(int number)
    {
        var service = BankingTestFactory.CreateService();

        Assert.False(service.AddAccount(1, number, AccountType.Savings).Success);
        Assert.Empty(service.GetAccounts());
    }

    [Fact]
    public void AccountRequiresAnExistingCustomer()
    {
        var service = BankingTestFactory.CreateService();

        Assert.False(service.AddAccount(999, 1001, AccountType.Savings).Success);
        Assert.Empty(service.GetAccounts());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void CustomerNameIsRequired(string name)
    {
        var service = BankingTestFactory.CreateService();

        Assert.False(service.AddCustomer(2, name, "9876543210", CustomerType.Regular).Success);
        Assert.Single(service.GetCustomers());
    }

    [Theory]
    [InlineData("")]
    [InlineData("1234")]
    [InlineData("1234567890123456")]
    [InlineData("abcdefghij")]
    public void InvalidPhoneNumbersAreRejected(string phone)
    {
        var service = BankingTestFactory.CreateService();

        Assert.False(service.AddCustomer(2, "Customer", phone, CustomerType.Regular).Success);
        Assert.Single(service.GetCustomers());
    }

    [Fact]
    public void FormattedPhoneNumberIsNormalized()
    {
        var service = BankingTestFactory.CreateService();

        Assert.True(service.AddCustomer(2, "Customer", "+91 98765-43210", CustomerType.Regular).Success);

        Assert.Equal("919876543210", service.GetCustomers().Single(customer => customer.Id == 2).Phone);
    }

    [Fact]
    public void UndefinedAccountAndCustomerTypesAreRejected()
    {
        var service = BankingTestFactory.CreateService();

        Assert.False(service.AddCustomer(2, "Customer", "9876543210", (CustomerType)999).Success);
        Assert.False(service.AddAccount(1, 1001, (AccountType)999).Success);
        Assert.Single(service.GetCustomers());
        Assert.Empty(service.GetAccounts());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("1.001")]
    public void InvalidAmountsCannotChangeBalancesOrTransactionCounts(string input)
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        Assert.True(service.Deposit(1001, 100m).Success);
        var amount = decimal.Parse(input, System.Globalization.CultureInfo.InvariantCulture);

        Assert.False(service.Deposit(1001, amount).Success);
        Assert.False(service.Withdraw(1001, amount).Success);
        Assert.False(service.Transfer(1001, 1002, amount).Success);

        Assert.Equal(100m, sender.Balance);
        Assert.Equal(1, sender.TransactionCount);
        Assert.Equal(0m, receiver.Balance);
        Assert.Equal(0, receiver.TransactionCount);
    }

    [Fact]
    public void DecimalAmountsRetainExactCents()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);

        Assert.True(service.Deposit(1001, 0.1m).Success);
        Assert.True(service.Deposit(1001, 0.2m).Success);

        Assert.Equal(0.3m, account.Balance);
    }

    [Fact]
    public void SavingsTransactionLimitRejectsTheSixthSuccessfulOperation()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        for (var index = 0; index < 5; index++)
        {
            Assert.True(service.Deposit(1001, 10m).Success);
        }

        Assert.False(service.Deposit(1001, 10m).Success);
        Assert.False(service.Withdraw(1001, 1m).Success);
        Assert.Equal(50m, account.Balance);
        Assert.Equal(5, account.TransactionCount);
    }

    [Fact]
    public void FailedSavingsWithdrawalAndTransferDoNotConsumeQuota()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        Assert.True(service.Deposit(1001, 10m).Success);

        Assert.False(service.Withdraw(1001, 11m).Success);
        Assert.False(service.Transfer(1001, 1002, 11m).Success);

        Assert.Equal(10m, sender.Balance);
        Assert.Equal(1, sender.TransactionCount);
        Assert.Equal(0m, receiver.Balance);
    }

    [Fact]
    public void CurrentAccountCanUseExactlyItsOverdraftLimit()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);

        Assert.True(service.Withdraw(1001, 10_000m).Success);
        Assert.False(service.Withdraw(1001, 0.01m).Success);

        Assert.Equal(-10_000m, account.Balance);
        Assert.Equal(1, account.TransactionCount);
    }

    [Fact]
    public void CurrentDepositsDoNotConsumeTheOutgoingTransactionLimit()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        for (var index = 0; index < 21; index++)
        {
            Assert.True(service.Deposit(1001, 10m).Success);
        }

        Assert.Equal(0, account.TransactionCount);
        for (var index = 0; index < 20; index++)
        {
            Assert.True(service.Withdraw(1001, 1m).Success);
        }

        Assert.False(service.Withdraw(1001, 1m).Success);
        Assert.True(service.Deposit(1001, 1m).Success);
        Assert.Equal(191m, account.Balance);
        Assert.Equal(20, account.TransactionCount);
    }

    [Fact]
    public void TransferConservesMoneyAndCountsOnlyTheSenderOperation()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Savings);
        Assert.True(service.Deposit(1001, 100m).Success);

        Assert.True(service.Transfer(1001, 1002, 25.50m).Success);

        Assert.Equal(74.50m, sender.Balance);
        Assert.Equal(25.50m, receiver.Balance);
        Assert.Equal(100m, sender.Balance + receiver.Balance);
        Assert.Equal(2, sender.TransactionCount);
        Assert.Equal(0, receiver.TransactionCount);
    }

    [Fact]
    public void IncomingTransferCanCreditASavingsAccountAtItsTransactionLimit()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Savings);
        Assert.True(service.Deposit(1001, 100m).Success);
        for (var index = 0; index < 5; index++)
        {
            Assert.True(service.Deposit(1002, 1m).Success);
        }

        Assert.True(service.Transfer(1001, 1002, 25m).Success);

        Assert.Equal(75m, sender.Balance);
        Assert.Equal(30m, receiver.Balance);
        Assert.Equal(5, receiver.TransactionCount);
    }

    [Fact]
    public void TransferCanUseCurrentAccountOverdraftWithoutExceedingIt()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Savings);

        Assert.True(service.Transfer(1001, 1002, 10_000m).Success);
        Assert.False(service.Transfer(1001, 1002, 0.01m).Success);

        Assert.Equal(-10_000m, sender.Balance);
        Assert.Equal(10_000m, receiver.Balance);
        Assert.Equal(1, sender.TransactionCount);
    }

    [Fact]
    public void SelfTransferFailsWithoutConsumingQuota()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        Assert.True(service.Deposit(1001, 100m).Success);

        Assert.False(service.Transfer(1001, 1001, 10m).Success);

        Assert.Equal(100m, account.Balance);
        Assert.Equal(1, account.TransactionCount);
    }

    [Fact]
    public void UnknownAccountsFailWithoutChangingAnExistingAccount()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        Assert.True(service.Deposit(1001, 100m).Success);

        Assert.False(service.Deposit(9999, 10m).Success);
        Assert.False(service.Withdraw(9999, 10m).Success);
        Assert.False(service.Transfer(1001, 9999, 10m).Success);
        Assert.False(service.Transfer(9999, 1001, 10m).Success);

        Assert.Equal(100m, account.Balance);
        Assert.Equal(1, account.TransactionCount);
    }

    [Fact]
    public void TransferPastSenderTransactionLimitDoesNotCreditReceiver()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        for (var index = 0; index < 5; index++)
        {
            Assert.True(service.Deposit(1001, 10m).Success);
        }

        Assert.False(service.Transfer(1001, 1002, 1m).Success);

        Assert.Equal(50m, sender.Balance);
        Assert.Equal(0m, receiver.Balance);
        Assert.Equal(5, sender.TransactionCount);
    }

    [Fact]
    public void DepositOverflowFailsWithoutChangingTheBalance()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        Assert.True(service.Deposit(1001, decimal.MaxValue).Success);

        Assert.False(service.Deposit(1001, 1m).Success);

        Assert.Equal(decimal.MaxValue, account.Balance);
        Assert.Equal(0, account.TransactionCount);
    }

    [Fact]
    public void ReceiverOverflowIsDetectedBeforeTheSenderIsDebited()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        Assert.True(service.Deposit(1001, 100m).Success);
        Assert.True(service.Deposit(1002, decimal.MaxValue).Success);

        Assert.False(service.Transfer(1001, 1002, 1m).Success);

        Assert.Equal(100m, sender.Balance);
        Assert.Equal(decimal.MaxValue, receiver.Balance);
        Assert.Equal(0, sender.TransactionCount);
        Assert.Equal(0, receiver.TransactionCount);
    }

    [Fact]
    public void HugeDepositCannotSilentlyRoundAwayAnExistingCent()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        Assert.True(service.Deposit(1001, 0.01m).Success);

        Assert.False(service.Deposit(1001, decimal.MaxValue).Success);

        Assert.Equal(0.01m, account.Balance);
        Assert.Equal(0, account.TransactionCount);
    }

    [Fact]
    public void HugeTransferCannotRoundAwayTheReceiversExistingCent()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        Assert.True(service.Deposit(1001, decimal.MaxValue).Success);
        Assert.True(service.Deposit(1002, 0.01m).Success);

        Assert.False(service.Transfer(1001, 1002, decimal.MaxValue).Success);

        Assert.Equal(decimal.MaxValue, sender.Balance);
        Assert.Equal(0.01m, receiver.Balance);
        Assert.Equal(0, sender.TransactionCount);
        Assert.Equal(0, receiver.TransactionCount);
    }

    [Fact]
    public void TinyWithdrawalCannotReportSuccessWithoutChangingAHugeBalance()
    {
        var service = BankingTestFactory.CreateService();
        var account = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        Assert.True(service.Deposit(1001, decimal.MaxValue).Success);

        Assert.False(service.Withdraw(1001, 0.01m).Success);

        Assert.Equal(decimal.MaxValue, account.Balance);
        Assert.Equal(0, account.TransactionCount);
    }

    [Fact]
    public void TinyTransferCannotCreditTheReceiverWithoutDebitingAHugeBalance()
    {
        var service = BankingTestFactory.CreateService();
        var sender = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var receiver = BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        Assert.True(service.Deposit(1001, decimal.MaxValue).Success);

        Assert.False(service.Transfer(1001, 1002, 0.01m).Success);

        Assert.Equal(decimal.MaxValue, sender.Balance);
        Assert.Equal(0m, receiver.Balance);
        Assert.Equal(0, sender.TransactionCount);
        Assert.Equal(0, receiver.TransactionCount);
    }
}
