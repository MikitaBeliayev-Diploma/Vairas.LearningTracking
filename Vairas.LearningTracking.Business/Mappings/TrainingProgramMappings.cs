namespace Vairas.LearningTracking.Business.Mappings;

public static class TrainingProgramMappings
{
    public static ProgramDto ToDto(this TrainingProgram program)
    {
        return new(program.Id, program.SchoolId, program.CategoryCode, program.Name, program.Revision);
    }
}
