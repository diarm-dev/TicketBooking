// Fills a running backend with demo events and a few demo bookings, only through the public REST API.
// Running it again adds nothing: an event is skipped when the same name already has a future date.
// Usage: node scripts/seed-demo.mjs [backend address]

const base = (process.argv[2] ?? process.env.API_PROXY_TARGET ?? 'http://localhost:5265').replace(/\/$/, '');

/** taken: how many demo bookings make part of the seats reserved or sold. */
const events = [
  { name: 'Prishtina Summer Festival', type: 'Concert', venue: 'Prishtina', days: 15, hour: 20, standard: [120, 30], vip: [36, 60], taken: 7 },
  { name: 'Kosovo Technology Conference', type: 'Conference', venue: 'Prishtina', days: 10, hour: 9, standard: [90, 50], vip: [20, 100], taken: 4 },
  { name: 'Kosovo Football Night', type: 'Match', venue: 'Fadil Vokrri Stadium', days: 5, hour: 19, standard: [170, 20], vip: [44, 40], taken: 12 },
  { name: 'Electronic Music Experience', type: 'Concert', venue: 'Prizren', days: 5, hour: 22, standard: [110, 25], vip: [30, 55], taken: 6 },
  { name: 'Future of Artificial Intelligence', type: 'Conference', venue: 'Prishtina', days: 45, hour: 10, standard: [80, 60], vip: [20, 120], taken: 3 },
  { name: 'Basketball Championship', type: 'Match', venue: 'Sports Arena', days: 12, hour: 18, standard: [130, 15], vip: [40, 35], taken: 9 },
  { name: 'Acoustic Night', type: 'Concert', venue: 'Prishtina', days: 1, hour: 20, standard: [40, 12], vip: [10, 25], taken: 7 },
  { name: 'Business Innovation Summit', type: 'Conference', venue: 'Prishtina', days: 20, hour: 9, standard: [80, 45], vip: [20, 90], taken: 4 },
  { name: 'International Music Festival', type: 'Concert', venue: 'Prishtina', days: 60, hour: 19, standard: [140, 40], vip: [40, 80], taken: 5 },
];
const GROUP_SIZES = [2, 4, 3, 2, 4, 1, 3];

async function call(path, body) {
  const response = await fetch(`${base}/api${path}`, {
    method: body === undefined ? 'GET' : 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: body === undefined ? undefined : JSON.stringify(body),
  });
  if (!response.ok) throw new Error(`${path}: ${response.status} ${await response.text()}`);
  return response.json();
}

function dateIn(days, hour) {
  const date = new Date();
  date.setDate(date.getDate() + days);
  date.setHours(hour, 0, 0, 0);
  return date.toISOString();
}

const asUtc = (value) => new Date(/Z$/.test(value) ? value : `${value}Z`);

const existing = await call('/events');
const known = new Set(existing.filter((event) => asUtc(event.date) > new Date()).map((event) => event.name));
const missing = events.filter((event) => !known.has(event.name));

if (missing.length > 0) {
  const visitor = await call('/customers', {
    fullName: 'Vizitor Demo',
    email: `vizitor.${Date.now()}@example.com`,
    isStudent: false,
  });

  for (const { name, type, venue, days, hour, standard, vip, taken } of missing) {
    const event = await call('/events', {
      name,
      type,
      venue,
      date: dateIn(days, hour),
      seats: [
        { category: 'Standard', count: standard[0], price: standard[1] },
        { category: 'VIP', count: vip[0], price: vip[1] },
      ],
    });

    // Spread the demo bookings over the plan. Every third one stays unpaid, so the plan shows reserved seats too.
    const seats = [...event.seats].sort((a, b) => a.number - b.number);
    const gap = Math.floor(seats.length / taken);
    for (let i = 0; i < taken; i++) {
      const start = i * gap + ((i * 5) % Math.max(1, gap - 4));
      const group = seats.slice(start, start + GROUP_SIZES[i % GROUP_SIZES.length]);
      const booking = await call('/bookings', { customerId: visitor.id, eventId: event.id, seatIds: group.map((seat) => seat.id) });
      if (i % 3 !== 2) await call(`/bookings/${booking.id}/pay`, { method: ['Card', 'PayPal', 'Cash'][i % 3] });
    }
    console.log(`+ ${name} (${event.seats.length} seats, ${taken} demo bookings)`);
  }
}
console.log(`${missing.length} events added, ${events.length - missing.length} already there.`);
