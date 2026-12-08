using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Basil.Infrastructure.Persistence.Migrations.Content;

/// <inheritdoc />
public partial class _20261208052328_AddBannerHighImage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "menu_banners",
            keyColumn: "image",
            keyValue: "Menu/Banners/default-banner@2x.png");

        migrationBuilder.AddColumn<string>(
            name: "high_image",
            table: "menu_banners",
            type: "character varying(255)",
            maxLength: 255,
            nullable: true);

        migrationBuilder.InsertData(
            table: "menu_banners",
            columns: new[] { "image", "created_at", "ends_at", "high_image", "starts_at", "url" },
            values: new object[] { "Menu/Banners/default-banner.png", new DateTimeOffset(new DateTime(2026, 11, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, "Menu/Banners/default-banner@2x.png", null, "https://github.com/thnhmai06/osuBasil" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DeleteData(
            table: "menu_banners",
            keyColumn: "image",
            keyValue: "Menu/Banners/default-banner.png");

        migrationBuilder.DropColumn(
            name: "high_image",
            table: "menu_banners");

        migrationBuilder.InsertData(
            table: "menu_banners",
            columns: new[] { "image", "created_at", "ends_at", "starts_at", "url" },
            values: new object[] { "Menu/Banners/default-banner@2x.png", new DateTimeOffset(new DateTime(2026, 11, 24, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), null, null, "https://github.com/thnhmai06/osuBasil" });
    }
}
