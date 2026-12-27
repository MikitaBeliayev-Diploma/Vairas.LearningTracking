namespace Vairas.LearningTracking.Persistence.Repositories;

/// <summary>
/// Raw SQL on a connection of the delivery role: the queue spans every school, and only that role may read the two
/// tables without a school selected.
/// </summary>
public sealed class ReconciliationQueueRepository(string connectionString) : IReconciliationQueueRepository
{
    public async Task<LessonSourceReference[]> ListLessonSourcesAsync(int take, CancellationToken ct)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT school_id,lesson_id FROM lesson_source_state ORDER BY last_verified_at,school_id,lesson_id LIMIT @take";
        command.Parameters.AddWithValue("take", take);
        var sources = new List<LessonSourceReference>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            sources.Add(new(reader.GetGuid(0), reader.GetGuid(1)));
        }

        return [.. sources];
    }

    public async Task<EnrollmentReference[]> ListEnrollmentsAfterAsync(
        EnrollmentReference last,
        int take,
        CancellationToken ct
    )
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT school_id,id FROM student_training WHERE (school_id,id)>(@school,@id) ORDER BY school_id,id LIMIT @take";
        command.Parameters.AddWithValue("school", last.SchoolId);
        command.Parameters.AddWithValue("id", last.EnrollmentId);
        command.Parameters.AddWithValue("take", take);
        var enrollments = new List<EnrollmentReference>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            enrollments.Add(new(reader.GetGuid(0), reader.GetGuid(1)));
        }

        return [.. enrollments];
    }
}
