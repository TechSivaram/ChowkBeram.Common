namespace ChowkBeram.SampleService.Infrastructure;

public interface IListingRepository
{
    Task<IReadOnlyList<ListingRecord>> GetAsync(CancellationToken cancellationToken);
}

public sealed record ListingRecord(Guid Id, string Name, string Category);
