import { Armchair } from 'lucide-react';
import { useState } from 'react';
import { useNavigate, useParams } from 'react-router';
import { toast } from 'sonner';
import { ApiError } from '../api/client';
import { BookingSteps } from '../components/bookings/BookingSteps';
import { CustomerForm } from '../components/bookings/CustomerForm';
import { OrderSummary } from '../components/bookings/OrderSummary';
import { Button, ButtonLink, EmptyState, ErrorState, LoadingRegion, PageHeader, Skeleton } from '../components/common/ui';
import { useActiveCustomer, useEvent, useReserve } from '../hooks/useApi';
import { apiErrorText } from '../i18n/apiErrorText';
import { useI18n } from '../i18n/context';
import { session, useSession } from '../services/session';
import { seatsById } from '../utils/events';

export function CheckoutPage() {
  const { eventId } = useParams();
  const { t } = useI18n();
  const navigate = useNavigate();
  const { draft } = useSession();
  const { data: event, error, refetch } = useEvent(eventId);
  const customer = useActiveCustomer();
  const { submit, isPending } = useReserve();
  const [leaving, setLeaving] = useState(false);

  if (error && !event)
    return (
      <div className="shell pt-10">
        <ErrorState error={error} onRetry={() => void refetch()} />
      </div>
    );
  if (!event || customer.isLoading || leaving)
    return (
      <div className="shell pt-10">
        <LoadingRegion>
          <Skeleton className="h-96" />
        </LoadingRegion>
      </div>
    );

  const seats = draft?.eventId === event.id ? seatsById(event, draft.seatIds) : [];
  if (seats.length === 0)
    return (
      <div className="shell pt-10">
        <EmptyState icon={Armchair} title={t('checkout.noSeats')} text={t('checkout.noSeatsText')}>
          <ButtonLink to={`/events/${event.id}/seats`}>{t('checkout.choose')}</ButtonLink>
        </EmptyState>
      </div>
    );

  const reserve = async () => {
    try {
      const booking = await submit({ customerId: customer.data!.id, eventId: event.id, seatIds: seats.map((seat) => seat.id) });
      if (!booking) return;
      // Keeps the page from showing "no seats" for a moment while the draft is cleared.
      setLeaving(true);
      session.setDraft(null);
      toast.success(t('checkout.reserved'));
      void navigate(`/bookings/${booking.id}/pay`, { replace: true });
    } catch (reserveError) {
      toast.error(apiErrorText(reserveError, t));
      if (!(reserveError instanceof ApiError)) return;
      // A taken seat sends the customer back to the refreshed plan to choose again.
      if (reserveError.status === 409) void navigate(`/events/${event.id}/seats`);
      if (reserveError.message === 'customer not found') session.forgetCustomer(customer.data!.id);
    }
  };

  return (
    <div className="shell pt-8">
      <BookingSteps current={customer.data ? 'confirm' : 'customer'} />
      <PageHeader title={t('checkout.title')} />
      <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_380px]">
        <section className="panel self-start p-6 sm:p-8">
          {customer.data ? (
            <>
              <h2 className="text-xl font-bold">{t('checkout.customer')}</h2>
              <p className="mt-4 text-lg font-semibold">{customer.data.fullName}</p>
              <p className="break-words text-muted">{customer.data.email}</p>
              {customer.data.phone && <p className="text-muted">{customer.data.phone}</p>}
              {customer.data.isStudent && <p className="mt-2 inline-block rounded-full bg-accent/20 px-3 py-1 text-sm font-semibold text-lilac">{t('checkout.student')}</p>}
              <div className="mt-8 border-t border-line pt-6">
                <h2 className="text-xl font-bold">{t('checkout.confirm')}</h2>
                <p className="mt-2 mb-6 text-muted">{t('checkout.confirmText')}</p>
                <div className="flex flex-wrap gap-3">
                  <Button busy={isPending} onClick={() => void reserve()}>
                    {t(isPending ? 'checkout.submitting' : 'checkout.submit')}
                  </Button>
                  <ButtonLink to={`/events/${event.id}/seats`} variant="secondary">
                    {t('checkout.change')}
                  </ButtonLink>
                </div>
              </div>
            </>
          ) : (
            <>
              <h2 className="text-xl font-bold">{t('register.title')}</h2>
              <p className="mt-2 mb-6 text-muted">{t('register.text')}</p>
              <CustomerForm />
            </>
          )}
        </section>
        <aside>
          <OrderSummary event={event} seats={seats} />
        </aside>
      </div>
    </div>
  );
}
