import { Banknote, CircleCheck, CircleX, CreditCard, ShieldCheck, Wallet } from 'lucide-react';
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { toast } from 'sonner';
import { ApiError } from '../api/client';
import { BookingSteps } from '../components/bookings/BookingSteps';
import { OrderSummary } from '../components/bookings/OrderSummary';
import { Button, ButtonLink, EmptyState, ErrorState, LoadingRegion, PageHeader, Skeleton } from '../components/common/ui';
import { usePayBooking } from '../hooks/useApi';
import { useBookingDetails } from '../hooks/useBookingDetails';
import { apiErrorText } from '../i18n/apiErrorText';
import { useI18n } from '../i18n/context';
import type { PaymentMethod } from '../types/api';
import { formatMoney } from '../utils/format';

const methods = [
  { value: 'Card', icon: CreditCard },
  { value: 'PayPal', icon: Wallet },
  { value: 'Cash', icon: Banknote },
] as const;

export function PaymentPage() {
  const { id } = useParams();
  const { t, language } = useI18n();
  const navigate = useNavigate();
  const { booking, event, customer, seats, error, retry } = useBookingDetails(id);
  const { submit, isPending } = usePayBooking(booking);
  const [method, setMethod] = useState<PaymentMethod>('Card');
  const [failed, setFailed] = useState(false);
  const [done, setDone] = useState(false);

  if (error)
    return (
      <div className="shell pt-10">
        <ErrorState error={error} onRetry={retry} />
      </div>
    );
  if (!booking || !event || !customer)
    return (
      <div className="shell pt-10">
        <LoadingRegion>
          <Skeleton className="h-96" />
        </LoadingRegion>
      </div>
    );

  if (booking.status !== 'Pending' && !isPending && !done) {
    const paid = booking.status === 'Paid';
    return (
      <div className="shell pt-10">
        <EmptyState icon={paid ? CircleCheck : CircleX} title={t(paid ? 'pay.already' : 'pay.cancelled')} text={event.name}>
          {paid && <ButtonLink to={`/bookings/${booking.id}/tickets`}>{t('bookings.tickets')}</ButtonLink>}
          <ButtonLink to="/bookings" variant="secondary">
            {t('nav.bookings')}
          </ButtonLink>
        </EmptyState>
      </div>
    );
  }

  const pay = async () => {
    setFailed(false);
    try {
      const paid = await submit(method);
      if (!paid) return;
      setDone(true);
      void navigate(`/bookings/${paid.id}/tickets`, { replace: true, state: { justPaid: true } });
    } catch (payError) {
      if (payError instanceof ApiError && payError.status === 422) setFailed(true);
      else toast.error(apiErrorText(payError, t));
    }
  };

  return (
    <div className="shell pt-8">
      <BookingSteps current="payment" />
      <PageHeader title={t('pay.title')} />
      <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_380px]">
        <div className="space-y-6">
          <div className="flex gap-3 rounded-card border border-cyan-brand/40 bg-cyan-brand/8 p-4">
            <ShieldCheck className="mt-0.5 size-5 shrink-0 text-cyan-brand" aria-hidden />
            <p>
              <span className="font-semibold">{t('pay.simulated')}</span> <span className="text-muted">{t('pay.simulatedText')}</span>
            </p>
          </div>

          <fieldset disabled={isPending} className="grid gap-3 sm:grid-cols-3">
            <legend className="sr-only">{t('pay.method')}</legend>
            {methods.map(({ value, icon: Icon }) => (
              <label key={value} className="panel flex cursor-pointer items-center gap-4 p-5 transition-colors hover:border-muted/50 has-checked:border-accent has-checked:bg-accent/15 has-focus-visible:outline-2 has-focus-visible:outline-offset-3 has-focus-visible:outline-cyan-brand sm:flex-col sm:items-start">
                <input type="radio" name="method" value={value} checked={method === value} onChange={() => setMethod(value)} className="sr-only" />
                <Icon className="size-8 text-lilac" strokeWidth={1.6} aria-hidden />
                <span>
                  <span className="block text-lg font-bold">{t(`pay.${value}`)}</span>
                  <span className="text-sm text-muted">{t(`pay.${value}.text`)}</span>
                </span>
              </label>
            ))}
          </fieldset>

          {failed && (
            <div role="alert" className="flex gap-3 rounded-card border border-bad/50 bg-bad/10 p-4">
              <CircleX className="mt-0.5 size-5 shrink-0 text-[#fca5a5]" aria-hidden />
              <p>
                <span className="font-semibold">{t('pay.failed')}.</span> <span className="text-muted">{t('pay.failedText')}</span>
              </p>
            </div>
          )}

          <div className="flex flex-wrap items-center justify-between gap-4">
            <p className="min-w-0">
              <span className="block text-sm text-muted">{customer.fullName}</span>
              <span className="text-2xl font-extrabold">{formatMoney(booking.totalPrice, language)}</span>
            </p>
            <Button busy={isPending} onClick={() => void pay()} className="w-full sm:w-auto sm:min-w-56">
              {t(isPending ? 'pay.submitting' : 'pay.submit')}
            </Button>
          </div>
        </div>
        <aside>
          <OrderSummary event={event} seats={seats} booking={booking} />
        </aside>
      </div>
    </div>
  );
}
