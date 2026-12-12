import js from '@eslint/js';
import reactHooks from 'eslint-plugin-react-hooks';
import globals from 'globals';
import tseslint from 'typescript-eslint';

// docs/security.md: dangerouslySetInnerHTML yasak (plan 0001, A-4).
const noDangerousHtml = {
  selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']",
  message: 'dangerouslySetInnerHTML yasak (docs/security.md).',
};

// Y6: ağ çağrısı yalnız src/api/** içinde.
const fetchOnlyInApi = 'Ağ çağrısı yalnız src/api/client.ts üzerinden yapılır (Y6).';
const noMemberFetch = {
  selector: "MemberExpression[property.name='fetch'][object.name=/^(window|globalThis|self)$/]",
  message: fetchOnlyInApi,
};

export default tseslint.config(
  { ignores: ['dist', 'coverage', 'src/api/schema.d.ts'] },
  {
    files: ['**/*.{ts,tsx}'],
    extends: [js.configs.recommended, ...tseslint.configs.strictTypeChecked],
    languageOptions: {
      globals: globals.browser,
      parserOptions: { projectService: true, tsconfigRootDir: import.meta.dirname },
    },
    plugins: { 'react-hooks': reactHooks },
    rules: {
      ...reactHooks.configs['recommended-latest'].rules,
      'no-restricted-globals': ['error', { name: 'fetch', message: fetchOnlyInApi }],
      'no-restricted-syntax': ['error', noDangerousHtml, noMemberFetch],
    },
  },
  {
    files: ['src/api/**'],
    rules: {
      'no-restricted-globals': 'off',
      'no-restricted-syntax': ['error', noDangerousHtml],
    },
  },
  {
    files: ['eslint.config.js'],
    extends: [js.configs.recommended],
    languageOptions: { globals: globals.node },
  },
);
