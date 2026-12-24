using System.Text.RegularExpressions;
using OrderManagement.Domain.Users;

namespace OrderManagement.Application.Users;

public static partial class UserValidator
{
    public const int MinPasswordLength = 6;
    public const int MaxPasswordLength = 128;

    public static Dictionary<string, string[]> Validate(
        string? username, string? fullName, string? password, int? customerId)
    {
        var errors = ValidatePassword(password);
        if (!UsernamePattern().IsMatch(User.NormalizeUsername(username ?? "")))
            errors["username"] = ["Usa de 3 a 50 letras sin tilde, números, puntos o guiones."];
        if (string.IsNullOrWhiteSpace(fullName) || fullName.Trim().Length > User.MaxFullNameLength)
            errors["fullName"] = ["El nombre es obligatorio y admite hasta 100 caracteres."];
        if (customerId is null or <= 0)
            errors["customerId"] = ["El número de cliente debe ser mayor que 0."];
        return errors;
    }

    public static Dictionary<string, string[]> ValidatePassword(string? password)
    {
        var errors = new Dictionary<string, string[]>();
        if (password?.Length is not (>= MinPasswordLength and <= MaxPasswordLength))
            errors["password"] =
                [$"La contraseña debe tener entre {MinPasswordLength} y {MaxPasswordLength} caracteres."];
        return errors;
    }

    [GeneratedRegex(@"^[a-z0-9._-]{3,50}\z")]
    private static partial Regex UsernamePattern();
}
