import { readFile } from 'node:fs/promises';
import { expect, test } from '@playwright/test';
import { continueButton, createEvent, register, reserve, seat, uniqueEmail } from './helpers';

for (const [type, max] of [['Concert', 6], ['Conference', 10], ['Match', 4]] as const) {
  test(`${type}: ${max} seats can be reserved and seat ${max + 1} is refused`, async ({ page, request }) => {
    const event = await createEvent(request, { type });
    await page.goto(`/events/${event.id}/seats`);
    for (let number = 1; number <= max; number++) await seat(page, number).click();
    await expect(page.locator('[data-state=Selected]')).toHaveCount(max);
    await seat(page, max + 1).click();
    await expect(page.getByText(`Arrite kufirin prej ${max} vendesh`)).toBeVisible();
    await expect(page.locator('[data-state=Selected]')).toHaveCount(max);

    await continueButton(page).click();
    await register(page);
    await page.getByRole('button', { name: 'Konfirmo rezervimin' }).click();
    await expect(page.getByRole('heading', { name: 'Zgjidh pagesën' })).toBeVisible();
    const id = /bookings\/([^/]+)\/pay/.exec(page.url())![1];
    const booking = await (await request.get(`/api/bookings/${id}`)).json();
    expect(booking.items).toHaveLength(max);

    // The backend enforces the same limit without the frontend.
    const other = await createEvent(request, { type });
    const response = await request.post('/api/bookings', {
      data: { customerId: booking.customerId, eventId: other.id, seatIds: other.seats.slice(0, max + 1).map((item) => item.id) },
    });
    expect(response.status()).toBe(409);
  });
}

test('payment and cancellation are sent once, also after a double click or a lost answer', async ({ page, request }) => {
  const event = await createEvent(request);
  await reserve(page, event, [1]);
  const calls = { pay: 0, cancel: 0 };
  let lost = true;
  await page.route(/\/(pay|cancel)$/, async (route) => {
    calls[route.request().url().endsWith('/pay') ? 'pay' : 'cancel']++;
    if (lost) return route.abort();
    await new Promise((resolve) => setTimeout(resolve, 300));
    return route.continue();
  });

  const pay = page.getByRole('button', { name: 'Konfirmo pagesën' });
  await pay.click();
  await expect(page.getByText(/Serveri nuk po përgjigjet/)).toBeVisible();
  // Longer than the first retry delay of the query library.
  await page.waitForTimeout(2500);
  expect(calls.pay).toBe(1);

  lost = false;
  await pay.dblclick();
  await expect(page.getByText('Pagesa u krye. Biletat janë gati.')).toBeVisible();
  expect(calls.pay).toBe(2);

  await page.goto('/bookings');
  const confirm = page.getByRole('button', { name: 'Po, anuloje' });
  lost = true;
  await page.getByRole('button', { name: 'Anulo rezervimin' }).click();
  await confirm.click();
  await page.waitForTimeout(2500);
  expect(calls.cancel).toBe(1);

  lost = false;
  await page.getByRole('button', { name: 'Anulo rezervimin' }).click();
  await confirm.dblclick();
  await expect(page.getByText('Rezervimi u anulua. Rimbursimi: 30 €.')).toBeVisible();
  expect(calls.cancel).toBe(2);
});

for (const [days, refund] of [[3, '15 €'], [1, null]] as const) {
  test(`a concert cancelled ${days} day(s) before shows the refund of the backend`, async ({ page, request }) => {
    const event = await createEvent(request, { days });
    const id = await reserve(page, event, [1]);
    await page.getByRole('button', { name: 'Konfirmo pagesën' }).click();
    await expect(page.getByText('Pagesa u krye. Biletat janë gati.')).toBeVisible();
    await page.goto('/bookings');
    await page.getByRole('button', { name: 'Anulo rezervimin' }).click();
    await page.getByRole('button', { name: 'Po, anuloje' }).click();
    await expect(page.getByText(refund ? `Rezervimi u anulua. Rimbursimi: ${refund}.` : 'Rezervimi u anulua, pa rimbursim.')).toBeVisible();
    const booking = await (await request.get(`/api/bookings/${id}`)).json();
    expect(booking.refundAmount).toBe(refund ? 15 : 0);
  });
}

test('the PDF has one page per ticket with the code from the API', async ({ page, request }) => {
  const event = await createEvent(request);
  const id = await reserve(page, event, [1, 2, 41], { email: uniqueEmail() });
  await page.getByRole('button', { name: 'Konfirmo pagesën' }).click();
  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Shkarko PDF' }).click();
  const pdf = await readFile(await (await download).path(), 'latin1');

  const booking = await (await request.get(`/api/bookings/${id}`)).json();
  expect(pdf.match(/\/Type \/Page\b/g)).toHaveLength(3);
  for (const ticket of booking.tickets) expect(pdf).toContain(ticket.code);
});

test('the pages are fully translated to English', async ({ page, request }, info) => {
  const event = await createEvent(request);
  await page.goto(`/events/${event.id}`);
  const phone = info.project.name === 'mobile';
  if (phone) await page.getByRole('button', { name: 'Hap menynë' }).click();
  await page.getByRole('button', { name: phone ? 'English' : 'Ndrysho gjuhën në anglisht' }).click();
  await expect(page.locator('html')).toHaveAttribute('lang', 'en');
  for (const path of ['/', '/events', `/events/${event.id}`, `/events/${event.id}/seats`, '/register', '/bookings', '/tickets', '/management', '/credits']) {
    await page.goto(path);
    await page.waitForLoadState('networkidle');
    let text = await page.locator('body').innerText();
    // Other tests add events with Albanian names while this one runs; names are data, not labels.
    const events: { name: string }[] = await (await request.get('/api/events')).json();
    for (const item of events) text = text.replaceAll(item.name, '');
    expect(text.match(/[ëç]/gi) ?? [], path).toEqual([]);
  }
});
