using AngularApp_freetrial.Server.Modules.Catalog.Domain;
using AngularApp_freetrial.Server.Modules.Orders.Domain;
using Xunit;

namespace AngularApp_freetrial.Tests.Domain;

public class CatalogAndOrderDomainTests
{
    [Fact]
    public void Product_Create_NormalizesSkuAndSetsDefaults()
    {
        var categoryId = Guid.NewGuid();
        var product = Product.Create(categoryId, "  NovaPods Pro ANC ", " nv-anc-01 ", 249.00m, 14);

        Assert.Equal("NovaPods Pro ANC", product.Name);
        Assert.Equal("NV-ANC-01", product.Sku);
        Assert.Equal(249.00m, product.Price);
        Assert.Equal(14, product.StockQuantity);
        Assert.True(product.IsActive);
    }

    [Fact]
    public void Product_AdjustStock_ThrowsWhenInsufficientStock()
    {
        var product = Product.Create(Guid.NewGuid(), "AeroGlide Mouse", "NV-MS-009", 89.00m, 2);

        product.AdjustStock(-2);
        Assert.Equal(0, product.StockQuantity);

        var ex = Assert.Throws<InvalidOperationException>(() => product.AdjustStock(-1));
        Assert.Equal("Insufficient stock.", ex.Message);
    }

    [Fact]
    public void Product_UpdatePrice_ThrowsWhenNonPositive()
    {
        var product = Product.Create(Guid.NewGuid(), "Keychron Q1 Pro", "NV-KB-002", 199.00m, 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => product.UpdatePrice(0));
        product.UpdatePrice(179.00m);
        Assert.Equal(179.00m, product.Price);
    }

    [Fact]
    public void Order_CreateAndCancel_CalculatesTotalAndTransitionsStatus()
    {
        var userId = Guid.NewGuid();
        var order = Order.Create(userId,
        [
            (Guid.NewGuid(), "NovaPods Pro ANC", 249.00m, 2),
            (Guid.NewGuid(), "AeroGlide Mouse", 89.00m, 1)
        ]);

        Assert.StartsWith("ORD-", order.OrderNumber);
        Assert.Equal(OrderStatus.Confirmed, order.Status);
        Assert.Equal(587.00m, order.TotalAmount);

        order.Cancel();
        Assert.Equal(OrderStatus.Cancelled, order.Status);
        Assert.Throws<InvalidOperationException>(() => order.Cancel());
    }
}
