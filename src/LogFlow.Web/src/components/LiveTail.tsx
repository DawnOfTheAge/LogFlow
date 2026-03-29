import { useLiveTail } from '../hooks/useLiveTail';
import { useLogStore } from '../store/logStore';
import { LogRow } from './LogRow';

export function LiveTail() {
  const { liveTailEnabled, liveTailEvents, toggleLiveTail, selectedEvent, setSelectedEvent } = useLogStore();

  useLiveTail({}, liveTailEnabled);

  return (
    <div>
      <div style={{
        display: 'flex', alignItems: 'center', gap: 10,
        padding: '8px 16px', borderBottom: '1px solid var(--lf-border)',
      }}>
        <button
          onClick={toggleLiveTail}
          style={{
            background: liveTailEnabled ? '#ef4444' : '#10b981',
            border: 'none',
            borderRadius: 4,
            color: '#fff',
            padding: '5px 14px',
            fontSize: 13,
            cursor: 'pointer',
            fontWeight: 600,
          }}
        >
          {liveTailEnabled ? 'Stop Live Tail' : 'Start Live Tail'}
        </button>
        {liveTailEnabled && (
          <span style={{ color: '#10b981', fontSize: 13 }}>
            {liveTailEvents.length} events captured
          </span>
        )}
      </div>
      {liveTailEnabled && liveTailEvents.length > 0 && (
        <div style={{ maxHeight: 400, overflow: 'auto' }}>
          {liveTailEvents.map((event) => (
            <LogRow
              key={event.id}
              event={event}
              selected={selectedEvent?.id === event.id}
              onClick={() => setSelectedEvent(selectedEvent?.id === event.id ? null : event)}
            />
          ))}
        </div>
      )}
    </div>
  );
}
