import { useState } from 'react';
import { Link } from 'react-router';
import { useEvent } from '../../hooks/useApi';
import { useI18n } from '../../i18n/context';
import type { Booking } from '../../types/api';
import { eventImage } from '../../utils/eventImages';
import { seatsById } from '../../utils/events';
import { formatDate, formatMoney, formatTime, shortId } from '../../utils/format';
import { Button, ButtonLink, Skeleton, StatusBadge } from '../common/ui';
import { CancelBookingDialog } from './CancelBookingDialog';
import { SeatChips } from './SeatChips';

export function BookingCard({ booking }: { booking: Booking }) {
  const { t, language } = useI18n();
  const { data: event } = useEvent(booking.eventId);
  const [cancelling, setCancelling] = useState(false);
  if (!event) return <Skeleton className="h-52" />;

  const money = (amount: number) => formatMoney(amount, language);
  const when = (value: string) => `${formatDate(value, language)}, ${formatTime(value)}`;
  const seats = seatsById(event, booking.items.map((item) => item.seatId));
  const discountKey = `discount.${booking.discountName}` as 'discount.Student';

  const details: [string, string][] = [
    [t('seats.subtotal'), money(booking.subtotal)],
    [t(discountKey), booking.discountAmount > 0 ? `−${money(booking.discountAmount)}` : money(0)],
    ...(booking.paymentMethod ? [[t('pay.method'), t(`pay.${booking.paymentMethod}`)] as [string, string]] : []),
    ...(booking.transactionId ? [[t('bookings.transaction'), booking.transactionId] as [string, string]] : []),
    ...(booking.paidAt ? [[t('bookings.paidAt'), when(booking.paidAt)] as [string, string]] : []),
    ...(booking.cancelledAt ? [[t('bookings.cancelledAt'), when(booking.cancelledAt)] as [string, string]] : []),
  ];

  return (
    <article className="panel overflow-hidden sm:flex" aria-label={`${event.name}, ${t(`status.${booking.status}`)}`}>
      <img src={eventImage(event)} alt="" loading="lazy" className={`h-36 w-full object-cover sm:h-auto sm:w-52 ${booking.status === 'Cancelled' ? 'grayscale' : ''}`} />
      <div className="min-w-0 flex-1 p-5">
        <div className="flex flex-wrap items-start justify-between gap-3">
          <div>
            <h2 className="text-xl leading-snug font-bold">
              <Link to={`/events/${event.id}`} className="hover:text-lilac">
                {event.name}
              </Link>
            </h2>
            <p className="mt-1 text-sm text-muted">
              {when(event.date)}, {event.venue}
            </p>
          </div>
          <StatusBadge status={booking.status} />
        </div>

        <div className="mt-4 flex flex-wrap items-end justify-between gap-4">
          <SeatChips seats={seats} />
          <p className="text-2xl font-extrabold">{money(booking.totalPrice)}</p>
        </div>

        {booking.status === 'Cancelled' && (
          <p className="mt-4 flex justify-between rounded-xl bg-deep px-4 py-3">
            <span className="text-muted">{t('bookings.refund')}</span>
            <span className="font-bold">{money(booking.refundAmount)}</span>
          </p>
        )}

        <details className="mt-4 border-t border-line pt-2">
          <summary className="flex min-h-11 items-center justify-between font-semibold text-muted hover:text-ink">
            <span>
              {t('bookings.details')} <span className="font-normal">{t('bookings.reference', { id: shortId(booking.id) })}</span>
            </span>
            <span className="hidden text-sm font-normal sm:inline">{t('bookings.created', { date: when(booking.createdAt) })}</span>
          </summary>
          <dl className="grid gap-x-8 gap-y-3 pt-2 pb-1 sm:grid-cols-2">
            {details.map(([label, value]) => (
              <div key={label} className="min-w-0">
                <dt className="text-sm text-muted">{label}</dt>
                <dd className="font-semibold break-all">{value}</dd>
              </div>
            ))}
          </dl>
        </details>

        {booking.status !== 'Cancelled' && (
          <div className="mt-4 flex flex-wrap gap-3">
            {booking.status === 'Pending' ? (
              <ButtonLink to={`/bookings/${booking.id}/pay`}>{t('bookings.pay')}</ButtonLink>
            ) : (
              <ButtonLink to={`/bookings/${booking.id}/tickets`}>{t('bookings.tickets')}</ButtonLink>
            )}
            <Button variant="secondary" onClick={() => setCancelling(true)}>
              {t('bookings.cancel')}
            </Button>
          </div>
        )}
      </div>
      <CancelBookingDialog booking={booking} event={event} open={cancelling} onClose={() => setCancelling(false)} />
    </article>
  );
}
