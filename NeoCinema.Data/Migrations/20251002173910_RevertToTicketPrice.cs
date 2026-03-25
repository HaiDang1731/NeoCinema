using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace NeoCinema.Data.Migrations
{
    /// <inheritdoc />
    public partial class RevertToTicketPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Price",
                table: "Showtimes",
                newName: "TicketPrice");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "TicketPrice",
                table: "Showtimes",
                newName: "Price");
        }
    }
}
