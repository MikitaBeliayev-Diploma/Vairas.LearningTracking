namespace Vairas.LearningTracking.Domain.Entities;

public sealed class TrainingProgramVersion : ISchoolRow
{
    public required Guid Id { get; init; }
    public required Guid SchoolId { get; init; }
    public required Guid ProgramId { get; init; }
    public int Version { get; set; }
    public ProgramStatus Status { get; set; }
    public string PathwayCode { get; set; } = "";
    public int RequiredTheoryMinutes { get; set; }
    public int RequiredPracticalMinutes { get; set; }
    public int TheoryMinutesPerUnit { get; set; }
    public int PracticalMinutesPerUnit { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool LegalBasisVerified { get; set; }
    public required Guid CreatedBy { get; init; }
    public DateTimeOffset CreatedAt { get; set; }
    public Guid? PublishedBy { get; set; }
    public DateTimeOffset? PublishedAt { get; set; }
    public DateTimeOffset? RetiredAt { get; set; }
    public Guid? JournalChecklistVersionId { get; set; }

    /// <summary>Replaces the descriptive part of a draft. Topics, assessments and rule sources are stored in their own rows.</summary>
    public void Describe(
        string pathwayCode,
        int requiredTheoryMinutes,
        int requiredPracticalMinutes,
        int theoryMinutesPerUnit,
        int practicalMinutesPerUnit,
        DateOnly effectiveFrom,
        DateOnly? effectiveTo,
        Guid? journalChecklistVersionId,
        bool legalBasisVerified
    )
    {
        PathwayCode = pathwayCode;
        RequiredTheoryMinutes = requiredTheoryMinutes;
        RequiredPracticalMinutes = requiredPracticalMinutes;
        TheoryMinutesPerUnit = theoryMinutesPerUnit;
        PracticalMinutesPerUnit = practicalMinutesPerUnit;
        EffectiveFrom = effectiveFrom;
        EffectiveTo = effectiveTo;
        JournalChecklistVersionId = journalChecklistVersionId;
        LegalBasisVerified = legalBasisVerified;
    }

    public void Publish(Guid publishedBy, DateTimeOffset publishedAt)
    {
        Status = ProgramStatus.Published;
        PublishedBy = publishedBy;
        PublishedAt = publishedAt;
    }

    public void Retire(DateTimeOffset retiredAt)
    {
        Status = ProgramStatus.Retired;
        RetiredAt = retiredAt;
    }
}
