import { act, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it } from 'vitest';
import { session } from '../services/session';
import type { Booking } from '../types/api';
import { customer, makeBooking, makeEvent, renderApp, stubBackend } from './testBackend';

const concert = makeEvent('e1', { name: 'Summer Festival' });
const match = makeEvent('e2', { name: 'Football Night', type: 'Match' });
const seat = (number: number) => screen.getByRole('button', { name: new RegExp(`vendi ${number},`) });

function customerWithDraft(seatIds: string[]) {
  session.addCustomer(customer.id);
  session.setDraft({ eventId: 'e1', seatIds });
}

describe('events', () => {
  it('shows a loading state, then the events with price and availability', async () => {
    stubBackend({ 'GET /events': () => ({ body: [concert, match] }) });
    renderApp('/events');
    expect(screen.getByRole('status', { name: 'Duke ngarkuar…' })).toBeInTheDocument();
    const card = (await screen.findByRole('heading', { name: 'Summer Festival' })).closest('article')!;
    expect(card).toHaveTextContent('30 €');
    expect(card).toHaveTextContent('Vetëm 10 vende');
  });

  it('filters by category and by search', async () => {
    stubBackend({ 'GET /events': () => ({ body: [concert, match] }) });
    renderApp('/events');
    await screen.findByText('2 evente');
    await userEvent.click(screen.getByRole('button', { name: 'Ndeshje' }));
    expect(screen.queryByRole('heading', { name: 'Summer Festival' })).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Football Night' })).toBeInTheDocument();
    await userEvent.type(screen.getByRole('searchbox', { name: 'Kërko sipas emrit ose lokacionit' }), 'summer');
    expect(screen.getByText('Asnjë event nuk përputhet')).toBeInTheDocument();
    await userEvent.click(screen.getByRole('button', { name: 'Hiq filtrat' }));
    expect(screen.getAllByRole('article')).toHaveLength(2);
  });

  it('explains a backend failure and recovers on retry', async () => {
    let working = false;
    stubBackend({ 'GET /events': () => (working ? { body: [concert] } : { status: 400, body: { error: 'x' } }) });
    renderApp('/events');
    expect(await screen.findByRole('alert')).toHaveTextContent('Diçka nuk shkoi');
    working = true;
    await userEvent.click(screen.getByRole('button', { name: 'Provo përsëri' }));
    expect(await screen.findByRole('heading', { name: 'Summer Festival' })).toBeInTheDocument();
  });

  it('switches to English', async () => {
    stubBackend({ 'GET /events': () => ({ body: [concert] }) });
    renderApp('/');
    await userEvent.click(screen.getByRole('button', { name: 'Ndrysho gjuhën në anglisht' }));
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Live the moments you never forget.');
    expect(document.documentElement.lang).toBe('en');
  });
});

describe('seat selection', () => {
  it('selects, prices and deselects seats', async () => {
    stubBackend({ 'GET /events/e1': () => ({ body: concert }) });
    renderApp('/events/e1/seats');
    await screen.findByText('Për këtë koncert mund të rezervosh maksimumi 6 vende.');
    await userEvent.click(seat(1));
    await userEvent.click(seat(9));
    expect(seat(9)).toHaveAttribute('aria-pressed', 'true');
    expect(screen.getAllByText('90 €').length).toBeGreaterThan(0);
    await userEvent.click(seat(1));
    expect(seat(1)).toHaveAttribute('aria-pressed', 'false');
    expect(session.get().draft?.seatIds).toEqual(['e1-s9']);
  });

  it('ignores sold and reserved seats', async () => {
    const event = makeEvent('e1', {}, [{ state: 'Sold' }, { state: 'Reserved' }, {}]);
    stubBackend({ 'GET /events/e1': () => ({ body: event }) });
    renderApp('/events/e1/seats');
    await screen.findByRole('button', { name: /vendi 1,.*I shitur/ });
    await userEvent.click(seat(1));
    await userEvent.click(seat(2));
    expect(screen.getAllByText('0 nga 6').length).toBeGreaterThan(0);
  });

  it('stops at the limit of the event type', async () => {
    stubBackend({ 'GET /events/e2': () => ({ body: match }) });
    renderApp('/events/e2/seats');
    await screen.findByText('Për këtë ndeshje mund të rezervosh maksimumi 4 vende.');
    for (const number of [1, 2, 3, 4, 5]) await userEvent.click(seat(number));
    expect(session.get().draft?.seatIds).toHaveLength(4);
    expect(await screen.findByText(/Arrite kufirin prej 4 vendesh/)).toBeInTheDocument();
  });

  it('can be used with the keyboard', async () => {
    stubBackend({ 'GET /events/e1': () => ({ body: concert }) });
    renderApp('/events/e1/seats');
    await screen.findByText('Zgjedhja jote');
    seat(1).focus();
    await userEvent.keyboard('{ArrowRight}{Enter}');
    expect(session.get().draft?.seatIds).toEqual(['e1-s2']);
  });
});

describe('registration', () => {
  it('validates before calling the API', async () => {
    const backend = stubBackend({});
    renderApp('/register');
    await userEvent.type(screen.getByLabelText('Email'), 'jo-email');
    await userEvent.click(screen.getAllByRole('button', { name: 'Regjistrohu' }).at(-1)!);
    expect(await screen.findByText('Shkruaj emrin dhe mbiemrin.')).toBeInTheDocument();
    expect(screen.getByLabelText('Email')).toHaveAccessibleDescription(/email të vlefshëm/);
    expect(backend.calls).toHaveLength(0);
  });

  it('registers and keeps only the customer id', async () => {
    const backend = stubBackend({ 'POST /customers': () => ({ status: 201, body: customer }), 'GET /events': () => ({ body: [] }) });
    renderApp('/register');
    await userEvent.type(screen.getByLabelText('Emri dhe mbiemri'), 'Arta Krasniqi');
    await userEvent.type(screen.getByLabelText('Email'), 'arta@example.com');
    await userEvent.click(screen.getByRole('checkbox', { name: /Jam student/ }));
    await userEvent.click(screen.getByRole('button', { name: 'Regjistrohu' }));
    await waitFor(() => expect(session.get().activeCustomerId).toBe('c1'));
    expect(backend.calls[0].body).toEqual({ fullName: 'Arta Krasniqi', email: 'arta@example.com', isStudent: true });
    expect(JSON.stringify(localStorage)).not.toContain('arta@example.com');
  });

  it('shows a duplicate email next to the field', async () => {
    stubBackend({ 'POST /customers': () => ({ status: 409, body: { error: 'email already exists' } }) });
    renderApp('/register');
    await userEvent.type(screen.getByLabelText('Emri dhe mbiemri'), 'Arta Krasniqi');
    await userEvent.type(screen.getByLabelText('Email'), 'arta@example.com');
    await userEvent.click(screen.getByRole('button', { name: 'Regjistrohu' }));
    await waitFor(() => expect(screen.getByLabelText('Email')).toHaveAccessibleDescription('Ky email është i regjistruar. Përdor një tjetër.'));
  });
});

describe('checkout', () => {
  const booking = makeBooking(concert, ['e1-s1', 'e1-s2']);

  it('sends one reservation even for a double click and shows the backend discount', async () => {
    customerWithDraft(['e1-s1', 'e1-s2']);
    const backend = stubBackend({
      'GET /events/e1': () => ({ body: concert }),
      'GET /events': () => ({ body: [concert] }),
      'GET /customers/c1': () => ({ body: customer }),
      'POST /bookings': async () => {
        await new Promise((resolve) => setTimeout(resolve, 50));
        return { status: 201, body: booking };
      },
      [`GET /bookings/${booking.id}`]: () => ({ body: booking }),
    });
    renderApp('/checkout/e1');
    const confirm = await screen.findByRole('button', { name: 'Konfirmo rezervimin' });
    expect(screen.getByText('Llogaritet pas rezervimit')).toBeInTheDocument();
    // Both clicks arrive before React can disable the button.
    act(() => {
      confirm.click();
      confirm.click();
    });
    expect(await screen.findByRole('heading', { name: 'Zgjidh pagesën' })).toBeInTheDocument();
    expect(backend.count('POST /bookings')).toBe(1);
    expect(backend.calls.find((call) => call.key === 'POST /bookings')?.body).toEqual({ customerId: 'c1', eventId: 'e1', seatIds: ['e1-s1', 'e1-s2'] });
    const summary = await screen.findByRole('region', { name: 'Përmbledhja' });
    expect(summary).toHaveTextContent('Zbritje për studentë−12 €');
    expect(summary).toHaveTextContent('Totali48 €');
  });

  it('returns to the refreshed plan when a seat was taken', async () => {
    customerWithDraft(['e1-s1', 'e1-s2']);
    let taken = false;
    stubBackend({
      'GET /events/e1': () => ({ body: taken ? { ...concert, seats: concert.seats.map((s) => (s.number === 2 ? { ...s, state: 'Sold' } : s)) } : concert }),
      'GET /events': () => ({ body: [concert] }),
      'GET /customers/c1': () => ({ body: customer }),
      'POST /bookings': () => {
        taken = true;
        return { status: 409, body: { error: 'seat 2 is not available' } };
      },
    });
    renderApp('/checkout/e1');
    await userEvent.click(await screen.findByRole('button', { name: 'Konfirmo rezervimin' }));
    expect(await screen.findByText(/Vendi 2 sapo u zu nga dikush tjetër/)).toBeInTheDocument();
    expect(await screen.findByRole('heading', { name: 'Zgjidh vendet' })).toBeInTheDocument();
    expect(seat(2)).toHaveAttribute('data-state', 'Sold');
    expect(session.get().draft?.seatIds).toEqual(['e1-s1']);
  });
});

describe('payment and tickets', () => {
  const pending = makeBooking(concert, ['e1-s1', 'e1-s2']);
  const paid: Booking = {
    ...pending,
    status: 'Paid',
    paymentMethod: 'PayPal',
    transactionId: 'pp-1',
    tickets: ['e1-s1', 'e1-s2'].map((seatId, i) => ({ id: `t${i}`, bookingId: pending.id, seatId, code: `TCK-0000000${i}` })),
  };
  const reads = (current: () => Booking) => ({
    'GET /events/e1': () => ({ body: concert }),
    'GET /events': () => ({ body: [concert] }),
    'GET /customers/c1': () => ({ body: customer }),
    [`GET /bookings/${pending.id}`]: () => ({ body: current() }),
  });

  it('pays with the chosen method and shows one ticket per seat', async () => {
    const backend = stubBackend({ ...reads(() => pending), [`POST /bookings/${pending.id}/pay`]: () => ({ body: paid }) });
    renderApp(`/bookings/${pending.id}/pay`);
    expect(await screen.findByText('Pagesë e simuluar për qëllime demonstrimi.')).toBeInTheDocument();
    expect(document.querySelectorAll('input:not([type=radio]):not([type=search])')).toHaveLength(0);
    await userEvent.click(screen.getByRole('radio', { name: /PayPal/ }));
    await userEvent.click(screen.getByRole('button', { name: 'Konfirmo pagesën' }));
    expect(await screen.findByText('Pagesa u krye. Biletat janë gati.')).toBeInTheDocument();
    expect(backend.calls.find((call) => call.key.endsWith('/pay'))?.body).toEqual({ method: 'PayPal' });
    expect(screen.getAllByRole('article')).toHaveLength(2);
    const ticket = screen.getAllByRole('article')[0];
    expect(within(ticket).getByRole('img', { name: 'Kod QR me TCK-00000000' })).toBeInTheDocument();
    expect(ticket).toHaveTextContent('Arta Krasniqi');
    expect(ticket).toHaveTextContent('Paguar me PayPal');
  });

  it('keeps the booking pending when the payment fails', async () => {
    const backend = stubBackend({ ...reads(() => pending), [`POST /bookings/${pending.id}/pay`]: () => ({ status: 422, body: { error: 'payment failed' } }) });
    renderApp(`/bookings/${pending.id}/pay`);
    await userEvent.click(await screen.findByRole('button', { name: 'Konfirmo pagesën' }));
    expect(await screen.findByRole('alert')).toHaveTextContent('Pagesa dështoi. Rezervimi yt mbetet në pritje');
    expect(screen.getByRole('button', { name: 'Konfirmo pagesën' })).toBeEnabled();
    expect(backend.count(`POST /bookings/${pending.id}/pay`)).toBe(1);
  });

  it('does not offer a second payment for a paid booking', async () => {
    stubBackend(reads(() => paid));
    renderApp(`/bookings/${pending.id}/pay`);
    expect(await screen.findByText('Ky rezervim është paguar')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Konfirmo pagesën' })).not.toBeInTheDocument();
  });

  it('cancels only after confirmation and shows the refund from the backend', async () => {
    session.addCustomer(customer.id);
    session.addBooking(pending.id, customer.id);
    const key = `POST /bookings/${pending.id}/cancel`;
    const backend = stubBackend({
      ...reads(() => paid),
      [key]: () => ({ body: { ...paid, status: 'Cancelled', refundAmount: 24, cancelledAt: '2027-01-02T10:00:00' } }),
    });
    renderApp('/bookings');
    await userEvent.click(await screen.findByRole('button', { name: 'Anulo rezervimin' }));
    await userEvent.click(within(screen.getByRole('dialog', { name: 'Të anulohet rezervimi?' })).getByRole('button', { name: 'Mbaje rezervimin' }));
    expect(backend.count(key)).toBe(0);
    await userEvent.click(screen.getByRole('button', { name: 'Anulo rezervimin' }));
    expect(screen.getByRole('dialog')).toHaveTextContent('Më shumë se 7 ditë');
    await userEvent.click(screen.getByRole('button', { name: 'Po, anuloje' }));
    expect(await screen.findByText('Rezervimi u anulua. Rimbursimi: 24 €.')).toBeInTheDocument();
    expect(screen.getByText('Anuluar')).toBeInTheDocument();
    expect(backend.count(key)).toBe(1);
  });
});

describe('management', () => {
  it('creates an event with the form values and opens it', async () => {
    const created = makeEvent('e9', { name: 'Jazz' });
    const backend = stubBackend({
      'GET /events': () => ({ body: [concert] }),
      'POST /events': () => ({ status: 201, body: created }),
      'GET /events/e9': () => ({ body: created }),
    });
    renderApp('/management');
    await userEvent.type(screen.getByLabelText('Emri i eventit'), 'Jazz');
    await userEvent.type(screen.getByLabelText('Lokacioni'), 'Prizren');
    await userEvent.click(screen.getByRole('button', { name: 'Krijo eventin' }));
    expect(await screen.findByText('Zgjidh një datë në të ardhmen.')).toBeInTheDocument();
    await userEvent.type(screen.getByLabelText('Data dhe ora'), '2099-05-01T20:00');
    await userEvent.click(screen.getByRole('button', { name: 'Krijo eventin' }));
    expect(await screen.findByRole('heading', { level: 1, name: 'Jazz' })).toBeInTheDocument();
    expect(backend.calls.find((call) => call.key === 'POST /events')?.body).toEqual({
      name: 'Jazz',
      type: 'Concert',
      venue: 'Prizren',
      date: new Date('2099-05-01T20:00').toISOString(),
      seats: [
        { category: 'Standard', count: 80, price: 20 },
        { category: 'VIP', count: 20, price: 40 },
      ],
    });
  });
});
