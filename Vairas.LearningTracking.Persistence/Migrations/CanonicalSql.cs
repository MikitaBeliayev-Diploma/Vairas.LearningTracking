namespace Vairas.LearningTracking.Persistence.Migrations;
public static class CanonicalSql
{
    public static string Read(string file)
    {
        using var stream = typeof(CanonicalSql).Assembly.GetManifestResourceStream($"Vairas.LearningTracking.Persistence.Migrations.Sql.{file}") ?? throw new InvalidOperationException("Missing frozen migration SQL.");
        using var reader = new StreamReader(stream); return reader.ReadToEnd();
    }
}
