using AngularApp_freetrial.Server.Common.Domain;

namespace AngularApp_freetrial.Server.Modules.Orders.Domain;

public enum OrderStatus
{
    Confirmed = 1,
    Cancelled = 2
}

public sealed class Order : AuditableEntity
{
    private readonly List<OrderItem> _items = [];

    private Order() { }

    public Guid UserId { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public decimal TotalAmount { get; private set; }
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    public static Order Create(Guid userId, IEnumerable<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)> lines)
    {
        if (userId == Guid.Empty)
            throw new ArgumentException("UserId is required.", nameof(userId));

        var lineList = lines.ToList();
        if (lineList.Count == 0)
            throw new ArgumentException("Order must contain at least one item.", nameof(lines));

        var orderId = Guid.CreateVersion7();
        var order = new Order
        {
            Id = orderId,
            UserId = userId,
            OrderNumber = $"ORD-{DateTimeOffset.UtcNow:yyyyMMdd}-{orderId.ToString("N")[^12..].ToUpperInvariant()}",
            Status = OrderStatus.Confirmed,
            CreatedAtUtc = DateTimeOffset.UtcNow
        };

        foreach (var line in lineList)
        {
            order._items.Add(OrderItem.Create(orderId, line.ProductId, line.ProductName, line.UnitPrice, line.Quantity));
        }

        order.TotalAmount = order._items.Sum(i => i.LineTotal);
        return order;
    }

    public void Cancel()
    {
        if (Status == OrderStatus.Cancelled)
            throw new InvalidOperationException("Order is already cancelled.");

        Status = OrderStatus.Cancelled;
        UpdatedAtUtc = DateTimeOffset.UtcNow;
    }
}

public sealed class OrderItem
{
    private OrderItem() { }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductName { get; private set; } = string.Empty;
    public decimal UnitPrice { get; private set; }
    public int Quantity { get; private set; }
    public decimal LineTotal { get; private set; }

    internal static OrderItem Create(Guid orderId, Guid productId, string productName, decimal unitPrice, int quantity)
    {
        if (productId == Guid.Empty)
            throw new ArgumentException("ProductId is required.", nameof(productId));
        ArgumentException.ThrowIfNullOrWhiteSpace(productName);
        if (unitPrice <= 0)
            throw new ArgumentOutOfRangeException(nameof(unitPrice), "Unit price must be greater than zero.");
        if (quantity <= 0)
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");

        return new OrderItem
        {
            Id = Guid.CreateVersion7(),
            OrderId = orderId,
            ProductId = productId,
            ProductName = productName,
            UnitPrice = unitPrice,
            Quantity = quantity,
            LineTotal = unitPrice * quantity
        };
    }
}
