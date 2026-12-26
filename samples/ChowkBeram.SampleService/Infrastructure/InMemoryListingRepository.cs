namespace ChowkBeram.SampleService.Infrastructure;

internal sealed class InMemoryListingRepository : IListingRepository
{
    private static readonly IReadOnlyList<ListingRecord> Listings =
    [
        new(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Fresh Vegetables", "Groceries"),
        new(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Local Plumbing", "Services")
    ];

    public Task<IReadOnlyList<ListingRecord>> GetAsync(CancellationToken cancellationToken) =>
        Task.FromResult(Listings);
}
