import type { LogQuery, SearchResult, LogStats } from './types';

const BASE = '';

function toParams(query: LogQuery): URLSearchParams {
  const params = new URLSearchParams();
  if (query.q) params.set('q', query.q);
  if (query.level) params.set('level', query.level);
  if (query.levels?.length) params.set('levels', query.levels.join(','));
  if (query.from) params.set('from', query.from);
  if (query.to) params.set('to', query.to);
  if (query.tags?.length) params.set('tags', query.tags.join(','));
  if (query.source) params.set('source', query.source);
  if (query.sortBy) params.set('sortBy', query.sortBy);
  if (query.sortDir) params.set('sortDir', query.sortDir);
  if (query.page) params.set('page', String(query.page));
  if (query.pageSize) params.set('pageSize', String(query.pageSize));
  return params;
}

export async function fetchLogs(query: LogQuery): Promise<SearchResult> {
  const res = await fetch(`${BASE}/api/logs?${toParams(query)}`);
  if (!res.ok) throw new Error(`Failed to fetch logs: ${res.status}`);
  return res.json();
}

export async function fetchTags(): Promise<string[]> {
  const res = await fetch(`${BASE}/api/tags`);
  if (!res.ok) throw new Error(`Failed to fetch tags: ${res.status}`);
  return res.json();
}

export async function fetchSources(): Promise<string[]> {
  const res = await fetch(`${BASE}/api/sources`);
  if (!res.ok) throw new Error(`Failed to fetch sources: ${res.status}`);
  return res.json();
}

export async function fetchStats(): Promise<LogStats> {
  const res = await fetch(`${BASE}/api/stats`);
  if (!res.ok) throw new Error(`Failed to fetch stats: ${res.status}`);
  return res.json();
}
