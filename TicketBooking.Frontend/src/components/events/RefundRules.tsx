import { useI18n } from '../../i18n/context';
import type { TextKey } from '../../i18n/dictionary';
import type { EventType } from '../../types/api';

// Copied from the refund policies in TicketBooking.Domain because the API does not expose them.
const RULES: Record<EventType, [TextKey, string][]> = {
  Concert: [
    ['refund.more7', '100%'],
    ['refund.2to7', '50%'],
    ['refund.less2', '0%'],
  ],
  Conference: [
    ['refund.atLeast2', '100%'],
    ['refund.less2', '0%'],
  ],
  Match: [['refund.any', '0%']],
};

export function RefundRules({ type }: { type: EventType }) {
  const { t } = useI18n();
  return (
    <table className="w-full text-left text-[15px]">
      <thead className="text-sm text-muted">
        <tr>
          <th className="pb-2 font-medium">{t('refund.before')}</th>
          <th className="pb-2 text-right font-medium">{t('refund.amount')}</th>
        </tr>
      </thead>
      <tbody>
        {RULES[type].map(([when, rate]) => (
          <tr key={when} className="border-t border-line">
            <td className="py-2.5 text-ink">{t(when)}</td>
            <td className="py-2.5 text-right font-bold text-ink">{rate}</td>
          </tr>
        ))}
      </tbody>
    </table>
  );
}
