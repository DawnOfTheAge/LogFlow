import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App'
import { applyThemeCssVars, DEFAULT_THEME } from './store/logStore'

// Apply persisted theme on startup
try {
  const stored = localStorage.getItem('logflow-theme')
  applyThemeCssVars(stored ? { ...DEFAULT_THEME, ...JSON.parse(stored) } : DEFAULT_THEME)
} catch {
  applyThemeCssVars(DEFAULT_THEME)
}

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App />
  </StrictMode>,
)
