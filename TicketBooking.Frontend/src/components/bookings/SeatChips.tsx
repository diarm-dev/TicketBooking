import { useI18n } from '../../i18n/context';
import type { Seat } from '../../types/api';

export function SeatChips({ seats }: { seats: Seat[] }) {
  const { t } = useI18n();
  return (
    <ul className="flex flex-wrap gap-2">
      {seats.map((seat) => (
        <li key={seat.id} className="rounded-lg border border-line px-2.5 py-1 text-sm">
          <span className="font-semibold">{t('seats.seat', { number: seat.number })}</span> <span className="text-muted">{seat.category}</span>
        </li>
      ))}
    </ul>
  );
}
