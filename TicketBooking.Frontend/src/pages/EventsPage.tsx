import { CalendarDays, Search, SearchX } from 'lucide-react';
import { useSearchParams } from 'react-router';
import { EventGrid, EventGridSkeleton } from '../components/events/EventCard';
import { Button, ButtonLink, EmptyState, ErrorState, LoadingRegion, PageHeader } from '../components/common/ui';
import { useEvents } from '../hooks/useApi';
import { useI18n } from '../i18n/context';
import type { EventType } from '../types/api';
import { EVENT_TYPES, filterEvents, isPast, startingPrice, type EventFilters, type EventSort } from '../utils/events';
import { formatMoney } from '../utils/format';

const SORTS: EventSort[] = ['date', 'priceAsc', 'priceDesc', 'name'];
const PRICE_STEPS = [25, 50, 75, 100, 200];

/** The filters live in the address, so a search can be shared and survives the back button. */
function readFilters(params: URLSearchParams): EventFilters {
  const type = params.get('type') as EventType | null;
  const sort = params.get('sort') as EventSort | null;
  const maxPrice = Number(params.get('max'));
  return {
    query: params.get('q') ?? '',
    type: type && EVENT_TYPES.includes(type) ? type : 'All',
    venue: params.get('venue') ?? '',
    from: params.get('from') ?? '',
    maxPrice: maxPrice > 0 ? maxPrice : null,
    sort: sort && SORTS.includes(sort) ? sort : 'date',
  };
}

export function EventsPage() {
  const { t, language } = useI18n();
  const [params, setParams] = useSearchParams();
  const { data, error, isPending, refetch } = useEvents();
  const filters = readFilters(params);
  const future = (data ?? []).filter((event) => !isPast(event));
  const found = filterEvents(future, filters);
  const venues = [...new Set(future.map((event) => event.venue))].sort((a, b) => a.localeCompare(b));
  const prices = future.map(startingPrice);
  const priceSteps = PRICE_STEPS.filter((step) => step === filters.maxPrice || (step >= Math.min(...prices) && step < Math.max(...prices)));

  const set = (name: string, value: string) =>
    setParams(
      (previous) => {
        const next = new URLSearchParams(previous);
        if (value) next.set(name, value);
        else next.delete(name);
        return next;
      },
      { replace: true },
    );

  const label = 'mb-1.5 block text-sm font-medium text-muted';

  return (
    <div className="shell pt-10">
      <PageHeader title={t('events.title')} />
      {error ? (
        <ErrorState error={error} onRetry={() => void refetch()} />
      ) : (
        <>
          <div className="relative">
            <Search className="pointer-events-none absolute top-1/2 left-4 size-5 -translate-y-1/2 text-muted" aria-hidden />
            <input type="search" aria-label={t('events.search')} placeholder={t('events.search')} value={filters.query} onChange={(event) => set('q', event.target.value)} className="field h-14 pl-12 text-lg" />
          </div>

          <div role="group" aria-label={t('events.type')} className="mt-4 flex flex-wrap gap-2">
            {(['All', ...EVENT_TYPES] as const).map((type) => (
              <button
                key={type}
                type="button"
                aria-pressed={filters.type === type}
                onClick={() => set('type', type === 'All' ? '' : type)}
                className="min-h-11 rounded-full border border-line px-5 font-semibold text-muted transition-colors hover:text-ink aria-pressed:border-accent aria-pressed:bg-accent aria-pressed:text-white"
              >
                {type === 'All' ? t('type.All') : t(`types.${type}`)}
              </button>
            ))}
          </div>

          <div className="mt-5 grid grid-cols-2 gap-3 lg:grid-cols-4">
            <label className="min-w-0">
              <span className={label}>{t('events.venue')}</span>
              <select value={filters.venue} onChange={(event) => set('venue', event.target.value)} className="field truncate">
                <option value="">{t('events.anyVenue')}</option>
                {venues.map((venue) => (
                  <option key={venue}>{venue}</option>
                ))}
              </select>
            </label>
            <label className="min-w-0">
              <span className={label}>{t('events.from')}</span>
              <input type="date" value={filters.from} onChange={(event) => set('from', event.target.value)} className="field" />
            </label>
            <label className="min-w-0">
              <span className={label}>{t('events.price')}</span>
              <select value={filters.maxPrice ?? ''} onChange={(event) => set('max', event.target.value)} className="field">
                <option value="">{t('events.anyPrice')}</option>
                {priceSteps.map((step) => (
                  <option key={step} value={step}>
                    {formatMoney(step, language)}
                  </option>
                ))}
              </select>
            </label>
            <label className="min-w-0">
              <span className={label}>{t('events.sort')}</span>
              <select value={filters.sort} onChange={(event) => set('sort', event.target.value === 'date' ? '' : event.target.value)} className="field">
                {SORTS.map((sort) => (
                  <option key={sort} value={sort}>
                    {t(`events.sort.${sort}`)}
                  </option>
                ))}
              </select>
            </label>
          </div>

          <p className="mt-8 mb-4 text-muted" aria-live="polite">
            {data && (found.length === 1 ? t('home.countOne') : t('home.count', { count: found.length }))}
          </p>
          {isPending ? (
            <LoadingRegion>
              <EventGridSkeleton />
            </LoadingRegion>
          ) : found.length > 0 ? (
            <EventGrid events={found} />
          ) : future.length === 0 ? (
            <EmptyState icon={CalendarDays} title={t('events.empty')} text={t('events.emptyText')}>
              <ButtonLink to="/management">{t('nav.management')}</ButtonLink>
            </EmptyState>
          ) : (
            <EmptyState icon={SearchX} title={t('events.none')} text={t('events.noneText')}>
              <Button onClick={() => setParams({}, { replace: true })}>{t('events.clear')}</Button>
            </EmptyState>
          )}
        </>
      )}
    </div>
  );
}
