# Banking Desk

A C# banking desktop application originally developed as an internship project and refactored to demonstrate MVVM, dependency injection, object-oriented domain modelling, and automated testing.

The app manages customers and savings/current accounts, with deposits, withdrawals, transfers, and live balance details.

![Account overview with fictional demo data](docs/screenshot.png)

## Run locally

Requirements: Windows and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). To use Visual Studio, install a version that supports .NET 10 with the **.NET desktop development** workload.

From the directory containing `Banking.slnx`:

```powershell
dotnet restore Banking.slnx
dotnet build Banking.slnx --configuration Release
dotnet run --project Banking/Banking.csproj --configuration Release --no-build
```

Alternatively, open `Banking.slnx` in Visual Studio and set **Banking** as the startup project.

The app starts empty. Data is held in memory and cleared on exit.

## Try it

1. Add a customer with ID `1`, a name, and a phone number containing 7–15 digits.
2. Open savings account `1001` and current account `1002` for that customer.
3. In **Transactions**, deposit `1500.50` into account `1001`.
4. Transfer `250.25` from `1001` to `1002`.
5. In **Account overview**, the balances will be `1250.25` and `250.25`.
6. Try withdrawing more than the savings balance to see validation without a balance change.

Use the decimal separator for your regional settings; omit thousands separators.

## Project structure

```text
Banking.slnx
├── Banking/                 WPF views, resources, and DI composition root
├── Banking.Core/            Domain models, repository interfaces, banking service
│   ├── Models/
│   ├── Repositories/
│   └── Services/
├── Banking.Presentation/    UI-independent ViewModels and commands
│   └── ViewModels/
├── Banking.Tests/           xUnit service and ViewModel regression tests
└── .github/workflows/       Windows build and portable test checks
```

### MVVM

- **View:** `MainWindow.xaml` binds controls to state and commands. Code-behind only initializes the view and receives its ViewModel.
- **ViewModel:** `BankingViewModel` owns input, selection, command availability, and success/error messages. `AccountItemViewModel` exposes account details and balance notifications.
- **Model:** `Customer`, `SavingsAccount`, and `CurrentAccount` hold validated data and banking rules. Their balance setters are private.
- **Application service:** `IBankingService` coordinates repositories and domain operations.

[CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) supplies `ObservableObject` and `RelayCommand`. ViewModels have no reference to WPF controls or dialogs, so their behavior is tested without opening a window.

### Dependency injection

`App.ConfigureServices` registers implementations using [Microsoft.Extensions.DependencyInjection](https://learn.microsoft.com/dotnet/core/extensions/dependency-injection). The container supplies dependencies through constructors:

```text
MainWindow
  └── BankingViewModel
        └── IBankingService → BankingService
              ├── ICustomerRepository → InMemoryCustomerRepository
              └── IAccountRepository  → InMemoryAccountRepository
```

Repositories, the service, and the main ViewModel are singletons for one application session. The window is transient. The container validates registrations at startup and is disposed when the app exits. Service resolution is confined to the composition root.

## Banking rules

These are demonstration rules inherited and clarified from the original project.

| Rule | Savings account | Current account |
| --- | --- | --- |
| Initial balance | 0 | 0 |
| Overdraft allowance | None | 10,000 |
| Session operation limit | 5 | 20 |
| Operations counted | Deposits, withdrawals, outgoing transfers | Withdrawals, outgoing transfers |
| Incoming transfers | Accepted without consuming the receiver's allowance | Accepted without consuming the receiver's allowance |

- Only successful operations use the allowance. The limits are per session, not per day.
- Money uses `decimal`; amounts must be positive and have at most two meaningful decimal places.
- Transfers validate both resulting balances before changing either account. Overflow or lost precision rejects the entire transfer.
- Customer IDs and account numbers must be positive and unique; every account belongs to an existing customer.
- Phone numbers are stored as strings, with conventional formatting removed after validation.
- Customer categories are descriptive; they do not change account rules.
- The demo uses a single unspecified currency.

## Tests

```powershell
dotnet test Banking.Tests/Banking.Tests.csproj --configuration Release
```

Core and Presentation target `net10.0`, so this test command also works on Linux/macOS. The WPF app requires Windows.

The regression suite covers customer/account validation, subtype creation, duplicate IDs, exact decimal arithmetic, overdraft boundaries, operation limits, failed transfers, balance conservation, selection independence, command availability, form preservation after errors, and regional decimal input.

GitHub Actions is configured to build the WPF solution on Windows and run the portable tests on Linux for pushes and pull requests.

## Scope and future work

This is an educational, single-user, in-memory application. It has no authentication, persistence, transaction ledger, or concurrency guarantees. Balances and operation counters reset on restart.

Possible extensions include SQLite persistence, a transaction history, and separate ViewModels for larger screens. Persistent transfers would need a database transaction around both balance updates.

## Learning focus

- Separating view state from domain rules.
- Replacing direct dependency construction with constructor injection.
- Encapsulation and polymorphism through account types.
- Reporting failures through explicit results.
- Testing business behavior and ViewModel commands independently of the UI.
