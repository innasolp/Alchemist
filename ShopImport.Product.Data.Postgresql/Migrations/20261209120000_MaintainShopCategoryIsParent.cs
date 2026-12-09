using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace ShopImport.Product.Data.Postgresql.Migrations;

[DbContext(typeof(AlchemyContextPostgres))]
[Migration("20261209120000_MaintainShopCategoryIsParent")]
public partial class MaintainShopCategoryIsParent : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            CREATE FUNCTION maintain_shop_category_is_parent() RETURNS trigger
            LANGUAGE plpgsql AS $$
            DECLARE
                affected_ids integer[];
            BEGIN
                IF TG_OP = 'INSERT' THEN
                    affected_ids := ARRAY[NEW.parent_id, NEW.id];
                ELSIF TG_OP = 'DELETE' THEN
                    affected_ids := ARRAY[OLD.parent_id];
                ELSIF NEW.parent_id IS DISTINCT FROM OLD.parent_id THEN
                    affected_ids := ARRAY[OLD.parent_id, NEW.parent_id];
                ELSE
                    RETURN NULL;
                END IF;

                -- Lock first so the next statement sees any concurrent child changes
                -- that committed while waiting for the same parent.
                PERFORM 1 FROM shop_category
                WHERE id = ANY(affected_ids)
                ORDER BY id
                FOR NO KEY UPDATE;

                UPDATE shop_category AS category
                SET is_parent = EXISTS (
                    SELECT 1 FROM shop_category AS child WHERE child.parent_id = category.id
                )
                WHERE category.id = ANY(affected_ids);

                RETURN NULL;
            END;
            $$;

            CREATE TRIGGER maintain_shop_category_is_parent
            AFTER INSERT OR UPDATE OF parent_id OR DELETE ON shop_category
            FOR EACH ROW EXECUTE FUNCTION maintain_shop_category_is_parent();

            UPDATE shop_category AS category
            SET is_parent = EXISTS (
                SELECT 1 FROM shop_category AS child WHERE child.parent_id = category.id
            );
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(
            """
            DROP TRIGGER maintain_shop_category_is_parent ON shop_category;
            DROP FUNCTION maintain_shop_category_is_parent();
            """);
    }
}
