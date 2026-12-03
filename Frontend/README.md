# React + TypeScript + Vite

This template provides a minimal setup to get React working in Vite with HMR and some ESLint rules.

## Run locally

Install dependencies once:

```sh
npm install
```

Configure the Backend API using the [Backend setup guide](../Backend/README.md). From the repository root, start the Backend in one terminal:

```sh
dotnet run --project Backend/MDMS.API
```

In another terminal, start JSON Server only if you are testing a feature that still uses its fixtures:

```sh
npm run seed:enterprise
npm run server
```

In another terminal, start the frontend:

```sh
npm run dev
```

Open the Vite URL shown in the terminal and sign in with the configured development account. End-user and Enterprise features use the ASP.NET Core API.

Enterprise Zone Management (including zone create, edit, and status changes), Zone Details (summary, meters, and users), Meter Management, User & Role Management, the Enterprise Dashboard, Reports & Analytics, Alerts, Audit Logs, and Settings read from the ASP.NET Core Backend. Zone create/edit/status changes, meter create/edit/status changes, user status changes, alert acknowledgement/resolution, and Settings updates are persisted by an authenticated Enterprise Admin. Meter creation is limited to active zones and active consumers assigned to the selected zone; meter edits preserve owner and zone relationships. During local development, Vite proxies `/api` to `https://localhost:7001`. To point the browser directly at another API origin, set `VITE_API_BASE_URL` to that API's base URL (including `/api`) in an ignored local env file such as `.env.local`. Do not put database credentials in frontend environment variables. Other pages continue to use JSON Server until their Backend API integration is implemented.

Currently, two official plugins are available:

- [@vitejs/plugin-react](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react) uses [Oxc](https://oxc.rs)
- [@vitejs/plugin-react-swc](https://github.com/vitejs/vite-plugin-react/blob/main/packages/plugin-react-swc) uses [SWC](https://swc.rs/)

## React Compiler

The React Compiler is not enabled on this template because of its impact on dev & build performances. To add it, see [this documentation](https://react.dev/learn/react-compiler/installation).

## Expanding the ESLint configuration

If you are developing a production application, we recommend updating the configuration to enable type-aware lint rules:

```js
export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...

      // Remove tseslint.configs.recommended and replace with this
      tseslint.configs.recommendedTypeChecked,
      // Alternatively, use this for stricter rules
      tseslint.configs.strictTypeChecked,
      // Optionally, add this for stylistic rules
      tseslint.configs.stylisticTypeChecked,

      // Other configs...
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```

You can also install [eslint-plugin-react-x](https://npmx.dev/package/eslint-plugin-react-x) and [eslint-plugin-react-dom](https://npmx.dev/package/eslint-plugin-react-dom) for React-specific lint rules:

```js
// eslint.config.js
import reactX from 'eslint-plugin-react-x'
import reactDom from 'eslint-plugin-react-dom'

export default defineConfig([
  globalIgnores(['dist']),
  {
    files: ['**/*.{ts,tsx}'],
    extends: [
      // Other configs...
      // Enable lint rules for React
      reactX.configs['recommended-typescript'],
      // Enable lint rules for React DOM
      reactDom.configs.recommended,
    ],
    languageOptions: {
      parserOptions: {
        project: ['./tsconfig.node.json', './tsconfig.app.json'],
        tsconfigRootDir: import.meta.dirname,
      },
      // other options...
    },
  },
])

```
