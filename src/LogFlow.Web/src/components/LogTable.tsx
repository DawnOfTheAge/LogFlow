import { useRef } from 'react';
import { useVirtualizer } from '@tanstack/react-virtual';
import type { LogEvent } from '../api/types';
import { LogRow } from './LogRow';
import { useLogStore } from '../store/logStore';

interface Props {
  events: LogEvent[];
  total: number;
}

export function LogTable({ events, total }: Props) {
  const parentRef = useRef<HTMLDivElement>(null);
  const { selectedEvent, setSelectedEvent, query, setQuery } = useLogStore();

  const virtualizer = useVirtualizer({
    count: events.length,
    getScrollElement: () => parentRef.current,
    estimateSize: () => 34,
    overscan: 20,
  });

  const totalPages = Math.ceil(total / (query.pageSize ?? 50));
  const currentPage = query.page ?? 1;

  return (
    <div style={{ flex: 1, display: 'flex', flexDirection: 'column', overflow: 'hidden' }}>
      <div ref={parentRef} style={{ flex: 1, overflow: 'auto' }}>
        <div style={{ height: virtualizer.getTotalSize(), position: 'relative' }}>
          {virtualizer.getVirtualItems().map((virtualRow) => {
            const event = events[virtualRow.index];
            return (
              <div
                key={event.id}
                style={{
                  position: 'absolute',
                  top: 0,
                  left: 0,
                  width: '100%',
                  transform: `translateY(${virtualRow.start}px)`,
                }}
              >
                <LogRow
                  event={event}
                  selected={selectedEvent?.id === event.id}
                  onClick={() => setSelectedEvent(selectedEvent?.id === event.id ? null : event)}
                />
              </div>
            );
          })}
        </div>
      </div>

      {/* Pagination */}
      <div style={{
        display: 'flex', justifyContent: 'space-between', alignItems: 'center',
        padding: '8px 16px', borderTop: '1px solid #2a2a4a',
        fontSize: 13, color: '#8888aa',
      }}>
        <span>{total.toLocaleString()} results</span>
        <div style={{ display: 'flex', gap: 8 }}>
          <button
            disabled={currentPage <= 1}
            onClick={() => setQuery({ page: currentPage - 1 })}
            style={pageBtnStyle}
          >
            Prev
          </button>
          <span>Page {currentPage} of {totalPages}</span>
          <button
            disabled={currentPage >= totalPages}
            onClick={() => setQuery({ page: currentPage + 1 })}
            style={pageBtnStyle}
          >
            Next
          </button>
        </div>
      </div>
    </div>
  );
}

const pageBtnStyle: React.CSSProperties = {
  background: '#1a1a2e',
  border: '1px solid #333',
  borderRadius: 4,
  color: '#a0a0c0',
  padding: '4px 12px',
  cursor: 'pointer',
  fontSize: 12,
};
