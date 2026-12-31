import { expect, test } from '@playwright/test';

test('waiter order flows through kitchen and cashier payment', async ({ page }) => {
  test.setTimeout(120_000);

  await page.goto('/');
  await page.getByRole('button', { name: 'Waiter', exact: true }).click();
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Floor operations' })).toBeVisible();

  const availableTable = page.locator('.table').filter({ hasText: 'Available' }).first();
  await expect(availableTable).toBeVisible();
  const tableNumber = await availableTable.locator('strong').innerText();
  await availableTable.click();
  await page.getByRole('button', { name: 'Start a session' }).click();
  await expect(page.getByText(new RegExp(`Session opened at table ${tableNumber}`))).toBeVisible();

  await page.getByRole('button', { name: 'Create customer QR code' }).click();
  await expect(page.locator('.qr-share img')).toBeVisible();
  const qrLink = await page.locator('.qr-link').getAttribute('href');
  expect(qrLink).toBeTruthy();
  const customerPage = await page.context().newPage();
  await customerPage.goto(qrLink!);
  await expect(customerPage.getByRole('heading', { name: 'Order from your table' })).toBeVisible();

  await customerPage.getByRole('button', { name: /Cappuccino/ }).click();
  const orderResponsePromise = customerPage.waitForResponse(response =>
    response.url().endsWith('/api/qr/orders') && response.request().method() === 'POST');
  await customerPage.getByRole('button', { name: 'Place order' }).click();
  const orderResponse = await orderResponsePromise;
  expect(orderResponse.ok(), `QR order failed: ${orderResponse.status()} ${await orderResponse.text()}`).toBeTruthy();
  const { id: orderId } = await orderResponse.json();
  await expect(customerPage.getByRole('status')).toContainText('sent to the kitchen');
  await expect(customerPage.locator('.customer-order')).toContainText('Submitted');
  await customerPage.getByRole('button', { name: 'Request bill' }).click();
  await expect(customerPage.getByRole('status')).toContainText('Bill requested');

  await page.getByRole('button', { name: 'Sign out' }).click();
  await page.getByRole('button', { name: 'Kitchen', exact: true }).click();
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Kitchen display' })).toBeVisible();

  const ticket = page.locator('.ticket').filter({ hasText: orderId.slice(0, 8) });
  await expect(ticket).toBeVisible();
  const readyResponsePromise = page.waitForResponse(response =>
    response.url().includes(`/api/kitchen/tickets/${orderId}/ready`) &&
    response.request().method() === 'PUT');
  await ticket.getByRole('button', { name: 'Mark ready' }).click();
  const readyResponse = await readyResponsePromise;
  expect(readyResponse.ok(), `Kitchen ready failed: ${readyResponse.status()} ${await readyResponse.text()}`).toBeTruthy();
  await expect(ticket).toHaveCount(0);

  await page.getByRole('button', { name: 'Sign out' }).click();
  await page.getByRole('button', { name: 'Waiter', exact: true }).click();
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Floor operations' })).toBeVisible();
  const waiterToken = await page.evaluate(() => localStorage.getItem('cafeflow_token'));
  expect(waiterToken).toBeTruthy();
  const orderDetailsResponse = await page.request.get(`http://localhost:5173/api/orders/${orderId}`, {
    headers: { Authorization: `Bearer ${waiterToken}` }
  });
  expect(orderDetailsResponse.ok()).toBeTruthy();
  const orderDetails = await orderDetailsResponse.json();
  const waiterItemId = orderDetails.items[0].id;
  const serveResponse = await page.request.put(
    `http://localhost:5173/api/orders/${orderId}/items/${waiterItemId}/serve`,
    { headers: { Authorization: `Bearer ${waiterToken}` } }
  );
  expect(serveResponse.ok()).toBeTruthy();

  await page.getByRole('button', { name: 'Sign out' }).click();
  await page.getByRole('button', { name: 'Cashier', exact: true }).click();
  await page.getByRole('button', { name: 'Sign in', exact: true }).click();
  await expect(page.getByRole('heading', { name: 'Cashier desk' }).first()).toBeVisible();

  const sessionPicker = page.getByRole('combobox', { name: 'Active session' });
  const sessionOption = sessionPicker.locator('option', { hasText: `Table ${tableNumber} ·` });
  await expect(sessionOption).toBeAttached();
  const sessionId = await sessionOption.getAttribute('value');
  expect(sessionId).toBeTruthy();
  await sessionPicker.selectOption(sessionId!);
  await page.getByRole('button', { name: 'Generate invoice' }).click();
  await expect(page.locator('.invoice')).toContainText('INV-');
  await expect(page.locator('.invoice')).toContainText('Generated');

  await page.getByRole('button', { name: 'Record cash payment' }).click();
  await expect(page.locator('.invoice')).toContainText('Paid');
  await page.getByRole('button', { name: 'Close paid session' }).click();
  await expect(page.getByRole('status')).toContainText('Session closed and table released');
  await expect(sessionOption).toHaveCount(0);

  const token = await page.evaluate(() => localStorage.getItem('cafeflow_token'));
  expect(token).toBeTruthy();
  const restaurantResponse = await page.request.get('http://localhost:5173/api/restaurants', {
    headers: { Authorization: `Bearer ${token}` }
  });
  expect(restaurantResponse.ok()).toBeTruthy();
  const restaurants = await restaurantResponse.json();
  const tablesResponse = await page.request.get(
    `http://localhost:5173/api/restaurants/${restaurants[0].id}/tables`,
    { headers: { Authorization: `Bearer ${token}` } }
  );
  expect(tablesResponse.ok()).toBeTruthy();
  const tables = await tablesResponse.json();
  expect(tables.find((table: { tableNumber: number }) => table.tableNumber === Number(tableNumber)).status)
    .toBe('Available');
  await customerPage.close();
});
