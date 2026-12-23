using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace SmartMall.API.Migrations
{
    /// <inheritdoc />
    public partial class ParkingANPRRedesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. ParkingFloors
            migrationBuilder.CreateTable(
                name: "ParkingFloors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    Name = table.Column<string>(type: "text", nullable: false),

                    FloorId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingFloors", x => x.Id);

                    table.ForeignKey(
                        name: "FK_ParkingFloors_Floors_FloorId",
                        column: x => x.FloorId,
                        principalTable: "Floors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // 2. ParkingRates
            migrationBuilder.CreateTable(
                name: "ParkingRates",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    RateName = table.Column<string>(type: "text", nullable: false),

                    HourlyRate = table.Column<decimal>(type: "numeric", nullable: false),

                    EffectiveFrom = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: false),

                    EffectiveTo = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: true),

                    IsActive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingRates", x => x.Id);
                });

            // 3. Vehicles
            migrationBuilder.CreateTable(
                name: "Vehicles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    LicensePlate = table.Column<string>(type: "text", nullable: false),

                    NormalizedLicensePlate = table.Column<string>(
                        type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Vehicles", x => x.Id);
                });

            // 4. ParkingZones
            migrationBuilder.CreateTable(
                name: "ParkingZones",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    Name = table.Column<string>(type: "text", nullable: false),

                    ParkingFloorId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingZones", x => x.Id);

                    table.ForeignKey(
                        name: "FK_ParkingZones_ParkingFloors_ParkingFloorId",
                        column: x => x.ParkingFloorId,
                        principalTable: "ParkingFloors",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // 5. ParkingSlots
            migrationBuilder.CreateTable(
                name: "ParkingSlots",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    SlotNumber = table.Column<string>(type: "text", nullable: false),

                    ParkingZoneId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingSlots", x => x.Id);

                    table.ForeignKey(
                        name: "FK_ParkingSlots_ParkingZones_ParkingZoneId",
                        column: x => x.ParkingZoneId,
                        principalTable: "ParkingZones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // 6. ParkingCameras
            migrationBuilder.CreateTable(
                name: "ParkingCameras",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    CameraCode = table.Column<string>(type: "text", nullable: false),

                    CameraName = table.Column<string>(type: "text", nullable: false),

                    ParkingZoneId = table.Column<int>(type: "integer", nullable: false),

                    CameraRole = table.Column<int>(type: "integer", nullable: false),

                    SourceType = table.Column<string>(type: "text", nullable: false),

                    SourceReference = table.Column<string>(type: "text", nullable: true),

                    IsActive = table.Column<bool>(type: "boolean", nullable: false),

                    LastSeenAt = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingCameras", x => x.Id);

                    table.ForeignKey(
                        name: "FK_ParkingCameras_ParkingZones_ParkingZoneId",
                        column: x => x.ParkingZoneId,
                        principalTable: "ParkingZones",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // 7. ParkingSessions
            migrationBuilder.CreateTable(
                name: "ParkingSessions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    VehicleId = table.Column<int>(type: "integer", nullable: false),

                    ParkingSlotId = table.Column<int>(type: "integer", nullable: true),

                    ParkingZoneId = table.Column<int>(type: "integer", nullable: true),

                    EntryCameraId = table.Column<int>(type: "integer", nullable: true),

                    ExitCameraId = table.Column<int>(type: "integer", nullable: true),

                    LastDetectedCameraId = table.Column<int>(type: "integer", nullable: true),

                    EntryTime = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: false),

                    ExitTime = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: true),

                    LastDetectedAt = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingSessions", x => x.Id);

                    table.ForeignKey(
                        name: "FK_ParkingSessions_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);

                    table.ForeignKey(
                        name: "FK_ParkingSessions_ParkingSlots_ParkingSlotId",
                        column: x => x.ParkingSlotId,
                        principalTable: "ParkingSlots",
                        principalColumn: "Id");

                    table.ForeignKey(
                        name: "FK_ParkingSessions_ParkingZones_ParkingZoneId",
                        column: x => x.ParkingZoneId,
                        principalTable: "ParkingZones",
                        principalColumn: "Id");

                    table.ForeignKey(
                        name: "FK_ParkingSessions_ParkingCameras_EntryCameraId",
                        column: x => x.EntryCameraId,
                        principalTable: "ParkingCameras",
                        principalColumn: "Id");

                    table.ForeignKey(
                        name: "FK_ParkingSessions_ParkingCameras_ExitCameraId",
                        column: x => x.ExitCameraId,
                        principalTable: "ParkingCameras",
                        principalColumn: "Id");

                    table.ForeignKey(
                        name: "FK_ParkingSessions_ParkingCameras_LastDetectedCameraId",
                        column: x => x.LastDetectedCameraId,
                        principalTable: "ParkingCameras",
                        principalColumn: "Id");
                });

            // 8. ParkingDetectionEvents
            migrationBuilder.CreateTable(
                name: "ParkingDetectionEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy",
                            NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),

                    ParkingCameraId = table.Column<int>(type: "integer", nullable: false),

                    VehicleId = table.Column<int>(type: "integer", nullable: true),

                    ParkingSessionId = table.Column<int>(type: "integer", nullable: true),

                    RawLicensePlate = table.Column<string>(type: "text", nullable: false),

                    NormalizedLicensePlate = table.Column<string>(type: "text", nullable: false),

                    Confidence = table.Column<decimal>(type: "numeric", nullable: true),

                    DetectedAt = table.Column<DateTime>(
                        type: "timestamp with time zone", nullable: false),

                    ImageReference = table.Column<string>(type: "text", nullable: true),

                    IsMatched = table.Column<bool>(type: "boolean", nullable: false),

                    ProcessingMessage = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParkingDetectionEvents", x => x.Id);

                    table.ForeignKey(
                        name: "FK_ParkingDetectionEvents_ParkingCameras_ParkingCameraId",
                        column: x => x.ParkingCameraId,
                        principalTable: "ParkingCameras",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);

                    table.ForeignKey(
                        name: "FK_ParkingDetectionEvents_Vehicles_VehicleId",
                        column: x => x.VehicleId,
                        principalTable: "Vehicles",
                        principalColumn: "Id");

                    table.ForeignKey(
                        name: "FK_ParkingDetectionEvents_ParkingSessions_ParkingSessionId",
                        column: x => x.ParkingSessionId,
                        principalTable: "ParkingSessions",
                        principalColumn: "Id");
                });

            // Indexes
            migrationBuilder.CreateIndex(
                name: "IX_ParkingFloors_FloorId",
                table: "ParkingFloors",
                column: "FloorId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingZones_ParkingFloorId",
                table: "ParkingZones",
                column: "ParkingFloorId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSlots_ParkingZoneId",
                table: "ParkingSlots",
                column: "ParkingZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingCameras_ParkingZoneId",
                table: "ParkingCameras",
                column: "ParkingZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSessions_VehicleId",
                table: "ParkingSessions",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSessions_ParkingSlotId",
                table: "ParkingSessions",
                column: "ParkingSlotId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSessions_ParkingZoneId",
                table: "ParkingSessions",
                column: "ParkingZoneId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSessions_EntryCameraId",
                table: "ParkingSessions",
                column: "EntryCameraId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSessions_ExitCameraId",
                table: "ParkingSessions",
                column: "ExitCameraId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingSessions_LastDetectedCameraId",
                table: "ParkingSessions",
                column: "LastDetectedCameraId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingDetectionEvents_ParkingCameraId",
                table: "ParkingDetectionEvents",
                column: "ParkingCameraId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingDetectionEvents_VehicleId",
                table: "ParkingDetectionEvents",
                column: "VehicleId");

            migrationBuilder.CreateIndex(
                name: "IX_ParkingDetectionEvents_ParkingSessionId",
                table: "ParkingDetectionEvents",
                column: "ParkingSessionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "ParkingDetectionEvents");
            migrationBuilder.DropTable(name: "ParkingRates");
            migrationBuilder.DropTable(name: "ParkingSessions");
            migrationBuilder.DropTable(name: "ParkingCameras");
            migrationBuilder.DropTable(name: "ParkingSlots");
            migrationBuilder.DropTable(name: "Vehicles");
            migrationBuilder.DropTable(name: "ParkingZones");
            migrationBuilder.DropTable(name: "ParkingFloors");
        }
    }
}
