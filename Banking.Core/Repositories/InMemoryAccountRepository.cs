using Banking.Core.Models;

namespace Banking.Core.Repositories;

public sealed class InMemoryAccountRepository : IAccountRepository
{
    private readonly Dictionary<int, Account> _accounts = [];

    public IReadOnlyList<Account> GetAll() => _accounts.Values.OrderBy(account => account.AccountNumber).ToArray();

    public Account? GetByNumber(int accountNumber) => _accounts.GetValueOrDefault(accountNumber);

    public bool Add(Account account)
    {
        ArgumentNullException.ThrowIfNull(account);
        return _accounts.TryAdd(account.AccountNumber, account);
    }
}
