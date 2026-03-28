import { useTags } from '../hooks/useLogs';
import { useLogStore } from '../store/logStore';

export function TagBrowser() {
  const { data: tags } = useTags();
  const { query, addTag, removeTag } = useLogStore();
  const activeTags = query.tags ?? [];

  if (!tags || tags.length === 0) {
    return (
      <div style={containerStyle}>
        <h3 style={headerStyle}>Tags</h3>
        <p style={{ color: '#666', fontSize: 12, padding: '0 8px' }}>No tags yet</p>
      </div>
    );
  }

  return (
    <div style={containerStyle}>
      <h3 style={headerStyle}>Tags</h3>
      <div style={{ display: 'flex', flexWrap: 'wrap', gap: 4, padding: '0 8px 8px' }}>
        {tags.map((tag) => {
          const isActive = activeTags.includes(tag);
          return (
            <button
              key={tag}
              onClick={() => isActive ? removeTag(tag) : addTag(tag)}
              style={{
                background: isActive ? '#3b82f6' : '#1a1a2e',
                color: isActive ? '#fff' : '#8888cc',
                border: '1px solid #2a2a4a',
                borderRadius: 12,
                padding: '3px 10px',
                fontSize: 11,
                cursor: 'pointer',
              }}
            >
              {tag}
            </button>
          );
        })}
      </div>
    </div>
  );
}

const containerStyle: React.CSSProperties = {
  borderBottom: '1px solid #2a2a4a',
  paddingBottom: 4,
};

const headerStyle: React.CSSProperties = {
  color: '#8888cc',
  fontSize: 12,
  fontWeight: 600,
  textTransform: 'uppercase',
  letterSpacing: 1,
  padding: '12px 8px 6px',
  margin: 0,
};
