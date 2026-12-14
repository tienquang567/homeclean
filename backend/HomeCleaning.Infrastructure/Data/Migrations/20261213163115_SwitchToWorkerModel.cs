using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HomeCleaning.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class SwitchToWorkerModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_ProviderProfiles_ProviderId",
                table: "Bookings");

            migrationBuilder.DropForeignKey(
                name: "FK_Services_ProviderProfiles_ProviderId",
                table: "Services");

            migrationBuilder.DropTable(
                name: "ProviderProfiles");

            migrationBuilder.DropTable(
                name: "ServiceAreas");

            migrationBuilder.DropTable(
                name: "ServiceImages");

            migrationBuilder.DropIndex(
                name: "IX_Services_ApprovalStatus_IsVisible_CategoryId",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Services_ProviderId",
                table: "Services");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Services_AvgRating",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_ProviderId_ScheduledStart_Status",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "AdminNote",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "ApprovalStatus",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "AvgRating",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "ProviderId",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "ReviewCount",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "ProviderId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "RejectReason",
                table: "Bookings");

            migrationBuilder.RenameColumn(
                name: "IsVisible",
                table: "Services",
                newName: "IsActive");

            migrationBuilder.AddColumn<string>(
                name: "ImageUrl",
                table: "Services",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "AcceptedAt",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "WorkerId",
                table: "Bookings",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WorkerProfiles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    Introduction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ExperienceYears = table.Column<int>(type: "int", nullable: false),
                    BankInfo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ApprovalStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    AdminNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedCount = table.Column<int>(type: "int", nullable: false),
                    CancelledByWorkerCount = table.Column<int>(type: "int", nullable: false),
                    AvgRating = table.Column<decimal>(type: "decimal(3,2)", precision: 3, scale: 2, nullable: false),
                    ReviewCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkerProfiles", x => x.UserId);
                    table.CheckConstraint("CK_WorkerProfiles_AvgRating", "[AvgRating] >= 0 AND [AvgRating] <= 5");
                    table.CheckConstraint("CK_WorkerProfiles_ExperienceYears", "[ExperienceYears] >= 0");
                    table.ForeignKey(
                        name: "FK_WorkerProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkerAreas",
                columns: table => new
                {
                    WorkerId = table.Column<int>(type: "int", nullable: false),
                    DistrictId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkerAreas", x => new { x.WorkerId, x.DistrictId });
                    table.ForeignKey(
                        name: "FK_WorkerAreas_Districts_DistrictId",
                        column: x => x.DistrictId,
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkerAreas_WorkerProfiles_WorkerId",
                        column: x => x.WorkerId,
                        principalTable: "WorkerProfiles",
                        principalColumn: "UserId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Services_IsActive_CategoryId",
                table: "Services",
                columns: new[] { "IsActive", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_Status_DistrictId_ScheduledStart",
                table: "Bookings",
                columns: new[] { "Status", "DistrictId", "ScheduledStart" });

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_WorkerId_ScheduledStart_Status",
                table: "Bookings",
                columns: new[] { "WorkerId", "ScheduledStart", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkerAreas_DistrictId",
                table: "WorkerAreas",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "IX_WorkerProfiles_ApprovalStatus",
                table: "WorkerProfiles",
                column: "ApprovalStatus");

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_WorkerProfiles_WorkerId",
                table: "Bookings",
                column: "WorkerId",
                principalTable: "WorkerProfiles",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_WorkerProfiles_WorkerId",
                table: "Bookings");

            migrationBuilder.DropTable(
                name: "WorkerAreas");

            migrationBuilder.DropTable(
                name: "WorkerProfiles");

            migrationBuilder.DropIndex(
                name: "IX_Services_IsActive_CategoryId",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_Status_DistrictId_ScheduledStart",
                table: "Bookings");

            migrationBuilder.DropIndex(
                name: "IX_Bookings_WorkerId_ScheduledStart_Status",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "ImageUrl",
                table: "Services");

            migrationBuilder.DropColumn(
                name: "AcceptedAt",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "WorkerId",
                table: "Bookings");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "Services",
                newName: "IsVisible");

            migrationBuilder.AddColumn<string>(
                name: "AdminNote",
                table: "Services",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovalStatus",
                table: "Services",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "Services",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "AvgRating",
                table: "Services",
                type: "decimal(3,2)",
                precision: 3,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "ProviderId",
                table: "Services",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ReviewCount",
                table: "Services",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ProviderId",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "RejectReason",
                table: "Bookings",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProviderProfiles",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    AdminNote = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    ApprovalStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    BankInfo = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CancelledByProviderCount = table.Column<int>(type: "int", nullable: false),
                    CompletedCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExperienceYears = table.Column<int>(type: "int", nullable: false),
                    Introduction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProviderProfiles", x => x.UserId);
                    table.CheckConstraint("CK_ProviderProfiles_ExperienceYears", "[ExperienceYears] >= 0");
                    table.ForeignKey(
                        name: "FK_ProviderProfiles_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ServiceAreas",
                columns: table => new
                {
                    ServiceId = table.Column<int>(type: "int", nullable: false),
                    DistrictId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceAreas", x => new { x.ServiceId, x.DistrictId });
                    table.ForeignKey(
                        name: "FK_ServiceAreas_Districts_DistrictId",
                        column: x => x.DistrictId,
                        principalTable: "Districts",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ServiceAreas_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ServiceImages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ServiceId = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ServiceImages", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ServiceImages_Services_ServiceId",
                        column: x => x.ServiceId,
                        principalTable: "Services",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Services_ApprovalStatus_IsVisible_CategoryId",
                table: "Services",
                columns: new[] { "ApprovalStatus", "IsVisible", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_Services_ProviderId",
                table: "Services",
                column: "ProviderId");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Services_AvgRating",
                table: "Services",
                sql: "[AvgRating] >= 0 AND [AvgRating] <= 5");

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_ProviderId_ScheduledStart_Status",
                table: "Bookings",
                columns: new[] { "ProviderId", "ScheduledStart", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProviderProfiles_ApprovalStatus",
                table: "ProviderProfiles",
                column: "ApprovalStatus");

            migrationBuilder.CreateIndex(
                name: "IX_ServiceAreas_DistrictId",
                table: "ServiceAreas",
                column: "DistrictId");

            migrationBuilder.CreateIndex(
                name: "UX_ServiceImages_Primary",
                table: "ServiceImages",
                column: "ServiceId",
                unique: true,
                filter: "[IsPrimary] = 1");

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_ProviderProfiles_ProviderId",
                table: "Bookings",
                column: "ProviderId",
                principalTable: "ProviderProfiles",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Services_ProviderProfiles_ProviderId",
                table: "Services",
                column: "ProviderId",
                principalTable: "ProviderProfiles",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
