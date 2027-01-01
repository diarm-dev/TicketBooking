import { useI18n } from '../../i18n/context';
import type { Booking, Customer, EventItem, Seat, Ticket } from '../../types/api';
import { eventImage } from '../../utils/eventImages';
import { formatDate, formatTime, shortId } from '../../utils/format';
import { QrCode } from '../common/QrCode';
import { TypeBadge } from '../common/ui';

export interface TicketDetails {
  ticket: Ticket;
  booking: Booking;
  event: EventItem;
  seat: Seat;
  customer: Customer;
}

function Detail({ label, value }: { label: string; value: string }) {
  return (
    <div className="min-w-0">
      <dt className="text-xs text-[#5b6478]">{label}</dt>
      <dd className="font-bold break-words">{value}</dd>
    </div>
  );
}

/** The ticket is light on purpose: a QR code scans best on white and it prints as shown. */
export function TicketCard({ ticket, booking, event, seat, customer }: TicketDetails) {
  const { t, language } = useI18n();
  const cancelled = booking.status === 'Cancelled';
  return (
    <article className={`print-ticket relative grid overflow-hidden rounded-[20px] bg-white text-[#0f1524] sm:grid-cols-[1fr_230px] ${cancelled ? 'opacity-60' : ''}`}>
      <div>
        <div className="relative flex h-40 items-end">
          <img src={eventImage(event)} alt="" className="absolute inset-0 size-full object-cover" />
          <div className="absolute inset-0 bg-linear-to-t from-black/85 via-black/35 to-transparent" />
          <div className="relative p-5 text-white">
            <TypeBadge type={event.type} />
            <h2 className="mt-2 text-2xl leading-tight font-extrabold">{event.name}</h2>
          </div>
        </div>
        <dl className="grid grid-cols-2 gap-x-4 gap-y-4 p-5 sm:grid-cols-3">
          <Detail label={t('event.date')} value={formatDate(event.date, language)} />
          <Detail label={t('event.time')} value={formatTime(event.date)} />
          <Detail label={t('event.venue')} value={event.venue} />
          <Detail label={t('ticket.seat')} value={`${seat.number}, ${seat.category}`} />
          <Detail label={t('ticket.holder')} value={customer.fullName} />
          <Detail label={t('ticket.booking')} value={shortId(booking.id)} />
        </dl>
      </div>
      <div className="relative flex flex-col items-center justify-center gap-3 border-t-2 border-dashed border-[#c4cad6] p-5 text-center sm:border-t-0 sm:border-l-2">
        <span aria-hidden className="ticket-notch absolute -top-3.5 -left-3.5 size-7 rounded-full bg-night" />
        <span aria-hidden className="ticket-notch absolute -top-3.5 -right-3.5 size-7 rounded-full bg-night sm:top-auto sm:right-auto sm:-bottom-3.5 sm:-left-3.5" />
        <QrCode value={ticket.code} label={t('ticket.qr', { code: ticket.code })} className="size-40" />
        <div>
          <p className="text-xs text-[#5b6478]">{t('ticket.code')}</p>
          <p className="text-lg font-extrabold tabular-nums">{ticket.code}</p>
        </div>
        <p className={`rounded-full px-3 py-1 text-xs font-bold ${cancelled ? 'bg-[#fee2e2] text-[#991b1b]' : 'bg-[#dcfce7] text-[#166534]'}`}>
          {cancelled ? t('ticket.void') : t('ticket.paid', { method: t(`pay.${booking.paymentMethod ?? 'Card'}`) })}
        </p>
      </div>
    </article>
  );
}
