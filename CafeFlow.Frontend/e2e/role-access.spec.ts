import { expect, test } from '@playwright/test';

const demoRoles = [
  { name: 'Owner', heading: 'Floor operations' },
  { name: 'Waiter', heading: 'Floor operations' },
  { name: 'Kitchen', heading: 'Kitchen display' },
  { name: 'Cashier', heading: 'Cashier desk' }
];

test('each seeded staff role can sign in to its workspace', async ({ browser }) => {
  for (const role of demoRoles) {
    const context = await browser.newContext();
    try {
      const page = await context.newPage();
      await page.goto('http://localhost:4200/');
      await page.getByRole('button', { name: role.name, exact: true }).click();
      const loginResponse = page.waitForResponse(response =>
        response.url().endsWith('/api/auth/login') &&
        response.request().method() === 'POST');
      await page.getByRole('button', { name: 'Sign in', exact: true }).click();
      const login = await loginResponse;
      expect(login.ok(), `Login failed for ${role.name}: ${login.status()} ${await login.text()}`).toBeTruthy();

      await expect(page.getByRole('heading', { name: role.heading }).first()).toBeVisible();
      await expect(page.locator('.user-details small')).toHaveText(role.name);

      if (role.name === 'Owner') {
        await expect(page.locator('.metric-card')).toHaveCount(4);
        await expect(page.locator('.table')).toHaveCount(6);
        await expect(page.locator('.menu-item')).toHaveCount(8);
      } else if (role.name === 'Waiter') {
        await expect(page.locator('.table')).toHaveCount(6);
        await expect(page.locator('.menu-item')).toHaveCount(8);
        await expect(page.locator('.metrics')).toHaveCount(0);
      } else if (role.name === 'Kitchen') {
        await expect(page.locator('.kitchen-panel')).toBeVisible();
      } else {
        await expect(page.getByLabel('Active session')).toBeVisible();
      }

      await page.getByRole('button', { name: 'Sign out' }).click();
      await expect(page.getByRole('heading', { name: 'Welcome back' })).toBeVisible();
    } finally {
      await context.close();
    }
  }
});

test('staff workspace remains usable at mobile and tablet widths', async ({ browser }) => {
  for (const viewport of [
    { width: 360, height: 800 },
    { width: 768, height: 1024 }
  ]) {
    const context = await browser.newContext({ viewport });
    try {
      const page = await context.newPage();
      await page.goto('http://localhost:4200/');
      await page.getByRole('button', { name: 'Owner', exact: true }).click();
      const loginResponse = page.waitForResponse(response =>
        response.url().endsWith('/api/auth/login') &&
        response.request().method() === 'POST');
      await page.getByRole('button', { name: 'Sign in', exact: true }).click();
      const login = await loginResponse;
      expect(login.ok(), `Owner login failed: ${login.status()} ${await login.text()}`).toBeTruthy();
      await expect(page.getByRole('heading', { name: 'Floor operations' })).toBeVisible();
      await expect(page.locator('.table')).toHaveCount(6);
      await expect(page.locator('.workspace')).toBeVisible();

      const shellWidth = await page.locator('.shell').evaluate(
        element => (element as HTMLElement).getBoundingClientRect().width
      );
      expect(shellWidth).toBeLessThanOrEqual(viewport.width);
      await expect(page.locator('body')).not.toHaveCSS('overflow-x', 'scroll');
    } finally {
      await context.close();
    }
  }
});
