import { defineConfig } from '@playwright/test';
import path from 'node:path';

const apiDirectory = path.resolve(__dirname, '..', 'CafeFlow.Api');

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  reporter: 'list',
  use: {
    baseURL: 'http://localhost:4200',
    trace: 'retain-on-failure'
  },
  projects: [
    {
      name: 'chromium',
      use: {
        browserName: 'chromium'
      }
    }
  ],
  webServer: [
    {
      command: 'dotnet run --no-build --launch-profile CafeFlow.Api',
      cwd: apiDirectory,
      url: 'http://localhost:5173/api/health',
      reuseExistingServer: !process.env.CI,
      timeout: 120_000
    },
    {
      command: 'npm start -- --host localhost --port 4200',
      cwd: __dirname,
      url: 'http://localhost:4200',
      reuseExistingServer: !process.env.CI,
      timeout: 120_000
    }
  ]
});
