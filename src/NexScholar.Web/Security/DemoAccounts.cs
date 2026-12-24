namespace NexScholar.Web.Security;

// Identifies email addresses reserved for the development demo accounts.
public static class DemoAccounts
{
    // Checks whether the email belongs to a reserved demo account.
    public static bool IsReservedEmail(string? email)
    {
        return email?.Trim().ToLowerInvariant() is "admin@nexscholar.com"
            or "organiser@nexscholar.com"
            or "trainer@nexscholar.com"
            or "participant@nexscholar.com";
    }
}