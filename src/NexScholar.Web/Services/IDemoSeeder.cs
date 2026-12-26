namespace NexScholar.Web.Services;

public interface IDemoSeeder
{
    Task<string> SeedAsync(
        CancellationToken cancellationToken = default);
}