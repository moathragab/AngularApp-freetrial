namespace AngularApp_freetrial.Server.Modules.Catalog.Contracts;

public sealed record CreateCategoryRequest(string Name, string Slug);

public sealed record RenameCategoryRequest(string Name, string Slug);

public sealed record CategoryResponse(
    Guid Id,
    string Name,
    string Slug,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record CreateProductRequest(
    Guid CategoryId,
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity);

public sealed record UpdateProductPriceRequest(decimal Price);

public sealed record ProductResponse(
    Guid Id,
    Guid CategoryId,
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);

public sealed record CategoryListItemResponse(
    Guid Id,
    string Name,
    string Slug,
    int ActiveProductCount);

public sealed record ProductListItemResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity,
    bool IsActive);

public sealed record ProductDetailsResponse(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string CategorySlug,
    string Name,
    string Sku,
    decimal Price,
    int StockQuantity,
    bool IsActive,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc);
