using Banking.Core.Models;

namespace Banking.Core.Repositories;

public interface IAccountRepository
{
    IReadOnlyList<Account> GetAll();
    Account? GetByNumber(int accountNumber);
    bool Add(Account account);
}
