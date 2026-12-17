using AngularApp_freetrial.Server.Common.Caching;
using AngularApp_freetrial.Server.Common.Web;
using AngularApp_freetrial.Server.Data;
using AngularApp_freetrial.Server.Modules.Catalog.Caching;
using AngularApp_freetrial.Server.Modules.Catalog.Contracts;
using AngularApp_freetrial.Server.Modules.Catalog.Domain;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace AngularApp_freetrial.Server.Modules.Catalog.Api;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/catalog")
            .WithTags("Catalog");

        group.MapCatalogReadEndpoints();

        group.MapPost("/categories", CreateCategory)
            .RequireAuthorization("AdminOnly")
            .Produces<CategoryResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/categories/{id:guid}", RenameCategory)
            .RequireAuthorization("AdminOnly")
            .Produces<CategoryResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/categories/{id:guid}", DeleteCategory)
            .RequireAuthorization("AdminOnly")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/products", CreateProduct)
            .RequireAuthorization("AdminOnly")
            .Produces<ProductResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/products/{id:guid}/price", UpdateProductPrice)
            .RequireAuthorization("AdminOnly")
            .Produces<ProductResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/products/{id:guid}", DeactivateProduct)
            .RequireAuthorization("AdminOnly")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<IResult> CreateCategory(
        CreateCategoryRequest request,
        IValidator<CreateCategoryRequest> validator,
        AppDbContext db,
        ICacheService cache,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var normalizedSlug = request.Slug.Trim().ToLowerInvariant();
        var slugExists = await db.Categories
            .AnyAsync(x => x.Slug == normalizedSlug, cancellationToken);

        if (slugExists)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Category slug already exists.",
                detail: $"A category with slug '{normalizedSlug}' already exists.");
        }

        var category = Category.Create(request.Name, request.Slug);
        db.Categories.Add(category);
        await db.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(CatalogCacheKeys.CategoriesList, cancellationToken);

        return Results.Created($"/api/catalog/categories/{category.Id}", ToResponse(category));
    }

    private static async Task<IResult> RenameCategory(
        Guid id,
        RenameCategoryRequest request,
        IValidator<RenameCategoryRequest> validator,
        AppDbContext db,
        ICacheService cache,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var category = await db.Categories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (category is null)
        {
            return NotFoundProblem("Category", id);
        }

        category.Rename(request.Name, request.Slug);
        await db.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(CatalogCacheKeys.CategoriesList, cancellationToken);

        return Results.Ok(ToResponse(category));
    }

    private static async Task<IResult> DeleteCategory(
        Guid id,
        AppDbContext db,
        ICacheService cache,
        CancellationToken cancellationToken)
    {
        var category = await db.Categories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (category is null)
        {
            return NotFoundProblem("Category", id);
        }

        db.Categories.Remove(category);
        await db.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(CatalogCacheKeys.CategoriesList, cancellationToken);

        return Results.NoContent();
    }

    private static async Task<IResult> CreateProduct(
        CreateProductRequest request,
        IValidator<CreateProductRequest> validator,
        AppDbContext db,
        ICacheService cache,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var categoryExists = await db.Categories
            .AnyAsync(x => x.Id == request.CategoryId, cancellationToken);

        if (!categoryExists)
        {
            return NotFoundProblem("Category", request.CategoryId);
        }

        var product = Product.Create(
            request.CategoryId,
            request.Name,
            request.Sku,
            request.Price,
            request.StockQuantity);

        db.Products.Add(product);
        await db.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(CatalogCacheKeys.CategoriesList, cancellationToken);

        return Results.Created($"/api/catalog/products/{product.Id}", ToResponse(product));
    }

    private static async Task<IResult> UpdateProductPrice(
        Guid id,
        UpdateProductPriceRequest request,
        IValidator<UpdateProductPriceRequest> validator,
        AppDbContext db,
        ICacheService cache,
        CancellationToken cancellationToken)
    {
        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        var product = await db.Products
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (product is null)
        {
            return NotFoundProblem("Product", id);
        }

        product.UpdatePrice(request.Price);
        await db.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(CatalogCacheKeys.ProductDetails(id), cancellationToken);

        return Results.Ok(ToResponse(product));
    }

    private static async Task<IResult> DeactivateProduct(
        Guid id,
        AppDbContext db,
        ICacheService cache,
        CancellationToken cancellationToken)
    {
        var product = await db.Products
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (product is null)
        {
            return NotFoundProblem("Product", id);
        }

        product.Deactivate();
        await db.SaveChangesAsync(cancellationToken);
        await cache.RemoveAsync(CatalogCacheKeys.ProductDetails(id), cancellationToken);
        await cache.RemoveAsync(CatalogCacheKeys.CategoriesList, cancellationToken);

        return Results.NoContent();
    }

    private static IResult NotFoundProblem(string entityName, Guid id) =>
        Results.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: $"{entityName} not found.",
            detail: $"{entityName} with id '{id}' was not found.");

    private static CategoryResponse ToResponse(Category category) =>
        new(category.Id, category.Name, category.Slug, category.CreatedAtUtc, category.UpdatedAtUtc);

    private static ProductResponse ToResponse(Product product) =>
        new(
            product.Id,
            product.CategoryId,
            product.Name,
            product.Sku,
            product.Price,
            product.StockQuantity,
            product.IsActive,
            product.CreatedAtUtc,
            product.UpdatedAtUtc);
}
