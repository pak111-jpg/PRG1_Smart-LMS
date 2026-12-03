using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchulApp.Migrations
{
    /// <inheritdoc />
    public partial class RenameSchemaToEnglish : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Subject",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                    Teacher = table.Column<string>(type: "TEXT", nullable: false),
                    CreatedAt = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Subject", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Document",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Title = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                    Type = table.Column<string>(type: "TEXT", nullable: false),
                    FilePath = table.Column<string>(type: "TEXT", nullable: true),
                    DueDate = table.Column<string>(type: "TEXT", nullable: true),
                    IsSubmitted = table.Column<bool>(type: "INTEGER", nullable: false),
                    SubjectId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Document", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Document_Subject_SubjectId",
                        column: x => x.SubjectId,
                        principalTable: "Subject",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            // EF Core scaffolds a rename of tables as drop + create, which would delete
            // all data. The data is therefore copied into the new tables before the
            // old ones are dropped.
            migrationBuilder.Sql(
                "INSERT INTO Subject (Id, Name, Teacher, CreatedAt) " +
                "SELECT Id, Name, Lehrperson, Erstellt FROM Fach;");

            migrationBuilder.Sql(
                "INSERT INTO Document (Id, Title, Type, FilePath, DueDate, IsSubmitted, SubjectId) " +
                "SELECT Id, Titel, Typ, Dateipfad, Frist, Abgegeben, FachId FROM Dokument;");

            migrationBuilder.DropTable(
                name: "Dokument");

            migrationBuilder.DropTable(
                name: "Fach");

            migrationBuilder.CreateIndex(
                name: "IX_Document_DueDate",
                table: "Document",
                column: "DueDate");

            migrationBuilder.CreateIndex(
                name: "IX_Document_SubjectId",
                table: "Document",
                column: "SubjectId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Fach",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Erstellt = table.Column<string>(type: "TEXT", nullable: false),
                    Lehrperson = table.Column<string>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Fach", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Dokument",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    FachId = table.Column<int>(type: "INTEGER", nullable: false),
                    Abgegeben = table.Column<bool>(type: "INTEGER", nullable: false),
                    Dateipfad = table.Column<string>(type: "TEXT", nullable: true),
                    Frist = table.Column<string>(type: "TEXT", nullable: true),
                    Titel = table.Column<string>(type: "TEXT", nullable: false, collation: "NOCASE"),
                    Typ = table.Column<string>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Dokument", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Dokument_Fach_FachId",
                        column: x => x.FachId,
                        principalTable: "Fach",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql(
                "INSERT INTO Fach (Id, Name, Lehrperson, Erstellt) " +
                "SELECT Id, Name, Teacher, CreatedAt FROM Subject;");

            migrationBuilder.Sql(
                "INSERT INTO Dokument (Id, Titel, Typ, Dateipfad, Frist, Abgegeben, FachId) " +
                "SELECT Id, Title, Type, FilePath, DueDate, IsSubmitted, SubjectId FROM Document;");

            migrationBuilder.DropTable(
                name: "Document");

            migrationBuilder.DropTable(
                name: "Subject");

            migrationBuilder.CreateIndex(
                name: "IX_Dokument_FachId",
                table: "Dokument",
                column: "FachId");

            migrationBuilder.CreateIndex(
                name: "IX_Dokument_Frist",
                table: "Dokument",
                column: "Frist");
        }
    }
}
