using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AngularApp_freetrial.Server.Migrations;

/// <inheritdoc />
public partial class _20261216121601_AddOrderOwnership : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "UserId",
            schema: "orders",
            table: "orders",
            type: "uuid",
            nullable: false,
            defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

        migrationBuilder.CreateIndex(
            name: "ix_orders_user_id",
            schema: "orders",
            table: "orders",
            column: "UserId");

        migrationBuilder.AddForeignKey(
            name: "FK_orders_users_UserId",
            schema: "orders",
            table: "orders",
            column: "UserId",
            principalSchema: "identity",
            principalTable: "users",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_orders_users_UserId",
            schema: "orders",
            table: "orders");

        migrationBuilder.DropIndex(
            name: "ix_orders_user_id",
            schema: "orders",
            table: "orders");

        migrationBuilder.DropColumn(
            name: "UserId",
            schema: "orders",
            table: "orders");
    }
}
