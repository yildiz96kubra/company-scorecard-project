import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './styles/tokens.css';
import { AppShell } from './app/AppShell';
import { SystemStatusPage } from './features/system-status/SystemStatusPage';
import { tr } from './i18n/tr';

const root = document.getElementById('root');
if (root === null) {
  throw new Error('#root bulunamadı');
}

createRoot(root).render(
  <StrictMode>
    <AppShell title={tr.status.title}>
      <SystemStatusPage />
    </AppShell>
  </StrictMode>,
);
