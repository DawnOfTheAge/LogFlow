export type LogLevel = 'Trace' | 'Debug' | 'Information' | 'Warning' | 'Error' | 'Fatal';

export interface LogEvent {
  id: string;
  timestamp: string;
  level: LogLevel;
  message: string;
  messageTemplate?: string;
  properties?: Record<string, unknown>;
  tags?: string[];
  source?: string;
}

export interface LogQuery {
  q?: string;
  level?: LogLevel;
  levels?: LogLevel[];
  from?: string;
  to?: string;
  tags?: string[];
  source?: string;
  sortBy?: 'timestamp' | 'level' | 'source';
  sortDir?: 'asc' | 'desc';
  page?: number;
  pageSize?: number;
}

export interface SearchResult {
  total: number;
  page: number;
  pageSize: number;
  items: LogEvent[];
}

export interface LogStats {
  total: number;
  byLevel: Record<string, number>;
  bySource: Record<string, number>;
  recentRate: number;
}

export interface StreamFilter {
  level?: string;
  tags?: string;
  source?: string;
}
