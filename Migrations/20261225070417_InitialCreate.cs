using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace _2221050640_baithi.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ChuanDauRa",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MaChuan = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    TenChuan = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    MoTa = table.Column<string>(type: "TEXT", nullable: true),
                    MucDo = table.Column<string>(type: "TEXT", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChuanDauRa", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KetQuaDanhGia",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    MaSinhVien = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false, collation: "NOCASE"),
                    HoTenSinhVien = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    DiemDanhGia = table.Column<double>(type: "REAL", nullable: false),
                    NgayDanhGia = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ChuanDauRaId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KetQuaDanhGia", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KetQuaDanhGia_ChuanDauRa_ChuanDauRaId",
                        column: x => x.ChuanDauRaId,
                        principalTable: "ChuanDauRa",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ChuanDauRa_MaChuan",
                table: "ChuanDauRa",
                column: "MaChuan",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KetQuaDanhGia_ChuanDauRaId",
                table: "KetQuaDanhGia",
                column: "ChuanDauRaId");

            migrationBuilder.CreateIndex(
                name: "IX_KetQuaDanhGia_MaSinhVien_ChuanDauRaId",
                table: "KetQuaDanhGia",
                columns: new[] { "MaSinhVien", "ChuanDauRaId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KetQuaDanhGia");

            migrationBuilder.DropTable(
                name: "ChuanDauRa");
        }
    }
}
