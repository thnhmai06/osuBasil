using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Basil.Infrastructure.Persistence.Migrations.Content;

/// <inheritdoc />
public partial class _20261208053119_RenameDefaultBanner : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "menu_banners",
            keyColumn: "image",
            keyValue: "Menu/Banners/default-banner@2x.png");

        migrationBuilder.InsertData(
            table: "menu_banners",
            columns: new[] { "image", "created_at", "ends_at", "starts_at", "url" },
            values: new object[] { "Menu/Banners/default-banner.png", new DateTimeOffset(new DateTime(2026, 11, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "https://github.com/thnhmai06/osuBasil" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "menu_banners",
            keyColumn: "image",
            keyValue: "Menu/Banners/default-banner.png");

        migrationBuilder.InsertData(
            table: "menu_banners",
            columns: new[] { "image", "created_at", "ends_at", "starts_at", "url" },
            values: new object[] { "Menu/Banners/default-banner@2x.png", new DateTimeOffset(new DateTime(2026, 11, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "https://github.com/thnhmai06/osuBasil" });
    }
}
