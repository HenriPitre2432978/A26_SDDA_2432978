using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyLittleRPG_Etape5.Migrations
{
    /// <inheritdoc />
    public partial class E5_Initial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "pokemonId",
                table: "Monster",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SpawnTownX",
                table: "Personnage",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SpawnTownY",
                table: "Personnage",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "InstanceMonstre",
                columns: table => new
                {
                    PositionX = table.Column<int>(type: "int", nullable: false),
                    PositionY = table.Column<int>(type: "int", nullable: false),
                    monstreID = table.Column<int>(type: "int", nullable: false),
                    Niveau = table.Column<int>(type: "int", nullable: false),
                    PointsVieMax = table.Column<int>(type: "int", nullable: false),
                    PointsVieActuels = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InstanceMonstre", x => new { x.PositionX, x.PositionY });
                    table.ForeignKey(
                        name: "FK_InstanceMonstre_Monster_monstreID",
                        column: x => x.monstreID,
                        principalTable: "Monster",
                        principalColumn: "idMonster",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_InstanceMonstre_Tile_PositionX_PositionY",
                        columns: x => new { x.PositionX, x.PositionY },
                        principalTable: "Tile",
                        principalColumns: new[] { "X", "Y" },
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_InstanceMonstre_monstreID",
                table: "InstanceMonstre",
                column: "monstreID");

            migrationBuilder.Sql("UPDATE Personnage SET SpawnTownX = PositionX, SpawnTownY = PositionY;");
            migrationBuilder.Sql("UPDATE Monster SET pokemonId = idMonster;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InstanceMonstre");

            migrationBuilder.DropColumn(
                name: "pokemonId",
                table: "Monster");

            migrationBuilder.DropColumn(
                name: "SpawnTownX",
                table: "Personnage");

            migrationBuilder.DropColumn(
                name: "SpawnTownY",
                table: "Personnage");
        }
    }
}
