using System.Globalization;
using Banking.Core.Models;
using Banking.Core.Services;
using Banking.Presentation.ViewModels;

namespace Banking.Tests;

public sealed class BankingViewModelTests
{
    [Fact]
    public void WithdrawalUsesItsOwnSelectionRatherThanTheDepositSelection()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        Assert.True(service.Deposit(1001, 100m).Success);
        Assert.True(service.Deposit(1002, 200m).Success);
        var viewModel = new BankingViewModel(service);
        viewModel.DepositAccount = viewModel.Accounts.Single(account => account.AccountNumber == 1001);
        viewModel.WithdrawAccount = viewModel.Accounts.Single(account => account.AccountNumber == 1002);
        viewModel.WithdrawAmountInput = Money(25m);

        viewModel.WithdrawCommand.Execute(null);

        Assert.False(viewModel.IsError);
        Assert.Equal(100m, viewModel.DepositAccount.Balance);
        Assert.Equal(175m, viewModel.WithdrawAccount.Balance);
    }

    [Fact]
    public void FailedWithdrawalReportsAnErrorAndKeepsTheEnteredAmount()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        var viewModel = new BankingViewModel(service);
        viewModel.WithdrawAccount = Assert.Single(viewModel.Accounts);
        viewModel.WithdrawAmountInput = Money(25m);

        viewModel.WithdrawCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.False(string.IsNullOrWhiteSpace(viewModel.StatusMessage));
        Assert.Equal(Money(25m), viewModel.WithdrawAmountInput);
        Assert.Equal(0m, viewModel.WithdrawAccount.Balance);
        Assert.Equal(0, viewModel.WithdrawAccount.TransactionCount);
    }

    [Fact]
    public void FailedTransferReportsFailureAndPreservesBothBalances()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        var viewModel = new BankingViewModel(service);
        viewModel.TransferFromAccount = viewModel.Accounts[0];
        viewModel.TransferToAccount = viewModel.Accounts[1];
        viewModel.TransferAmountInput = Money(10m);

        viewModel.TransferCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.False(string.IsNullOrWhiteSpace(viewModel.StatusMessage));
        Assert.Equal(Money(10m), viewModel.TransferAmountInput);
        Assert.Equal(0m, viewModel.TransferFromAccount.Balance);
        Assert.Equal(0m, viewModel.TransferToAccount.Balance);
    }

    [Fact]
    public void TransferRefreshesBothBalancesWithoutReplacingSelectedItems()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        BankingTestFactory.AddAccount(service, 1002, AccountType.Savings);
        Assert.True(service.Deposit(1001, 100m).Success);
        var viewModel = new BankingViewModel(service);
        var sender = viewModel.Accounts[0];
        var receiver = viewModel.Accounts[1];
        viewModel.TransferFromAccount = sender;
        viewModel.TransferToAccount = receiver;
        viewModel.SelectedAccount = receiver;
        viewModel.DepositAccount = sender;
        viewModel.WithdrawAccount = receiver;
        viewModel.TransferAmountInput = Money(25.50m);
        var changedProperties = new List<string?>();
        receiver.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        viewModel.TransferCommand.Execute(null);

        Assert.False(viewModel.IsError);
        Assert.Equal(74.50m, sender.Balance);
        Assert.Equal(25.50m, receiver.Balance);
        Assert.Same(sender, viewModel.TransferFromAccount);
        Assert.Same(receiver, viewModel.TransferToAccount);
        Assert.Same(receiver, viewModel.SelectedAccount);
        Assert.Same(sender, viewModel.DepositAccount);
        Assert.Same(receiver, viewModel.WithdrawAccount);
        Assert.Same(sender, viewModel.Accounts[0]);
        Assert.Same(receiver, viewModel.Accounts[1]);
        Assert.Contains(nameof(AccountItemViewModel.Balance), changedProperties);
        Assert.Equal(string.Empty, viewModel.TransferAmountInput);
    }

    [Fact]
    public void CreatingAnAccountUsesTheSelectedCustomer()
    {
        var service = BankingTestFactory.CreateService();
        Assert.True(service.AddCustomer(2, "Second Customer", "8765432109", CustomerType.Premium).Success);
        var viewModel = new BankingViewModel(service)
        {
            AccountNumberInput = "1001",
            SelectedAccountType = AccountType.Current
        };
        viewModel.SelectedCustomer = viewModel.Customers.Single(customer => customer.Id == 2);

        viewModel.AddAccountCommand.Execute(null);

        Assert.False(viewModel.IsError);
        var account = Assert.Single(viewModel.Accounts);
        Assert.Equal(2, account.CustomerId);
        Assert.Equal("Second Customer", account.CustomerName);
        Assert.Equal("8765432109", account.CustomerPhone);
        Assert.Equal(CustomerType.Premium, account.CustomerType);
        Assert.Equal(AccountType.Current, account.Type);
        Assert.Same(account, viewModel.SelectedAccount);
        Assert.Equal(string.Empty, viewModel.AccountNumberInput);
    }

    [Fact]
    public void SuccessfulCustomerCreationRefreshesTheListAndSelectsTheNewCustomer()
    {
        var service = BankingTestFactory.CreateService();
        var viewModel = new BankingViewModel(service)
        {
            CustomerIdInput = "2",
            CustomerNameInput = "New Customer",
            CustomerPhoneInput = "8765432109",
            SelectedCustomerType = CustomerType.Vip
        };

        viewModel.AddCustomerCommand.Execute(null);

        Assert.False(viewModel.IsError);
        Assert.Equal(2, viewModel.Customers.Count);
        Assert.Equal(2, viewModel.SelectedCustomer?.Id);
        Assert.Equal(CustomerType.Vip, viewModel.SelectedCustomer?.Type);
        Assert.Equal(string.Empty, viewModel.CustomerIdInput);
        Assert.Equal(string.Empty, viewModel.CustomerNameInput);
        Assert.Equal(string.Empty, viewModel.CustomerPhoneInput);
    }

    [Fact]
    public void DuplicateCustomerDoesNotClearTheFormOrDisplaySuccess()
    {
        var viewModel = new BankingViewModel(BankingTestFactory.CreateService())
        {
            CustomerIdInput = "1",
            CustomerNameInput = "Duplicate Customer",
            CustomerPhoneInput = "8765432109"
        };

        viewModel.AddCustomerCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.Equal("1", viewModel.CustomerIdInput);
        Assert.Equal("Duplicate Customer", viewModel.CustomerNameInput);
        Assert.Equal("8765432109", viewModel.CustomerPhoneInput);
        Assert.Single(viewModel.Customers);
    }

    [Fact]
    public void DuplicateAccountDoesNotClearTheFormOrReplaceAnExistingItem()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Savings);
        var viewModel = new BankingViewModel(service)
        {
            AccountNumberInput = "1001",
            SelectedAccountType = AccountType.Current
        };
        viewModel.SelectedCustomer = Assert.Single(viewModel.Customers);
        var originalAccount = Assert.Single(viewModel.Accounts);

        viewModel.AddAccountCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.Equal("1001", viewModel.AccountNumberInput);
        Assert.Same(originalAccount, Assert.Single(viewModel.Accounts));
        Assert.Equal(AccountType.Savings, originalAccount.Type);
    }

    [Theory]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("not a number")]
    [InlineData("")]
    public void InvalidAmountTextCannotReachABalanceMutation(string input)
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var viewModel = new BankingViewModel(service)
        {
            DepositAmountInput = input
        };
        viewModel.DepositAccount = Assert.Single(viewModel.Accounts);

        viewModel.DepositCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.Equal(input, viewModel.DepositAmountInput);
        Assert.Equal(0m, viewModel.DepositAccount.Balance);
    }

    [Theory]
    [InlineData("not an id")]
    [InlineData("999999999999999999999")]
    [InlineData("")]
    public void InvalidCustomerIdTextLeavesTheFormAvailableForCorrection(string input)
    {
        var viewModel = new BankingViewModel(BankingTestFactory.CreateService())
        {
            CustomerIdInput = input,
            CustomerNameInput = "Customer",
            CustomerPhoneInput = "9876543210"
        };

        viewModel.AddCustomerCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.Equal(input, viewModel.CustomerIdInput);
        Assert.Single(viewModel.Customers);
    }

    [Fact]
    public void CommandsRequireTheirOwnSelectionsAndRaiseAvailabilityChanges()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        BankingTestFactory.AddAccount(service, 1002, AccountType.Savings);
        var viewModel = new BankingViewModel(service)
        {
            SelectedCustomer = null,
            DepositAccount = null,
            WithdrawAccount = null,
            TransferFromAccount = null,
            TransferToAccount = null
        };

        Assert.True(viewModel.AddCustomerCommand.CanExecute(null));
        Assert.False(viewModel.AddAccountCommand.CanExecute(null));
        Assert.False(viewModel.DepositCommand.CanExecute(null));
        Assert.False(viewModel.WithdrawCommand.CanExecute(null));
        Assert.False(viewModel.TransferCommand.CanExecute(null));
        var withdrawalAvailabilityChanged = false;
        viewModel.WithdrawCommand.CanExecuteChanged += (_, _) => withdrawalAvailabilityChanged = true;

        viewModel.SelectedCustomer = viewModel.Customers[0];
        viewModel.DepositAccount = viewModel.Accounts[0];
        viewModel.WithdrawAccount = viewModel.Accounts[1];
        viewModel.TransferFromAccount = viewModel.Accounts[0];
        viewModel.TransferToAccount = viewModel.Accounts[1];

        Assert.True(viewModel.AddAccountCommand.CanExecute(null));
        Assert.True(viewModel.DepositCommand.CanExecute(null));
        Assert.True(viewModel.WithdrawCommand.CanExecute(null));
        Assert.True(viewModel.TransferCommand.CanExecute(null));
        Assert.True(withdrawalAvailabilityChanged);

        viewModel.TransferToAccount = viewModel.TransferFromAccount;
        Assert.False(viewModel.TransferCommand.CanExecute(null));
    }

    [Fact]
    public void DirectCommandExecutionWithNoSelectionStillFailsGracefully()
    {
        var viewModel = new BankingViewModel(BankingTestFactory.CreateService())
        {
            WithdrawAccount = null,
            WithdrawAmountInput = Money(10m)
        };

        viewModel.WithdrawCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.False(string.IsNullOrWhiteSpace(viewModel.StatusMessage));
        Assert.Equal(Money(10m), viewModel.WithdrawAmountInput);
    }

    [Fact]
    public void SuccessfulOperationClearsAnEarlierError()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var viewModel = new BankingViewModel(service);
        viewModel.DepositAccount = Assert.Single(viewModel.Accounts);
        viewModel.DepositAmountInput = "invalid";
        viewModel.DepositCommand.Execute(null);
        Assert.True(viewModel.IsError);

        viewModel.DepositAmountInput = Money(10m);
        viewModel.DepositCommand.Execute(null);

        Assert.False(viewModel.IsError);
        Assert.Equal(10m, viewModel.DepositAccount.Balance);
        Assert.Equal(string.Empty, viewModel.DepositAmountInput);
    }

    [Theory]
    [InlineData("deposit")]
    [InlineData("withdraw")]
    [InlineData("transfer")]
    public void ExcessivePrecisionCannotBeRoundedIntoAValidTransaction(string operation)
    {
        var service = BankingTestFactory.CreateService();
        var source = BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var target = BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
        Assert.True(service.Deposit(1001, 100m).Success);
        var viewModel = new BankingViewModel(service);
        viewModel.DepositAccount = viewModel.Accounts[0];
        viewModel.WithdrawAccount = viewModel.Accounts[0];
        viewModel.TransferFromAccount = viewModel.Accounts[0];
        viewModel.TransferToAccount = viewModel.Accounts[1];
        // Decimal.TryParse rounds this to 1 unless text precision is checked first.
        var input = "1" + CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator
            + "00000000000000000000000000001";
        viewModel.DepositAmountInput = input;
        viewModel.WithdrawAmountInput = input;
        viewModel.TransferAmountInput = input;

        switch (operation)
        {
            case "deposit":
                viewModel.DepositCommand.Execute(null);
                break;
            case "withdraw":
                viewModel.WithdrawCommand.Execute(null);
                break;
            case "transfer":
                viewModel.TransferCommand.Execute(null);
                break;
        }

        Assert.True(viewModel.IsError);
        Assert.Equal(100m, source.Balance);
        Assert.Equal(0m, target.Balance);
        Assert.Equal(0, source.TransactionCount);
        Assert.Equal(0, target.TransactionCount);
        Assert.Equal(input, viewModel.DepositAmountInput);
        Assert.Equal(input, viewModel.WithdrawAmountInput);
        Assert.Equal(input, viewModel.TransferAmountInput);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("fr-FR")]
    public void TransactionInputsRespectTheCurrentCulturesDecimalSeparator(string cultureName)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentCulture = culture;
            var service = BankingTestFactory.CreateService();
            BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
            BankingTestFactory.AddAccount(service, 1002, AccountType.Current);
            var viewModel = new BankingViewModel(service);
            var sender = viewModel.Accounts[0];
            var receiver = viewModel.Accounts[1];
            viewModel.DepositAccount = sender;
            viewModel.WithdrawAccount = sender;
            viewModel.TransferFromAccount = sender;
            viewModel.TransferToAccount = receiver;

            viewModel.DepositAmountInput = 12.50m.ToString("F2", culture);
            viewModel.DepositCommand.Execute(null);
            Assert.False(viewModel.IsError);
            Assert.Equal(12.50m, sender.Balance);

            viewModel.WithdrawAmountInput = 2.25m.ToString("F2", culture);
            viewModel.WithdrawCommand.Execute(null);
            Assert.False(viewModel.IsError);
            Assert.Equal(10.25m, sender.Balance);

            viewModel.TransferAmountInput = 0.25m.ToString("F2", culture);
            viewModel.TransferCommand.Execute(null);
            Assert.False(viewModel.IsError);
            Assert.Equal(10m, sender.Balance);
            Assert.Equal(0.25m, receiver.Balance);
        }
        finally
        {
            // Change only this test's execution context, never the process default.
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    [Fact]
    public void AmountBeyondDecimalRangeCannotBeRoundedDownToAnAcceptedDeposit()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var viewModel = new BankingViewModel(service);
        viewModel.DepositAccount = Assert.Single(viewModel.Accounts);
        viewModel.DepositAmountInput = decimal.MaxValue.ToString(CultureInfo.CurrentCulture)
            + CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator + "01";

        viewModel.DepositCommand.Execute(null);

        Assert.True(viewModel.IsError);
        Assert.Equal(0m, viewModel.DepositAccount.Balance);
        Assert.Equal(0, viewModel.DepositAccount.TransactionCount);
    }

    [Fact]
    public void TrailingFractionalZerosDoNotChangeTheEnteredAmount()
    {
        var service = BankingTestFactory.CreateService();
        BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
        var viewModel = new BankingViewModel(service);
        viewModel.DepositAccount = Assert.Single(viewModel.Accounts);
        viewModel.DepositAmountInput = "1"
            + CultureInfo.CurrentCulture.NumberFormat.NumberDecimalSeparator + "2300";

        viewModel.DepositCommand.Execute(null);

        Assert.False(viewModel.IsError);
        Assert.Equal(1.23m, viewModel.DepositAccount.Balance);
    }

    [Theory]
    [InlineData("en-US")]
    [InlineData("fr-FR")]
    public void AmbiguousGroupingAndExponentInputsAreRejected(string cultureName)
    {
        var previousCulture = CultureInfo.CurrentCulture;
        try
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);
            CultureInfo.CurrentCulture = culture;
            var service = BankingTestFactory.CreateService();
            BankingTestFactory.AddAccount(service, 1001, AccountType.Current);
            var viewModel = new BankingViewModel(service);
            viewModel.DepositAccount = Assert.Single(viewModel.Accounts);

            foreach (var input in new[] { "1" + culture.NumberFormat.NumberGroupSeparator + "000", "1e2" })
            {
                viewModel.DepositAmountInput = input;
                viewModel.DepositCommand.Execute(null);

                Assert.True(viewModel.IsError);
                Assert.Equal(input, viewModel.DepositAmountInput);
                Assert.Equal(0m, viewModel.DepositAccount.Balance);
            }
        }
        finally
        {
            CultureInfo.CurrentCulture = previousCulture;
        }
    }

    private static string Money(decimal amount) => amount.ToString(CultureInfo.CurrentCulture);
}
