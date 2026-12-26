namespace NexScholar.Web.Services;

public class DemoSeeder : IDemoSeeder
{
    public Task<string> SeedAsync(
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(
            "Demo Seeder skeleton executed. No database records were changed.");
    }
}