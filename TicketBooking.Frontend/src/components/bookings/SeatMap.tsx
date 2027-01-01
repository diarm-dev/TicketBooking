import { Maximize, Minus, Plus } from 'lucide-react';
import { memo, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent } from 'react';
import { useI18n } from '../../i18n/context';
import type { EventType, Seat } from '../../types/api';
import { formatMoney } from '../../utils/format';
import { buildSeatLayout, nextSeat, SEAT_SIZE, type Direction, type PlacedSeat } from '../../utils/seatLayout';

interface Props {
  type: EventType;
  seats: Seat[];
  selectedIds: string[];
  onToggle: (seat: Seat) => void;
}

function seatColor(seat: Seat, selected: boolean): string {
  if (selected) return 'bg-accent text-white ring-2 ring-white scale-110 z-10';
  if (seat.state === 'Sold') return 'bg-seat-sold text-white';
  if (seat.state === 'Reserved') return 'bg-seat-reserved text-white';
  return seat.category === 'VIP' ? 'bg-seat-vip text-[#241a00] hover:brightness-125' : 'bg-seat-standard text-white hover:brightness-125';
}

interface SeatButtonProps {
  placed: PlacedSeat;
  selected: boolean;
  focusable: boolean;
  label: string;
}

const SeatButton = memo(function SeatButton({ placed: { seat, x, y }, selected, focusable, label }: SeatButtonProps) {
  const free = seat.state === 'Available';
  return (
    <button
      type="button"
      data-seat={seat.id}
      data-state={selected ? 'Selected' : seat.state}
      aria-pressed={selected}
      aria-disabled={!free}
      aria-label={label}
      title={label}
      tabIndex={focusable ? 0 : -1}
      style={{ left: x - SEAT_SIZE / 2, top: y - SEAT_SIZE / 2, width: SEAT_SIZE, height: SEAT_SIZE }}
      className={`absolute rounded-t-[10px] rounded-b-[5px] text-[11px] font-bold tabular-nums transition-[transform,background-color,filter] duration-150 aria-disabled:cursor-not-allowed ${seatColor(seat, selected)}`}
    >
      {seat.number}
    </button>
  );
});

const MIN_ZOOM = 0.3;
const MAX_ZOOM = 1.6;
/** Below this the seats are too small to tap, so small screens start here and scroll sideways. */
const MIN_START_ZOOM = 0.85;

export function SeatMap({ type, seats, selectedIds, onToggle }: Props) {
  const { t, language } = useI18n();
  const layout = useMemo(() => buildSeatLayout(type, seats), [type, seats]);
  const viewport = useRef<HTMLDivElement>(null);
  const [zoom, setZoom] = useState(1);
  const [focusedId, setFocusedId] = useState<string | null>(null);
  const focusId = focusedId ?? layout.seats.find(({ seat }) => seat.state === 'Available')?.seat.id ?? layout.seats[0]?.seat.id;

  const fit = () => Math.min(1.25, Math.max(MIN_ZOOM, (viewport.current?.clientWidth ?? layout.width) / layout.width));

  useLayoutEffect(() => {
    const element = viewport.current!;
    const startZoom = () => Math.max(MIN_START_ZOOM, Math.min(1.25, element.clientWidth / layout.width || 1));
    const resize = () => setZoom(startZoom());
    resize();
    const center = requestAnimationFrame(() => {
      element.scrollLeft = (layout.width * startZoom() - element.clientWidth) / 2;
    });
    window.addEventListener('resize', resize);
    return () => {
      cancelAnimationFrame(center);
      window.removeEventListener('resize', resize);
    };
  }, [layout.width]);

  const byId = (target: EventTarget) => {
    const id = (target as HTMLElement).closest<HTMLElement>('[data-seat]')?.dataset.seat;
    return layout.seats.find(({ seat }) => seat.id === id);
  };

  const onKeyDown = (event: KeyboardEvent) => {
    if (!event.key.startsWith('Arrow')) return;
    const from = byId(event.target);
    if (!from) return;
    event.preventDefault();
    const next = nextSeat(layout.seats, from, event.key as Direction);
    if (!next) return;
    setFocusedId(next.seat.id);
    viewport.current?.querySelector<HTMLElement>(`[data-seat="${next.seat.id}"]`)?.focus();
  };

  const { venue } = layout;
  const zoomButton = 'grid size-11 place-items-center rounded-xl border border-line bg-raised text-ink hover:border-muted/60 disabled:opacity-40';

  return (
    <div>
      <div className="mb-3 flex justify-end gap-2">
        <button type="button" aria-label={t('seats.zoomOut')} disabled={zoom <= MIN_ZOOM} onClick={() => setZoom((z) => Math.max(MIN_ZOOM, z - 0.15))} className={zoomButton}>
          <Minus className="size-5" aria-hidden />
        </button>
        <button type="button" aria-label={t('seats.zoomFit')} onClick={() => setZoom(fit())} className={zoomButton}>
          <Maximize className="size-5" aria-hidden />
        </button>
        <button type="button" aria-label={t('seats.zoomIn')} disabled={zoom >= MAX_ZOOM} onClick={() => setZoom((z) => Math.min(MAX_ZOOM, z + 0.15))} className={zoomButton}>
          <Plus className="size-5" aria-hidden />
        </button>
      </div>

      <div ref={viewport} className="max-h-[72dvh] overflow-auto rounded-card bg-deep py-4">
        <div className="mx-auto" style={{ width: layout.width * zoom, height: layout.height * zoom }}>
          <div
            role="group"
            aria-label={t('seats.mapLabel')}
            className="relative origin-top-left"
            style={{ width: layout.width, height: layout.height, transform: `scale(${zoom})` }}
            onClick={(event) => {
              const placed = byId(event.target);
              if (!placed) return;
              setFocusedId(placed.seat.id);
              if (placed.seat.state === 'Available') onToggle(placed.seat);
            }}
            onKeyDown={onKeyDown}
          >
            {type === 'Match' ? (
              <div aria-hidden className="absolute grid place-items-center overflow-hidden rounded-xl bg-[#14532d]" style={{ left: venue.x, top: venue.y, width: venue.width, height: venue.height }}>
                <div className="absolute inset-3 rounded-sm border-2 border-white/35" />
                <div className="absolute inset-y-3 left-1/2 border-l-2 border-white/35" />
                <div className="size-20 rounded-full border-2 border-white/35" />
                <span className="absolute bottom-5 left-7 text-xs font-bold tracking-wide text-white/80">{t('seats.field')}</span>
              </div>
            ) : (
              <div
                aria-hidden
                className={`absolute grid place-items-center bg-linear-to-b from-[#4c1d95] to-[#312e81] text-sm font-bold tracking-wider text-white ${type === 'Concert' ? 'rounded-t-xl rounded-b-[50%_40%]' : 'rounded-xl'}`}
                style={{ left: venue.x, top: venue.y, width: venue.width, height: venue.height }}
              >
                {t(type === 'Concert' ? 'seats.stage' : 'seats.podium')}
              </div>
            )}
            {layout.rowLabels.map((label) => (
              <span key={label.text} aria-hidden className="absolute -translate-1/2 text-xs font-semibold text-muted" style={{ left: label.x, top: label.y }}>
                {label.text}
              </span>
            ))}
            {layout.seats.map((placed) => {
              const selected = selectedIds.includes(placed.seat.id);
              const state = selected
                ? t('seats.selected')
                : t(placed.seat.state === 'Available' ? (placed.seat.category === 'VIP' ? 'seats.availableVip' : 'seats.availableStandard') : placed.seat.state === 'Sold' ? 'seats.sold' : 'seats.reserved');
              return (
                <SeatButton
                  key={placed.seat.id}
                  placed={placed}
                  selected={selected}
                  focusable={placed.seat.id === focusId}
                  label={`${t('seats.rowSeat', { row: placed.row, number: placed.seat.number })}, ${placed.seat.category}, ${formatMoney(placed.seat.price, language)}, ${state}`}
                />
              );
            })}
          </div>
        </div>
      </div>
    </div>
  );
}

const legend = [
  ['bg-seat-standard', 'seats.availableStandard'],
  ['bg-seat-vip', 'seats.availableVip'],
  ['bg-accent ring-2 ring-white', 'seats.selected'],
  ['bg-seat-reserved', 'seats.reserved'],
  ['bg-seat-sold', 'seats.sold'],
] as const;

export function SeatLegend() {
  const { t } = useI18n();
  return (
    <ul aria-label={t('seats.legend')} className="flex flex-wrap gap-x-5 gap-y-2 text-sm text-muted">
      {legend.map(([color, key]) => (
        <li key={key} className="flex items-center gap-2">
          <span className={`size-4 rounded-t-[6px] rounded-b-[3px] ${color}`} aria-hidden /> {t(key)}
        </li>
      ))}
    </ul>
  );
}
