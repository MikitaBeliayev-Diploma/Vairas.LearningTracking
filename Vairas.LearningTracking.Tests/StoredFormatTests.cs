using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NUnit.Framework;
using Vairas.LearningTracking.Business;

namespace Vairas.LearningTracking.Tests;

/// <summary>
/// What the service stores or hashes and reads back later: the fingerprint of a command, its saved answer, the body of
/// an outgoing event, the checksum of a checklist. Existing rows were written with these names in this order, so a
/// renamed or moved property would make the service refuse its own data or change what other services receive.
/// </summary>
[TestFixture, Category("Unit")]
public sealed class StoredFormatTests
{
    /// <summary>
    /// The payload of every command (hashed into its fingerprint), the saved answer of every command, and the records
    /// whose JSON is hashed: the checklist, the document decision, the incoming message, the planning basis.
    /// </summary>
    private static readonly Dictionary<Type, string> Records = new()
    {
        [typeof(CreateProgramRequest)] = "{schoolId:Guid,categoryCode:String,name:String}",
        [typeof(ProgramVersionRequest)] =
            "{schoolId:Guid,expectedRevision:Int64,pathwayCode:String,requiredTheoryMinutes:Int32,requiredPractic"
            + "alMinutes:Int32,theoryMinutesPerUnit:Int32,practicalMinutesPerUnit:Int32,effectiveFrom:DateOnly,effe"
            + "ctiveTo:DateOnly?,checklistVersionId:Guid,topics:{topicId:Guid,key:String,name:String,description:St"
            + "ring}[],assessments:{definitionId:Guid,definitionVersionId:Guid,code:String,name:String,trainingKind"
            + ":enum(Theory|Practical),stage:enum(Midterm|Final),minimumMark:Int32,maximumMark:Int32,passingMark:In"
            + "t32,requiredForCompletion:Boolean,topicIds:Guid[],requirements:{requirementId:Guid,code:String,kind:"
            + "enum(MinimumTheoryMinutes|MinimumPracticalMinutes|AssessmentPassed|MinimumMark),minimumMinutes:Int32"
            + "?,prerequisiteDefinitionVersionId:Guid?,minimumMark:Int32?}[]}[],sources:{sourceId:Guid,ruleCode:Str"
            + "ing,sourceUri:String,edition:String,applicability:String,effectiveFrom:DateOnly,effectiveTo:DateOnly"
            + "?,unitDescription:String,verified:Boolean}[],planningPolicies:{kind:enum(Theory|Practical),lessonMin"
            + "utes:Int32,allowShortFinalLesson:Boolean,minimumFinalLessonMinutes:Int32}[]}",
        [typeof(RevisionRequest)] = "{expectedRevision:Int64,reason:String}",
        [typeof(StartTrainingRequest)] = "{schoolId:Guid,enrollmentId:Guid,programVersionId:Guid}",
        [typeof(PracticalFactsRequest)] =
            "{schoolId:Guid,enrollmentId:Guid,lessonId:Guid,programVersionId:Guid,sourceSnapshotId:Guid,trainingM"
            + "inutes:Int32,distanceKm:Decimal,topicIds:Guid[],durationExplanation:String,expectedRevision:Int64?,c"
            + "orrectionReason:String}",
        [typeof(TheoryFactsRequest)] =
            "{schoolId:Guid,lessonId:Guid,sourceSnapshotId:Guid,trainingMinutes:Int32,attendanceRows:{enrollmentI"
            + "d:Guid,studentId:Guid,attendance:enum(Present|Absent)}[],durationExplanation:String,expectedRevision"
            + ":Int64?,correctionReason:String}",
        [typeof(EvaluateReadinessRequest)] = "{assessmentDefinitionVersionId:Guid}",
        [typeof(ReadinessDecisionRequest)] =
            "{evaluationId:Guid,decision:enum(Approved|NotApproved),reason:String,expectedRevision:Int64}",
        [typeof(AssessmentResultRequest)] =
            "{schoolId:Guid,enrollmentId:Guid,assessmentDefinitionVersionId:Guid,mark:Int32,assessedAt:DateTimeOf"
            + "fset,readinessDecisionId:Guid?,appointmentId:Guid?,comment:String,topicMarks:{assessmentTopicId:Guid"
            + ",mark:Int32,comment:String}[]}",
        [typeof(CorrectAssessmentRequest)] =
            "{expectedRevision:Int64,mark:Int32,status:enum(Recorded|ReviewRequired|Annulled),correctionReason:St"
            + "ring,reviewedInvalidationAt:DateTimeOffset?,comment:String,topicMarks:{assessmentTopicId:Guid,mark:I"
            + "nt32,comment:String}[]}",
        [typeof(PrepareEvidenceRequest)] = "{kind:enum(Journal|CompletionReport)}",
        [typeof(ReportingDeclarationRequest)] = "{snapshotId:Guid,statement:String}",
        [typeof(DocumentReleaseRequest)] =
            "{schoolId:Guid,enrollmentId:Guid,snapshotId:Guid,expectedDependencyRevision:Int64,documentVersionId:"
            + "Guid,actorUserId:Guid,kind:String,artifactDigest:String,purpose:String,teacherId:Guid?}",
        [typeof(IntegrationMessage)] =
            "{eventId:Guid,eventType:String,eventVersion:Int32,producer:String,schoolId:Guid,aggregateId:Guid,agg"
            + "regateVersion:Int64,occurredAt:DateTimeOffset,correlationId:String,payload:String}",
        [typeof(ProgramResponse)] = "{programId:Guid,schoolId:Guid,categoryCode:String,name:String,revision:Int64}",
        [typeof(ProgramVersionResponse)] =
            "{programVersionId:Guid,programId:Guid,schoolId:Guid,version:Int32,status:enum(Draft|Published|Retire"
            + "d),revision:Int64,curriculum:{schoolId:Guid,expectedRevision:Int64,pathwayCode:String,requiredTheory"
            + "Minutes:Int32,requiredPracticalMinutes:Int32,theoryMinutesPerUnit:Int32,practicalMinutesPerUnit:Int3"
            + "2,effectiveFrom:DateOnly,effectiveTo:DateOnly?,checklistVersionId:Guid,topics:{topicId:Guid,key:Stri"
            + "ng,name:String,description:String}[],assessments:{definitionId:Guid,definitionVersionId:Guid,code:St"
            + "ring,name:String,trainingKind:enum(Theory|Practical),stage:enum(Midterm|Final),minimumMark:Int32,max"
            + "imumMark:Int32,passingMark:Int32,requiredForCompletion:Boolean,topicIds:Guid[],requirements:{require"
            + "mentId:Guid,code:String,kind:enum(MinimumTheoryMinutes|MinimumPracticalMinutes|AssessmentPassed|Mini"
            + "mumMark),minimumMinutes:Int32?,prerequisiteDefinitionVersionId:Guid?,minimumMark:Int32?}[]}[],source"
            + "s:{sourceId:Guid,ruleCode:String,sourceUri:String,edition:String,applicability:String,effectiveFrom:"
            + "DateOnly,effectiveTo:DateOnly?,unitDescription:String,verified:Boolean}[],planningPolicies:{kind:enu"
            + "m(Theory|Practical),lessonMinutes:Int32,allowShortFinalLesson:Boolean,minimumFinalLessonMinutes:Int3"
            + "2}[]}}",
        [typeof(TrainingEnrollmentResponse)] =
            "{enrollmentId:Guid,schoolId:Guid,studentId:Guid,programVersionId:Guid?,dependencyRevision:Int64}",
        [typeof(PracticalRecordResult)] =
            "{recordId:Guid,enrollmentId:Guid,revision:Int64,factVersion:Int32,status:String,facts:{schoolId:Guid"
            + ",enrollmentId:Guid,lessonId:Guid,programVersionId:Guid,sourceSnapshotId:Guid,trainingMinutes:Int32,d"
            + "istanceKm:Decimal,topicIds:Guid[],durationExplanation:String,expectedRevision:Int64?,correctionReaso"
            + "n:String},responses:{role:enum(Instructor|Student),response:enum(Confirm|Dispute),factVersion:Int32}"
            + "[],creditEligible:Boolean}",
        [typeof(TheoryRecordResult)] =
            "{recordId:Guid,revision:Int64,factVersion:Int32,status:String,facts:{schoolId:Guid,lessonId:Guid,sou"
            + "rceSnapshotId:Guid,trainingMinutes:Int32,attendanceRows:{enrollmentId:Guid,studentId:Guid,attendance"
            + ":enum(Present|Absent)}[],durationExplanation:String,expectedRevision:Int64?,correctionReason:String}"
            + ",confirmedBy:Guid?,confirmedAt:DateTimeOffset?,sourceCurrent:Boolean}",
        [typeof(ReadinessResponse)] =
            "{evaluationId:Guid,readinessId:Guid,enrollmentId:Guid,assessmentDefinitionVersionId:Guid,revision:In"
            + "t64,formalStatus:enum(Incomplete|Satisfied|Unverified),status:String,requirements:{requirementId:Gui"
            + "d,status:enum(Incomplete|Satisfied|Unverified),observedMinutes:Int32?,observedMark:Int32?,explanatio"
            + "n:String}[],decisionId:Guid?,decision:enum(Approved|NotApproved)?,invalidated:Boolean,decisionInvali"
            + "datedAt:DateTimeOffset?}",
        [typeof(AssessmentResponse)] =
            "{assessmentId:Guid,resultVersionId:Guid,enrollmentId:Guid,assessmentDefinitionVersionId:Guid,attempt"
            + "Number:Int32,revision:Int64,version:Int32,mark:Int32,outcome:enum(Passed|Failed),status:enum(Recorde"
            + "d|ReviewRequired|Annulled),assessedAt:DateTimeOffset,readinessDecisionId:Guid?,readinessInvalidatedA"
            + "t:DateTimeOffset?,reviewedInvalidationAt:DateTimeOffset?}",
        [typeof(EvidenceResponse)] =
            "{snapshotId:Guid,enrollmentId:Guid,programVersionId:Guid,kind:enum(Journal|CompletionReport),status:"
            + "enum(Ready|Incomplete),dependencyRevision:Int64,checklistVersionId:Guid?,current:Boolean,checks:{cod"
            + "e:String,field:String,scope:enum(Snapshot|EvidenceItem),evidenceItemId:Guid?,outcome:enum(Satisfied|"
            + "Unsatisfied|Unverified),explanation:String}[],schoolId:Guid}",
        [typeof(ReportingDeclarationResponse)] = "{declarationId:Guid,snapshotId:Guid,declaredAt:DateTimeOffset}",
        [typeof(DocumentReleaseResponse)] =
            "{operationId:Guid,status:String,evaluatedRevision:Int64,decidedAt:DateTimeOffset,reason:String}",
        [typeof(ChecklistPolicy)] =
            "{versionId:Guid,schoolId:Guid,category:String,pathway:String,sourceUri:String,edition:String,verifie"
            + "dBy:Guid,verifiedAt:DateTimeOffset,effectiveFrom:DateOnly,effectiveTo:DateOnly?,synthetic:Boolean,pr"
            + "acticalFields:String[],journalChecks:String[]}",
        [typeof(Participant)] = "{enrollmentId:Guid,studentId:Guid}",
        [typeof(Allocation)] =
            "{lessonId:Guid,kind:enum(Theory|Practical),enrollmentId:Guid?,groupId:Guid?,minutes:Int32,status:Str"
            + "ing}",
    };

    private static readonly Dictionary<string, string> EventPayloads = new()
    {
        ["AssessmentFailed"] = "{schoolId:string,enrollmentId:string,assessmentId:string,assessedAt:string}",
        ["AssessmentPassed"] = "{schoolId:string,enrollmentId:string,assessmentId:string,assessedAt:string}",
        ["AssessmentResultRevised"] =
            "{schoolId:string,enrollmentId:string,assessmentId:string,version:number,status:string}",
        ["PracticalRecordConfirmed"] =
            "{schoolId:string,enrollmentId:string,lessonId:string,recordId:string,recordRevision:number,creditedD"
            + "urationMinutes:number,confirmedAt:string}",
        ["PracticalRecordRevised"] =
            "{schoolId:string,enrollmentId:string,lessonId:string,recordId:string,previousRevision:number,recordR"
            + "evision:number,revisedAt:string}",
        ["TrainingEvidenceInvalidated"] =
            "{schoolId:string,enrollmentId:string,dependencyRevision:number,reason:string}",
    };

    private static readonly ChecklistPolicy FixedPolicy = new(
        Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"),
        Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002"),
        "B",
        "synthetic",
        "https://synthetic.invalid/checklist",
        "test-only",
        Guid.Parse("aaaaaaaa-0000-0000-0000-000000000003"),
        new(2026, 11, 23, 12, 0, 0, TimeSpan.Zero),
        new(2026, 1, 1),
        new(2027, 1, 1),
        true,
        ["Identity", "ActualInterval"],
        ["Programme", "Sources"]
    );

    private static IEnumerable<Type> StoredRecords => Records.Keys;

    [TestCaseSource(nameof(StoredRecords))]
    public void A_stored_or_hashed_record_keeps_its_property_names_order_and_values(Type record)
    {
        Assert.That(Describe(record), Is.EqualTo(Records[record]));
    }

    [Test]
    public async Task The_fingerprint_of_a_command_is_the_hash_of_its_name_target_actor_channel_and_payload()
    {
        var w = new TestWorld();
        var admin = w.Admin;
        await w.Programs.CreateProgramAsync(new(w.School, "B", "Synthetic programme"), Guid.NewGuid(), admin, default);
        var created = w.Memory.Rows.OfType<LearningOperation>().Single();
        Assert.That(created.Command, Is.EqualTo("CreateProgram"));
        Assert.That(
            created.Fingerprint,
            Is.EqualTo(
                Hash(
                    """{"command":"CreateProgram","target":null,"userId":"<0>","channel":"Web","payload":{"schoolId":"<1>","categoryCode":"B","name":"Synthetic programme"}}"""
                        .Replace("<0>", w.AdminUser.ToString("D"))
                        .Replace("<1>", w.School.ToString("D"))
                )
            )
        );
    }

    [Test]
    public async Task The_fingerprint_of_a_confirmation_hashes_the_revision_and_the_reason()
    {
        var w = new TestWorld();
        await w.Published();
        var practical = await w.Practical();
        await w.PracticalConfirmations.RespondAsync(
            w.School,
            practical.RecordId,
            practical.Revision,
            ResponseKind.Confirm,
            null,
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        var theory = await w.Theory();
        await w.TheoryConfirmations.ConfirmTheoryAsync(
            w.School,
            theory.RecordId,
            theory.Revision,
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        var operations = w.Memory.Rows.OfType<LearningOperation>().ToArray();
        Assert.That(
            operations.Single(x => x.Command == "ConfirmPracticalRecord").Fingerprint,
            Is.EqualTo(
                Hash(
                    """{"command":"ConfirmPracticalRecord","target":"<0>","userId":"<1>","channel":"Web","payload":{"revision":<2>,"reason":null}}"""
                        .Replace("<0>", practical.RecordId.ToString("D"))
                        .Replace("<1>", w.TeacherUser.ToString("D"))
                        .Replace("<2>", practical.Revision.ToString())
                )
            )
        );
        Assert.That(
            operations.Single(x => x.Command == "ConfirmTheoryRecord").Fingerprint,
            Is.EqualTo(
                Hash(
                    """{"command":"ConfirmTheoryRecord","target":"<0>","userId":"<1>","channel":"Web","payload":{"revision":<2>}}"""
                        .Replace("<0>", theory.RecordId.ToString("D"))
                        .Replace("<1>", w.TeacherUser.ToString("D"))
                        .Replace("<2>", theory.Revision.ToString())
                )
            )
        );
    }

    [Test]
    public async Task The_saved_answer_of_a_command_is_read_back_as_the_same_answer()
    {
        var w = new TestWorld();
        var operation = Guid.NewGuid();
        var admin = w.Admin;
        var first = await w.Programs.CreateProgramAsync(
            new(w.School, "B", "Synthetic programme"),
            operation,
            admin,
            default
        );
        var saved = w.Memory.Rows.OfType<LearningOperation>().Single();
        Assert.That(
            saved.ResultJson,
            Is.EqualTo(
                """{"programId":"<0>","schoolId":"<1>","categoryCode":"B","name":"Synthetic programme","revision":1}"""
                    .Replace("<0>", first.Value.ProgramId.ToString("D"))
                    .Replace("<1>", w.School.ToString("D"))
            )
        );
        var replay = await w.Programs.CreateProgramAsync(
            new(w.School, "B", "Synthetic programme"),
            operation,
            admin,
            default
        );
        Assert.That(replay.Replayed, Is.True);
        Assert.That(replay.Value, Is.EqualTo(first.Value));
    }

    [Test]
    public async Task Outgoing_events_keep_the_names_and_order_of_their_payload()
    {
        var w = new TestWorld();
        await w.Published();
        var practical = await w.Practical(true);
        await w.Theory(true);
        var approval = await w.Approved();
        w.Clock.Now = w.Clock.Now.AddSeconds(1);
        var assessment = (
            await w.Assessments.AssessAsync(
                new(w.School, w.Enrollment, w.FinalDefinition, 8, w.Clock.Now, approval.DecisionId),
                Guid.NewGuid(),
                w.Instructor,
                default
            )
        ).Value;
        await w.AssessmentCorrections.CorrectAssessmentAsync(
            w.School,
            assessment.AssessmentId,
            new(assessment.Revision, 9, ResultStatus.Recorded, "Corrected recorded grade"),
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        await w.PracticalJournal.PracticalAsync(
            practical.RecordId,
            practical.Facts with
            {
                ExpectedRevision = practical.Revision,
                CorrectionReason = "Distance needs review",
                DistanceKm = 13,
            },
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        await w.Assessments.AssessAsync(
            new(w.School, w.Enrollment, w.MidtermDefinition, 3, w.Clock.Now),
            Guid.NewGuid(),
            w.Instructor,
            default
        );
        var payloads = w
            .Memory.Rows.OfType<OutboxMessage>()
            .GroupBy(x => x.EventType)
            .ToDictionary(
                g => g.Key,
                g =>
                    string.Join(
                        " || ",
                        g.Select(x => Shape(JsonDocument.Parse(x.Payload).RootElement)).Distinct().Order()
                    )
            );
        Assert.That(payloads, Is.EquivalentTo(EventPayloads));
    }

    [Test]
    public void The_checksum_of_a_checklist_is_the_hash_of_its_published_form()
    {
        Assert.That(
            Wire.Save(FixedPolicy),
            Is.EqualTo(
                "{\"versionId\":\"aaaaaaaa-0000-0000-0000-000000000001\",\"schoolId\":\"aaaaaaaa-0000-0000-0000-000000000002"
                    + "\",\"category\":\"B\",\"pathway\":\"synthetic\",\"sourceUri\":\"https://synthetic.invalid/checklist\",\"edition\":\""
                    + "test-only\",\"verifiedBy\":\"aaaaaaaa-0000-0000-0000-000000000003\",\"verifiedAt\":\"2026-11-23T12:00:00+00:"
                    + "00\",\"effectiveFrom\":\"2026-01-01\",\"effectiveTo\":\"2027-01-01\",\"synthetic\":true,\"practicalFields\":[\"Ide"
                    + "ntity\",\"ActualInterval\"],\"journalChecks\":[\"Programme\",\"Sources\"]}"
            )
        );
    }

    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    /// <summary>The JSON form of a record: property names in their order, with the type of each value.</summary>
    private static string Describe(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } inner)
        {
            return Describe(inner) + "?";
        }

        if (type.IsArray)
        {
            return Describe(type.GetElementType()!) + "[]";
        }

        if (type.IsEnum)
        {
            return "enum(" + string.Join('|', Enum.GetNames(type)) + ")";
        }

        if (type.Assembly == typeof(Wire).Assembly || type.Assembly == typeof(ISchoolRow).Assembly)
        {
            return "{"
                + string.Join(
                    ',',
                    type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                        .Where(property => property.Name != "EqualityContract")
                        .Select(property =>
                            JsonNamingPolicy.CamelCase.ConvertName(property.Name)
                            + ":"
                            + Describe(property.PropertyType)
                        )
                )
                + "}";
        }

        return type.Name;
    }

    private static string Shape(JsonElement value)
    {
        return value.ValueKind switch
        {
            JsonValueKind.Object => "{"
                + string.Join(
                    ',',
                    value.EnumerateObject().Select(property => property.Name + ":" + Shape(property.Value))
                )
                + "}",
            JsonValueKind.Array => "[" + string.Join(',', value.EnumerateArray().Select(Shape).Distinct()) + "]",
            JsonValueKind.String => "string",
            JsonValueKind.Number => "number",
            JsonValueKind.True or JsonValueKind.False => "boolean",
            _ => "null",
        };
    }
}
