import { useStats } from '../hooks/useLogs';
import { useLogStore } from '../store/logStore';

export function StatsBar() {
  const { data: stats } = useStats();
  const levelColors = useLogStore((s) => s.levelColors);

  if (!stats) return null;

  return (
    <div style={{
      display: 'flex', gap: 16, padding: '8px 16px',
      background: 'var(--lf-bg-alt)', borderBottom: '1px solid var(--lf-border)',
      fontSize: 13, color: 'var(--lf-fg-muted)', alignItems: 'center',
    }}>
      <span>Total: <b style={{ color: 'var(--lf-fg-bright)' }}>{stats.total.toLocaleString()}</b></span>
      <span>Events/min: <b style={{ color: 'var(--lf-fg-bright)' }}>{stats.recentRate}</b></span>
      <span style={{ marginLeft: 'auto', display: 'flex', gap: 10 }}>
        {Object.entries(stats.byLevel).map(([level, count]) => (
          <span key={level} style={{ color: levelColors[level as keyof typeof levelColors] || '#888' }}>
            {level}: {count}
          </span>
        ))}
      </span>
    </div>
  );
}
