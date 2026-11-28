
namespace Accounting.Application.Security;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Accountant = "Accountant";
    public const string Reader = "Reader";

    public const string WriteAccess = Admin + "," + Accountant;

    public static readonly IReadOnlyList<string> All =
        Array.AsReadOnly(new[]
        {
            Admin,
            Accountant,
            Reader
        });
}
