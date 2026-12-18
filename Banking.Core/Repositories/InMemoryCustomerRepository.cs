using Banking.Core.Models;

namespace Banking.Core.Repositories;

public sealed class InMemoryCustomerRepository : ICustomerRepository
{
    private readonly Dictionary<int, Customer> _customers = [];

    public IReadOnlyList<Customer> GetAll() => _customers.Values.OrderBy(customer => customer.Id).ToArray();

    public Customer? GetById(int id) => _customers.GetValueOrDefault(id);

    public bool Add(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        return _customers.TryAdd(customer.Id, customer);
    }
}
