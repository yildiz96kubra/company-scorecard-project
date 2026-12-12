using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ScoreCard.Organizations.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AccountDirectoryLookup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // H1 katman 2 (spec 0002 AC-13): dizin tablosu uygulama rolüne okunamaz (RowLevelSecurity.cs).
            migrationBuilder.Sql(RowLevelSecurity.DirectoryLookupUp);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(RowLevelSecurity.DirectoryLookupDown);
        }
    }
}
