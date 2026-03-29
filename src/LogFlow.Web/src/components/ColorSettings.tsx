import type { LogLevel } from '../api/types';
import { useLogStore, DEFAULT_LEVEL_COLORS, DEFAULT_THEME, type ThemeColors } from '../store/logStore';

const LEVELS: LogLevel[] = ['Trace', 'Debug', 'Information', 'Warning', 'Error', 'Fatal'];

const THEME_FIELDS: { key: keyof ThemeColors; label: string }[] = [
  { key: 'panelBg',       label: 'Background' },
  { key: 'panelBgAlt',    label: 'Background Alt' },
  { key: 'panelBgInput',  label: 'Background Input' },
  { key: 'panelFg',       label: 'Foreground' },
  { key: 'panelFgMuted',  label: 'Foreground Muted' },
  { key: 'panelFgBright', label: 'Foreground Bright' },
  { key: 'panelBorder',   label: 'Border' },
  { key: 'accent',        label: 'Accent' },
];

export function ColorSettings() {
  const {
    levelColors, setLevelColor, resetLevelColors,
    theme, setThemeColor, resetTheme,
    settingsOpen, toggleSettings,
  } = useLogStore();

  if (!settingsOpen) return null;

  return (
    <div style={{
      position: 'fixed', top: 0, left: 0, right: 0, bottom: 0,
      background: 'rgba(0,0,0,0.6)', zIndex: 200,
      display: 'flex', alignItems: 'center', justifyContent: 'center',
    }}
      onClick={(e) => { if (e.target === e.currentTarget) toggleSettings(); }}
    >
      <div style={{
        background: theme.panelBgInput, border: `1px solid ${theme.panelBorder}`,
        borderRadius: 8, padding: 24, width: 420, maxHeight: '85vh', overflowY: 'auto',
        boxShadow: '0 8px 32px rgba(0,0,0,0.5)',
      }}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBottom: 20 }}>
          <h2 style={{ margin: 0, fontSize: 16, color: theme.panelFgBright }}>Settings</h2>
          <button onClick={toggleSettings} style={{
            background: 'transparent', border: 'none', color: theme.panelFgMuted, fontSize: 18, cursor: 'pointer',
          }}>X</button>
        </div>

        {/* Level Colors */}
        <SectionHeader title="Level Colors" />
        <div style={{ display: 'flex', flexDirection: 'column', gap: 10, marginBottom: 20 }}>
          {LEVELS.map((level) => (
            <ColorRow
              key={level}
              color={levelColors[level]}
              label={level}
              defaultColor={DEFAULT_LEVEL_COLORS[level]}
              onChange={(c) => setLevelColor(level, c)}
            />
          ))}
          <ResetButton onClick={resetLevelColors} />
        </div>

        {/* Panel Theme */}
        <SectionHeader title="Panel Colors" />
        <div style={{ display: 'flex', flexDirection: 'column', gap: 10, marginBottom: 20 }}>
          {THEME_FIELDS.map(({ key, label }) => (
            <ColorRow
              key={key}
              color={theme[key]}
              label={label}
              defaultColor={DEFAULT_THEME[key]}
              onChange={(c) => setThemeColor(key, c)}
            />
          ))}
          <ResetButton onClick={resetTheme} />
        </div>

        <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
          <button onClick={toggleSettings} style={{
            background: theme.accent, border: 'none', borderRadius: 4,
            color: '#fff', padding: '6px 14px', fontSize: 13, cursor: 'pointer',
          }}>
            Done
          </button>
        </div>
      </div>
    </div>
  );
}

function SectionHeader({ title }: { title: string }) {
  return (
    <div style={{
      fontSize: 12, fontWeight: 600, textTransform: 'uppercase', letterSpacing: 1,
      color: 'var(--lf-fg-muted)', marginBottom: 8, borderBottom: '1px solid var(--lf-border)',
      paddingBottom: 4,
    }}>
      {title}
    </div>
  );
}

function ColorRow({ color, label, defaultColor, onChange }: {
  color: string; label: string; defaultColor: string; onChange: (c: string) => void;
}) {
  return (
    <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
      <input
        type="color"
        value={color}
        onChange={(e) => onChange(e.target.value)}
        style={{
          width: 32, height: 24, border: '1px solid var(--lf-border)',
          borderRadius: 4, background: 'transparent', cursor: 'pointer', padding: 0,
        }}
      />
      <span style={{ color, fontSize: 13, fontWeight: 600, width: 130 }}>{label}</span>
      <span style={{ color: 'var(--lf-fg-muted)', fontSize: 11, fontFamily: 'monospace' }}>{color}</span>
      {color !== defaultColor && (
        <button
          onClick={() => onChange(defaultColor)}
          style={{
            background: 'transparent', border: '1px solid var(--lf-border)', borderRadius: 4,
            color: 'var(--lf-fg-muted)', fontSize: 11, padding: '2px 8px', cursor: 'pointer', marginLeft: 'auto',
          }}
        >
          Reset
        </button>
      )}
    </div>
  );
}

function ResetButton({ onClick }: { onClick: () => void }) {
  return (
    <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
      <button onClick={onClick} style={{
        background: 'var(--lf-bg-alt)', border: '1px solid var(--lf-border)', borderRadius: 4,
        color: 'var(--lf-fg-muted)', padding: '4px 12px', fontSize: 12, cursor: 'pointer',
      }}>
        Reset All
      </button>
    </div>
  );
}
