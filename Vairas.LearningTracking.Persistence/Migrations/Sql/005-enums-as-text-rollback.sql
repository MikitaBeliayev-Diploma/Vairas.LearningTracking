-- Back to the 19 enum types with their labels in the original order. The checks that list the values go: the
-- types refuse any other value themselves. The 13 constraints and lt_draft_content_guard get the casts to the enum
-- types back.

CREATE TYPE lt_assessment_stage AS ENUM ('Midterm', 'Final');
CREATE TYPE lt_attendance AS ENUM ('Present', 'Absent');
CREATE TYPE lt_channel AS ENUM ('Web', 'MCP', 'Integration', 'System');
CREATE TYPE lt_check_outcome AS ENUM ('Satisfied', 'Unsatisfied', 'Unverified');
CREATE TYPE lt_check_scope AS ENUM ('Snapshot', 'EvidenceItem');
CREATE TYPE lt_decision AS ENUM ('Approved', 'NotApproved');
CREATE TYPE lt_evidence_kind AS ENUM ('Journal', 'CompletionReport');
CREATE TYPE lt_evidence_status AS ENUM ('Ready', 'Incomplete');
CREATE TYPE lt_formal_status AS ENUM ('Incomplete', 'Satisfied', 'Unverified');
CREATE TYPE lt_freshness AS ENUM ('Current', 'ReconciliationPending', 'Unavailable');
CREATE TYPE lt_invalidation_scope AS ENUM ('ProspectiveOnly', 'HistoricalReviewRequired');
CREATE TYPE lt_outcome AS ENUM ('Passed', 'Failed');
CREATE TYPE lt_program_status AS ENUM ('Draft', 'Published', 'Retired');
CREATE TYPE lt_requirement_kind AS ENUM ('MinimumTheoryMinutes', 'MinimumPracticalMinutes', 'AssessmentPassed', 'MinimumMark');
CREATE TYPE lt_response_kind AS ENUM ('Confirm', 'Dispute');
CREATE TYPE lt_response_role AS ENUM ('Instructor', 'Student');
CREATE TYPE lt_result_status AS ENUM ('Recorded', 'ReviewRequired', 'Annulled');
CREATE TYPE lt_training_kind AS ENUM ('Theory', 'Practical');
CREATE TYPE lt_validation AS ENUM ('Incomplete', 'Valid', 'Invalid');

ALTER TABLE admission_requirement
  DROP CONSTRAINT admission_requirement_kind_known;
ALTER TABLE assessment_definition_version
  DROP CONSTRAINT assessment_definition_version_training_kind_known,
  DROP CONSTRAINT assessment_definition_version_stage_known;
ALTER TABLE assessment_result_version
  DROP CONSTRAINT assessment_result_version_status_known,
  DROP CONSTRAINT assessment_result_version_outcome_known;
ALTER TABLE learning_audit_event
  DROP CONSTRAINT learning_audit_event_channel_known;
ALTER TABLE lesson_planning_policy
  DROP CONSTRAINT lesson_planning_policy_kind_known;
ALTER TABLE lesson_source_snapshot
  DROP CONSTRAINT lesson_source_snapshot_kind_known;
ALTER TABLE lesson_source_state
  DROP CONSTRAINT lesson_source_state_freshness_known;
ALTER TABLE practical_record_response
  DROP CONSTRAINT practical_record_response_actor_role_known,
  DROP CONSTRAINT practical_record_response_response_known;
ALTER TABLE practical_record_version
  DROP CONSTRAINT practical_record_version_validation_known;
ALTER TABLE readiness_decision
  DROP CONSTRAINT readiness_decision_decision_known,
  DROP CONSTRAINT readiness_decision_invalidation_scope_known;
ALTER TABLE readiness_evaluation
  DROP CONSTRAINT readiness_evaluation_formal_status_known;
ALTER TABLE readiness_requirement_result
  DROP CONSTRAINT readiness_requirement_result_status_known;
ALTER TABLE theory_attendance
  DROP CONSTRAINT theory_attendance_attendance_known;
ALTER TABLE theory_record_version
  DROP CONSTRAINT theory_record_version_validation_known;
ALTER TABLE training_evidence_check
  DROP CONSTRAINT training_evidence_check_check_scope_known,
  DROP CONSTRAINT training_evidence_check_outcome_known;
ALTER TABLE training_evidence_snapshot
  DROP CONSTRAINT training_evidence_snapshot_kind_known,
  DROP CONSTRAINT training_evidence_snapshot_status_known;
ALTER TABLE training_program_version
  DROP CONSTRAINT training_program_version_status_known;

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
  ALTER COLUMN kind TYPE lt_requirement_kind USING kind::lt_requirement_kind;
ALTER TABLE assessment_definition_version
  ALTER COLUMN training_kind TYPE lt_training_kind USING training_kind::lt_training_kind,
  ALTER COLUMN stage TYPE lt_assessment_stage USING stage::lt_assessment_stage;
ALTER TABLE assessment_result_version
  ALTER COLUMN status TYPE lt_result_status USING status::lt_result_status,
  ALTER COLUMN outcome TYPE lt_outcome USING outcome::lt_outcome;
ALTER TABLE learning_audit_event
  ALTER COLUMN channel TYPE lt_channel USING channel::lt_channel;
ALTER TABLE lesson_planning_policy
  ALTER COLUMN kind TYPE lt_training_kind USING kind::lt_training_kind;
ALTER TABLE lesson_source_snapshot
  ALTER COLUMN kind TYPE lt_training_kind USING kind::lt_training_kind;
ALTER TABLE lesson_source_state
  ALTER COLUMN freshness TYPE lt_freshness USING freshness::lt_freshness;
ALTER TABLE practical_record_response
  ALTER COLUMN actor_role TYPE lt_response_role USING actor_role::lt_response_role,
  ALTER COLUMN response TYPE lt_response_kind USING response::lt_response_kind;
ALTER TABLE practical_record_version
  ALTER COLUMN validation TYPE lt_validation USING validation::lt_validation;
ALTER TABLE readiness_decision
  ALTER COLUMN decision TYPE lt_decision USING decision::lt_decision,
  ALTER COLUMN invalidation_scope TYPE lt_invalidation_scope USING invalidation_scope::lt_invalidation_scope;
ALTER TABLE readiness_evaluation
  ALTER COLUMN formal_status TYPE lt_formal_status USING formal_status::lt_formal_status;
ALTER TABLE readiness_requirement_result
  ALTER COLUMN status TYPE lt_formal_status USING status::lt_formal_status;
ALTER TABLE theory_attendance
  ALTER COLUMN attendance TYPE lt_attendance USING attendance::lt_attendance;
ALTER TABLE theory_record_version
  ALTER COLUMN validation TYPE lt_validation USING validation::lt_validation;
ALTER TABLE training_evidence_check
  ALTER COLUMN check_scope TYPE lt_check_scope USING check_scope::lt_check_scope,
  ALTER COLUMN outcome TYPE lt_check_outcome USING outcome::lt_check_outcome;
ALTER TABLE training_evidence_snapshot
  ALTER COLUMN kind TYPE lt_evidence_kind USING kind::lt_evidence_kind,
  ALTER COLUMN status TYPE lt_evidence_status USING status::lt_evidence_status;
ALTER TABLE training_program_version
  ALTER COLUMN status TYPE lt_program_status USING status::lt_program_status;

ALTER TABLE admission_requirement
  ADD CONSTRAINT requirement_typed_shape CHECK ((((kind = ANY (ARRAY['MinimumTheoryMinutes'::lt_requirement_kind, 'MinimumPracticalMinutes'::lt_requirement_kind])) AND (minimum_minutes IS NOT NULL) AND (minimum_minutes >= 0) AND (prerequisite_definition_version_id IS NULL) AND (minimum_mark IS NULL)) OR ((kind = 'AssessmentPassed'::lt_requirement_kind) AND (minimum_minutes IS NULL) AND (prerequisite_definition_version_id IS NOT NULL) AND (minimum_mark IS NULL)) OR ((kind = 'MinimumMark'::lt_requirement_kind) AND (minimum_minutes IS NULL) AND (prerequisite_definition_version_id IS NOT NULL) AND (minimum_mark IS NOT NULL))));
ALTER TABLE assessment_result_version
  ADD CONSTRAINT assessment_result_reason CHECK ((((version = 1) AND (status = 'Recorded'::lt_result_status) AND (correction_reason IS NULL)) OR ((version > 1) AND (correction_reason IS NOT NULL) AND (length(TRIM(BOTH FROM correction_reason)) > 0)))),
  ADD CONSTRAINT result_review_pending_shape CHECK ((((status = 'ReviewRequired'::lt_result_status) AND (version > 1) AND (reviewed_invalidation_at IS NOT NULL)) OR (status <> 'ReviewRequired'::lt_result_status)));
ALTER TABLE lesson_source_snapshot
  ADD CONSTRAINT source_kind_shape CHECK ((((kind = 'Practical'::lt_training_kind) AND (enrollment_id IS NOT NULL) AND (student_id IS NOT NULL) AND (vehicle_id IS NOT NULL) AND (group_id IS NULL) AND (membership_revision IS NULL)) OR ((kind = 'Theory'::lt_training_kind) AND (enrollment_id IS NULL) AND (student_id IS NULL) AND (vehicle_id IS NULL) AND (group_id IS NOT NULL) AND (membership_revision IS NOT NULL) AND (membership_revision > 0))));
ALTER TABLE practical_record_response
  ADD CONSTRAINT dispute_reason CHECK (((response <> 'Dispute'::lt_response_kind) OR ((reason IS NOT NULL) AND (length(TRIM(BOTH FROM reason)) > 0))));
ALTER TABLE practical_record_version
  ADD CONSTRAINT practical_valid_shape CHECK (((validation <> 'Valid'::lt_validation) OR ((training_minutes IS NOT NULL) AND (distance_km IS NOT NULL))));
ALTER TABLE readiness_decision
  ADD CONSTRAINT decision_terminal_invalidation_shape CHECK ((((invalidated_at IS NULL) AND (invalidated_by IS NULL) AND (invalidation_reason IS NULL) AND (invalidation_dependency_revision IS NULL) AND (invalidation_scope IS NULL) AND (invalidation_effective_at IS NULL)) OR ((decision = 'Approved'::lt_decision) AND (invalidated_at IS NOT NULL) AND (invalidated_by IS NOT NULL) AND (invalidation_reason IS NOT NULL) AND (length(TRIM(BOTH FROM invalidation_reason)) > 0) AND (invalidation_dependency_revision IS NOT NULL) AND (invalidation_dependency_revision > 0) AND (invalidated_at >= decided_at) AND (invalidation_scope IS NOT NULL) AND ((invalidation_scope = 'HistoricalReviewRequired'::lt_invalidation_scope) OR ((invalidation_scope = 'ProspectiveOnly'::lt_invalidation_scope) AND (invalidation_effective_at IS NOT NULL) AND (invalidation_effective_at >= decided_at)))))),
  ADD CONSTRAINT decline_reason CHECK (((decision <> 'NotApproved'::lt_decision) OR (length(TRIM(BOTH FROM reason)) > 0)));
ALTER TABLE theory_record_version
  ADD CONSTRAINT theory_confirmed_valid CHECK (((confirmed_at IS NULL) OR (validation = 'Valid'::lt_validation)));
ALTER TABLE training_evidence_check
  ADD CONSTRAINT evidence_check_scope_shape CHECK ((((check_scope = 'Snapshot'::lt_check_scope) AND (evidence_item_id IS NULL)) OR ((check_scope = 'EvidenceItem'::lt_check_scope) AND (evidence_item_id IS NOT NULL))));
ALTER TABLE training_evidence_snapshot
  ADD CONSTRAINT ready_evidence_basis CHECK (((status <> 'Ready'::lt_evidence_status) OR ((checklist_version_id IS NOT NULL) AND (source_verified_at IS NOT NULL))));
ALTER TABLE training_program_version
  ADD CONSTRAINT program_publication_shape CHECK ((((status = 'Draft'::lt_program_status) AND (published_at IS NULL) AND (published_by IS NULL) AND (retired_at IS NULL)) OR ((status = 'Published'::lt_program_status) AND (published_at IS NOT NULL) AND (published_by IS NOT NULL) AND (retired_at IS NULL) AND legal_basis_verified) OR ((status = 'Retired'::lt_program_status) AND (published_at IS NOT NULL) AND (published_by IS NOT NULL) AND (retired_at IS NOT NULL) AND (retired_at >= published_at) AND legal_basis_verified))),
  ADD CONSTRAINT published_checklist CHECK (((status = 'Draft'::lt_program_status) OR (journal_checklist_version_id IS NOT NULL)));

CREATE OR REPLACE FUNCTION lt_draft_content_guard() RETURNS trigger LANGUAGE plpgsql
SET search_path=pg_catalog,public,pg_temp AS $guard$
DECLARE version_id uuid; current_status lt_program_status;
BEGIN
 version_id := CASE WHEN TG_OP='DELETE' THEN OLD.program_version_id ELSE NEW.program_version_id END;
 SELECT status INTO current_status FROM training_program_version WHERE id=version_id FOR SHARE;
 IF current_status IS DISTINCT FROM 'Draft'::lt_program_status THEN RAISE EXCEPTION 'Published curriculum is immutable' USING ERRCODE='23514'; END IF;
 IF TG_OP='UPDATE' AND (OLD.school_id,OLD.program_version_id) IS DISTINCT FROM (NEW.school_id,NEW.program_version_id) THEN
  RAISE EXCEPTION 'Curriculum ownership is immutable' USING ERRCODE='23514';
 END IF;
 IF TG_OP='DELETE' THEN RETURN OLD; END IF;
 RETURN NEW;
END $guard$;

