using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AngularApp_freetrial.Server.Migrations;

/// <inheritdoc />
public partial class _20261216081113_AddOrdersModule : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "orders");

        migrationBuilder.CreateTable(
            name: "orders",
            schema: "orders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OrderNumber = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                Status = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                TotalAmount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_orders", x => x.Id);
                table.CheckConstraint("ck_orders_total_positive", "\"TotalAmount\" > 0");
            });

        migrationBuilder.CreateTable(
            name: "order_items",
            schema: "orders",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                OrderId = table.Column<Guid>(type: "uuid", nullable: false),
                ProductId = table.Column<Guid>(type: "uuid", nullable: false),
                ProductName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                UnitPrice = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                Quantity = table.Column<int>(type: "integer", nullable: false),
                LineTotal = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_order_items", x => x.Id);
                table.CheckConstraint("ck_order_items_line_total_positive", "\"LineTotal\" > 0");
                table.CheckConstraint("ck_order_items_quantity_positive", "\"Quantity\" > 0");
                table.CheckConstraint("ck_order_items_unit_price_positive", "\"UnitPrice\" > 0");
                table.ForeignKey(
                    name: "FK_order_items_orders_OrderId",
                    column: x => x.OrderId,
                    principalSchema: "orders",
                    principalTable: "orders",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_order_items_products_ProductId",
                    column: x => x.ProductId,
                    principalSchema: "catalog",
                    principalTable: "products",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_order_items_order_id",
            schema: "orders",
            table: "order_items",
            column: "OrderId");

        migrationBuilder.CreateIndex(
            name: "IX_order_items_ProductId",
            schema: "orders",
            table: "order_items",
            column: "ProductId");

        migrationBuilder.CreateIndex(
            name: "ux_orders_order_number",
            schema: "orders",
            table: "orders",
            column: "OrderNumber",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "order_items",
            schema: "orders");

        migrationBuilder.DropTable(
            name: "orders",
            schema: "orders");
    }
}
