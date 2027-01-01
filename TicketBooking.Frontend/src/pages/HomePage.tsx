import { ArrowRight, CalendarDays, GraduationCap, MapPin, Timer, Users } from 'lucide-react';
import { Link } from 'react-router';
import { EventGrid, EventGridSkeleton } from '../components/events/EventCard';
import { ButtonLink, EmptyState, ErrorState, LoadingRegion, Skeleton, TypeBadge } from '../components/common/ui';
import { useEvents } from '../hooks/useApi';
import { useI18n } from '../i18n/context';
import type { EventItem } from '../types/api';
import { categoryImage, eventImage } from '../utils/eventImages';
import { availableSeats, EVENT_TYPES, filterEvents, startingPrice } from '../utils/events';
import { formatDate, formatMoney, formatTime, monthShort, parseApiDate } from '../utils/format';

const SELECTED = 3;

function FeaturedEvent({ event }: { event: EventItem }) {
  const { t, language } = useI18n();
  return (
    <Link to={`/events/${event.id}`} className="group flex overflow-hidden rounded-card border border-white/15 bg-night/80 backdrop-blur-sm transition-colors hover:border-white/35 lg:flex-col">
      <img src={eventImage(event)} alt="" width={960} height={640} className="w-28 shrink-0 object-cover sm:w-44 lg:aspect-[16/9] lg:w-full" />
      <div className="min-w-0 p-4 sm:p-5">
        <div className="flex flex-wrap items-center gap-x-3 gap-y-1">
          <TypeBadge type={event.type} />
          <span className="text-sm text-muted">{t('hero.featured')}</span>
        </div>
        <p className="mt-2.5 text-lg leading-snug font-bold sm:text-xl">{event.name}</p>
        <p className="mt-2 flex gap-2 text-sm text-muted">
          <CalendarDays className="mt-0.5 size-4 shrink-0" aria-hidden />
          {formatDate(event.date, language)}, {formatTime(event.date)}
        </p>
        <p className="mt-1 flex gap-2 text-sm text-muted">
          <MapPin className="mt-0.5 size-4 shrink-0" aria-hidden />
          {event.venue}
        </p>
        <p className="mt-3 text-sm text-muted">
          {t('card.from')} <span className="text-lg font-extrabold text-ink">{formatMoney(startingPrice(event), language)}</span>
        </p>
      </div>
    </Link>
  );
}

function SectionTitle({ title, text, link }: { title: string; text?: string; link?: boolean }) {
  const { t } = useI18n();
  return (
    <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
      <div>
        <h2 className="text-2xl font-extrabold tracking-tight sm:text-3xl">{title}</h2>
        {text && <p className="mt-1 text-muted">{text}</p>}
      </div>
      {link && (
        <Link to="/events" className="inline-flex min-h-11 items-center gap-2 font-semibold text-lilac hover:text-ink">
          {t('home.all')} <ArrowRight className="size-4" aria-hidden />
        </Link>
      )}
    </div>
  );
}

function UpcomingRow({ event }: { event: EventItem }) {
  const { t, language } = useI18n();
  return (
    <li>
      <Link to={`/events/${event.id}`} className="group flex items-center gap-4 py-4 sm:gap-6">
        <span className="w-14 shrink-0 text-center">
          <span className="block text-3xl leading-none font-extrabold tabular-nums">{parseApiDate(event.date).getDate()}</span>
          <span className="mt-1 block text-sm text-muted">{monthShort(event.date, language)}</span>
        </span>
        <img src={eventImage(event)} alt="" loading="lazy" width={960} height={640} className="hidden h-16 w-24 rounded-xl object-cover sm:block" />
        <span className="min-w-0 flex-1">
          <span className="block font-bold transition-colors group-hover:text-lilac sm:text-lg">{event.name}</span>
          <span className="block text-sm text-muted">
            {event.venue}, {formatTime(event.date)}
          </span>
        </span>
        <span className="text-right text-sm text-muted">
          {availableSeats(event).length > 0 ? t('card.from') : t('card.soldOut')}{' '}
          <span className="block text-lg font-extrabold text-ink sm:inline">{formatMoney(startingPrice(event), language)}</span>
        </span>
        <ArrowRight className="hidden size-5 text-muted transition-transform group-hover:translate-x-1 sm:block" aria-hidden />
      </Link>
    </li>
  );
}

export function HomePage() {
  const { t } = useI18n();
  const { data, error, isPending, refetch } = useEvents();
  const upcoming = filterEvents(data ?? [], { query: '', type: 'All', venue: '', from: '', maxPrice: null, sort: 'date' });
  const featured = upcoming.find((event) => availableSeats(event).length > 0) ?? upcoming[0];
  const rest = upcoming.filter((event) => event !== featured);
  const discounts = [
    { icon: GraduationCap, title: 'home.student', text: 'home.studentText', value: '20%' },
    { icon: Timer, title: 'home.early', text: 'home.earlyText', value: '15%' },
    { icon: Users, title: 'home.group', text: 'home.groupText', value: '10%' },
  ] as const;

  return (
    <>
      <section className="relative isolate -mt-18 overflow-hidden pt-18">
        <img src="/images/hero.webp" alt="" fetchPriority="high" className="absolute inset-0 -z-20 size-full object-cover object-[50%_35%]" />
        <div className="absolute inset-0 -z-10 bg-linear-to-t from-night via-night/25 to-night/20" />
        <div className="absolute inset-0 -z-10 bg-linear-to-r from-night/80 via-night/20 to-transparent" />
        <div className="shell grid items-end gap-10 py-16 sm:py-24 lg:min-h-[640px] lg:grid-cols-[1fr_340px] lg:py-20">
          <div className="lg:pb-4">
            <h1 className="max-w-3xl text-[2.6rem] leading-[1.06] font-extrabold tracking-[-0.03em] sm:text-6xl lg:text-7xl">{t('hero.title')}</h1>
            <p className="mt-5 max-w-xl text-lg text-[#d5dceb]">{t('hero.text')}</p>
            <div className="mt-8 flex flex-wrap gap-3">
              <ButtonLink to="/events" className="min-h-13 px-7">
                {t('hero.cta')} <ArrowRight className="size-5" aria-hidden />
              </ButtonLink>
              <ButtonLink to="/tickets" variant="secondary" className="min-h-13 px-7">
                {t('hero.tickets')}
              </ButtonLink>
            </div>
          </div>
          {featured && <FeaturedEvent event={featured} />}
          {isPending && <Skeleton className="h-80 opacity-60" />}
        </div>
      </section>

      <div className="shell mt-16 space-y-20">
        {error ? (
          <ErrorState error={error} onRetry={() => void refetch()} />
        ) : isPending ? (
          <LoadingRegion>
            <EventGridSkeleton count={3} />
          </LoadingRegion>
        ) : upcoming.length === 0 ? (
          <EmptyState icon={CalendarDays} title={t('events.empty')} text={t('events.emptyText')}>
            <ButtonLink to="/management">{t('nav.management')}</ButtonLink>
          </EmptyState>
        ) : (
          <>
            {rest.length > 0 && (
              <section>
                <SectionTitle title={t('home.selected')} text={t('home.selectedText')} link />
                <EventGrid events={rest.slice(0, SELECTED)} />
              </section>
            )}

            <section>
              <SectionTitle title={t('home.byCategory')} />
              <ul className="grid gap-4 md:grid-cols-3">
                {EVENT_TYPES.map((type) => {
                  const count = upcoming.filter((event) => event.type === type).length;
                  return (
                    <li key={type}>
                      <Link to={`/events?type=${type}`} className="group relative flex h-40 items-end overflow-hidden rounded-card md:h-64">
                        <img src={categoryImage[type]} alt="" loading="lazy" className="absolute inset-0 size-full object-cover transition-transform duration-500 group-hover:scale-105" />
                        <span className="absolute inset-0 bg-linear-to-t from-night/95 via-night/35 to-transparent" />
                        <span className="relative p-5">
                          <span className="block text-2xl font-extrabold">{t(`types.${type}`)}</span>
                          <span className="text-[#d5dceb]">{count === 1 ? t('home.countOne') : t('home.count', { count })}</span>
                        </span>
                      </Link>
                    </li>
                  );
                })}
              </ul>
            </section>

            {rest.length > SELECTED && (
              <section>
                <SectionTitle title={t('home.upcoming')} />
                <ul className="divide-y divide-line border-y border-line">
                  {rest.slice(SELECTED, SELECTED + 5).map((event) => (
                    <UpcomingRow key={event.id} event={event} />
                  ))}
                </ul>
              </section>
            )}

            <section className="grid gap-8 rounded-card bg-deep p-6 sm:p-10 lg:grid-cols-[1fr_2fr]">
              <div>
                <h2 className="text-2xl font-extrabold tracking-tight">{t('home.discounts')}</h2>
                <p className="mt-2 text-muted">{t('home.discountsText')}</p>
              </div>
              <ul className="grid gap-6 sm:grid-cols-3">
                {discounts.map(({ icon: Icon, title, text, value }) => (
                  <li key={title}>
                    <p className="flex items-center gap-2 text-4xl font-extrabold">
                      {value} <Icon className="size-6 text-lilac" aria-hidden />
                    </p>
                    <p className="mt-2 font-bold">{t(title)}</p>
                    <p className="text-sm text-muted">{t(text)}</p>
                  </li>
                ))}
              </ul>
            </section>
          </>
        )}
      </div>
    </>
  );
}
