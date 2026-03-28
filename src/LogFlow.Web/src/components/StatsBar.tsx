import { useStats } from '../hooks/useLogs';
import { LEVEL_COLORS } from './LogRow';

export function StatsBar() {
  const { data: stats } = useStats();

  if (!stats) return null;

  return (
    <div style={{
      display: 'flex', gap: 16, padding: '8px 16px',
      background: '#1a1a2e', borderBottom: '1px solid #2a2a4a',
      fontSize: 13, color: '#a0a0c0', alignItems: 'center',
    }}>
      <span>Total: <b style={{ color: '#e0e0ff' }}>{stats.total.toLocaleString()}</b></span>
      <span>Events/min: <b style={{ color: '#e0e0ff' }}>{stats.recentRate}</b></span>
      <span style={{ marginLeft: 'auto', display: 'flex', gap: 10 }}>
        {Object.entries(stats.byLevel).map(([level, count]) => (
          <span key={level} style={{ color: LEVEL_COLORS[level] || '#888' }}>
            {level}: {count}
          </span>
        ))}
      </span>
    </div>
  );
}
