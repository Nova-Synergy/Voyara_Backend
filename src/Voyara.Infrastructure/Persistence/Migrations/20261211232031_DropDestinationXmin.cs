using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voyara.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DropDestinationXmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "IF COL_LENGTH(N'[Destinations]', N'xmin') IS NOT NULL ALTER TABLE [Destinations] DROP COLUMN [xmin];");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "xmin",
                table: "Destinations",
                type: "bigint",
                rowVersion: true,
                nullable: false,
                defaultValue: 0L);
        }
    }
}
