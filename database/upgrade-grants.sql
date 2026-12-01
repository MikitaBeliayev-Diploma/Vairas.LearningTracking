-- Re-runnable grants added after the first release of canonical-roles.sql. A database initialized earlier gets them from
-- this file; a new database gets the same grants from canonical-roles.sql.
-- AC-067: a standing approval is carried to the next dependency revision when no confirmed fact changed.
GRANT UPDATE(dependency_revision) ON readiness_evaluation TO v_learning_tracking_runtime;
