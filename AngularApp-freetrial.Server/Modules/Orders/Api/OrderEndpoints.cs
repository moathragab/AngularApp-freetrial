using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using AngularApp_freetrial.Server.Common.Caching;
using AngularApp_freetrial.Server.Common.Data;
using AngularApp_freetrial.Server.Common.Outbox;
using AngularApp_freetrial.Server.Common.Web;
using AngularApp_freetrial.Server.Data;
using AngularApp_freetrial.Server.Modules.Catalog.Caching;
using AngularApp_freetrial.Server.Modules.Orders.Contracts;
using AngularApp_freetrial.Server.Modules.Orders.Domain;
using Dapper;
using FluentValidation;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace AngularApp_freetrial.Server.Modules.Orders.Api;

public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Orders")
            .RequireAuthorization();

        group.MapGet("/", GetMyOrders)
            .Produces<IReadOnlyList<OrderSummaryResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        group.MapPost("/", PlaceOrder)
            .RequireRateLimiting("orders")
            .Produces<OrderResponse>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id:guid}", GetOrderById)
            .Produces<OrderResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/cancel", CancelOrder)
            .RequireRateLimiting("orders")
            .Produces<OrderResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    private static async Task<IResult> GetMyOrders(
        ClaimsPrincipal principal,
        ISqlConnectionFactory connectionFactory,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(principal, out var userId, out var isAdmin))
        {
            return UnauthorizedProblem();
        }

        const string sql = """
            SELECT
                "Id",
                "UserId",
                "OrderNumber",
                "Status",
                "TotalAmount",
                "CreatedAtUtc"
            FROM orders.orders
            WHERE (@IsAdmin = TRUE OR "UserId" = @UserId)
            ORDER BY "CreatedAtUtc" DESC
            LIMIT 50;
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var items = (await connection.QueryAsync<OrderSummaryResponse>(
            new CommandDefinition(sql, new { UserId = userId, IsAdmin = isAdmin }, cancellationToken: cancellationToken)))
            .AsList();

        return Results.Ok(items);
    }

    private static async Task<IResult> PlaceOrder(
        PlaceOrderRequest request,
        ClaimsPrincipal principal,
        IValidator<PlaceOrderRequest> validator,
        AppDbContext db,
        ICacheService cache,
        IBackgroundJobClient backgroundJobs,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(principal, out var userId, out _))
        {
            return UnauthorizedProblem();
        }

        if (await validator.ValidateRequestAsync(request, cancellationToken) is { } validationError)
        {
            return validationError;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var requestedIds = request.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products
            .Where(p => requestedIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        var orderLines = new List<(Guid ProductId, string ProductName, decimal UnitPrice, int Quantity)>(request.Items.Count);

        foreach (var item in request.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Product not found.",
                    detail: $"Product with id '{item.ProductId}' was not found.");
            }

            if (!product.IsActive)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Product is inactive.",
                    detail: $"Product '{product.Name}' is currently inactive and cannot be ordered.");
            }

            product.AdjustStock(-item.Quantity);
            orderLines.Add((product.Id, product.Name, product.Price, item.Quantity));
        }

        var order = Order.Create(userId, orderLines);
        db.Orders.Add(order);

        var outboxMessage = OutboxMessage.Create("OrderConfirmed", new
        {
            order.Id,
            order.UserId,
            order.OrderNumber,
            order.TotalAmount,
            ItemCount = order.Items.Count
        });
        db.OutboxMessages.Add(outboxMessage);

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        backgroundJobs.Enqueue<OutboxProcessorJob>(job => job.ProcessPendingAsync(CancellationToken.None));

        foreach (var productId in requestedIds)
        {
            await cache.RemoveAsync(CatalogCacheKeys.ProductDetails(productId), cancellationToken);
        }

        return Results.Created($"/api/orders/{order.Id}", ToResponse(order));
    }

    private static async Task<IResult> GetOrderById(
        Guid id,
        ClaimsPrincipal principal,
        ISqlConnectionFactory connectionFactory,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(principal, out var userId, out var isAdmin))
        {
            return UnauthorizedProblem();
        }

        const string sql = """
            SELECT
                "Id",
                "UserId",
                "OrderNumber",
                "Status",
                "TotalAmount",
                "CreatedAtUtc",
                "UpdatedAtUtc"
            FROM orders.orders
            WHERE "Id" = @Id;

            SELECT
                "Id",
                "ProductId",
                "ProductName",
                "UnitPrice",
                "Quantity",
                "LineTotal"
            FROM orders.order_items
            WHERE "OrderId" = @Id
            ORDER BY "Id";
            """;

        using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        using var multi = await connection.QueryMultipleAsync(
            new CommandDefinition(sql, new { Id = id }, cancellationToken: cancellationToken));

        var header = await multi.ReadSingleOrDefaultAsync<OrderHeaderRow>();
        if (header is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Order not found.",
                detail: $"Order with id '{id}' was not found.");
        }

        if (header.UserId != userId && !isAdmin)
        {
            return ForbiddenProblem("You do not have permission to view this order.");
        }

        var items = (await multi.ReadAsync<OrderItemResponse>()).AsList();

        return Results.Ok(new OrderResponse(
            header.Id,
            header.UserId,
            header.OrderNumber,
            header.Status,
            header.TotalAmount,
            header.CreatedAtUtc,
            header.UpdatedAtUtc,
            items));
    }

    private static async Task<IResult> CancelOrder(
        Guid id,
        ClaimsPrincipal principal,
        AppDbContext db,
        ICacheService cache,
        CancellationToken cancellationToken)
    {
        if (!TryGetCurrentUser(principal, out var userId, out var isAdmin))
        {
            return UnauthorizedProblem();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var order = await db.Orders
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Order not found.",
                detail: $"Order with id '{id}' was not found.");
        }

        if (order.UserId != userId && !isAdmin)
        {
            return ForbiddenProblem("You do not have permission to cancel this order.");
        }

        order.Cancel();

        var productIds = order.Items.Select(i => i.ProductId).ToList();
        var products = await db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, cancellationToken);

        foreach (var item in order.Items)
        {
            if (products.TryGetValue(item.ProductId, out var product))
            {
                product.AdjustStock(item.Quantity);
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        foreach (var productId in productIds)
        {
            await cache.RemoveAsync(CatalogCacheKeys.ProductDetails(productId), cancellationToken);
        }

        return Results.Ok(ToResponse(order));
    }

    private static bool TryGetCurrentUser(ClaimsPrincipal principal, out Guid userId, out bool isAdmin)
    {
        var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        isAdmin = principal.IsInRole("Admin");
        return Guid.TryParse(sub, out userId);
    }

    private static IResult UnauthorizedProblem() =>
        Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Unauthorized.",
            detail: "Valid authentication is required.");

    private static IResult ForbiddenProblem(string detail) =>
        Results.Problem(
            statusCode: StatusCodes.Status403Forbidden,
            title: "Forbidden.",
            detail: detail);

    private static OrderResponse ToResponse(Order order) =>
        new(
            order.Id,
            order.UserId,
            order.OrderNumber,
            order.Status.ToString(),
            order.TotalAmount,
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            order.Items.Select(i => new OrderItemResponse(
                i.Id,
                i.ProductId,
                i.ProductName,
                i.UnitPrice,
                i.Quantity,
                i.LineTotal)).ToList());

    private sealed record OrderHeaderRow(
        Guid Id,
        Guid UserId,
        string OrderNumber,
        string Status,
        decimal TotalAmount,
        DateTimeOffset CreatedAtUtc,
        DateTimeOffset? UpdatedAtUtc);
}
