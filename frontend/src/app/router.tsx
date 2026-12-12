import { Navigate } from 'react-router';
import type { RouteObject } from 'react-router';
import { SignInPage } from '../features/auth/SignInPage';
import { SignUpPage } from '../features/auth/SignUpPage';
import { HomePage } from './HomePage';
import { GuestOnly, HOME_PATH, RequireSession, SIGN_IN_PATH, SIGN_UP_PATH } from './RequireSession';

/** Uygulamanın rotaları; testler aynı listeyi bellek yönlendiricisiyle kullanır. */
export const routes: RouteObject[] = [
  {
    Component: GuestOnly,
    children: [
      { path: SIGN_IN_PATH, Component: SignInPage },
      { path: SIGN_UP_PATH, Component: SignUpPage },
    ],
  },
  {
    Component: RequireSession,
    children: [
      { path: HOME_PATH, Component: HomePage },
      { path: '*', element: <Navigate to={HOME_PATH} replace /> },
    ],
  },
];
