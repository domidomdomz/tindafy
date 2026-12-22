using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Errors;
using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Products;

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products");
        group.MapGet("", List).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapGet("/{productId:guid}", Get).RequireAuthorization(AuthPolicies.AnyMember);
        group.MapPost("", Create).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPut("/{productId:guid}", Update).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPost("/{productId:guid}/variants", CreateVariant).RequireAuthorization(AuthPolicies.InventoryAccess);
        group.MapPut("/{productId:guid}/variants/{variantId:guid}", UpdateVariant)
            .RequireAuthorization(AuthPolicies.InventoryAccess);
        return app;
    }

    private static async Task<IResult> List(string? q, AppDbContext db, CancellationToken ct)
    {
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(p =>
                EF.Functions.ILike(p.Name, $"%{term}%")
                || EF.Functions.ILike(p.Sku, $"%{term}%")
                || (p.Barcode != null && EF.Functions.ILike(p.Barcode, $"%{term}%"))
                || p.Variants.Any(v =>
                    EF.Functions.ILike(v.Name, $"%{term}%")
                    || EF.Functions.ILike(v.Sku, $"%{term}%")
                    || (v.Barcode != null && EF.Functions.ILike(v.Barcode, $"%{term}%"))));
        }

        var items = await query.OrderBy(p => p.Name)
            .Select(p => new ProductSummaryResponse(
                p.Id, p.Name, p.Sku, p.Barcode, p.Price, p.TrackStock, p.TrackExpiry, p.IsActive,
                p.Category, p.UnitOfMeasure, p.MinimumStock))
            .ToListAsync(ct);
        return Results.Ok(items);
    }

    private static async Task<IResult> Get(Guid productId, AppDbContext db, CancellationToken ct)
    {
        var product = await db.Products.AsNoTracking()
            .Include(p => p.Variants.OrderBy(v => v.Name))
            .FirstOrDefaultAsync(p => p.Id == productId, ct);
        return product is null ? NotFound() : Results.Ok(ToResponse(product));
    }

    private static async Task<IResult> Create(
        CreateProductRequest request,
        IValidator<CreateProductRequest> validator,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var orgId = tenant.RequireOrganizationId();
        var sku = NormalizeSku(request.Sku);
        var barcode = NormalizeBarcode(request.Barcode);

        if (await CatalogCodeTaken(db, sku, barcode, excludeProductId: null, excludeVariantId: null, ct))
            return SkuOrBarcodeTaken();

        var product = new Product
        {
            OrganizationId = orgId,
            Name = request.Name.Trim(),
            Sku = sku,
            Barcode = barcode,
            Category = NormalizeOptional(request.Category),
            UnitOfMeasure = NormalizeOptional(request.UnitOfMeasure),
            MinimumStock = request.MinimumStock,
            Notes = NormalizeOptional(request.Notes),
            Price = request.Price,
            Cost = request.Cost,
            TrackStock = request.TrackStock,
            TrackExpiry = request.TrackExpiry,
            IsTaxable = request.IsTaxable,
            IsActive = request.IsActive,
        };
        db.Products.Add(product);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return SkuOrBarcodeTaken();
        }

        return Results.Created($"/api/products/{product.Id}", ToResponse(product));
    }

    private static async Task<IResult> Update(
        Guid productId,
        UpdateProductRequest request,
        IValidator<UpdateProductRequest> validator,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var product = await db.Products.Include(p => p.Variants).FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
            return NotFound();

        var sku = NormalizeSku(request.Sku);
        var barcode = NormalizeBarcode(request.Barcode);
        if (await CatalogCodeTaken(db, sku, barcode, productId, excludeVariantId: null, ct))
            return SkuOrBarcodeTaken();

        product.Name = request.Name.Trim();
        product.Sku = sku;
        product.Barcode = barcode;
        product.Category = NormalizeOptional(request.Category);
        product.UnitOfMeasure = NormalizeOptional(request.UnitOfMeasure);
        product.MinimumStock = request.MinimumStock;
        product.Notes = NormalizeOptional(request.Notes);
        product.Price = request.Price;
        product.Cost = request.Cost;
        product.TrackStock = request.TrackStock;
        product.TrackExpiry = request.TrackExpiry;
        product.IsTaxable = request.IsTaxable;
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return SkuOrBarcodeTaken();
        }

        return Results.Ok(ToResponse(product));
    }

    private static async Task<IResult> CreateVariant(
        Guid productId,
        CreateProductVariantRequest request,
        IValidator<CreateProductVariantRequest> validator,
        ITenantContext tenant,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId, ct);
        if (product is null)
            return NotFound();

        var sku = NormalizeSku(request.Sku);
        var barcode = NormalizeBarcode(request.Barcode);
        if (await CatalogCodeTaken(db, sku, barcode, excludeProductId: null, excludeVariantId: null, ct))
            return SkuOrBarcodeTaken();

        var variant = new ProductVariant
        {
            OrganizationId = tenant.RequireOrganizationId(),
            ProductId = product.Id,
            Name = request.Name.Trim(),
            Sku = sku,
            Barcode = barcode,
            Price = request.Price,
            Cost = request.Cost,
            IsActive = request.IsActive,
        };
        db.ProductVariants.Add(variant);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return SkuOrBarcodeTaken();
        }

        return Results.Created(
            $"/api/products/{product.Id}/variants/{variant.Id}",
            ToVariantResponse(variant));
    }

    private static async Task<IResult> UpdateVariant(
        Guid productId,
        Guid variantId,
        UpdateProductVariantRequest request,
        IValidator<UpdateProductVariantRequest> validator,
        AppDbContext db,
        CancellationToken ct)
    {
        if (await EndpointHelpers.ValidationError(validator, request, ct) is { } problem)
            return problem;

        var variant = await db.ProductVariants.FirstOrDefaultAsync(v => v.Id == variantId && v.ProductId == productId, ct);
        if (variant is null)
            return NotFound();

        var sku = NormalizeSku(request.Sku);
        var barcode = NormalizeBarcode(request.Barcode);
        if (await CatalogCodeTaken(db, sku, barcode, excludeProductId: null, variantId, ct))
            return SkuOrBarcodeTaken();

        variant.Name = request.Name.Trim();
        variant.Sku = sku;
        variant.Barcode = barcode;
        variant.Price = request.Price;
        variant.Cost = request.Cost;
        variant.IsActive = request.IsActive;
        variant.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return SkuOrBarcodeTaken();
        }

        return Results.Ok(ToVariantResponse(variant));
    }

    private static async Task<bool> CatalogCodeTaken(
        AppDbContext db,
        string sku,
        string? barcode,
        Guid? excludeProductId,
        Guid? excludeVariantId,
        CancellationToken ct)
    {
        var productSkuTaken = await db.Products.AnyAsync(
            p => p.Sku == sku && (excludeProductId == null || p.Id != excludeProductId), ct);
        if (productSkuTaken)
            return true;

        var variantSkuTaken = await db.ProductVariants.AnyAsync(
            v => v.Sku == sku && (excludeVariantId == null || v.Id != excludeVariantId), ct);
        if (variantSkuTaken)
            return true;

        if (barcode is null)
            return false;

        var productBarcodeTaken = await db.Products.AnyAsync(
            p => p.Barcode == barcode && (excludeProductId == null || p.Id != excludeProductId), ct);
        if (productBarcodeTaken)
            return true;

        return await db.ProductVariants.AnyAsync(
            v => v.Barcode == barcode && (excludeVariantId == null || v.Id != excludeVariantId), ct);
    }

    private static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    private static string? NormalizeBarcode(string? barcode)
    {
        if (string.IsNullOrWhiteSpace(barcode))
            return null;
        return barcode.Trim();
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private static ProductResponse ToResponse(Product p) =>
        new(
            p.Id,
            p.Name,
            p.Sku,
            p.Barcode,
            p.Price,
            p.Cost,
            p.TrackStock,
            p.TrackExpiry,
            p.IsTaxable,
            p.IsActive,
            p.Variants.OrderBy(v => v.Name).Select(ToVariantResponse).ToList(),
            p.Category,
            p.UnitOfMeasure,
            p.MinimumStock,
            p.Notes);

    private static ProductVariantResponse ToVariantResponse(ProductVariant v) =>
        new(v.Id, v.Name, v.Sku, v.Barcode, v.Price, v.Cost, v.IsActive);

    private static IResult NotFound() =>
        DomainError.NotFound("product.not_found", "Product was not found.").ToHttpResult();

    private static IResult SkuOrBarcodeTaken() =>
        DomainError.Conflict("product.code_taken", "A product or variant with this SKU or barcode already exists.")
            .ToHttpResult();
}
