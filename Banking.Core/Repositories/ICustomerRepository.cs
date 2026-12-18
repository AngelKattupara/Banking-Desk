using Banking.Core.Models;

namespace Banking.Core.Repositories;

public interface ICustomerRepository
{
    IReadOnlyList<Customer> GetAll();
    Customer? GetById(int id);
    bool Add(Customer customer);
}
