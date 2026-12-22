using Microsoft.EntityFrameworkCore;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.Api.Persistence.Seeding;

namespace Tindafy.Api.Features.PublicApi;

public sealed record PublicApiIndexResponse(string Name, string ApiVersion, IReadOnlyList<string> Endpoints);

public sealed record PublicDemoProductResponse(
    Guid Id,
    string Name,
    string Sku,
    string? Category,
    string? UnitOfMeasure,
    decimal Price,
    string CurrencyCode);

public sealed record PublicDemoProductListResponse(
    IReadOnlyList<PublicDemoProductResponse> Items,
    int TotalCount,
    int Limit);

/// <summary>
/// Anonymous, read-only v1 surface. Every query is pinned to the resettable demo organization;
/// cost, stock, and customer data are never exposed here.
/// </summary>
public static class PublicApiEndpoints
{
    private const int DefaultLimit = 20;
    private const int MaxLimit = 50;
    private const int MaxQueryLength = 100;

    public static IEndpointRouteBuilder MapPublicApiEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1").AllowAnonymous();
        group.MapGet("", Index)
            .WithSummary("List the public v1 endpoints")
            .WithDescription("Returns the API name, version, and the endpoints callable without signing in.")
            .Produces<PublicApiIndexResponse>();
        group.MapGet("/demo/products", ListProducts)
            .WithSummary("Search demo products")
            .WithDescription(
                "Searches active products in the public demo shop by name or SKU. No sign-in needed. "
                + "limit must be 1-50 (default 20); q may be at most 100 characters.")
            .Produces<PublicDemoProductListResponse>();
        group.MapGet("/demo/products/{productId:guid}", GetProduct)
            .WithSummary("Get one demo product")
            .WithDescription("Returns one active product from the public demo shop by id. No sign-in needed.")
            .Produces<PublicDemoProductResponse>();
        return app;
    }

    private static IResult Index() =>
        Results.Ok(new PublicApiIndexResponse(
            "Tindafy API",
            "1",
            [
                "/api/v1/health",
                "/api/v1/health/ready",
                "/api/v1/demo/products",
                "/api/v1/demo/products/{productId}",
            ]));

    private static async Task<IResult> ListProducts(string? q, int? limit, AppDbContext db, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var take = limit ?? DefaultLimit;
        if (take is < 1 or > MaxLimit)
        {
            errors["limit"] = [$"limit must be between 1 and {MaxLimit}."];
        }

        var term = q?.Trim() ?? string.Empty;
        if (term.Length > MaxQueryLength)
        {
            errors["q"] = [$"q must be at most {MaxQueryLength} characters."];
        }

        if (errors.Count > 0)
        {
            return DomainError.Validation("One or more query parameters are invalid.", errors).ToHttpResult();
        }

        var query = DemoProducts(db);
        if (term.Length > 0)
        {
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, $"%{term}%") || EF.Functions.ILike(p.Sku, $"%{term}%"));
        }

        var total = await query.CountAsync(ct);
        var products = await query.OrderBy(p => p.Name).ThenBy(p => p.Id).Take(take).ToListAsync(ct);
        return Results.Ok(new PublicDemoProductListResponse([.. products.Select(ToResponse)], total, take));
    }

    private static async Task<IResult> GetProduct(Guid productId, AppDbContext db, CancellationToken ct)
    {
        var product = await DemoProducts(db).FirstOrDefaultAsync(p => p.Id == productId, ct);
        return product is null
            ? DomainError.NotFound("product.not_found", "Demo product was not found.").ToHttpResult()
            : Results.Ok(ToResponse(product));
    }

    // Filters are bypassed because callers have no tenant; the explicit demo id replaces them.
    private static IQueryable<Product> DemoProducts(AppDbContext db) =>
        db.Products.IgnoreQueryFilters().AsNoTracking()
            .Where(p => p.OrganizationId == DemoSeedConstants.OrganizationId && p.IsActive);

    private static PublicDemoProductResponse ToResponse(Product p) =>
        new(p.Id, p.Name, p.Sku, p.Category, p.UnitOfMeasure, p.Price, "PHP");
}
