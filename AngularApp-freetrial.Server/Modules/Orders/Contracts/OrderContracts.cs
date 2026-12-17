namespace AngularApp_freetrial.Server.Modules.Orders.Contracts;

public sealed record PlaceOrderItemRequest(Guid ProductId, int Quantity);

public sealed record PlaceOrderRequest(IReadOnlyList<PlaceOrderItemRequest> Items);

public sealed record OrderItemResponse(
    Guid Id,
    Guid ProductId,
    string ProductName,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal);

public sealed record OrderSummaryResponse(
    Guid Id,
    Guid UserId,
    string OrderNumber,
    string Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAtUtc);

public sealed record OrderResponse(
    Guid Id,
    Guid UserId,
    string OrderNumber,
    string Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    IReadOnlyList<OrderItemResponse> Items);
