using ChowkBeram.SampleService.Infrastructure;

namespace ChowkBeram.SampleService.Application;

internal sealed class ListingService(IListingRepository repository) : IListingService
{
    public async Task<IReadOnlyList<ListingDto>> GetAsync(CancellationToken cancellationToken)
    {
        var listings = await repository.GetAsync(cancellationToken);
        return listings.Select(x => new ListingDto(x.Id, x.Name, x.Category)).ToArray();
    }
}
