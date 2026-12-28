namespace Vairas.LearningTracking.Domain.Constants;

/// <summary>
/// Every reason this service refuses or fails for. The code is what the services on the internal routes receive and
/// what tests and stored planning gaps name, so it never changes; the sentence is what a person reads.
/// </summary>
public static class FailureReasons
{
    // The request itself is wrong.
    public static readonly FailureReason ValidationFailed = new("VALIDATION_FAILED", "The request is not valid.");
    public static readonly FailureReason IdempotencyKeyRequired = new(
        "IDEMPOTENCY_KEY_REQUIRED",
        "The request needs an Idempotency-Key header."
    );
    public static readonly FailureReason CreateHasNoExpectedRevision = new(
        "CREATE_HAS_NO_EXPECTED_REVISION",
        "A new record takes neither an expected revision nor a correction reason."
    );
    public static readonly FailureReason DuplicateCurriculumIdentity = new(
        "DUPLICATE_CURRICULUM_IDENTITY",
        "The programme version names the same topic, assessment, rule source or planning policy twice."
    );
    public static readonly FailureReason PlanningInputsIncomplete = new(
        "PLANNING_INPUTS_INCOMPLETE",
        "The planning request needs a programme version, teachers, time windows, a period of at most 90 days and at least one learner or group."
    );
    public static readonly FailureReason InvalidIntegrationMessage = new(
        "INVALID_INTEGRATION_MESSAGE",
        "The integration message is not one this service accepts."
    );
    public static readonly FailureReason InvalidEventHeaders = new(
        "INVALID_EVENT_HEADERS",
        "The headers of the event are not valid."
    );
    public static readonly FailureReason InvalidEventSchool = new(
        "INVALID_EVENT_SCHOOL",
        "The event does not name its school consistently."
    );
    public static readonly FailureReason EventAggregateMismatch = new(
        "EVENT_AGGREGATE_MISMATCH",
        "The body of the event does not belong to the aggregate its headers name."
    );

    // The caller is not known or not allowed.
    public static readonly FailureReason AuthenticationRequired = new(
        "AUTHENTICATION_REQUIRED",
        "Authentication is required."
    );
    public static readonly FailureReason InvalidIdentity = new(
        "INVALID_IDENTITY",
        "The token does not identify a person."
    );
    public static readonly FailureReason SessionInvalid = new("SESSION_INVALID", "The session is no longer valid.");
    public static readonly FailureReason AccessDenied = new(
        "ACCESS_DENIED",
        "You do not have permission for this action in this school."
    );
    public static readonly FailureReason NotFound = new("NOT_FOUND", "The resource was not found.");

    // The state changed, or the same key was used for something else.
    public static readonly FailureReason RevisionConflict = new(
        "REVISION_CONFLICT",
        "The record was changed in the meantime. Reload and try again."
    );
    public static readonly FailureReason IdempotencyKeyReused = new(
        "IDEMPOTENCY_KEY_REUSED",
        "The Idempotency-Key was already used for a different request."
    );
    public static readonly FailureReason EventIdReused = new(
        "EVENT_ID_REUSED",
        "The event identifier was already used for a different message."
    );
    public static readonly FailureReason SourceStale = new(
        "SOURCE_STALE",
        "The lesson changed after it was verified. Verify the lesson again."
    );
    public static readonly FailureReason ReadinessEvaluationStale = new(
        "READINESS_EVALUATION_STALE",
        "The readiness evaluation is no longer the current one. Evaluate again."
    );
    public static readonly FailureReason NotDraft = new("NOT_DRAFT", "Only a draft version can be published.");
    public static readonly FailureReason NotPublished = new(
        "NOT_PUBLISHED",
        "Only a published version can be retired."
    );
    public static readonly FailureReason PublishedCurriculumImmutable = new(
        "PUBLISHED_CURRICULUM_IMMUTABLE",
        "A published programme version cannot be changed."
    );
    public static readonly FailureReason PublishedPeriodOverlap = new(
        "PUBLISHED_PERIOD_OVERLAP",
        "Another published version already covers this period."
    );
    public static readonly FailureReason AssessmentIdentityMismatch = new(
        "ASSESSMENT_IDENTITY_MISMATCH",
        "The assessment identifier already belongs to another programme or another code."
    );
    public static readonly FailureReason AssessmentCodeTaken = new(
        "ASSESSMENT_CODE_TAKEN",
        "Another assessment of the programme already has this code."
    );
    public static readonly FailureReason ProgrammeTransferUnsupported = new(
        "PROGRAMME_TRANSFER_UNSUPPORTED",
        "The enrollment already follows another programme version."
    );
    public static readonly FailureReason EnrollmentBindingChanged = new(
        "ENROLLMENT_BINDING_CHANGED",
        "The enrollment now names another learner or another licence category."
    );
    public static readonly FailureReason PracticalRecordExists = new(
        "PRACTICAL_RECORD_EXISTS",
        "This lesson already has a practical record. Correct that record instead."
    );
    public static readonly FailureReason TheoryRecordExists = new(
        "THEORY_RECORD_EXISTS",
        "This lesson already has a theory record. Correct that record instead."
    );
    public static readonly FailureReason ConfirmationNotPending = new(
        "CONFIRMATION_NOT_PENDING",
        "This participant has already confirmed this version of the record."
    );
    public static readonly FailureReason DisputedVersionClosed = new(
        "DISPUTED_VERSION_CLOSED",
        "This version was disputed. Correct the record to create a new version."
    );
    public static readonly FailureReason AppointmentAlreadyRecorded = new(
        "APPOINTMENT_ALREADY_RECORDED",
        "A result is already recorded for this appointment."
    );

    // A rule of the programme, the journal or the assessment forbids it.
    public static readonly FailureReason EnrollmentNotActive = new(
        "ENROLLMENT_NOT_ACTIVE",
        "This enrollment is no longer active, so the action is not available."
    );
    public static readonly FailureReason EnrollmentNotCompletable = new(
        "ENROLLMENT_NOT_COMPLETABLE",
        "The enrollment is neither active nor completed, so a completion report cannot be declared."
    );
    public static readonly FailureReason ProgrammeNotAssigned = new(
        "PROGRAMME_NOT_ASSIGNED",
        "The enrollment has no programme assigned yet."
    );
    public static readonly FailureReason ProgrammeNotApplicable = new(
        "PROGRAMME_NOT_APPLICABLE",
        "The programme version is not published, not verified or not in effect for this learner."
    );
    public static readonly FailureReason ProgrammeCategoryMismatch = new(
        "PROGRAMME_CATEGORY_MISMATCH",
        "The programme is for another licence category than the enrollment."
    );
    public static readonly FailureReason ProgrammeBindingMismatch = new(
        "PROGRAMME_BINDING_MISMATCH",
        "The record names another learner or another programme version than the enrollment follows."
    );
    public static readonly FailureReason ProgrammeVersionUnverified = new(
        "PROGRAMME_VERSION_UNVERIFIED",
        "The programme version is not verified, not in effect or has no verified journal checklist."
    );
    public static readonly FailureReason EnrollmentProgrammeMismatch = new(
        "ENROLLMENT_PROGRAMME_MISMATCH",
        "A selected learner follows another programme version."
    );
    public static readonly FailureReason VerifiedChecklistRequired = new(
        "VERIFIED_CHECKLIST_REQUIRED",
        "The programme version has no verified journal checklist."
    );
    public static readonly FailureReason ChecklistVersionContentChanged = new(
        "CHECKLIST_VERSION_CONTENT_CHANGED",
        "The journal checklist changed after the programme version was published."
    );
    public static readonly FailureReason VerifiedSchoolAssociationRequired = new(
        "VERIFIED_SCHOOL_ASSOCIATION_REQUIRED",
        "The school does not confirm that this learner is assigned to this programme version."
    );
    public static readonly FailureReason VerifiedSourceRequired = new(
        "VERIFIED_SOURCE_REQUIRED",
        "The lesson has not been verified yet."
    );
    public static readonly FailureReason CompletedSourceRequired = new(
        "COMPLETED_SOURCE_REQUIRED",
        "Only a lesson that was actually completed can be recorded."
    );
    public static readonly FailureReason TheorySourceRequired = new(
        "THEORY_SOURCE_REQUIRED",
        "This lesson is not a theory lesson."
    );
    public static readonly FailureReason SourceEnrollmentMismatch = new(
        "SOURCE_ENROLLMENT_MISMATCH",
        "The lesson is not a practical lesson of this enrollment."
    );
    public static readonly FailureReason TopicProgrammeMismatch = new(
        "TOPIC_PROGRAMME_MISMATCH",
        "A topic does not belong to the programme of the learner."
    );
    public static readonly FailureReason RecordIdentityImmutable = new(
        "RECORD_IDENTITY_IMMUTABLE",
        "A record keeps its lesson and its enrollment; create another record instead."
    );
    public static readonly FailureReason ValidFactVersionRequired = new(
        "VALID_FACT_VERSION_REQUIRED",
        "The current version of the record is not valid and cannot be confirmed or disputed."
    );
    public static readonly FailureReason RosterMismatch = new(
        "ROSTER_MISMATCH",
        "The submitted learners differ from the group roster of this lesson."
    );
    public static readonly FailureReason RosterStudentMismatch = new(
        "ROSTER_STUDENT_MISMATCH",
        "A learner on the roster does not match the enrolled student."
    );
    public static readonly FailureReason FinalDefinitionRequired = new(
        "FINAL_DEFINITION_REQUIRED",
        "Readiness is evaluated only for a final assessment of the programme the learner follows."
    );
    public static readonly FailureReason ReadinessRequirementsNotSatisfied = new(
        "READINESS_REQUIREMENTS_NOT_SATISFIED",
        "The readiness requirements are not satisfied by the current confirmed evidence."
    );
    public static readonly FailureReason CurrentReadinessApprovalRequired = new(
        "CURRENT_READINESS_APPROVAL_REQUIRED",
        "A final assessment needs the current readiness approval of this learner."
    );
    public static readonly FailureReason MidtermHasNoFinalReadiness = new(
        "MIDTERM_HAS_NO_FINAL_READINESS",
        "A midterm assessment does not take a readiness approval."
    );
    public static readonly FailureReason AssessmentProgrammeMismatch = new(
        "ASSESSMENT_PROGRAMME_MISMATCH",
        "The assessment does not belong to the programme the learner follows, or it is dated before the training started."
    );
    public static readonly FailureReason AssessmentAppointmentMismatch = new(
        "ASSESSMENT_APPOINTMENT_MISMATCH",
        "The result does not match the appointment: learner, assessment, assessor or time differ."
    );
    public static readonly FailureReason AssessmentTopicMismatch = new(
        "ASSESSMENT_TOPIC_MISMATCH",
        "A topic mark names a topic that is not part of this assessment."
    );
    public static readonly FailureReason AssessmentNotApplicable = new(
        "ASSESSMENT_NOT_APPLICABLE",
        "This assessment does not apply to the enrollment at that time."
    );
    public static readonly FailureReason MarkOutsidePinnedScale = new(
        "MARK_OUTSIDE_PINNED_SCALE",
        "The mark is outside the scale of this assessment."
    );
    public static readonly FailureReason AnnulledAttemptClosed = new(
        "ANNULLED_ATTEMPT_CLOSED",
        "An annulled attempt cannot be recorded again."
    );
    public static readonly FailureReason AnnulmentRetainsHistoricalMark = new(
        "ANNULMENT_RETAINS_HISTORICAL_MARK",
        "An annulment keeps the mark that was recorded."
    );
    public static readonly FailureReason ExactHistoricalReviewRequired = new(
        "EXACT_HISTORICAL_REVIEW_REQUIRED",
        "The correction must name the exact withdrawal of the approval it reviews."
    );
    public static readonly FailureReason AssessmentWithoutValidApproval = new(
        "ASSESSMENT_WITHOUT_VALID_APPROVAL",
        "The assessment was held without a valid approval and cannot stay recorded."
    );
    public static readonly FailureReason CurrentReadyCompletionReportRequired = new(
        "CURRENT_READY_COMPLETION_REPORT_REQUIRED",
        "The declaration needs the current completion report of this enrollment, and the report must be ready."
    );
    public static readonly FailureReason PublishedCompletionReportRequired = new(
        "PUBLISHED_COMPLETION_REPORT_REQUIRED",
        "The declaration needs a completion report that an administrator reviewed and published as ready."
    );
    public static readonly FailureReason CategoryMismatch = new(
        "CATEGORY_MISMATCH",
        "A selected learner or group is of another licence category than the programme."
    );
    public static readonly FailureReason NoEligibleParticipants = new(
        "NO_ELIGIBLE_PARTICIPANTS",
        "A selected group has nobody who can be planned."
    );
    public static readonly FailureReason PlanningPolicyRequired = new(
        "PLANNING_POLICY_REQUIRED",
        "The programme version has no lesson planning policy for this kind of training."
    );
    public static readonly FailureReason GroupDemandRequiresExplicitSplit = new(
        "GROUP_DEMAND_REQUIRES_EXPLICIT_SPLIT",
        "The learners of the group have different amounts of training left; plan them separately."
    );
    public static readonly FailureReason NoConfiguredPlacementOptions = new(
        "NO_CONFIGURED_PLACEMENT_OPTIONS",
        "No lesson fits the offered teachers, vehicles and time windows."
    );
    public static readonly FailureReason PlanningLimitExceeded = new(
        "PLANNING_LIMIT_EXCEEDED",
        "The request is too large to plan at once."
    );

    // A rule of the curriculum or of the journal, checked by LearningRules.
    public static readonly FailureReason TrainingMinutesOutsideInterval = new(
        "TRAINING_MINUTES_OUTSIDE_INTERVAL",
        "Teaching minutes must be greater than zero and within the actual interval of the lesson."
    );
    public static readonly FailureReason DurationExplanationRequired = new(
        "DURATION_EXPLANATION_REQUIRED",
        "Explain why fewer teaching minutes than the lesson interval are recorded."
    );
    public static readonly FailureReason InvalidProgrammeMinutes = new(
        "INVALID_PROGRAMME_MINUTES",
        "Required minutes cannot be negative, and a training unit must be longer than zero minutes."
    );
    public static readonly FailureReason InvalidEffectivePeriod = new(
        "INVALID_EFFECTIVE_PERIOD",
        "The programme version cannot end before it takes effect."
    );
    public static readonly FailureReason VerifiedRulesRequired = new(
        "VERIFIED_RULES_REQUIRED",
        "A programme version is published with a checklist and with verified legal sources that cover its whole period."
    );
    public static readonly FailureReason ProgrammeExpired = new(
        "PROGRAMME_EXPIRED",
        "The programme version has already ended and cannot be published."
    );
    public static readonly FailureReason InvalidAssessmentScale = new(
        "INVALID_ASSESSMENT_SCALE",
        "The lowest mark of an assessment must be below the highest, and the passing mark must lie between them."
    );
    public static readonly FailureReason DuplicateDefinition = new(
        "DUPLICATE_DEFINITION",
        "An assessment appears in the programme version more than once."
    );
    public static readonly FailureReason RequirementDefinitionMismatch = new(
        "REQUIREMENT_DEFINITION_MISMATCH",
        "An admission requirement belongs to an assessment of another programme version."
    );
    public static readonly FailureReason InvalidRequirementKind = new(
        "INVALID_REQUIREMENT_KIND",
        "An admission requirement has an unknown kind."
    );
    public static readonly FailureReason InvalidMinuteRequirement = new(
        "INVALID_MINUTE_REQUIREMENT",
        "A requirement of training minutes names minutes only: no earlier assessment and no mark."
    );
    public static readonly FailureReason InvalidAssessmentPrerequisite = new(
        "INVALID_ASSESSMENT_PREREQUISITE",
        "A requirement of an earlier assessment names another assessment of the same programme version and no minutes."
    );
    public static readonly FailureReason InvalidMarkRequirement = new(
        "INVALID_MARK_REQUIREMENT",
        "A requirement of a passed assessment names no mark; a requirement of a mark names one within the scale of that assessment."
    );
    public static readonly FailureReason CyclicPrerequisites = new(
        "CYCLIC_PREREQUISITES",
        "The assessments of the programme version require each other in a circle."
    );
    public static readonly FailureReason InvalidPlanningPolicy = new(
        "INVALID_PLANNING_POLICY",
        "The lesson planning policy of the programme version is not usable: check the lesson length and the shortest final lesson."
    );
    public static readonly FailureReason RemainderNotPlannable = new(
        "REMAINDER_NOT_PLANNABLE",
        "The training left does not divide into lessons of the configured length, and a shorter final lesson is not allowed."
    );

    // Something this service depends on did not answer, or answered what cannot be trusted.
    public static readonly FailureReason DependencyUnavailable = new(
        "DEPENDENCY_UNAVAILABLE",
        "A service this operation depends on is unavailable."
    );
    public static readonly FailureReason ProviderNotConfigured = new(
        "PROVIDER_NOT_CONFIGURED",
        "This function is not connected in this environment."
    );
    public static readonly FailureReason AdmissionExpired = new(
        "ADMISSION_EXPIRED",
        "The permission check took too long and expired. Try again."
    );
    public static readonly FailureReason AuthorityExpired = new(
        "AUTHORITY_EXPIRED",
        "The permission check took too long and expired. Try again."
    );
    public static readonly FailureReason InvalidSessionEvidence = new(
        "INVALID_SESSION_EVIDENCE",
        "The session could not be verified."
    );
    public static readonly FailureReason InvalidSchoolEvidence = new(
        "INVALID_SCHOOL_EVIDENCE",
        "The answer of the school service about this person cannot be used."
    );
    public static readonly FailureReason InvalidSchoolRevision = new(
        "INVALID_SCHOOL_REVISION",
        "The school service has not yet reached the revision the event names."
    );
    public static readonly FailureReason SchoolRevisionStale = new(
        "SCHOOL_REVISION_STALE",
        "The permission was checked against an older state of the school. Try again."
    );
    public static readonly FailureReason InvalidEnrollmentEvidence = new(
        "INVALID_ENROLLMENT_EVIDENCE",
        "The answer of the school service about this enrollment cannot be used."
    );
    public static readonly FailureReason InvalidProspectiveAssociation = new(
        "INVALID_PROSPECTIVE_ASSOCIATION",
        "The school service does not confirm this learner in this group."
    );
    public static readonly FailureReason OwnerRevisionNotVisible = new(
        "OWNER_REVISION_NOT_VISIBLE",
        "The owning service has not yet reached the revision the event names."
    );
    public static readonly FailureReason InvalidSourceIdentity = new(
        "INVALID_SOURCE_IDENTITY",
        "The scheduling service answered for another lesson."
    );
    public static readonly FailureReason SourceUnavailable = new(
        "SOURCE_UNAVAILABLE",
        "The lesson could not be verified with the scheduling service."
    );
    public static readonly FailureReason SourceReconciliationRequired = new(
        "SOURCE_RECONCILIATION_REQUIRED",
        "The scheduling service reports the same revision of the lesson with different facts."
    );
    public static readonly FailureReason CurrentEvidenceUnavailable = new(
        "CURRENT_EVIDENCE_UNAVAILABLE",
        "The training evidence could not be verified as current."
    );
    public static readonly FailureReason EvidenceOwnerMismatch = new(
        "EVIDENCE_OWNER_MISMATCH",
        "A stored evidence row belongs to another enrollment."
    );
    public static readonly FailureReason AssessmentResultMissing = new(
        "ASSESSMENT_RESULT_MISSING",
        "The assessment has no recorded result."
    );
    public static readonly FailureReason InvalidAllocationBasis = new(
        "INVALID_ALLOCATION_BASIS",
        "The answer of the scheduling service about planned lessons cannot be used."
    );
    public static readonly FailureReason InvalidResourceBasis = new(
        "INVALID_RESOURCE_BASIS",
        "The answer of the school service about teachers and learners cannot be used."
    );
    public static readonly FailureReason ProgrammeOrProgressUnverified = new(
        "PROGRAMME_OR_PROGRESS_UNVERIFIED",
        "The programme or the progress of a learner could not be verified."
    );
    public static readonly FailureReason InvalidStoredOutcome = new(
        "INVALID_STORED_OUTCOME",
        "The stored answer of an earlier request cannot be read."
    );

    /// <summary>
    /// A refusal of the owning service, passed on with the code that service gave: it names a rule of that service,
    /// which this one does not know.
    /// </summary>
    /// <param name="code">The code the owning service gave.</param>
    /// <param name="message">What the owning service said about the refusal, when it said anything a person can read.</param>
    public static FailureReason ReportedByOwner(string code, string? message = null)
    {
        return new FailureReason(code, message ?? "The service that owns this data refused the operation.");
    }
}
