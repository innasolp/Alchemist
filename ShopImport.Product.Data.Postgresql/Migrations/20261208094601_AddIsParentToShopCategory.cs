using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ShopImport.Product.Data.Postgresql.Migrations
{
    /// <inheritdoc />
    public partial class AddIsParentToShopCategory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_parent",
                table: "shop_category",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql(
                """
                UPDATE shop_category
                SET is_parent = true
                WHERE EXISTS (
                    SELECT 1
                    FROM shop_category AS child
                    WHERE child.parent_id = shop_category.id
                );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "is_parent",
                table: "shop_category");
        }
    }
}
