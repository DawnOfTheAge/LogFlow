import { create } from 'zustand';
import type { LogEvent, LogLevel, LogQuery } from '../api/types';

interface LogStore {
  query: LogQuery;
  selectedEvent: LogEvent | null;
  liveTailEnabled: boolean;
  liveTailEvents: LogEvent[];

  setQuery: (partial: Partial<LogQuery>) => void;
  resetQuery: () => void;
  setSelectedEvent: (event: LogEvent | null) => void;
  toggleLiveTail: () => void;
  addLiveTailEvent: (event: LogEvent) => void;
  clearLiveTailEvents: () => void;
  toggleLevel: (level: LogLevel) => void;
  addTag: (tag: string) => void;
  removeTag: (tag: string) => void;
}

const defaultQuery: LogQuery = {
  sortBy: 'timestamp',
  sortDir: 'desc',
  page: 1,
  pageSize: 50,
};

export const useLogStore = create<LogStore>((set) => ({
  query: { ...defaultQuery },
  selectedEvent: null,
  liveTailEnabled: false,
  liveTailEvents: [],

  setQuery: (partial) =>
    set((s) => ({ query: { ...s.query, ...partial, page: partial.page ?? 1 } })),

  resetQuery: () => set({ query: { ...defaultQuery }, selectedEvent: null }),

  setSelectedEvent: (event) => set({ selectedEvent: event }),

  toggleLiveTail: () =>
    set((s) => ({
      liveTailEnabled: !s.liveTailEnabled,
      liveTailEvents: !s.liveTailEnabled ? [] : s.liveTailEvents,
    })),

  addLiveTailEvent: (event) =>
    set((s) => ({
      liveTailEvents: [event, ...s.liveTailEvents].slice(0, 500),
    })),

  clearLiveTailEvents: () => set({ liveTailEvents: [] }),

  toggleLevel: (level) =>
    set((s) => {
      const current = s.query.levels ?? [];
      const next = current.includes(level)
        ? current.filter((l) => l !== level)
        : [...current, level];
      return { query: { ...s.query, levels: next.length ? next : undefined, page: 1 } };
    }),

  addTag: (tag) =>
    set((s) => {
      const current = s.query.tags ?? [];
      if (current.includes(tag)) return s;
      return { query: { ...s.query, tags: [...current, tag], page: 1 } };
    }),

  removeTag: (tag) =>
    set((s) => {
      const next = (s.query.tags ?? []).filter((t) => t !== tag);
      return { query: { ...s.query, tags: next.length ? next : undefined, page: 1 } };
    }),
}));
