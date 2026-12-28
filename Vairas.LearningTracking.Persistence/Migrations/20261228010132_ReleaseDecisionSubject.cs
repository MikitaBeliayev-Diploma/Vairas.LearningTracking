using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Vairas.LearningTracking.Persistence.Migrations;

/// <summary>Adds the evidence snapshot and the purpose to the decisions about documents (AC-080).</summary>
public partial class ReleaseDecisionSubject : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(CanonicalSql.Read("006-release-decision-subject.sql"));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("Retained publication decisions require a reviewed retention migration.");
    }
}
