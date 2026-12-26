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

    private static ProgramResponse ProgramDto(TrainingProgram p) =>
        new(p.Id, p.SchoolId, p.CategoryCode, p.Name, p.Revision);

    public async Task<CommandResult<ProgramResponse>> CreateProgramAsync(
        CreateProgramRequest request,
        Guid operation,
        LearningActor actor,
        CancellationToken ct
    )
    {
        InputRules.RequireText(request.Name, 200);
        InputRules.RequireText(request.CategoryCode, 16);
        var authority = await admission.AuthorizeAsync(request.SchoolId, actor, null, ct);
        authority.RequireAdministrator();
        return await operationJournal.ExecuteAsync(
            request.SchoolId,
            operation,
            "CreateProgram",
            null,
            request,
            actor,
            authority,
            () =>
            {
                var program = new TrainingProgram
                {
                    Id = Guid.NewGuid(),
                    SchoolId = request.SchoolId,
                    CategoryCode = request.CategoryCode.Trim(),
                    Name = request.Name.Trim(),
                    Revision = 1,
                    CreatedAt = Now,
                };
                programRepository.Add(program);
                return Task.FromResult(ProgramDto(program));
            },
            ct
        );
    }

    public async Task<ProgramResponse[]> ProgramsAsync(Guid school, LearningActor actor, CancellationToken ct)
    {
        var authority = await admission.AuthorizeAsync(school, actor, null, ct);
        authority.RequireAdministrator();
        await using var transaction = await unitOfWork.BeginTransactionAsync(school, false, ct);
        return (await programRepository.ListAsync(ct)).OrderBy(x => x.Name).Select(ProgramDto).ToArray();
    }

    public async Task<ProgramVersionResponse[]> ProgramVersionsAsync(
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
        var result = new List<ProgramVersionResponse>();
        foreach (var version in versions.OrderByDescending(x => x.Version))
        {
            result.Add(await programVersionReader.ReadAsync(root, version, ct));
        }

        return result.ToArray();
    }

    public async Task<ProgramVersionResponse> VersionAsync(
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
