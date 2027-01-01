import { expect, test } from '@playwright/test';
import { createEvent, register, reserve, seat, unique } from './helpers';

test('creates an event from the management page', async ({ page }) => {
  const name = unique('Mbrëmje xhazi');
  await page.goto('/management');
  await page.getByLabel('Emri i eventit').fill(name);
  await page.getByLabel('Lokacioni').fill('Prizren');
  await page.getByLabel('Data dhe ora').fill('2099-06-01T20:30');
  await page.getByRole('button', { name: 'Krijo eventin' }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
  await expect(page.getByText('80 nga 80 të lira')).toBeVisible();
  await expect(page.getByText('20:30')).toBeVisible();
});

test('explains that the server does not answer', async ({ page }) => {
  await page.route('**/api/**', (route) => route.abort());
  await page.goto('/events');
  await expect(page.getByRole('alert')).toContainText('Serveri nuk po përgjigjet');
  await page.unroute('**/api/**');
  await page.getByRole('button', { name: 'Provo përsëri' }).click();
  await expect(page.getByRole('alert')).toBeHidden();
});

test('bookings of another customer stay hidden', async ({ page, request }) => {
  const event = await createEvent(request);
  await reserve(page, event, [1]);
  await page.goto('/bookings');
  await expect(page.getByRole('article')).toHaveCount(1);
  await page.goto('/register');
  await register(page);
  await page.waitForURL('**/events');
  await page.goto('/bookings');
  await expect(page.getByText('Ende nuk ke rezervime')).toBeVisible();
});

test('seat plan and cancel dialog work with the keyboard', async ({ page, request }) => {
  const event = await createEvent(request, { type: 'Conference' });
  await page.goto(`/events/${event.id}/seats`);
  // VIP is the first row, so the first tab stop in the plan is seat 41.
  await seat(page, 41).focus();
  await page.keyboard.press('ArrowRight');
  await expect(seat(page, 42)).toBeFocused();
  await page.keyboard.press('Space');
  await expect(seat(page, 42)).toHaveAttribute('aria-pressed', 'true');

  await reserve(page, event, [1]);
  await page.goto('/bookings');
  const cancel = page.getByRole('button', { name: 'Anulo rezervimin' });
  await cancel.focus();
  await page.keyboard.press('Enter');
  await expect(page.getByRole('dialog')).toBeVisible();
  for (let i = 0; i < 4; i++) await page.keyboard.press('Tab');
  expect(await page.evaluate(() => !document.activeElement || document.activeElement === document.body || !!document.activeElement.closest('dialog'))).toBe(true);
  await page.keyboard.press('Escape');
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(cancel).toBeFocused();
  await expect(page.getByText('Në pritje', { exact: true })).toBeVisible();
});

test('the reservation bar stays on screen on a phone', async ({ page, request }, info) => {
  test.skip(info.project.name !== 'mobile', 'The bar exists only on small screens');
  const event = await createEvent(request);
  await page.goto(`/events/${event.id}/seats`);
  await expect(page.getByRole('button', { name: 'Vazhdo' }).filter({ visible: true })).toBeInViewport();
});

for (const [width, height] of [[390, 844], [768, 1024], [1366, 768], [1920, 1080]]) {
  test(`fits ${width}x${height} without overflow, broken images or errors`, async ({ page, request }, info) => {
    test.skip(info.project.name !== 'desktop', 'The sizes are set here');
    const event = await createEvent(request, { type: width > 800 ? 'Match' : 'Concert' });
    const problems: string[] = [];
    page.on('pageerror', (error) => problems.push(error.message));
    page.on('console', (message) => message.type() === 'error' && problems.push(message.text()));
    await page.setViewportSize({ width, height });
    for (const path of ['/', '/events', `/events/${event.id}`, `/events/${event.id}/seats`, '/register', '/bookings', '/tickets', '/management', '/credits', '/nuk-ekziston']) {
      await page.goto(path);
      await page.waitForLoadState('networkidle');
      await page.evaluate(() => document.querySelectorAll('img').forEach((image) => (image.loading = 'eager')));
      await page.waitForFunction(() => [...document.images].every((image) => image.complete));
      const state = await page.evaluate(() => ({
        overflow: document.documentElement.scrollWidth - document.documentElement.clientWidth,
        broken: [...document.images].filter((image) => image.naturalWidth === 0).map((image) => image.src),
      }));
      expect(state, path).toEqual({ overflow: 0, broken: [] });
    }
    expect(problems).toEqual([]);
  });
}

test('a long event name wraps instead of being cut off', async ({ page, request }) => {
  const event = await createEvent(request);
  await page.setViewportSize({ width: 390, height: 844 });
  await page.goto(`/events/${event.id}`);
  const title = page.getByRole('heading', { level: 1, name: event.name });
  await expect(title).toBeVisible();
  expect(await title.evaluate((element) => element.scrollWidth - element.clientWidth)).toBeLessThanOrEqual(0);
});
