import { useI18n } from '../../i18n/context';
import type { Booking, EventItem, Seat } from '../../types/api';
import { eventImage } from '../../utils/eventImages';
import { sumPrices } from '../../utils/events';
import { formatDate, formatMoney, formatTime } from '../../utils/format';

/** Before the reservation only the subtotal is known. Discount and total always come from the backend booking. */
export function OrderSummary({ event, seats, booking }: { event: EventItem; seats: Seat[]; booking?: Booking }) {
  const { t, language } = useI18n();
  const money = (amount: number) => formatMoney(amount, language);
  const hasDiscount = !!booking && booking.discountAmount > 0;
  const discountKey = `discount.${booking?.discountName}` as 'discount.Student';

  return (
    <section className="panel overflow-hidden" aria-label={t('checkout.summary')}>
      <img src={eventImage(event)} alt="" width={960} height={640} className="h-36 w-full object-cover" />
      <div className="p-5">
        <h2 className="text-lg leading-snug font-bold">{event.name}</h2>
        <p className="mt-1 text-sm text-muted">
          {formatDate(event.date, language)}, {formatTime(event.date)}
          <br />
          {event.venue}
        </p>
        <ul className="mt-4 space-y-2 border-t border-line pt-4">
          {seats.map((seat) => (
            <li key={seat.id} className="flex justify-between gap-3">
              <span>
                {t('checkout.seat', { number: seat.number })} <span className="text-sm text-muted">{seat.category}</span>
              </span>
              <span>{money(booking?.items.find((item) => item.seatId === seat.id)?.price ?? seat.price)}</span>
            </li>
          ))}
        </ul>
        <dl className="mt-4 space-y-2 border-t border-line pt-4">
          <div className="flex justify-between">
            <dt className="text-muted">{t('seats.subtotal')}</dt>
            <dd>{money(booking?.subtotal ?? sumPrices(seats))}</dd>
          </div>
          <div className="flex justify-between gap-3">
            <dt className="text-muted">{booking ? t(discountKey) : t('checkout.discount')}</dt>
            <dd className={hasDiscount ? 'font-semibold text-[#4ade80]' : 'text-right text-muted'}>
              {booking ? (hasDiscount ? `−${money(booking.discountAmount)}` : money(0)) : t('checkout.afterReserve')}
            </dd>
          </div>
          {booking && (
            <div className="flex items-baseline justify-between border-t border-line pt-3">
              <dt className="font-semibold">{t('checkout.total')}</dt>
              <dd className="text-2xl font-extrabold">{money(booking.totalPrice)}</dd>
            </div>
          )}
        </dl>
      </div>
    </section>
  );
}
