using ShopLite.Api.Endpoints;
using ShopLite.Api.ErrorHandling;
using ShopLite.Api.Logging;
using Microsoft.EntityFrameworkCore;
using ShopLite.Application;
using ShopLite.Application.Caching;
using ShopLite.Application.Discounts;
using ShopLite.Application.Orders;
using ShopLite.Application.Products;
using ShopLite.Domain.Orders;
using ShopLite.Infrastructure;
using ShopLite.Infrastructure.Caching;
using ShopLite.Infrastructure.Orders;
using ShopLite.Infrastructure.Persistence;
using ShopLite.Infrastructure.Products;

var builder = WebApplication.CreateBuilder(args);

// --- Logging ---
// In Development, print each log entry as one JSON object, so you can see the structured fields
// (ProductId, StatusCode, ...) as separate properties instead of one flat sentence.
// In Production the default text format stays, and Azure Monitor takes over on Day 10.
if (builder.Environment.IsDevelopment())
{
    builder.Logging.AddJsonConsole();
}

// --- Services (dependency injection) ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Error handling: ProblemDetails for every error response, and our exception-to-status mapping.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Options pattern: strongly typed settings from the "Discount" config section.
// ValidateOnStart makes a bad value fail when the app starts, not on the first request that uses it.
builder.Services.AddOptions<DiscountOptions>()
    .BindConfiguration(DiscountOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Health checks: /health is a READINESS check, not just "the process is up".
// AddDbContextCheck asks EF Core whether it can reach SQL Server (CanConnectAsync); if not, /health
// answers 503 Unhealthy, so a load balancer or Azure stops sending traffic to an instance that cannot work.
// Day 5 adds a Redis check next to it.
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ShopDbContext>("sql-server");

// SQL Server through EF Core. The connection string is a user secret in development (never in git).
// AddDbContext is SCOPED: one DbContext per HTTP request, disposed when the request ends.
var connectionString = builder.Configuration.GetConnectionString("ShopDb")
    ?? throw new InvalidOperationException(
        "Connection string 'ShopDb' is missing. Set it with: dotnet user-secrets set \"ConnectionStrings:ShopDb\" \"...\" --project src/ShopLite.Api");
builder.Services.AddDbContext<ShopDbContext>(options => options.UseSqlServer(connectionString));

// Everything that touches the DbContext is scoped too, so a request shares one context (and one transaction).
builder.Services.AddScoped<IProductRepository, EfProductRepository>();
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IDiscountPolicy, ThresholdDiscountPolicy>();
builder.Services.AddScoped<PlaceOrderHandler>();
builder.Services.AddScoped<CreateProductHandler>();

// TEMPORARY until Step 5: an in-process cache, so the handlers can be resolved. Redis replaces it.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddScoped<ICacheService, DistributedCacheService>();

var app = builder.Build();

// Development only: bring the local database up to date at startup, so a fresh clone just works.
// Never in Production: several app instances could run migrations at once, and the app's login
// should not be allowed to change the schema. Day 9 runs migrations as a pipeline step instead.
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<ShopDbContext>().Database.MigrateAsync();
}

// --- Request pipeline (middleware order matters) ---

// Outermost, so it sees the FINAL status code: when an endpoint throws, UseExceptionHandler below
// turns it into a 500/400/404 response before control returns here, and that is what gets logged.
app.UseMiddleware<RequestLoggingMiddleware>();

// Next, so it wraps everything after it and catches exceptions from any later middleware or endpoint.
app.UseExceptionHandler();

// Gives error responses that have no body (e.g. a bare 404 or 405) a ProblemDetails body.
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapProductEndpoints();
app.MapOrderEndpoints();
app.MapHealthChecks("/health");
app.Run();

// Lets the acceptance tests (Day 6) start the API with WebApplicationFactory<Program>.
public partial class Program;
