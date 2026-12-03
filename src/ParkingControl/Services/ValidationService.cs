using System.Text.RegularExpressions;

namespace ParkingControl.Services;

public static partial class ValidationService
{
    public static void RequireNotEmpty(string? value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidOperationException($"Поле «{fieldName}» обязательно.");
    }

    public static void RequirePhone(string? phone)
    {
        RequireNotEmpty(phone, "Телефон");
        if (!PhoneRegex().IsMatch(phone!.Trim()))
            throw new InvalidOperationException("Телефон должен содержать 10–15 цифр и может начинаться со знака +.");
    }

    public static void RequireEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return;
        if (!EmailRegex().IsMatch(email.Trim()))
            throw new InvalidOperationException("Укажите корректный адрес электронной почты.");
    }

    public static void RequirePlate(string? plateNumber)
    {
        RequireNotEmpty(plateNumber, "Госномер");
        if (!PlateRegex().IsMatch(plateNumber!.Trim()))
            throw new InvalidOperationException("Госномер должен содержать 6–10 букв и цифр.");
    }

    [GeneratedRegex(@"^\+?\d{10,15}$")]
    private static partial Regex PhoneRegex();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    [GeneratedRegex(@"^(?=.*[А-ЯЁA-Z])(?=.*\d)[А-ЯЁA-Z0-9]{6,10}$")]
    private static partial Regex PlateRegex();
}
