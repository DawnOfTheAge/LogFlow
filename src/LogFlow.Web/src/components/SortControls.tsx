import { useLogStore } from '../store/logStore';

export function SortControls() {
  const { query, setQuery } = useLogStore();

  return (
    <div style={{ display: 'flex', gap: 8, padding: '0 16px 8px', alignItems: 'center', fontSize: 13 }}>
      <label style={{ color: 'var(--lf-fg-muted)' }}>Sort:</label>
      <select
        value={query.sortBy ?? 'timestamp'}
        onChange={(e) => setQuery({ sortBy: e.target.value as 'timestamp' | 'level' | 'source' })}
        style={selectStyle}
      >
        <option value="timestamp">Timestamp</option>
        <option value="level">Level</option>
        <option value="source">Source</option>
      </select>
      <button
        onClick={() => setQuery({ sortDir: query.sortDir === 'asc' ? 'desc' : 'asc' })}
        style={{
          background: 'transparent',
          border: '1px solid var(--lf-border)',
          borderRadius: 4,
          color: 'var(--lf-fg-muted)',
          padding: '4px 10px',
          cursor: 'pointer',
          fontSize: 13,
        }}
      >
        {query.sortDir === 'asc' ? 'ASC' : 'DESC'}
      </button>
    </div>
  );
}

const selectStyle: React.CSSProperties = {
  background: 'var(--lf-bg)',
  border: '1px solid var(--lf-border)',
  borderRadius: 4,
  color: 'var(--lf-fg-bright)',
  padding: '4px 8px',
  fontSize: 13,
};
