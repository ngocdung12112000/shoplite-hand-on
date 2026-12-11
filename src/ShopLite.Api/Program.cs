using ShopLite.Api.Endpoints;
using ShopLite.Application.Products;
using ShopLite.Infrastructure.Products;

var builder = WebApplication.CreateBuilder(args);

// --- Services (dependency injection) ---
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Singleton: the in-memory store must outlive a single request.
// Day 4 switches this to a scoped EF Core repository (one per request).
builder.Services.AddSingleton<IProductRepository, InMemoryProductRepository>();

var app = builder.Build();

// --- Request pipeline (middleware order matters; Day 2 goes deeper) ---
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.MapProductEndpoints();

app.Run();

// Lets the acceptance tests (Day 6) start the API with WebApplicationFactory<Program>.
public partial class Program;
