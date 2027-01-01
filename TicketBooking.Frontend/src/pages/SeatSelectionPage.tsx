import { Info, Minus, Plus, X } from 'lucide-react';
import { useEffect } from 'react';
import { useNavigate, useParams } from 'react-router';
import { toast } from 'sonner';
import { BookingSteps } from '../components/bookings/BookingSteps';
import { SeatLegend, SeatMap } from '../components/bookings/SeatMap';
import { Button, ButtonLink, EmptyState, ErrorState, LoadingRegion, PageHeader, Skeleton } from '../components/common/ui';
import { useEvent } from '../hooks/useApi';
import { useI18n } from '../i18n/context';
import { session, useSession } from '../services/session';
import type { Seat, SeatCategory } from '../types/api';
import { availableSeats, categorySummary, isPast, MAX_SEATS, sumPrices } from '../utils/events';
import { formatDate, formatMoney, formatTime } from '../utils/format';

export function SeatSelectionPage() {
  const { id } = useParams();
  const { t, language } = useI18n();
  const navigate = useNavigate();
  const { draft } = useSession();
  const { data: event, error, refetch } = useEvent(id, { live: true });
  const draftIds = draft && draft.eventId === id ? draft.seatIds : [];
  const selected = event ? draftIds.flatMap((seatId) => event.seats.filter((seat) => seat.id === seatId && seat.state === 'Available')) : [];
  const lost = !!event && selected.length < draftIds.length;
  const selectedIds = selected.map((seat) => seat.id);

  // Someone else took a selected seat while this page was open.
  useEffect(() => {
    if (!lost) return;
    session.setDraft({ eventId: id!, seatIds: selectedIds });
    toast.warning(t('seats.lost'), { id: 'seats-lost' });
  });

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
          <Skeleton className="h-[560px]" />
        </LoadingRegion>
      </div>
    );
  if (isPast(event) || availableSeats(event).length === 0)
    return (
      <div className="shell pt-10">
        <EmptyState icon={Info} title={event.name} text={t(isPast(event) ? 'event.past' : 'event.soldOut')}>
          <ButtonLink to="/events">{t('event.back')}</ButtonLink>
        </EmptyState>
      </div>
    );

  const max = MAX_SEATS[event.type];
  const setSelection = (seatIds: string[]) => session.setDraft({ eventId: event.id, seatIds });
  const toggle = (seat: Seat) => {
    if (selectedIds.includes(seat.id)) setSelection(selectedIds.filter((known) => known !== seat.id));
    else if (selectedIds.length >= max) toast.warning(t('seats.limitReached', { max }), { id: 'seat-limit' });
    else setSelection([...selectedIds, seat.id]);
  };
  const quickAdd = (category: SeatCategory) => {
    const next = availableSeats(event)
      .filter((seat) => seat.category === category && !selectedIds.includes(seat.id))
      .sort((a, b) => a.number - b.number)[0];
    if (next) toggle(next);
  };
  const quickRemove = (category: SeatCategory) => {
    const last = selected.filter((seat) => seat.category === category).at(-1);
    if (last) toggle(last);
  };
  const subtotal = formatMoney(sumPrices(selected), language);
  const stepButton = 'grid size-11 place-items-center rounded-xl border border-line bg-raised hover:border-muted/60 disabled:opacity-40';

  return (
    <div className="shell pt-8 pb-24 lg:pb-0">
      <BookingSteps current="seats" />
      <PageHeader title={t('seats.title')} text={`${event.name}, ${formatDate(event.date, language)}, ${formatTime(event.date)}`} />
      <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_350px]">
        <div className="min-w-0">
          <p className="mb-4 font-semibold">{t(`seats.limit.${event.type}`, { max })}</p>
          <SeatLegend />
          <SeatMap type={event.type} seats={event.seats} selectedIds={selectedIds} onToggle={toggle} />
          <p className="mt-3 flex gap-2 text-sm text-muted">
            <Info className="mt-0.5 size-4 shrink-0" aria-hidden /> {t('seats.illustrative')}
          </p>
        </div>

        <aside className="space-y-5 lg:sticky lg:top-26 lg:self-start">
          <section className="panel p-5">
            <h2 className="font-bold">{t('seats.quick')}</h2>
            <p className="text-sm text-muted">{t('seats.quickText')}</p>
            {(['Standard', 'VIP'] as const).map((category) => {
              const { total, available, prices } = categorySummary(event, category);
              const count = selected.filter((seat) => seat.category === category).length;
              if (total === 0) return null;
              return (
                <div key={category} className="mt-4 flex items-center justify-between">
                  <div>
                    <p className="font-semibold">{category}</p>
                    <p className="text-sm text-muted">{prices.map((price) => formatMoney(price, language)).join(' / ')}</p>
                  </div>
                  <div className="flex items-center gap-2">
                    <button type="button" aria-label={t('seats.remove', { category })} disabled={count === 0} onClick={() => quickRemove(category)} className={stepButton}>
                      <Minus className="size-5" aria-hidden />
                    </button>
                    <span className="w-7 text-center text-lg font-bold tabular-nums">{count}</span>
                    <button type="button" aria-label={t('seats.add', { category })} disabled={available === count || selected.length >= max} onClick={() => quickAdd(category)} className={stepButton}>
                      <Plus className="size-5" aria-hidden />
                    </button>
                  </div>
                </div>
              );
            })}
          </section>

          <section className="panel p-5" aria-live="polite">
            <div className="flex items-baseline justify-between">
              <h2 className="font-bold">{t('seats.yours')}</h2>
              <p className="text-sm text-muted">{t('seats.count', { count: selected.length, max })}</p>
            </div>
            {selected.length === 0 ? (
              <p className="mt-3 text-muted">{t('seats.none')}</p>
            ) : (
              <ul className="mt-3 divide-y divide-line">
                {selected.map((seat) => (
                  <li key={seat.id} className="flex items-center gap-3 py-1">
                    <span className={`size-4 rounded-t-[6px] rounded-b-[3px] ${seat.category === 'VIP' ? 'bg-seat-vip' : 'bg-seat-standard'}`} aria-hidden />
                    <span className="flex-1">
                      <span className="font-semibold">{t('seats.seat', { number: seat.number })}</span> <span className="text-sm text-muted">{seat.category}</span>
                    </span>
                    <span className="font-semibold">{formatMoney(seat.price, language)}</span>
                    <button type="button" aria-label={t('seats.removeSeat', { number: seat.number })} onClick={() => toggle(seat)} className="grid size-11 place-items-center rounded-lg text-muted hover:text-ink">
                      <X className="size-4" aria-hidden />
                    </button>
                  </li>
                ))}
              </ul>
            )}
            <div className="mt-4 flex items-baseline justify-between border-t border-line pt-4">
              <span className="text-muted">{t('seats.subtotal')}</span>
              <span className="text-2xl font-extrabold">{subtotal}</span>
            </div>
            <p className="mt-1 text-sm text-muted">{t('seats.discountNote')}</p>
            <Button className="mt-5 w-full max-lg:hidden" disabled={selected.length === 0} onClick={() => void navigate(`/checkout/${event.id}`)}>
              {t('seats.continue')}
            </Button>
          </section>
        </aside>
      </div>

      <div className="fixed inset-x-0 bottom-0 z-30 border-t border-line bg-deep/95 backdrop-blur-sm lg:hidden">
        <div className="shell flex items-center justify-between gap-4 py-3">
          <p>
            <span className="block text-sm text-muted">{t('seats.count', { count: selected.length, max })}</span>
            <span className="text-xl font-extrabold">{subtotal}</span>
          </p>
          <Button disabled={selected.length === 0} onClick={() => void navigate(`/checkout/${event.id}`)} className="min-w-36">
            {t('seats.continue')}
          </Button>
        </div>
      </div>
    </div>
  );
}
