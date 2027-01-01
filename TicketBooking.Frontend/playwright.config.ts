import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { defineConfig, devices } from '@playwright/test';

// The tests start their own backend with a new temporary database and a production build of the frontend,
// so they never touch the demo database and can run while the demo is open.
const BACKEND = 'http://localhost:5275';
const BACKEND_OUTPUT = 'node_modules/.cache/e2e-backend';
const FRONTEND = 'http://localhost:5183';
// Playwright loads this file again in every worker; the variable keeps one database for the whole run.
process.env.E2E_DATABASE ??= join(tmpdir(), `ticketbooking-e2e-${Date.now()}.db`);

export default defineConfig({
  testDir: './e2e',
  outputDir: './test-results',
  fullyParallel: true,
  workers: 3,
  timeout: 40_000,
  reporter: [['list']],
  // Uses the Edge browser that Windows already has. Set E2E_CHANNEL=chrome for Chrome.
  use: { baseURL: FRONTEND, channel: process.env.E2E_CHANNEL ?? 'msedge', locale: 'sq-AL', screenshot: 'only-on-failure' },
  projects: [
    { name: 'desktop', use: { viewport: { width: 1366, height: 768 } } },
    { name: 'mobile', use: { ...devices['Pixel 7'], viewport: { width: 390, height: 844 } } },
  ],
  webServer: [
    {
      // A separate output folder, because Windows locks the files of a running demo backend.
      command: `dotnet build ../TicketBooking.Bootstrap -c Release -v quiet --nologo -o ${BACKEND_OUTPUT} && dotnet ${BACKEND_OUTPUT}/TicketBooking.Bootstrap.dll`,
      url: `${BACKEND}/api/events`,
      timeout: 90_000,
      env: { ASPNETCORE_URLS: BACKEND, ConnectionStrings__Default: `Data Source=${process.env.E2E_DATABASE}` },
    },
    { command: 'npx vite build --logLevel warn && npx vite preview --port 5183', url: FRONTEND, env: { API_PROXY_TARGET: BACKEND } },
  ],
});
