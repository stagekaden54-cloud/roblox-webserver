-- 0112_add_session_token_hash.sql
-- TokenService performs a transactional startup backfill of legacy rows:
-- it hashes their bearer tokens, replaces plaintext primary-key values with
-- opaque row keys, and then enforces NOT NULL on token_hash.
ALTER TABLE sessions ADD COLUMN IF NOT EXISTS token_hash text NULL;
CREATE UNIQUE INDEX IF NOT EXISTS idx_sessions_token_hash ON sessions(token_hash);
