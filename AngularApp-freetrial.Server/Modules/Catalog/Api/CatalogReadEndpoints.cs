using AngularApp_freetrial.Server.Common.Caching;
using AngularApp_freetrial.Server.Common.Contracts;
using AngularApp_freetrial.Server.Common.Data;
using AngularApp_freetrial.Server.Modules.Catalog.Caching;
using AngularApp_freetrial.Server.Modules.Catalog.Contracts;
using Dapper;

namespace AngularApp_freetrial.Server.Modules.Catalog.Api;

internal static class CatalogReadEndpoints
{
    private static readonly TimeSpan CategoriesCacheTtl = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan ProductDetailsCacheTtl = TimeSpan.FromMinutes(2);

    public static RouteGroupBuilder MapCatalogReadEndpoints(this RouteGroupBuilder group)
    {
        group.MapGet("/categories", GetCategories)
            .Produces<IReadOnlyList<CategoryListItemResponse>>(StatusCodes.Status200OK);

        group.MapGet("/products", GetProducts)
            .Produces<PagedResult<ProductListItemResponse>>(StatusCodes.Status200OK);

        group.MapGet("/products/{id:guid}", GetProductById)
            .Produces<ProductDetailsResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return group;
    }

    private static async Task<IResult> GetCategories(
        ISqlConnectionFactory connectionFactory,
        ICacheService cache,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await cache.GetOrCreateAsync(
            CatalogCacheKeys.CategoriesList,
            async ct =>
            {
                const string sql = """
                    SELECT
                        c."Id",
                        c."Name",
                        c."Slug",
                        COUNT(p."Id") FILTER (WHERE p."IsActive" = TRUE)::int AS "ActiveProductCount"
                    FROM catalog.categories c
                    LEFT JOIN catalog.products p ON p."CategoryId" = c."Id"
                    GROUP BY c."Id", c."Name", c."Slug"
                    ORDER BY c."Name";
                    """;

                using var connection = await connectionFactory.CreateOpenConnectionAsync(ct);
                return (await connection.QueryAsync<CategoryListItemResponse>(
                    new CommandDefinition(sql, cancellationToken: ct))).AsList();
            },
            CategoriesCacheTtl,
            cancellationToken);

        httpContext.Response.Headers["X-Cache"] = result.IsHit ? "HIT" : "MISS";
        return Results.Ok(result.Value);
    }

    private static async Task<IResult> GetProducts(
        ISqlConnectionFactory connectionFactory,
        Guid? categoryId = null,
        bool? isActive = true,
        string? search = null,
        int page = 1,
        int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        var safePage = Math.Max(1, page);
        var safePageSize = Math.Clamp(pageSize, 1, 100);
        var offset = (safePage - 1) * safePageSize;
        var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : $"%{search.Trim()}%";

        const string sql = """
            SELECT COUNT(*)::int
            FROM catalog.products p
            WHERE (@CategoryId IS NULL OR p."CategoryId" = @CategoryId)
              AND (@IsActive IS NULL OR p."IsActive" = @IsActive)
              AND (@Search IS NULL OR p."Name" ILIKE @Search OR p."Sku" ILIKE @Search);

            SELECT
                p."Id",
                p."CategoryId",
                c."Name" AS "CategoryName",
                p."Name",
                p."Sku",
                p."Price",
                p."StockQuantity",
                p."IsActive"
            FROM catalog.products p
            INNER JOIN catalog.categories c ON c."Id" = p."CategoryId"
            WHERE (@CategoryId IS NULL OR p."CategoryId" = @CategoryId)
              AND (@IsActive IS NULL OR p."IsActive" = @IsActive)
              AND (@Search IS NULL OR p."Name" ILIKE @Search OR p."Sku" ILIKE @Search)
            ORDER BY p."CreatedAtUtc" DESC, p."Id" DESC
            LIMIT @PageSize OFFSET @Offset;
            """;

        var parameters = new
        {
            CategoryId = categoryId,
            IsActive = isActive,
            Search = normalizedSearch,
            PageSize = safePageSize,
            Offset = offset
        };

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, parameters, cancellationToken: cancellationToken));

        var totalCount = await multi.ReadSingleAsync<int>();
        var items = (await multi.ReadAsync<ProductListItemResponse>()).AsList();

        return Results.Ok(new PagedResult<ProductListItemResponse>(items, safePage, safePageSize, totalCount));
    }

    private static async Task<IResult> GetProductById(
        Guid id,
        ISqlConnectionFactory connectionFactory,
        ICacheService cache,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var result = await cache.GetOrCreateAsync<ProductDetailsResponse?>(
            CatalogCacheKeys.ProductDetails(id),
            async ct =>
            {
                const string sql = """
                    SELECT
                        p."Id",
                        p."CategoryId",
                        c."Name" AS "CategoryName",
                        c."Slug" AS "CategorySlug",
                        p."Name",
                        p."Sku",
                        p."Price",
                        p."StockQuantity",
                        p."IsActive",
                        p."CreatedAtUtc",
                        p."UpdatedAtUtc"
                    FROM catalog.products p
                    INNER JOIN catalog.categories c ON c."Id" = p."CategoryId"
                    WHERE p."Id" = @Id;
                    """;

                using var connection = await connectionFactory.CreateOpenConnectionAsync(ct);
                return await connection.QuerySingleOrDefaultAsync<ProductDetailsResponse>(
                    new CommandDefinition(sql, new { Id = id }, cancellationToken: ct));
            },
            ProductDetailsCacheTtl,
            cancellationToken);

        if (result.Value is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Product not found.",
                detail: $"Product with id '{id}' was not found.");
        }

        httpContext.Response.Headers["X-Cache"] = result.IsHit ? "HIT" : "MISS";
        return Results.Ok(result.Value);
    }
}
