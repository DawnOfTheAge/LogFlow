import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { useLogs } from './hooks/useLogs';
import { useLogStore } from './store/logStore';
import { StatsBar } from './components/StatsBar';
import { SearchBar } from './components/SearchBar';
import { SeverityFilter } from './components/SeverityFilter';
import { SortControls } from './components/SortControls';
import { TagBrowser } from './components/TagBrowser';
import { LogTable } from './components/LogTable';
import { LogDetail } from './components/LogDetail';
import { LiveTail } from './components/LiveTail';

const queryClient = new QueryClient();

function AppContent() {
  const { query, selectedEvent, setSelectedEvent } = useLogStore();
  const { data } = useLogs(query);

  return (
    <div style={{
      display: 'flex', flexDirection: 'column', height: '100vh',
      background: '#0d0d1a', color: '#c8c8e0',
    }}>
      <StatsBar />
      <SearchBar />
      <div style={{ display: 'flex', flex: 1, overflow: 'hidden' }}>
        {/* Sidebar */}
        <div style={{
          width: 220, borderRight: '1px solid #2a2a4a',
          overflowY: 'auto', flexShrink: 0,
          background: '#10102a',
        }}>
          <TagBrowser />
        </div>

        {/* Main content */}
        <div style={{ flex: 1, display: 'flex', flexDirection: 'column', overflow: 'hidden' }}>
          <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between' }}>
            <SeverityFilter />
            <SortControls />
          </div>
          <LiveTail />
          <LogTable events={data?.items ?? []} total={data?.total ?? 0} />
        </div>
      </div>

      {selectedEvent && (
        <LogDetail event={selectedEvent} onClose={() => setSelectedEvent(null)} />
      )}
    </div>
  );
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <AppContent />
    </QueryClientProvider>
  );
}
