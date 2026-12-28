-- AC-080: a completion report can be declared as reported only after an administrator reviewed and published it. The
-- decision about a document now says which evidence it concerns and what it was asked for. Rows written earlier keep
-- NULL in both columns: they are immutable, and the hash they carry does not tell the snapshot or the purpose.
ALTER TABLE document_release_decision
  ADD COLUMN snapshot_id uuid,
  ADD COLUMN purpose text,
  ADD CONSTRAINT document_release_decision_purpose_check CHECK (purpose IN ('Publication','CurrentUse')),
  ADD CONSTRAINT document_release_decision_subject_check CHECK ((snapshot_id IS NULL) = (purpose IS NULL)),
  ADD CONSTRAINT document_release_decision_snapshot_fkey FOREIGN KEY (snapshot_id, school_id, enrollment_id)
    REFERENCES training_evidence_snapshot (id, school_id, enrollment_id);

-- The table grows with every download; the declaration asks only for the accepted publications of one snapshot.
CREATE INDEX document_release_decision_publication_idx ON document_release_decision (snapshot_id)
  WHERE purpose = 'Publication' AND status = 'Accepted';
