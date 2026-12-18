namespace Banking.Core.Models;

public sealed record Customer
{
    public Customer(int id, string name, string phone, CustomerType type)
    {
        var error = CustomerInput.Validate(id, name, phone, type, out var normalizedName, out var normalizedPhone);
        if (error is not null)
        {
            throw new ArgumentException(error);
        }

        Id = id;
        Name = normalizedName;
        Phone = normalizedPhone;
        Type = type;
    }

    public int Id { get; }
    public string Name { get; }
    public string Phone { get; }
    public CustomerType Type { get; }
}
