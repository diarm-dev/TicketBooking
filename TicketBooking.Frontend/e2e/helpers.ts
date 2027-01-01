import { expect, type APIRequestContext, type Page } from '@playwright/test';

export interface TestEvent {
  id: string;
  name: string;
  seats: { id: string; number: number; category: string; state: string }[];
}

let counter = 0;
export const unique = (text: string) => `${text} ${Date.now()}${process.pid}${counter++}`;
export const uniqueEmail = (domain = 'example.com') => `${unique('klient').replace(' ', '.')}@${domain}`;

/** Creates real data through the public API, so every test has its own event. */
export async function createEvent(request: APIRequestContext, { type = 'Concert', days = 20 } = {}): Promise<TestEvent> {
  const response = await request.post('/api/events', {
    data: {
      name: unique(`E2E ${type}`),
      type,
      venue: 'Prishtina',
      date: new Date(Date.now() + days * 86_400_000).toISOString(),
      seats: [
        { category: 'Standard', count: 40, price: 30 },
        { category: 'VIP', count: 12, price: 60 },
      ],
    },
  });
  expect(response.status()).toBe(201);
  return (await response.json()) as TestEvent;
}

export const seat = (page: Page, number: number) => page.getByRole('button', { name: new RegExp(`vendi ${number},`) });

/** The seat page has one visible continue button per screen size. */
export const continueButton = (page: Page) => page.getByRole('button', { name: 'Vazhdo' }).filter({ visible: true });

export async function register(page: Page, { email = uniqueEmail(), student = false } = {}) {
  await page.getByLabel('Emri dhe mbiemri').fill('Arta Krasniqi');
  await page.getByLabel('Email').fill(email);
  if (student) await page.getByLabel('Jam student').check();
  await page.locator('main').getByRole('button', { name: 'Regjistrohu' }).click();
  return email;
}

/** Selects seats, registers a customer and reserves. Ends on the payment page. */
export async function reserve(page: Page, event: TestEvent, numbers: number[], customer?: Parameters<typeof register>[1]) {
  await page.goto(`/events/${event.id}/seats`);
  for (const number of numbers) await seat(page, number).click();
  await continueButton(page).click();
  await register(page, customer);
  await page.getByRole('button', { name: 'Konfirmo rezervimin' }).click();
  await expect(page.getByRole('heading', { name: 'Zgjidh pagesën' })).toBeVisible();
  return /bookings\/([^/]+)\/pay/.exec(page.url())![1];
}
