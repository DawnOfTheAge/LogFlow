import { useEffect } from 'react';
import type { LogEvent, StreamFilter } from '../api/types';
import { useLogStore } from '../store/logStore';

export function useLiveTail(filter: StreamFilter, enabled: boolean) {
  const addEvent = useLogStore((s) => s.addLiveTailEvent);

  useEffect(() => {
    if (!enabled) return;

    const params = new URLSearchParams();
    if (filter.level) params.set('level', filter.level);
    if (filter.tags) params.set('tags', filter.tags);
    if (filter.source) params.set('source', filter.source);

    const es = new EventSource(`/api/stream?${params}`);
    es.onmessage = (e) => {
      const event: LogEvent = JSON.parse(e.data);
      addEvent(event);
    };
    es.onerror = () => {
      // Will auto-reconnect
    };
    return () => es.close();
  }, [enabled, filter.level, filter.tags, filter.source, addEvent]);
}
