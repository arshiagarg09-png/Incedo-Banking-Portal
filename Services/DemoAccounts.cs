namespace WmBankingPortal;

public static class DemoAccounts
{
    public const string AgentEmail = "agent@example.test";
    public const string AdminEmail = "admin@example.test";

    public static bool IsReservedStaff(string? email) =>
        string.Equals(email, AgentEmail, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(email, AdminEmail, StringComparison.OrdinalIgnoreCase);
}