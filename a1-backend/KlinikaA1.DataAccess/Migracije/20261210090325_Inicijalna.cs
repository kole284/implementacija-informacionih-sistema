using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace KlinikaA1.DataAccess.Migracije
{
    /// <inheritdoc />
    public partial class Inicijalna : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Cenovnici",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Naziv = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    VaziOd = table.Column<DateOnly>(type: "date", nullable: false),
                    VaziDo = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cenovnici", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "Lekari",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    BrojLicence = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Ime = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Prezime = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Telefon = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lekari", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "OsiguravajuceKuce",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Naziv = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Pib = table.Column<string>(type: "character(9)", fixedLength: true, maxLength: 9, nullable: false),
                    ProcenatPokrica = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OsiguravajuceKuce", x => x.ID);
                    table.CheckConstraint("CK_Osiguranje_Procenat", "\"ProcenatPokrica\" >= 0 AND \"ProcenatPokrica\" <= 100");
                });

            migrationBuilder.CreateTable(
                name: "Outbox",
                columns: table => new
                {
                    ID = table.Column<Guid>(type: "uuid", nullable: false),
                    Tip = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ZakazivanjeID = table.Column<long>(type: "bigint", nullable: false),
                    Payload = table.Column<string>(type: "jsonb", nullable: false),
                    NastaloU = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ObjavljenoU = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Outbox", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "Usluge",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Naziv = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Opis = table.Column<string>(type: "text", nullable: true),
                    TrajanjeMin = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Usluge", x => x.ID);
                    table.CheckConstraint("CK_Usluga_Trajanje", "\"TrajanjeMin\" > 0");
                });

            migrationBuilder.CreateTable(
                name: "Valute",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kod = table.Column<string>(type: "character(3)", fixedLength: true, maxLength: 3, nullable: false),
                    Naziv = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Simbol = table.Column<string>(type: "character varying(5)", maxLength: 5, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Valute", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "RasporediRada",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    LekarID = table.Column<long>(type: "bigint", nullable: false),
                    Datum = table.Column<DateOnly>(type: "date", nullable: false),
                    VremeOd = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    VremeDo = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RasporediRada", x => x.ID);
                    table.CheckConstraint("CK_Smena_Vreme", "\"VremeDo\" > \"VremeOd\"");
                    table.ForeignKey(
                        name: "FK_RasporediRada_Lekari_LekarID",
                        column: x => x.LekarID,
                        principalTable: "Lekari",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "LekarUsluge",
                columns: table => new
                {
                    LekarID = table.Column<long>(type: "bigint", nullable: false),
                    UslugaID = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LekarUsluge", x => new { x.LekarID, x.UslugaID });
                    table.ForeignKey(
                        name: "FK_LekarUsluge_Lekari_LekarID",
                        column: x => x.LekarID,
                        principalTable: "Lekari",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LekarUsluge_Usluge_UslugaID",
                        column: x => x.UslugaID,
                        principalTable: "Usluge",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StavkeCenovnika",
                columns: table => new
                {
                    CenovnikID = table.Column<long>(type: "bigint", nullable: false),
                    UslugaID = table.Column<long>(type: "bigint", nullable: false),
                    CenaRsd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StavkeCenovnika", x => new { x.CenovnikID, x.UslugaID });
                    table.CheckConstraint("CK_StavkaCenovnika_Cena", "\"CenaRsd\" > 0");
                    table.ForeignKey(
                        name: "FK_StavkeCenovnika_Cenovnici_CenovnikID",
                        column: x => x.CenovnikID,
                        principalTable: "Cenovnici",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StavkeCenovnika_Usluge_UslugaID",
                        column: x => x.UslugaID,
                        principalTable: "Usluge",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PromoKodovi",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Kod = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    ProcenatPopusta = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
                    GenerisanZaZakazivanjeID = table.Column<long>(type: "bigint", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    VaziDo = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IskoriscenU = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PromoKodovi", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "Zakazivanja",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    KodRezervacije = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    OsiguravajucaKucaID = table.Column<long>(type: "bigint", nullable: true),
                    BrojPolise = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    ValutaID = table.Column<long>(type: "bigint", nullable: false),
                    IskorisceniPromoKodID = table.Column<long>(type: "bigint", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RazlogOdbijanja = table.Column<string>(type: "text", nullable: true),
                    KreiranoU = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IzmenjenoU = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    OtkazanoU = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    Obracun_Kurs = table.Column<decimal>(type: "numeric(12,6)", precision: 12, scale: 6, nullable: false),
                    Obracun_OsnovicaRsd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Obracun_PopustOsiguranjeRsd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Obracun_PopustPromoRsd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Obracun_UkupnoRsd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Obracun_UkupnoValuta = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false),
                    Pacijent_Adresa = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Pacijent_DatumRodjenja = table.Column<DateOnly>(type: "date", nullable: false),
                    Pacijent_Email = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Pacijent_Ime = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Pacijent_Jmbg = table.Column<string>(type: "character(13)", fixedLength: true, maxLength: 13, nullable: false),
                    Pacijent_Prezime = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Pacijent_Telefon = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Zakazivanja", x => x.ID);
                    table.ForeignKey(
                        name: "FK_Zakazivanja_OsiguravajuceKuce_OsiguravajucaKucaID",
                        column: x => x.OsiguravajucaKucaID,
                        principalTable: "OsiguravajuceKuce",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Zakazivanja_PromoKodovi_IskorisceniPromoKodID",
                        column: x => x.IskorisceniPromoKodID,
                        principalTable: "PromoKodovi",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Zakazivanja_Valute_ValutaID",
                        column: x => x.ValutaID,
                        principalTable: "Valute",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StavkeZakazivanja",
                columns: table => new
                {
                    ID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ZakazivanjeID = table.Column<long>(type: "bigint", nullable: false),
                    Rb = table.Column<int>(type: "integer", nullable: false),
                    UslugaID = table.Column<long>(type: "bigint", nullable: false),
                    LekarID = table.Column<long>(type: "bigint", nullable: false),
                    RasporedRadaID = table.Column<long>(type: "bigint", nullable: false),
                    Pocetak = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Kraj = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    CenaRsd = table.Column<decimal>(type: "numeric(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StavkeZakazivanja", x => x.ID);
                    table.CheckConstraint("CK_Stavka_Interval", "\"Kraj\" > \"Pocetak\"");
                    table.ForeignKey(
                        name: "FK_StavkeZakazivanja_Lekari_LekarID",
                        column: x => x.LekarID,
                        principalTable: "Lekari",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StavkeZakazivanja_RasporediRada_RasporedRadaID",
                        column: x => x.RasporedRadaID,
                        principalTable: "RasporediRada",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StavkeZakazivanja_Usluge_UslugaID",
                        column: x => x.UslugaID,
                        principalTable: "Usluge",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StavkeZakazivanja_Zakazivanja_ZakazivanjeID",
                        column: x => x.ZakazivanjeID,
                        principalTable: "Zakazivanja",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Cenovnici",
                columns: new[] { "ID", "Naziv", "Status", "VaziDo", "VaziOd" },
                values: new object[,]
                {
                    { 1L, "Cenovnik 2025", "Pasivan", new DateOnly(2025, 12, 31), new DateOnly(2025, 1, 1) },
                    { 2L, "Cenovnik 2026", "Aktivan", null, new DateOnly(2026, 1, 1) }
                });

            migrationBuilder.InsertData(
                table: "Lekari",
                columns: new[] { "ID", "BrojLicence", "Email", "Ime", "Prezime", "Status", "Telefon" },
                values: new object[,]
                {
                    { 1L, "LK-100231", "m.pavic@klinika.test", "Marko", "Pavić", "Aktivan", "011/100-201" },
                    { 2L, "LK-100232", "j.ristic@klinika.test", "Jelena", "Ristić", "Aktivan", "011/100-202" },
                    { 3L, "LK-100233", "s.lazic@klinika.test", "Stefan", "Lazić", "Aktivan", "011/100-203" },
                    { 4L, "LK-100234", "a.vukovic@klinika.test", "Ana", "Vuković", "Aktivan", "011/100-204" },
                    { 5L, "LK-100235", "m.tomic@klinika.test", "Milica", "Tomić", "Aktivan", "011/100-205" },
                    { 6L, "LK-100236", "n.savic@klinika.test", "Nikola", "Savić", "UObradi", null }
                });

            migrationBuilder.InsertData(
                table: "OsiguravajuceKuce",
                columns: new[] { "ID", "Naziv", "Pib", "ProcenatPokrica", "Status" },
                values: new object[,]
                {
                    { 1L, "Zdravlje Plus osiguranje", "100000011", 20m, "Aktivan" },
                    { 2L, "Medika osiguranje", "100000022", 35m, "Aktivan" },
                    { 3L, "Sigurna ruka", "100000033", 50m, "UObradi" }
                });

            migrationBuilder.InsertData(
                table: "Usluge",
                columns: new[] { "ID", "Naziv", "Opis", "Status", "TrajanjeMin" },
                values: new object[,]
                {
                    { 1L, "Opšti pregled", "Pregled lekara opšte prakse", "Aktivan", 30 },
                    { 2L, "Krvna slika (KKS)", "Kompletna krvna slika", "Aktivan", 15 },
                    { 3L, "EKG", "Elektrokardiogram", "Aktivan", 20 },
                    { 4L, "Ultrazvuk abdomena", null, "Aktivan", 30 },
                    { 5L, "Kardiološki pregled", null, "Aktivan", 30 },
                    { 6L, "Dermatološki pregled", null, "Aktivan", 20 },
                    { 7L, "Oftalmološki pregled", null, "Aktivan", 30 },
                    { 8L, "Rendgen pluća", null, "Aktivan", 15 },
                    { 9L, "Holter pritiska", "24h merenje pritiska", "UObradi", 15 },
                    { 10L, "Spirometrija", "Ukinuta usluga", "Pasivan", 20 }
                });

            migrationBuilder.InsertData(
                table: "Valute",
                columns: new[] { "ID", "Kod", "Naziv", "Simbol", "Status" },
                values: new object[,]
                {
                    { 1L, "RSD", "Srpski dinar", "din.", "Aktivan" },
                    { 2L, "EUR", "Evro", "€", "Aktivan" },
                    { 3L, "USD", "Američki dolar", "$", "Aktivan" },
                    { 4L, "CHF", "Švajcarski franak", "Fr.", "Aktivan" },
                    { 5L, "GBP", "Britanska funta", "£", "UObradi" }
                });

            migrationBuilder.InsertData(
                table: "LekarUsluge",
                columns: new[] { "LekarID", "UslugaID" },
                values: new object[,]
                {
                    { 1L, 1L },
                    { 1L, 3L },
                    { 1L, 5L },
                    { 2L, 1L },
                    { 2L, 6L },
                    { 3L, 4L },
                    { 3L, 8L },
                    { 4L, 7L },
                    { 5L, 2L },
                    { 5L, 3L },
                    { 6L, 1L }
                });

            migrationBuilder.InsertData(
                table: "StavkeCenovnika",
                columns: new[] { "CenovnikID", "UslugaID", "CenaRsd" },
                values: new object[,]
                {
                    { 1L, 1L, 3000m },
                    { 1L, 2L, 1000m },
                    { 1L, 3L, 2200m },
                    { 1L, 4L, 4000m },
                    { 1L, 5L, 4500m },
                    { 1L, 6L, 3300m },
                    { 1L, 7L, 3500m },
                    { 1L, 8L, 2500m },
                    { 2L, 1L, 3500m },
                    { 2L, 2L, 1200m },
                    { 2L, 3L, 2500m },
                    { 2L, 4L, 4500m },
                    { 2L, 5L, 5000m },
                    { 2L, 6L, 3800m },
                    { 2L, 7L, 4000m },
                    { 2L, 8L, 2800m }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Lekari_BrojLicence",
                table: "Lekari",
                column: "BrojLicence",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LekarUsluge_UslugaID",
                table: "LekarUsluge",
                column: "UslugaID");

            migrationBuilder.CreateIndex(
                name: "IX_OsiguravajuceKuce_Naziv",
                table: "OsiguravajuceKuce",
                column: "Naziv",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OsiguravajuceKuce_Pib",
                table: "OsiguravajuceKuce",
                column: "Pib",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Outbox_NastaloU",
                table: "Outbox",
                column: "NastaloU",
                filter: "\"ObjavljenoU\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PromoKodovi_GenerisanZaZakazivanjeID",
                table: "PromoKodovi",
                column: "GenerisanZaZakazivanjeID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PromoKodovi_Kod",
                table: "PromoKodovi",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RasporediRada_LekarID_Datum",
                table: "RasporediRada",
                columns: new[] { "LekarID", "Datum" });

            migrationBuilder.CreateIndex(
                name: "IX_StavkeCenovnika_UslugaID",
                table: "StavkeCenovnika",
                column: "UslugaID");

            migrationBuilder.CreateIndex(
                name: "IX_StavkeZakazivanja_LekarID_Pocetak",
                table: "StavkeZakazivanja",
                columns: new[] { "LekarID", "Pocetak" });

            migrationBuilder.CreateIndex(
                name: "IX_StavkeZakazivanja_RasporedRadaID",
                table: "StavkeZakazivanja",
                column: "RasporedRadaID");

            migrationBuilder.CreateIndex(
                name: "IX_StavkeZakazivanja_UslugaID",
                table: "StavkeZakazivanja",
                column: "UslugaID");

            migrationBuilder.CreateIndex(
                name: "IX_StavkeZakazivanja_ZakazivanjeID_Rb",
                table: "StavkeZakazivanja",
                columns: new[] { "ZakazivanjeID", "Rb" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Usluge_Naziv",
                table: "Usluge",
                column: "Naziv",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Valute_Kod",
                table: "Valute",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_IskorisceniPromoKodID",
                table: "Zakazivanja",
                column: "IskorisceniPromoKodID");

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_KodRezervacije",
                table: "Zakazivanja",
                column: "KodRezervacije",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_KreiranoU",
                table: "Zakazivanja",
                column: "KreiranoU");

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_OsiguravajucaKucaID",
                table: "Zakazivanja",
                column: "OsiguravajucaKucaID");

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_Status",
                table: "Zakazivanja",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Zakazivanja_ValutaID",
                table: "Zakazivanja",
                column: "ValutaID");

            migrationBuilder.AddForeignKey(
                name: "FK_PromoKodovi_Zakazivanja_GenerisanZaZakazivanjeID",
                table: "PromoKodovi",
                column: "GenerisanZaZakazivanjeID",
                principalTable: "Zakazivanja",
                principalColumn: "ID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_PromoKodovi_Zakazivanja_GenerisanZaZakazivanjeID",
                table: "PromoKodovi");

            migrationBuilder.DropTable(
                name: "LekarUsluge");

            migrationBuilder.DropTable(
                name: "Outbox");

            migrationBuilder.DropTable(
                name: "StavkeCenovnika");

            migrationBuilder.DropTable(
                name: "StavkeZakazivanja");

            migrationBuilder.DropTable(
                name: "Cenovnici");

            migrationBuilder.DropTable(
                name: "RasporediRada");

            migrationBuilder.DropTable(
                name: "Usluge");

            migrationBuilder.DropTable(
                name: "Lekari");

            migrationBuilder.DropTable(
                name: "Zakazivanja");

            migrationBuilder.DropTable(
                name: "OsiguravajuceKuce");

            migrationBuilder.DropTable(
                name: "PromoKodovi");

            migrationBuilder.DropTable(
                name: "Valute");
        }
    }
}
