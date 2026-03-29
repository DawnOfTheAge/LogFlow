import { format } from 'date-fns';
import type { LogEvent } from '../api/types';
import { useLogStore } from '../store/logStore';

interface Props {
  event: LogEvent;
  onClose: () => void;
}

export function LogDetail({ event, onClose }: Props) {
  const levelColors = useLogStore((s) => s.levelColors);
  const color = levelColors[event.level] || '#888';

  return (
    <div style={{
      position: 'fixed', top: 0, right: 0, bottom: 0,
      width: 480, background: 'var(--lf-bg-input)', borderLeft: '1px solid var(--lf-border)',
      overflowY: 'auto', zIndex: 100, padding: 20,
      boxShadow: '-4px 0 20px rgba(0,0,0,0.5)',
    }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 16 }}>
        <span style={{ background: color, color: '#fff', padding: '2px 10px', borderRadius: 4, fontSize: 13, fontWeight: 600 }}>
          {event.level}
        </span>
        <button onClick={onClose} style={{
          background: 'transparent', border: 'none', color: 'var(--lf-fg-muted)', fontSize: 20, cursor: 'pointer',
        }}>
          X
        </button>
      </div>

      <Section label="Timestamp">
        {format(new Date(event.timestamp), 'yyyy-MM-dd HH:mm:ss.SSS')}
      </Section>

      <Section label="ID">
        <span style={{ fontFamily: 'monospace', fontSize: 12 }}>{event.id}</span>
      </Section>

      {event.source && <Section label="Source">{event.source}</Section>}

      <Section label="Message">
        <pre style={{ whiteSpace: 'pre-wrap', wordBreak: 'break-word', margin: 0, color: 'var(--lf-fg-bright)', fontFamily: 'monospace', fontSize: 13 }}>
          {event.message}
        </pre>
      </Section>

      {event.messageTemplate && (
        <Section label="Template">
          <code style={{ color: 'var(--lf-fg-muted)', fontSize: 12 }}>{event.messageTemplate}</code>
        </Section>
      )}

      {event.properties && Object.keys(event.properties).length > 0 && (
        <Section label="Properties">
          <table style={{ width: '100%', borderCollapse: 'collapse', fontSize: 12 }}>
            <tbody>
              {Object.entries(event.properties).map(([key, value]) => (
                <tr key={key} style={{ borderBottom: '1px solid var(--lf-bg-alt)' }}>
                  <td style={{ padding: '4px 8px', color: 'var(--lf-fg-muted)', fontWeight: 600, verticalAlign: 'top', whiteSpace: 'nowrap' }}>{key}</td>
                  <td style={{ padding: '4px 8px', color: 'var(--lf-fg)', fontFamily: 'monospace', wordBreak: 'break-all' }}>
                    {typeof value === 'object' ? JSON.stringify(value) : String(value ?? '')}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </Section>
      )}

      {event.tags && event.tags.length > 0 && (
        <Section label="Tags">
          <div style={{ display: 'flex', gap: 6, flexWrap: 'wrap' }}>
            {event.tags.map((tag) => (
              <span key={tag} style={{
                background: 'var(--lf-bg-alt)', color: 'var(--lf-fg-muted)', padding: '3px 10px', borderRadius: 12, fontSize: 12,
              }}>
                {tag}
              </span>
            ))}
          </div>
        </Section>
      )}
    </div>
  );
}

function Section({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div style={{ marginBottom: 14 }}>
      <div style={{ color: 'var(--lf-fg-muted)', fontSize: 11, fontWeight: 600, textTransform: 'uppercase', letterSpacing: 0.5, marginBottom: 4 }}>
        {label}
      </div>
      <div style={{ color: 'var(--lf-fg)', fontSize: 13 }}>{children}</div>
    </div>
  );
}
