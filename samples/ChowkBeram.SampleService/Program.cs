using ChowkBeram.Common.Observability;
using ChowkBeram.Common.Security;
using ChowkBeram.Common.Web;
using ChowkBeram.SampleService.Application;
using ChowkBeram.SampleService.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
builder.Services.AddChowkBeramWeb();
builder.Services.AddChowkBeramSecurity(builder.Configuration);
builder.Services.AddChowkBeramObservability("ChowkBeram.SampleService", builder.Configuration);
builder.Services.AddScoped<IListingService, ListingService>();
builder.Services.AddSingleton<IListingRepository, InMemoryListingRepository>();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseChowkBeramWeb();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers().RequireAuthorization("Listings.Read");
app.MapHealthChecks("/health").AllowAnonymous();

app.Run();
