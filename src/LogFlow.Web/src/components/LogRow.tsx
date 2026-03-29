import { format } from 'date-fns';
import type { LogEvent } from '../api/types';
import { useLogStore } from '../store/logStore';

interface Props {
  event: LogEvent;
  selected: boolean;
  onClick: () => void;
}

export function LogRow({ event, selected, onClick }: Props) {
  const levelColors = useLogStore((s) => s.levelColors);
  const color = levelColors[event.level] || '#888';
  const ts = format(new Date(event.timestamp), 'HH:mm:ss.SSS');

  return (
    <div
      onClick={onClick}
      style={{
        display: 'flex',
        gap: 10,
        padding: '6px 16px',
        cursor: 'pointer',
        background: selected ? 'var(--lf-bg-alt)' : 'transparent',
        borderBottom: '1px solid var(--lf-bg-input)',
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
      <span style={{ color: 'var(--lf-fg-muted)', flexShrink: 0, width: 90 }}>{ts}</span>
      {event.source && (
        <span style={{ color: 'var(--lf-accent)', flexShrink: 0, maxWidth: 120, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
          {event.source}
        </span>
      )}
      <span style={{ color: 'var(--lf-fg)', flex: 1, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
        {event.message}
      </span>
      {event.tags && event.tags.length > 0 && (
        <span style={{ display: 'flex', gap: 3, flexShrink: 0 }}>
          {event.tags.slice(0, 3).map((tag) => (
            <span key={tag} style={{
              background: 'var(--lf-bg-alt)',
              color: 'var(--lf-fg-muted)',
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
