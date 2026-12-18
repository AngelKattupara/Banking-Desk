namespace Banking.Core.Models;

internal static class CustomerInput
{
    internal static string? Validate(
        int id,
        string? name,
        string? phone,
        CustomerType type,
        out string normalizedName,
        out string normalizedPhone)
    {
        normalizedName = name?.Trim() ?? string.Empty;
        normalizedPhone = string.Empty;

        if (id <= 0)
        {
            return "Customer ID must be a positive number.";
        }

        if (normalizedName.Length is < 1 or > 100)
        {
            return "Customer name must contain between 1 and 100 characters.";
        }

        if (!Enum.IsDefined(type))
        {
            return "Select a valid customer type.";
        }

        var input = phone?.Trim() ?? string.Empty;
        var digits = new List<char>();
        for (var index = 0; index < input.Length; index++)
        {
            var character = input[index];
            if (character is >= '0' and <= '9')
            {
                digits.Add(character);
            }
            else if (character != ' ' && character != '-' && !(character == '+' && index == 0))
            {
                return "Phone number may contain digits, spaces, hyphens, and an optional leading +.";
            }
        }

        if (digits.Count is < 7 or > 15)
        {
            return "Phone number must contain between 7 and 15 digits.";
        }

        normalizedPhone = new string(digits.ToArray());
        return null;
    }
}
