import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { createBrowserRouter, RouterProvider } from 'react-router';
import './styles/tokens.css';
import { routes } from './app/router';
import { SessionProvider } from './app/SessionContext';

const root = document.getElementById('root');
if (root === null) {
  throw new Error('#root bulunamadı');
}

const router = createBrowserRouter(routes);

createRoot(root).render(
  <StrictMode>
    <SessionProvider>
      <RouterProvider router={router} />
    </SessionProvider>
  </StrictMode>,
);
