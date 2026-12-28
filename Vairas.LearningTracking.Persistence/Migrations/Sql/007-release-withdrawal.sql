-- AC-080: Document Management tells when a published document is withdrawn, and a report whose publication was
-- withdrawn can no longer be declared as reported. A withdrawal is one more purpose of a decision about a document.
ALTER TABLE document_release_decision
  DROP CONSTRAINT document_release_decision_purpose_check,
  ADD CONSTRAINT document_release_decision_purpose_check
    CHECK (purpose IN ('Publication','CurrentUse','Withdrawal'));

-- The declaration asks for the latest accepted publication or withdrawal of one snapshot.
DROP INDEX document_release_decision_publication_idx;
CREATE INDEX document_release_decision_release_idx ON document_release_decision (snapshot_id, decided_at DESC)
  WHERE purpose IN ('Publication','Withdrawal') AND status = 'Accepted';
