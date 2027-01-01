import { CalendarDays, MapPin } from 'lucide-react';
import { Link } from 'react-router';
import { useI18n } from '../../i18n/context';
import type { EventItem } from '../../types/api';
import { eventImage } from '../../utils/eventImages';
import { availableSeats, startingPrice } from '../../utils/events';
import { formatDate, formatMoney, formatTime } from '../../utils/format';
import { Skeleton, TypeBadge } from '../common/ui';

const FEW_SEATS = 15;

export function Availability({ event }: { event: EventItem }) {
  const { t } = useI18n();
  const count = availableSeats(event).length;
  if (count === 0) return <span className="font-semibold text-[#fca5a5]">{t('card.soldOut')}</span>;
  if (count <= FEW_SEATS) return <span className="font-semibold text-[#fbbf24]">{t('card.few', { count })}</span>;
  return <span className="text-[#4ade80]">{t('card.free', { count })}</span>;
}

export function EventCard({ event }: { event: EventItem }) {
  const { t, language } = useI18n();
  const soldOut = availableSeats(event).length === 0;
  return (
    <article className="group panel relative flex flex-col overflow-hidden transition-[transform,border-color] duration-300 hover:-translate-y-1 hover:border-muted/50">
      <div className="relative aspect-[3/2] overflow-hidden">
        <img src={eventImage(event)} alt="" loading="lazy" width={960} height={640} className="size-full object-cover transition-transform duration-500 group-hover:scale-105" />
        <div className="absolute top-3 left-3">
          <TypeBadge type={event.type} />
        </div>
      </div>
      <div className="flex flex-1 flex-col p-5">
        <h3 className="text-lg leading-snug font-bold">
          {/* The ::after makes the whole card clickable without nesting links. */}
          <Link to={`/events/${event.id}`} className="after:absolute after:inset-0 after:rounded-card">
            {event.name}
          </Link>
        </h3>
        <ul className="mt-3 mb-5 space-y-1.5 text-sm text-muted">
          <li className="flex gap-2">
            <CalendarDays className="mt-0.5 size-4 shrink-0" aria-hidden />
            {formatDate(event.date, language)}, {formatTime(event.date)}
          </li>
          <li className="flex gap-2">
            <MapPin className="mt-0.5 size-4 shrink-0" aria-hidden />
            {event.venue}
          </li>
        </ul>
        <div className="mt-auto flex items-end justify-between gap-3">
          <div className="text-sm">
            <p>
              <span className="text-muted">{t('card.from')}</span>{' '}
              <span className="text-xl font-extrabold">{formatMoney(startingPrice(event), language)}</span>
            </p>
            <Availability event={event} />
          </div>
          <Link
            to={soldOut ? `/events/${event.id}` : `/events/${event.id}/seats`}
            aria-label={`${soldOut ? t('card.details') : t('card.book')}: ${event.name}`}
            className="relative z-10 inline-flex min-h-11 items-center rounded-xl bg-accent px-4 text-sm font-semibold text-white transition-colors hover:bg-accent-hover"
          >
            {soldOut ? t('card.details') : t('card.book')}
          </Link>
        </div>
      </div>
    </article>
  );
}

const grid = 'grid gap-5 sm:grid-cols-2 lg:grid-cols-3';

export function EventGrid({ events }: { events: EventItem[] }) {
  return (
    <ul className={grid}>
      {events.map((event) => (
        <li key={event.id} className="grid">
          <EventCard event={event} />
        </li>
      ))}
    </ul>
  );
}

export function EventGridSkeleton({ count = 6 }: { count?: number }) {
  return (
    <div className={grid}>
      {Array.from({ length: count }, (_, i) => (
        <Skeleton key={i} className="h-96" />
      ))}
    </div>
  );
}
