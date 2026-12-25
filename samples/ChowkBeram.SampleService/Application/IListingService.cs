namespace ChowkBeram.SampleService.Application;

public interface IListingService
{
    Task<IReadOnlyList<ListingDto>> GetAsync(CancellationToken cancellationToken);
}

public sealed record ListingDto(Guid Id, string Name, string Category);
