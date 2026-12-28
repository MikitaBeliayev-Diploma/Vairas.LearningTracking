using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vairas.LearningTracking.Persistence.Migrations;

/// <summary>Lets a decision about a document record that its publication was withdrawn (AC-080).</summary>
public partial class ReleaseWithdrawal : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(CanonicalSql.Read("007-release-withdrawal.sql"));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("Retained withdrawal records require a reviewed retention migration.");
    }
}
