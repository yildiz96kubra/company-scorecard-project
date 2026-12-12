import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import './styles/tokens.css';
import { tr } from './i18n/tr';

const root = document.getElementById('root');
if (root === null) {
  throw new Error('#root bulunamadı');
}

createRoot(root).render(
  <StrictMode>
    <p>
      {tr.appNamePrimary} {tr.appNameAccent}
    </p>
  </StrictMode>,
);
