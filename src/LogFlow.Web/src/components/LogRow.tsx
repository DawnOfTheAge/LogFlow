import { format } from 'date-fns';
import type { LogEvent } from '../api/types';

export const LEVEL_COLORS: Record<string, string> = {
  Trace:       '#6b7280',
  Debug:       '#3b82f6',
  Information: '#10b981',
  Warning:     '#f59e0b',
  Error:       '#ef4444',
  Fatal:       '#7c3aed',
};

interface Props {
  event: LogEvent;
  selected: boolean;
  onClick: () => void;
}

export function LogRow({ event, selected, onClick }: Props) {
  const color = LEVEL_COLORS[event.level] || '#888';
  const ts = format(new Date(event.timestamp), 'HH:mm:ss.SSS');

  return (
    <div
      onClick={onClick}
      style={{
        display: 'flex',
        gap: 10,
        padding: '6px 16px',
        cursor: 'pointer',
        background: selected ? '#1e1e3a' : 'transparent',
        borderBottom: '1px solid #1a1a2e',
        alignItems: 'flex-start',
        fontSize: 13,
        fontFamily: 'monospace',
      }}
    >
      <span style={{
        background: color,
        color: '#fff',
        padding: '1px 6px',
        borderRadius: 3,
        fontSize: 11,
        fontWeight: 600,
        minWidth: 36,
        textAlign: 'center',
        flexShrink: 0,
      }}>
        {event.level.substring(0, 3).toUpperCase()}
      </span>
      <span style={{ color: '#6b7280', flexShrink: 0, width: 90 }}>{ts}</span>
      {event.source && (
        <span style={{ color: '#6b82b6', flexShrink: 0, maxWidth: 120, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
          {event.source}
        </span>
      )}
      <span style={{ color: '#c8c8e0', flex: 1, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
        {event.message}
      </span>
      {event.tags && event.tags.length > 0 && (
        <span style={{ display: 'flex', gap: 3, flexShrink: 0 }}>
          {event.tags.slice(0, 3).map((tag) => (
            <span key={tag} style={{
              background: '#1a1a3e',
              color: '#7777bb',
              padding: '1px 6px',
              borderRadius: 8,
              fontSize: 10,
            }}>
              {tag}
            </span>
          ))}
        </span>
      )}
    </div>
  );
}
