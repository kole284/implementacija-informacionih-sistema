using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KlinikaA2.Api.Podaci.Migracije
{
    /// <inheritdoc />
    public partial class Inicijalna : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ObradjeniDogadjaji",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Tip = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ObradjenU = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ObradjeniDogadjaji", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Zakazivanja",
                columns: table => new
                {
                    ZakazivanjeId = table.Column<long>(type: "bigint", nullable: false),
                    KodRezervacije = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    DatumZakazivanja = table.Column<DateOnly>(type: "date", nullable: false),
                    DatumPrvogTermina = table.Column<DateOnly>(type: "date", nullable: true),
                    BrojUsluga = table.Column<int>(type: "integer", nullable: false),
                    UkupnoRsd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    SaOsiguranjem = table.Column<bool>(type: "boolean", nullable: false),
                    BrojIzmena = table.Column<int>(type: "integer", nullable: false),
                    DatumOtkazivanja = table.Column<DateOnly>(type: "date", nullable: true),
                    PoslednjiDogadjajU = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zakazivanja", x => x.ZakazivanjeId);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_DatumPrvogTermina",
                table: "Zakazivanja",
                column: "DatumPrvogTermina");

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_DatumZakazivanja",
                table: "Zakazivanja",
                column: "DatumZakazivanja");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ObradjeniDogadjaji");

            migrationBuilder.DropTable(
                name: "Zakazivanja");
        }
    }
}
