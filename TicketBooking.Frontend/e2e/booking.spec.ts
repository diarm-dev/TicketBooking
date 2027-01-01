import { expect, test } from '@playwright/test';
import { continueButton, createEvent, register, reserve, seat, uniqueEmail } from './helpers';

test('books, pays, gets tickets, cancels and releases the seats', async ({ page, request }) => {
  const event = await createEvent(request);

  await page.goto('/');
  await expect(page.getByRole('heading', { level: 1 })).toHaveText('Përjeto momentet që nuk harrohen.');
  await page.getByRole('link', { name: 'Zbulo eventet' }).click();
  await page.getByRole('searchbox', { name: 'Kërko sipas emrit ose lokacionit' }).fill(event.name);
  await expect(page.getByRole('article')).toHaveCount(1);
  await page.getByRole('heading', { name: event.name }).getByRole('link').click();
  await page.getByRole('link', { name: 'Rezervo tani' }).click();

  await seat(page, 3).click();
  await seat(page, 41).click();
  await expect(page.getByText('90 €').filter({ visible: true }).first()).toBeVisible();
  await continueButton(page).click();
  await register(page, { student: true });
  await page.getByRole('button', { name: 'Konfirmo rezervimin' }).click();

  // 20% student discount, calculated by the backend.
  const summary = page.getByRole('region', { name: 'Përmbledhja' });
  await expect(summary).toContainText('−18 €');
  await expect(summary).toContainText('72 €');
  await page.getByText('Karta e simuluar').click();
  await page.getByRole('button', { name: 'Konfirmo pagesën' }).click();
  await expect(page.getByText('Pagesa u krye. Biletat janë gati.')).toBeVisible();
  const bookingId = /bookings\/([^/]+)\/tickets/.exec(page.url())![1];

  // The QR code on screen must decode to the real ticket code.
  const booking = await (await request.get(`/api/bookings/${bookingId}`)).json();
  expect(booking.status).toBe('Paid');
  const codes: string[] = booking.tickets.map((ticket: { code: string }) => ticket.code);
  expect(codes).toHaveLength(2);
  await page.addScriptTag({ path: 'node_modules/jsqr/dist/jsQR.js' });
  const decoded = await page.getByRole('img', { name: /^Kod QR/ }).evaluateAll((images) =>
    Promise.all(
      images.map(async (svg) => {
        const image = new Image(400, 400);
        image.src = `data:image/svg+xml,${encodeURIComponent(new XMLSerializer().serializeToString(svg))}`;
        await image.decode();
        const context = Object.assign(document.createElement('canvas'), { width: 400, height: 400 }).getContext('2d')!;
        context.drawImage(image, 0, 0, 400, 400);
        const { jsQR } = window as unknown as { jsQR: (data: Uint8ClampedArray, w: number, h: number) => { data: string } | null };
        return jsQR(context.getImageData(0, 0, 400, 400).data, 400, 400)?.data;
      }),
    ),
  );
  expect([...decoded].sort()).toEqual([...codes].sort());

  const download = page.waitForEvent('download');
  await page.getByRole('button', { name: 'Shkarko PDF' }).click();
  expect((await download).suggestedFilename()).toMatch(/^TicketBooking-.*\.pdf$/);

  await page.getByRole('link', { name: 'Shiko rezervimin' }).click();
  await page.getByRole('button', { name: 'Anulo rezervimin' }).click();
  await page.getByRole('button', { name: 'Po, anuloje' }).click();
  await expect(page.getByText('Rezervimi u anulua. Rimbursimi: 72 €.')).toBeVisible();
  await expect(page.getByText('Anuluar', { exact: true })).toBeVisible();

  const after = await (await request.get(`/api/events/${event.id}`)).json();
  expect(after.seats.every((item: { state: string }) => item.state === 'Available')).toBe(true);
  await page.goto(`/events/${event.id}/seats`);
  await expect(seat(page, 3)).toHaveAttribute('data-state', 'Available');
});

test('a failed payment keeps the booking pending, then it can be cancelled without a refund', async ({ page, request }) => {
  const event = await createEvent(request);
  const id = await reserve(page, event, [1], { email: uniqueEmail('fail.test') });
  for (const method of ['PayPal i simuluar', 'Në arkë, e simuluar']) {
    await page.getByText(method).click();
    await page.getByRole('button', { name: 'Konfirmo pagesën' }).click();
    await expect(page.getByRole('alert')).toContainText('Rezervimi yt mbetet në pritje');
  }
  const booking = await (await request.get(`/api/bookings/${id}`)).json();
  expect(booking).toMatchObject({ status: 'Pending', tickets: [], transactionId: null });

  await page.goto('/bookings');
  await expect(page.getByText('Në pritje', { exact: true })).toBeVisible();
  await page.getByRole('button', { name: 'Anulo rezervimin' }).click();
  await expect(page.getByRole('dialog')).toContainText('nuk është paguar');
  await page.getByRole('button', { name: 'Po, anuloje' }).click();
  await expect(page.getByText('Rezervimi u anulua, pa rimbursim.')).toBeVisible();
});

test('a booking cannot be paid twice', async ({ page, request }) => {
  const event = await createEvent(request);
  const id = await reserve(page, event, [5]);
  // The same booking is paid somewhere else while this page is open.
  expect((await request.post(`/api/bookings/${id}/pay`, { data: { method: 'Cash' } })).status()).toBe(200);
  await page.getByRole('button', { name: 'Konfirmo pagesën' }).click();
  await expect(page.getByText('Ky rezervim nuk është më në pritje.')).toBeVisible();
  await expect(page.getByText('Ky rezervim është paguar')).toBeVisible();
  const booking = await (await request.get(`/api/bookings/${id}`)).json();
  expect(booking).toMatchObject({ paymentMethod: 'Cash' });
  expect(booking.tickets).toHaveLength(1);
});

test('a seat taken by someone else is reported and the plan is refreshed', async ({ page, request }) => {
  const event = await createEvent(request);
  await page.goto(`/events/${event.id}/seats`);
  await seat(page, 7).click();
  await seat(page, 8).click();
  await continueButton(page).click();
  await register(page);
  await expect(page.getByRole('button', { name: 'Konfirmo rezervimin' })).toBeVisible();

  const other = await (await request.post('/api/customers', { data: { fullName: 'Tjeter Klient', email: uniqueEmail(), isStudent: false } })).json();
  const seatId = event.seats.find((item) => item.number === 8)!.id;
  expect((await request.post('/api/bookings', { data: { customerId: other.id, eventId: event.id, seatIds: [seatId] } })).status()).toBe(201);

  await page.getByRole('button', { name: 'Konfirmo rezervimin' }).click();
  await expect(page.getByText(/Vendi 8 sapo u zu nga dikush tjetër/)).toBeVisible();
  await expect(page.getByRole('heading', { name: 'Zgjidh vendet' })).toBeVisible();
  await expect(seat(page, 8)).toHaveAttribute('data-state', 'Reserved');
  await expect(seat(page, 7)).toHaveAttribute('data-state', 'Selected');
});

test('a registered email is rejected next to the field', async ({ page, request }) => {
  const email = uniqueEmail();
  await request.post('/api/customers', { data: { fullName: 'Klient Ekzistues', email, isStudent: false } });
  await page.goto('/register');
  await register(page, { email });
  await expect(page.getByLabel('Email')).toHaveAccessibleDescription('Ky email është i regjistruar. Përdor një tjetër.');
});

test('a match shows its own limit and refund rule', async ({ page, request }) => {
  const event = await createEvent(request, { type: 'Match' });
  await page.goto(`/events/${event.id}`);
  await expect(page.getByText('Maksimumi 4 vende për një rezervim')).toBeVisible();
  await expect(page.getByRole('row', { name: 'Në çdo kohë 0%' })).toBeVisible();
  await page.getByRole('link', { name: 'Rezervo tani' }).click();
  for (const number of [30, 31, 32, 33, 34]) await seat(page, number).click();
  await expect(page.getByText(/Arrite kufirin prej 4 vendesh/)).toBeVisible();
  await expect(page.locator('[data-state=Selected]')).toHaveCount(4);
});
