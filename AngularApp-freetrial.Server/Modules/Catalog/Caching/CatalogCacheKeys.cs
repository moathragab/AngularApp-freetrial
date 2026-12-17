namespace AngularApp_freetrial.Server.Modules.Catalog.Caching;

public static class CatalogCacheKeys
{
    public const string CategoriesList = "catalog:categories";

    public static string ProductDetails(Guid productId) => $"catalog:product:{productId}";
}
