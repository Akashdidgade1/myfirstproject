import { expect, test } from '@playwright/test';

test('owner can sign in and view seeded restaurant data', async ({ page }) => {
  await page.goto('/');

  await expect(page.getByRole('heading', { name: 'Welcome back' })).toBeVisible();
  await page.getByRole('button', { name: 'Owner', exact: true }).click();
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();

  await expect(page.getByRole('heading', { name: 'Floor operations' })).toBeVisible();
  await expect(page.locator('.table')).toHaveCount(6);
  await expect(page.locator('.menu-item')).toHaveCount(8);
});
