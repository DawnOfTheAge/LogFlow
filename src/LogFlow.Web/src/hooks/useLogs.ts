import { useQuery } from '@tanstack/react-query';
import { fetchLogs, fetchTags, fetchSources, fetchStats } from '../api/client';
import type { LogQuery } from '../api/types';

export function useLogs(query: LogQuery) {
  return useQuery({
    queryKey: ['logs', query],
    queryFn: () => fetchLogs(query),
    refetchInterval: 5000,
  });
}

export function useTags() {
  return useQuery({
    queryKey: ['tags'],
    queryFn: fetchTags,
    refetchInterval: 30000,
  });
}

export function useSources() {
  return useQuery({
    queryKey: ['sources'],
    queryFn: fetchSources,
    refetchInterval: 30000,
  });
}

export function useStats() {
  return useQuery({
    queryKey: ['stats'],
    queryFn: fetchStats,
    refetchInterval: 5000,
  });
}
