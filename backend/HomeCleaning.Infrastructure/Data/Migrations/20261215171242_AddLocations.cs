using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeCleaning.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddLocations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<double>(
                name: "BaseLatitude",
                table: "WorkerProfiles",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "BaseLongitude",
                table: "WorkerProfiles",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Bookings",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Bookings",
                type: "float",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_WorkerProfiles_BaseLocation",
                table: "WorkerProfiles",
                sql: "([BaseLatitude] IS NULL AND [BaseLongitude] IS NULL) OR ([BaseLatitude] IS NOT NULL AND [BaseLongitude] IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Bookings_Location",
                table: "Bookings",
                sql: "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_WorkerProfiles_BaseLocation",
                table: "WorkerProfiles");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Bookings_Location",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "BaseLatitude",
                table: "WorkerProfiles");

            migrationBuilder.DropColumn(
                name: "BaseLongitude",
                table: "WorkerProfiles");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Bookings");
        }
    }
}
