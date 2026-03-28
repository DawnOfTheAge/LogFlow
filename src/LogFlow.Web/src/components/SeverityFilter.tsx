import type { LogLevel } from '../api/types';
import { useLogStore } from '../store/logStore';
import { LEVEL_COLORS } from './LogRow';

const LEVELS: LogLevel[] = ['Trace', 'Debug', 'Information', 'Warning', 'Error', 'Fatal'];

export function SeverityFilter() {
  const { query, toggleLevel } = useLogStore();
  const active = query.levels ?? [];

  return (
    <div style={{ display: 'flex', gap: 4, padding: '8px 16px' }}>
      {LEVELS.map((level) => {
        const isActive = active.includes(level);
        const color = LEVEL_COLORS[level] || '#888';
        return (
          <button
            key={level}
            onClick={() => toggleLevel(level)}
            style={{
              background: isActive ? color : 'transparent',
              color: isActive ? '#fff' : color,
              border: `1px solid ${color}`,
              borderRadius: 4,
              padding: '4px 10px',
              fontSize: 12,
              cursor: 'pointer',
              fontWeight: isActive ? 600 : 400,
              opacity: isActive ? 1 : 0.7,
            }}
          >
            {level}
          </button>
        );
      })}
    </div>
  );
}
