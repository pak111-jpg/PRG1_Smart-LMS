using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SchulApp.Migrations
{
    /// <inheritdoc />
    public partial class UniqueUppercaseSubjectName : Migration
    {
        // upper() in SQLite only converts a-z. The accented letters that occur in
        // German and French subject names are therefore replaced one by one.
        private static readonly (string Lower, string Upper)[] AccentedLetters =
        {
            ("ä", "Ä"), ("ö", "Ö"), ("ü", "Ü"),
            ("à", "À"), ("â", "Â"), ("ç", "Ç"),
            ("é", "É"), ("è", "È"), ("ê", "Ê"), ("ë", "Ë"),
            ("î", "Î"), ("ï", "Ï"), ("ô", "Ô"),
            ("ù", "Ù"), ("û", "Û")
        };

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Existing names get the new spelling: trimmed and in upper case.
            string upperCaseName = "upper(trim(Name))";
            foreach (var (lower, upper) in AccentedLetters)
                upperCaseName = $"replace({upperCaseName}, '{lower}', '{upper}')";

            migrationBuilder.Sql($"UPDATE Subject SET Name = {upperCaseName};");

            // 2. Subjects that now have the same name (e.g. "Französisch" and
            // "FRANZÖSISCH" from an older version): the oldest keeps the name, the
            // others get their id appended. Nothing is deleted - the user decides.
            migrationBuilder.Sql(
                "UPDATE Subject SET Name = Name || ' (' || Id || ')' " +
                "WHERE Id NOT IN (SELECT MIN(Id) FROM Subject GROUP BY Name);");

            // 3. From now on the database guarantees that a name exists only once.
            migrationBuilder.CreateIndex(
                name: "IX_Subject_Name",
                table: "Subject",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The original spelling of the names is not stored anywhere, so only the
            // index is removed; the names stay in upper case.
            migrationBuilder.DropIndex(
                name: "IX_Subject_Name",
                table: "Subject");
        }
    }
}
