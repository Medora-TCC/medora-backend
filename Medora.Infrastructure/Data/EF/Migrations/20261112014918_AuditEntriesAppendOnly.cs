using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Medora.Infrastructure.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class AuditEntriesAppendOnly : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
        CREATE OR REPLACE FUNCTION prevent_audit_entries_changes() RETURNS trigger AS $$
        BEGIN
            -- única exceção: exclusão feita pela rotina de retenção
            IF TG_OP = 'DELETE' AND current_setting('medora.audit_retention', true) = 'on' THEN
                RETURN OLD;
            END IF;

            RAISE EXCEPTION 'AuditEntries aceita somente inserção: % não é permitido.', TG_OP;
        END;
        $$ LANGUAGE plpgsql;

        CREATE TRIGGER audit_entries_no_update_delete
        BEFORE UPDATE OR DELETE ON "AuditEntries"
        FOR EACH ROW EXECUTE FUNCTION prevent_audit_entries_changes();

        CREATE TRIGGER audit_entries_no_truncate
        BEFORE TRUNCATE ON "AuditEntries"
        FOR EACH STATEMENT EXECUTE FUNCTION prevent_audit_entries_changes();
        """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
        DROP TRIGGER IF EXISTS audit_entries_no_truncate ON "AuditEntries";
        DROP TRIGGER IF EXISTS audit_entries_no_update_delete ON "AuditEntries";
        DROP FUNCTION IF EXISTS prevent_audit_entries_changes();
        """);
        }
    }
}
