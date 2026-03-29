import { create } from 'zustand';
import type { LogEvent, LogLevel, LogQuery } from '../api/types';

export type LevelColors = Record<LogLevel, string>;

export const DEFAULT_LEVEL_COLORS: LevelColors = {
  Trace:       '#6b7280',
  Debug:       '#3b82f6',
  Information: '#10b981',
  Warning:     '#f59e0b',
  Error:       '#ef4444',
  Fatal:       '#7c3aed',
};

export interface ThemeColors {
  panelBg: string;
  panelBgAlt: string;
  panelBgInput: string;
  panelFg: string;
  panelFgMuted: string;
  panelFgBright: string;
  panelBorder: string;
  accent: string;
}

export const DEFAULT_THEME: ThemeColors = {
  panelBg:       '#0d0d1a',
  panelBgAlt:    '#1a1a2e',
  panelBgInput:  '#10102a',
  panelFg:       '#c8c8e0',
  panelFgMuted:  '#8888aa',
  panelFgBright: '#e0e0ff',
  panelBorder:   '#2a2a4a',
  accent:        '#3b82f6',
};

function loadColors(): LevelColors {
  try {
    const stored = localStorage.getItem('logflow-level-colors');
    if (stored) return { ...DEFAULT_LEVEL_COLORS, ...JSON.parse(stored) };
  } catch { /* ignore */ }
  return { ...DEFAULT_LEVEL_COLORS };
}

function saveColors(colors: LevelColors) {
  localStorage.setItem('logflow-level-colors', JSON.stringify(colors));
}

function loadTheme(): ThemeColors {
  try {
    const stored = localStorage.getItem('logflow-theme');
    if (stored) return { ...DEFAULT_THEME, ...JSON.parse(stored) };
  } catch { /* ignore */ }
  return { ...DEFAULT_THEME };
}

function saveTheme(theme: ThemeColors) {
  localStorage.setItem('logflow-theme', JSON.stringify(theme));
}

export function applyThemeCssVars(theme: ThemeColors) {
  const root = document.documentElement;
  root.style.setProperty('--lf-bg', theme.panelBg);
  root.style.setProperty('--lf-bg-alt', theme.panelBgAlt);
  root.style.setProperty('--lf-bg-input', theme.panelBgInput);
  root.style.setProperty('--lf-fg', theme.panelFg);
  root.style.setProperty('--lf-fg-muted', theme.panelFgMuted);
  root.style.setProperty('--lf-fg-bright', theme.panelFgBright);
  root.style.setProperty('--lf-border', theme.panelBorder);
  root.style.setProperty('--lf-accent', theme.accent);
}

interface LogStore {
  query: LogQuery;
  selectedEvent: LogEvent | null;
  liveTailEnabled: boolean;
  liveTailEvents: LogEvent[];
  levelColors: LevelColors;
  theme: ThemeColors;
  settingsOpen: boolean;

  setQuery: (partial: Partial<LogQuery>) => void;
  resetQuery: () => void;
  setSelectedEvent: (event: LogEvent | null) => void;
  toggleLiveTail: () => void;
  addLiveTailEvent: (event: LogEvent) => void;
  clearLiveTailEvents: () => void;
  toggleLevel: (level: LogLevel) => void;
  addTag: (tag: string) => void;
  removeTag: (tag: string) => void;
  setLevelColor: (level: LogLevel, color: string) => void;
  resetLevelColors: () => void;
  setThemeColor: (key: keyof ThemeColors, color: string) => void;
  resetTheme: () => void;
  toggleSettings: () => void;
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
  levelColors: loadColors(),
  theme: loadTheme(),
  settingsOpen: false,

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

  setLevelColor: (level, color) =>
    set((s) => {
      const updated = { ...s.levelColors, [level]: color };
      saveColors(updated);
      return { levelColors: updated };
    }),

  resetLevelColors: () => {
    const colors = { ...DEFAULT_LEVEL_COLORS };
    saveColors(colors);
    return set({ levelColors: colors });
  },

  setThemeColor: (key, color) =>
    set((s) => {
      const updated = { ...s.theme, [key]: color };
      saveTheme(updated);
      applyThemeCssVars(updated);
      return { theme: updated };
    }),

  resetTheme: () => {
    const theme = { ...DEFAULT_THEME };
    saveTheme(theme);
    applyThemeCssVars(theme);
    return set({ theme });
  },

  toggleSettings: () => set((s) => ({ settingsOpen: !s.settingsOpen })),
}));
