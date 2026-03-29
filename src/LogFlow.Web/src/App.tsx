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
import { ColorSettings } from './components/ColorSettings';

const queryClient = new QueryClient();

function AppContent() {
  const { query, selectedEvent, setSelectedEvent, toggleSettings } = useLogStore();
  const { data } = useLogs(query);

  return (
    <div style={{
      display: 'flex', flexDirection: 'column', height: '100vh',
      background: 'var(--lf-bg)', color: 'var(--lf-fg)',
    }}>
      <StatsBar />
      <SearchBar />
      <div style={{ display: 'flex', flex: 1, overflow: 'hidden' }}>
        {/* Sidebar */}
        <div style={{
          width: 220, borderRight: '1px solid var(--lf-border)',
          overflowY: 'auto', flexShrink: 0,
          background: 'var(--lf-bg-input)',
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

      <ColorSettings />

      <button
        onClick={toggleSettings}
        title="Configure colors and theme"
        style={{
          position: 'fixed', bottom: 16, right: 16, zIndex: 50,
          background: 'var(--lf-bg-alt)', border: '1px solid var(--lf-border)', borderRadius: 8,
          color: 'var(--lf-fg-muted)', padding: '8px 12px', cursor: 'pointer', fontSize: 13,
        }}
      >
        Settings
      </button>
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
