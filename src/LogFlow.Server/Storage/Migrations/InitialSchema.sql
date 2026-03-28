CREATE TABLE IF NOT EXISTS log_events (
    id          TEXT PRIMARY KEY,
    timestamp   TEXT NOT NULL,
    level       TEXT NOT NULL,
    level_ord   INTEGER NOT NULL,
    message     TEXT NOT NULL,
    message_template TEXT,
    properties  TEXT,
    tags        TEXT,
    source      TEXT,
    created_at  TEXT DEFAULT (datetime('now'))
);

CREATE INDEX IF NOT EXISTS idx_timestamp  ON log_events(timestamp DESC);
CREATE INDEX IF NOT EXISTS idx_level_ord  ON log_events(level_ord);
CREATE INDEX IF NOT EXISTS idx_source     ON log_events(source);
CREATE INDEX IF NOT EXISTS idx_created_at ON log_events(created_at DESC);

CREATE VIRTUAL TABLE IF NOT EXISTS log_fts USING fts5(
    id UNINDEXED,
    message,
    properties,
    source,
    content='log_events',
    content_rowid='rowid'
);

CREATE TRIGGER IF NOT EXISTS log_events_ai AFTER INSERT ON log_events BEGIN
    INSERT INTO log_fts(rowid, id, message, properties, source)
    VALUES (new.rowid, new.id, new.message, new.properties, new.source);
END;

CREATE TABLE IF NOT EXISTS log_tags (
    event_id    TEXT NOT NULL REFERENCES log_events(id) ON DELETE CASCADE,
    tag         TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS idx_tags_tag   ON log_tags(tag);
CREATE INDEX IF NOT EXISTS idx_tags_event ON log_tags(event_id);
