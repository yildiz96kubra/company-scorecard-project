import { render } from '@testing-library/react';
import { createMemoryRouter, RouterProvider } from 'react-router';
import { resetAuthClientForTests } from '../api/auth';
import { routes } from '../app/router';
import { SessionProvider } from '../app/SessionContext';

/** Uygulamayı gerçek rotalarıyla, bellekteki bir adreste açar. */
export function renderApp(path: string) {
  resetAuthClientForTests();
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  const utils = render(
    <SessionProvider>
      <RouterProvider router={router} />
    </SessionProvider>,
  );
  return { router, ...utils };
}
