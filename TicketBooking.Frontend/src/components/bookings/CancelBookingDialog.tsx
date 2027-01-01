import { toast } from 'sonner';
import { useCancelBooking } from '../../hooks/useApi';
import { apiErrorText } from '../../i18n/apiErrorText';
import { useI18n } from '../../i18n/context';
import type { Booking, EventItem } from '../../types/api';
import { formatMoney } from '../../utils/format';
import { ConfirmDialog } from '../common/ConfirmDialog';
import { RefundRules } from '../events/RefundRules';

export function CancelBookingDialog({ booking, event, open, onClose }: { booking: Booking; event: EventItem; open: boolean; onClose: () => void }) {
  const { t, language } = useI18n();
  const { submit, isPending } = useCancelBooking(booking);

  const cancel = async () => {
    try {
      const cancelled = await submit();
      if (!cancelled) return;
      toast.success(cancelled.refundAmount > 0 ? t('cancel.doneRefund', { amount: formatMoney(cancelled.refundAmount, language) }) : t('cancel.done'));
    } catch (error) {
      toast.error(apiErrorText(error, t));
    }
    onClose();
  };

  return (
    <ConfirmDialog
      open={open}
      title={t('cancel.title')}
      confirmLabel={t('cancel.confirm')}
      busyLabel={t('cancel.confirming')}
      cancelLabel={t('cancel.keep')}
      busy={isPending}
      onConfirm={() => void cancel()}
      onClose={onClose}
    >
      <p className="mb-3 font-semibold text-ink">{event.name}</p>
      {booking.status === 'Paid' ? (
        <>
          <p className="mb-4">{t('cancel.paid')}</p>
          <RefundRules type={event.type} />
        </>
      ) : (
        <p>{t('cancel.pending')}</p>
      )}
      <p className="mt-4">{t('cancel.undo')}</p>
    </ConfirmDialog>
  );
}
