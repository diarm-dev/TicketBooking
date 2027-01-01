import { ArrowLeft, CalendarDays, Clock, Info, MapPin, Users } from 'lucide-react';
import { Link, useParams } from 'react-router';
import { Availability } from '../components/events/EventCard';
import { RefundRules } from '../components/events/RefundRules';
import { Button, ButtonLink, ErrorState, LoadingRegion, Skeleton, TypeBadge } from '../components/common/ui';
import { useEvent } from '../hooks/useApi';
import { useI18n } from '../i18n/context';
import type { SeatCategory } from '../types/api';
import { eventImage } from '../utils/eventImages';
import { availableSeats, categorySummary, isPast, MAX_SEATS, startingPrice } from '../utils/events';
import { formatDate, formatMoney, formatTime } from '../utils/format';

const categories: SeatCategory[] = ['Standard', 'VIP'];

export function EventDetailsPage() {
  const { id } = useParams();
  const { t, language } = useI18n();
  const { data: event, error, refetch } = useEvent(id, { live: true });

  if (error && !event)
    return (
      <div className="shell pt-10">
        <ErrorState error={error} onRetry={() => void refetch()} />
      </div>
    );
  if (!event)
    return (
      <div className="shell pt-10">
        <LoadingRegion>
          <Skeleton className="h-96" />
          <Skeleton className="mt-6 h-56" />
        </LoadingRegion>
      </div>
    );

  const blocked = isPast(event) ? t('event.past') : availableSeats(event).length === 0 ? t('event.soldOut') : null;
  const facts = [
    { icon: CalendarDays, label: t('event.date'), value: formatDate(event.date, language, true) },
    { icon: Clock, label: t('event.time'), value: formatTime(event.date) },
    { icon: MapPin, label: t('event.venue'), value: event.venue },
  ];

  return (
    <>
      <section className="relative isolate -mt-18 overflow-hidden pt-18">
        <img src={eventImage(event)} alt="" className="absolute inset-0 -z-20 size-full object-cover object-[50%_40%]" />
        <div className="absolute inset-0 -z-10 bg-linear-to-t from-night via-night/60 to-night/45" />
        <div className="shell flex min-h-[380px] flex-col justify-between gap-16 pt-6 pb-8 sm:min-h-[460px]">
          <Link to="/events" className="inline-flex min-h-11 items-center gap-2 self-start font-semibold hover:text-lilac">
            <ArrowLeft className="size-5" aria-hidden /> {t('event.back')}
          </Link>
          <div>
            <TypeBadge type={event.type} />
            <h1 className="mt-4 max-w-4xl text-4xl leading-[1.08] font-extrabold tracking-[-0.025em] sm:text-6xl">{event.name}</h1>
          </div>
        </div>
      </section>

      <div className="shell mt-6 grid gap-10 lg:grid-cols-[1fr_360px]">
        <div className="space-y-12">
          <dl className="grid gap-5 sm:grid-cols-3">
            {facts.map(({ icon: Icon, label, value }) => (
              <div key={label} className="flex gap-3">
                <Icon className="mt-1 size-5 shrink-0 text-lilac" aria-hidden />
                <div>
                  <dt className="text-sm text-muted">{label}</dt>
                  <dd className="font-semibold first-letter:uppercase">{value}</dd>
                </div>
              </div>
            ))}
          </dl>

          <section>
            <h2 className="mb-4 text-2xl font-extrabold tracking-tight">{t('event.seats')}</h2>
            <div className="grid gap-4 sm:grid-cols-2">
              {categories.map((category) => {
                const { total, available, prices } = categorySummary(event, category);
                if (total === 0) return null;
                return (
                  <div key={category} className="panel p-5">
                    <p className="flex items-center gap-2.5 font-bold">
                      <span className={`size-4 rounded-md ${category === 'VIP' ? 'bg-seat-vip' : 'bg-seat-standard'}`} aria-hidden />
                      {t(`category.${category}`)}
                    </p>
                    <p className="mt-3 text-3xl font-extrabold">{prices.map((price) => formatMoney(price, language)).join(' / ')}</p>
                    <div className="mt-4 h-1.5 overflow-hidden rounded-full bg-line" aria-hidden>
                      <div className={`h-full rounded-full ${category === 'VIP' ? 'bg-seat-vip' : 'bg-seat-standard'}`} style={{ width: `${(available / total) * 100}%` }} />
                    </div>
                    <p className="mt-2 text-sm text-muted">{t('event.available', { available, total })}</p>
                  </div>
                );
              })}
            </div>
          </section>

          <section>
            <h2 className="text-2xl font-extrabold tracking-tight">{t('event.policy')}</h2>
            <p className="mt-2 mb-5 max-w-prose text-muted">{t('event.policyText')}</p>
            <div className="max-w-lg">
              <RefundRules type={event.type} />
            </div>
          </section>

          <p className="flex gap-2 text-sm text-muted">
            <Info className="mt-0.5 size-4 shrink-0" aria-hidden /> {t('event.noDescription')}
          </p>
        </div>

        <aside className="order-first lg:order-none">
          <div className="panel p-6 lg:sticky lg:top-26">
            <p className="text-muted">{t('card.from')}</p>
            <p className="text-4xl font-extrabold">{formatMoney(startingPrice(event), language)}</p>
            <p className="mt-1">
              <Availability event={event} />
            </p>
            <p className="my-5 flex gap-2 text-sm text-muted">
              <Users className="mt-0.5 size-4 shrink-0" aria-hidden /> {t('event.limit', { max: MAX_SEATS[event.type] })}
            </p>
            {blocked ? (
              <Button disabled className="w-full">
                {blocked}
              </Button>
            ) : (
              <ButtonLink to={`/events/${event.id}/seats`} className="w-full">
                {t('event.reserve')}
              </ButtonLink>
            )}
          </div>
        </aside>
      </div>
    </>
  );
}
