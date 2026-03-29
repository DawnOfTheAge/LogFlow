import { useState } from 'react';
import { useLogStore } from '../store/logStore';

export function SearchBar() {
  const { query, setQuery, resetQuery } = useLogStore();
  const [text, setText] = useState(query.q ?? '');
  const [source, setSource] = useState(query.source ?? '');
  const [from, setFrom] = useState(query.from ?? '');
  const [to, setTo] = useState(query.to ?? '');

  const apply = () => {
    setQuery({
      q: text || undefined,
      source: source || undefined,
      from: from || undefined,
      to: to || undefined,
    });
  };

  const handleKeyDown = (e: React.KeyboardEvent) => {
    if (e.key === 'Enter') apply();
  };

  return (
    <div style={{
      display: 'flex', gap: 8, padding: '8px 16px',
      background: 'var(--lf-bg-input)', borderBottom: '1px solid var(--lf-border)',
      flexWrap: 'wrap', alignItems: 'center',
    }}>
      <input
        type="text"
        placeholder="Search logs..."
        value={text}
        onChange={(e) => setText(e.target.value)}
        onKeyDown={handleKeyDown}
        style={inputStyle}
      />
      <input
        type="text"
        placeholder="Source"
        value={source}
        onChange={(e) => setSource(e.target.value)}
        onKeyDown={handleKeyDown}
        style={{ ...inputStyle, width: 140 }}
      />
      <input
        type="datetime-local"
        value={from}
        onChange={(e) => setFrom(e.target.value)}
        style={{ ...inputStyle, width: 180 }}
        title="From"
      />
      <input
        type="datetime-local"
        value={to}
        onChange={(e) => setTo(e.target.value)}
        style={{ ...inputStyle, width: 180 }}
        title="To"
      />
      <button onClick={apply} style={btnStyle}>Search</button>
      <button onClick={() => { resetQuery(); setText(''); setSource(''); setFrom(''); setTo(''); }} style={{ ...btnStyle, background: 'var(--lf-bg-alt)' }}>
        Clear
      </button>
    </div>
  );
}

const inputStyle: React.CSSProperties = {
  background: 'var(--lf-bg)',
  border: '1px solid var(--lf-border)',
  borderRadius: 4,
  color: 'var(--lf-fg-bright)',
  padding: '6px 10px',
  fontSize: 13,
  flex: 1,
  minWidth: 120,
};

const btnStyle: React.CSSProperties = {
  background: 'var(--lf-accent)',
  border: 'none',
  borderRadius: 4,
  color: '#fff',
  padding: '6px 14px',
  fontSize: 13,
  cursor: 'pointer',
};
