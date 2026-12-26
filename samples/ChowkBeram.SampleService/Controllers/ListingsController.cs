using ChowkBeram.SampleService.Application;
using Microsoft.AspNetCore.Mvc;

namespace ChowkBeram.SampleService.Controllers;

[ApiController]
[Route("api/listings")]
public sealed class ListingsController(IListingService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ListingDto>>> Get(CancellationToken cancellationToken) =>
        Ok(await service.GetAsync(cancellationToken));
}
