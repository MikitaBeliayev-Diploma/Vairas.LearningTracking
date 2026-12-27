-- The 23 enum columns become text holding the same label, and the 19 enum types are dropped. The labels already
-- are the C# names of the values, so every column converts by a plain cast and no row is rewritten by hand.
--
-- PostgreSQL stores a check constraint with a cast to the enum type, so the 13 constraints that compare such a
-- column with a label are dropped first and created again afterwards with the same text. An enum type refused any
-- other value by itself; a text column does not, so each of the 23 columns gets a check that lists its values.
-- lt_draft_content_guard kept the status of a programme version in a variable of the enum type and is replaced
-- with the same body over text. The other trigger functions compare the columns with plain literals and work with
-- either type. Indexes over the columns are rebuilt by ALTER COLUMN; column privileges and policies stay.

ALTER TABLE admission_requirement
  DROP CONSTRAINT requirement_typed_shape;
ALTER TABLE assessment_result_version
  DROP CONSTRAINT assessment_result_reason,
  DROP CONSTRAINT result_review_pending_shape;
ALTER TABLE lesson_source_snapshot
  DROP CONSTRAINT source_kind_shape;
ALTER TABLE practical_record_response
  DROP CONSTRAINT dispute_reason;
ALTER TABLE practical_record_version
  DROP CONSTRAINT practical_valid_shape;
ALTER TABLE readiness_decision
  DROP CONSTRAINT decision_terminal_invalidation_shape,
  DROP CONSTRAINT decline_reason;
ALTER TABLE theory_record_version
  DROP CONSTRAINT theory_confirmed_valid;
ALTER TABLE training_evidence_check
  DROP CONSTRAINT evidence_check_scope_shape;
ALTER TABLE training_evidence_snapshot
  DROP CONSTRAINT ready_evidence_basis;
ALTER TABLE training_program_version
  DROP CONSTRAINT program_publication_shape,
  DROP CONSTRAINT published_checklist;

ALTER TABLE admission_requirement
  ALTER COLUMN kind TYPE text USING kind::text;
ALTER TABLE assessment_definition_version
  ALTER COLUMN training_kind TYPE text USING training_kind::text,
  ALTER COLUMN stage TYPE text USING stage::text;
ALTER TABLE assessment_result_version
  ALTER COLUMN status TYPE text USING status::text,
  ALTER COLUMN outcome TYPE text USING outcome::text;
ALTER TABLE learning_audit_event
  ALTER COLUMN channel TYPE text USING channel::text;
ALTER TABLE lesson_planning_policy
  ALTER COLUMN kind TYPE text USING kind::text;
ALTER TABLE lesson_source_snapshot
  ALTER COLUMN kind TYPE text USING kind::text;
ALTER TABLE lesson_source_state
  ALTER COLUMN freshness TYPE text USING freshness::text;
ALTER TABLE practical_record_response
  ALTER COLUMN actor_role TYPE text USING actor_role::text,
  ALTER COLUMN response TYPE text USING response::text;
ALTER TABLE practical_record_version
  ALTER COLUMN validation TYPE text USING validation::text;
ALTER TABLE readiness_decision
  ALTER COLUMN decision TYPE text USING decision::text,
  ALTER COLUMN invalidation_scope TYPE text USING invalidation_scope::text;
ALTER TABLE readiness_evaluation
  ALTER COLUMN formal_status TYPE text USING formal_status::text;
ALTER TABLE readiness_requirement_result
  ALTER COLUMN status TYPE text USING status::text;
ALTER TABLE theory_attendance
  ALTER COLUMN attendance TYPE text USING attendance::text;
ALTER TABLE theory_record_version
  ALTER COLUMN validation TYPE text USING validation::text;
ALTER TABLE training_evidence_check
  ALTER COLUMN check_scope TYPE text USING check_scope::text,
  ALTER COLUMN outcome TYPE text USING outcome::text;
ALTER TABLE training_evidence_snapshot
  ALTER COLUMN kind TYPE text USING kind::text,
  ALTER COLUMN status TYPE text USING status::text;
ALTER TABLE training_program_version
  ALTER COLUMN status TYPE text USING status::text;

ALTER TABLE admission_requirement
  ADD CONSTRAINT requirement_typed_shape CHECK ((((kind = ANY (ARRAY['MinimumTheoryMinutes', 'MinimumPracticalMinutes'])) AND (minimum_minutes IS NOT NULL) AND (minimum_minutes >= 0) AND (prerequisite_definition_version_id IS NULL) AND (minimum_mark IS NULL)) OR ((kind = 'AssessmentPassed') AND (minimum_minutes IS NULL) AND (prerequisite_definition_version_id IS NOT NULL) AND (minimum_mark IS NULL)) OR ((kind = 'MinimumMark') AND (minimum_minutes IS NULL) AND (prerequisite_definition_version_id IS NOT NULL) AND (minimum_mark IS NOT NULL))));
ALTER TABLE assessment_result_version
  ADD CONSTRAINT assessment_result_reason CHECK ((((version = 1) AND (status = 'Recorded') AND (correction_reason IS NULL)) OR ((version > 1) AND (correction_reason IS NOT NULL) AND (length(TRIM(BOTH FROM correction_reason)) > 0)))),
  ADD CONSTRAINT result_review_pending_shape CHECK ((((status = 'ReviewRequired') AND (version > 1) AND (reviewed_invalidation_at IS NOT NULL)) OR (status <> 'ReviewRequired')));
ALTER TABLE lesson_source_snapshot
  ADD CONSTRAINT source_kind_shape CHECK ((((kind = 'Practical') AND (enrollment_id IS NOT NULL) AND (student_id IS NOT NULL) AND (vehicle_id IS NOT NULL) AND (group_id IS NULL) AND (membership_revision IS NULL)) OR ((kind = 'Theory') AND (enrollment_id IS NULL) AND (student_id IS NULL) AND (vehicle_id IS NULL) AND (group_id IS NOT NULL) AND (membership_revision IS NOT NULL) AND (membership_revision > 0))));
ALTER TABLE practical_record_response
  ADD CONSTRAINT dispute_reason CHECK (((response <> 'Dispute') OR ((reason IS NOT NULL) AND (length(TRIM(BOTH FROM reason)) > 0))));
ALTER TABLE practical_record_version
  ADD CONSTRAINT practical_valid_shape CHECK (((validation <> 'Valid') OR ((training_minutes IS NOT NULL) AND (distance_km IS NOT NULL))));
ALTER TABLE readiness_decision
  ADD CONSTRAINT decision_terminal_invalidation_shape CHECK ((((invalidated_at IS NULL) AND (invalidated_by IS NULL) AND (invalidation_reason IS NULL) AND (invalidation_dependency_revision IS NULL) AND (invalidation_scope IS NULL) AND (invalidation_effective_at IS NULL)) OR ((decision = 'Approved') AND (invalidated_at IS NOT NULL) AND (invalidated_by IS NOT NULL) AND (invalidation_reason IS NOT NULL) AND (length(TRIM(BOTH FROM invalidation_reason)) > 0) AND (invalidation_dependency_revision IS NOT NULL) AND (invalidation_dependency_revision > 0) AND (invalidated_at >= decided_at) AND (invalidation_scope IS NOT NULL) AND ((invalidation_scope = 'HistoricalReviewRequired') OR ((invalidation_scope = 'ProspectiveOnly') AND (invalidation_effective_at IS NOT NULL) AND (invalidation_effective_at >= decided_at)))))),
  ADD CONSTRAINT decline_reason CHECK (((decision <> 'NotApproved') OR (length(TRIM(BOTH FROM reason)) > 0)));
ALTER TABLE theory_record_version
  ADD CONSTRAINT theory_confirmed_valid CHECK (((confirmed_at IS NULL) OR (validation = 'Valid')));
ALTER TABLE training_evidence_check
  ADD CONSTRAINT evidence_check_scope_shape CHECK ((((check_scope = 'Snapshot') AND (evidence_item_id IS NULL)) OR ((check_scope = 'EvidenceItem') AND (evidence_item_id IS NOT NULL))));
ALTER TABLE training_evidence_snapshot
  ADD CONSTRAINT ready_evidence_basis CHECK (((status <> 'Ready') OR ((checklist_version_id IS NOT NULL) AND (source_verified_at IS NOT NULL))));
ALTER TABLE training_program_version
  ADD CONSTRAINT program_publication_shape CHECK ((((status = 'Draft') AND (published_at IS NULL) AND (published_by IS NULL) AND (retired_at IS NULL)) OR ((status = 'Published') AND (published_at IS NOT NULL) AND (published_by IS NOT NULL) AND (retired_at IS NULL) AND legal_basis_verified) OR ((status = 'Retired') AND (published_at IS NOT NULL) AND (published_by IS NOT NULL) AND (retired_at IS NOT NULL) AND (retired_at >= published_at) AND legal_basis_verified))),
  ADD CONSTRAINT published_checklist CHECK (((status = 'Draft') OR (journal_checklist_version_id IS NOT NULL)));

ALTER TABLE admission_requirement
  ADD CONSTRAINT admission_requirement_kind_known CHECK (kind IN ('MinimumTheoryMinutes', 'MinimumPracticalMinutes', 'AssessmentPassed', 'MinimumMark'));
ALTER TABLE assessment_definition_version
  ADD CONSTRAINT assessment_definition_version_training_kind_known CHECK (training_kind IN ('Theory', 'Practical')),
  ADD CONSTRAINT assessment_definition_version_stage_known CHECK (stage IN ('Midterm', 'Final'));
ALTER TABLE assessment_result_version
  ADD CONSTRAINT assessment_result_version_status_known CHECK (status IN ('Recorded', 'ReviewRequired', 'Annulled')),
  ADD CONSTRAINT assessment_result_version_outcome_known CHECK (outcome IN ('Passed', 'Failed'));
ALTER TABLE learning_audit_event
  ADD CONSTRAINT learning_audit_event_channel_known CHECK (channel IN ('Web', 'MCP', 'Integration', 'System'));
ALTER TABLE lesson_planning_policy
  ADD CONSTRAINT lesson_planning_policy_kind_known CHECK (kind IN ('Theory', 'Practical'));
ALTER TABLE lesson_source_snapshot
  ADD CONSTRAINT lesson_source_snapshot_kind_known CHECK (kind IN ('Theory', 'Practical'));
ALTER TABLE lesson_source_state
  ADD CONSTRAINT lesson_source_state_freshness_known CHECK (freshness IN ('Current', 'ReconciliationPending', 'Unavailable'));
ALTER TABLE practical_record_response
  ADD CONSTRAINT practical_record_response_actor_role_known CHECK (actor_role IN ('Instructor', 'Student')),
  ADD CONSTRAINT practical_record_response_response_known CHECK (response IN ('Confirm', 'Dispute'));
ALTER TABLE practical_record_version
  ADD CONSTRAINT practical_record_version_validation_known CHECK (validation IN ('Incomplete', 'Valid', 'Invalid'));
ALTER TABLE readiness_decision
  ADD CONSTRAINT readiness_decision_decision_known CHECK (decision IN ('Approved', 'NotApproved')),
  ADD CONSTRAINT readiness_decision_invalidation_scope_known CHECK (invalidation_scope IN ('ProspectiveOnly', 'HistoricalReviewRequired'));
ALTER TABLE readiness_evaluation
  ADD CONSTRAINT readiness_evaluation_formal_status_known CHECK (formal_status IN ('Incomplete', 'Satisfied', 'Unverified'));
ALTER TABLE readiness_requirement_result
  ADD CONSTRAINT readiness_requirement_result_status_known CHECK (status IN ('Incomplete', 'Satisfied', 'Unverified'));
ALTER TABLE theory_attendance
  ADD CONSTRAINT theory_attendance_attendance_known CHECK (attendance IN ('Present', 'Absent'));
ALTER TABLE theory_record_version
  ADD CONSTRAINT theory_record_version_validation_known CHECK (validation IN ('Incomplete', 'Valid', 'Invalid'));
ALTER TABLE training_evidence_check
  ADD CONSTRAINT training_evidence_check_check_scope_known CHECK (check_scope IN ('Snapshot', 'EvidenceItem')),
  ADD CONSTRAINT training_evidence_check_outcome_known CHECK (outcome IN ('Satisfied', 'Unsatisfied', 'Unverified'));
ALTER TABLE training_evidence_snapshot
  ADD CONSTRAINT training_evidence_snapshot_kind_known CHECK (kind IN ('Journal', 'CompletionReport')),
  ADD CONSTRAINT training_evidence_snapshot_status_known CHECK (status IN ('Ready', 'Incomplete'));
ALTER TABLE training_program_version
  ADD CONSTRAINT training_program_version_status_known CHECK (status IN ('Draft', 'Published', 'Retired'));

CREATE OR REPLACE FUNCTION lt_draft_content_guard() RETURNS trigger LANGUAGE plpgsql
SET search_path=pg_catalog,public,pg_temp AS $guard$
DECLARE version_id uuid; current_status text;
BEGIN
 version_id := CASE WHEN TG_OP='DELETE' THEN OLD.program_version_id ELSE NEW.program_version_id END;
 SELECT status INTO current_status FROM training_program_version WHERE id=version_id FOR SHARE;
 IF current_status IS DISTINCT FROM 'Draft' THEN RAISE EXCEPTION 'Published curriculum is immutable' USING ERRCODE='23514'; END IF;
 IF TG_OP='UPDATE' AND (OLD.school_id,OLD.program_version_id) IS DISTINCT FROM (NEW.school_id,NEW.program_version_id) THEN
  RAISE EXCEPTION 'Curriculum ownership is immutable' USING ERRCODE='23514';
 END IF;
 IF TG_OP='DELETE' THEN RETURN OLD; END IF;
 RETURN NEW;
END $guard$;

DROP TYPE lt_assessment_stage;
DROP TYPE lt_attendance;
DROP TYPE lt_channel;
DROP TYPE lt_check_outcome;
DROP TYPE lt_check_scope;
DROP TYPE lt_decision;
DROP TYPE lt_evidence_kind;
DROP TYPE lt_evidence_status;
DROP TYPE lt_formal_status;
DROP TYPE lt_freshness;
DROP TYPE lt_invalidation_scope;
DROP TYPE lt_outcome;
DROP TYPE lt_program_status;
DROP TYPE lt_requirement_kind;
DROP TYPE lt_response_kind;
DROP TYPE lt_response_role;
DROP TYPE lt_result_status;
DROP TYPE lt_training_kind;
DROP TYPE lt_validation;
