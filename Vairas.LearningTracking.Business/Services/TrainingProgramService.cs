namespace Vairas.LearningTracking.Business.Services;

public sealed class TrainingProgramService(
    IUnitOfWork unitOfWork,
    ITrainingProgramRepository programRepository,
    ILearningAdmission admission,
    IOperationJournal operationJournal,
    IProgramVersionReader programVersionReader,
    TimeProvider clock
) : ITrainingProgramService
{
    private DateTimeOffset Now => clock.GetUtcNow();

    public async Task<CommandOutcome<ProgramDto>> CreateProgramAsync(
        CreateProgramCommand command,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireText(command.Name, 200);
        InputRules.RequireText(command.CategoryCode, 16);
        var authority = await admission.AuthorizeAsync(command.SchoolId, actor, null, ct);
        authority.RequireAdministrator();
        return await operationJournal.ExecuteAsync(
            command.SchoolId,
            operation,
            "CreateProgram",
            null,
            command,
            actor,
            authority,
            () =>
            {
                var program = new TrainingProgram
                {
                    Id = Guid.NewGuid(),
                    SchoolId = command.SchoolId,
                    CategoryCode = command.CategoryCode.Trim(),
                    Name = command.Name.Trim(),
                    Revision = 1,
                    CreatedAt = Now,
                };
                programRepository.Add(program);
                return Task.FromResult(program.ToDto());
            },
            ct
        );
    }

    public async Task<ProgramDto[]> ProgramsAsync(Guid school, LearningActor actor, CancellationToken ct)
    {
        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return (await programRepository.ListAsync(ct)).OrderBy(x => x.Name).Select(x => x.ToDto()).ToArray();
    }

    public async Task<ProgramVersionDto[]> ProgramVersionsAsync(
        Guid school,
        Guid program,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var root = await programRepository.FindAsync(program, ct).RequiredAsync();
        var versions = await programRepository.ListVersionsAsync(program, ct);
        var result = new List<ProgramVersionDto>();
        foreach (var version in versions.OrderByDescending(x => x.Version))
        {
            result.Add(await programVersionReader.ReadAsync(root, version, ct));
        }

        return result.ToArray();
    }

    public async Task<ProgramVersionDto> VersionAsync(
        Guid school,
        Guid version,
        LearningActor actor,
        CancellationToken ct
    )
    {
        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        var v = await programRepository.FindVersionAsync(version, ct).RequiredAsync();
        return await programVersionReader.ReadAsync(
            await programRepository.FindAsync(v.ProgramId, ct).RequiredAsync(),
            v,
            ct
        );
    }
}
