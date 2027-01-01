import { Info, Ticket as TicketIcon } from 'lucide-react';
import { useLocation, useParams } from 'react-router';
import { BookingSteps } from '../components/bookings/BookingSteps';
import { ButtonLink, EmptyState, ErrorState, LoadingRegion, PageHeader, Skeleton } from '../components/common/ui';
import { TicketActions } from '../components/tickets/TicketActions';
import { TicketCard, type TicketDetails } from '../components/tickets/TicketCard';
import { useBookingDetails } from '../hooks/useBookingDetails';
import { useI18n } from '../i18n/context';

function SuccessMark() {
  return (
    <span className="grid size-16 shrink-0 animate-pop place-items-center rounded-full bg-ok">
      <svg viewBox="0 0 24 24" className="size-9" fill="none" stroke="#052e16" strokeWidth="3" strokeLinecap="round" strokeLinejoin="round" aria-hidden>
        <path d="M5 12.5l4.5 4.5L19 7.5" strokeDasharray="30" className="animate-draw" />
      </svg>
    </span>
  );
}

export function BookingTicketsPage() {
  const { id } = useParams();
  const { t } = useI18n();
  const justPaid = (useLocation().state as { justPaid?: boolean } | null)?.justPaid ?? false;
  const { booking, event, customer, seats, error, retry } = useBookingDetails(id);

  if (error)
    return (
      <div className="shell pt-10">
        <ErrorState error={error} onRetry={retry} />
      </div>
    );
  if (!booking || !event || !customer)
    return (
      <div className="shell max-w-4xl pt-10">
        <LoadingRegion>
          <Skeleton className="h-80" />
        </LoadingRegion>
      </div>
    );
  if (booking.tickets.length === 0)
    return (
      <div className="shell pt-10">
        <EmptyState icon={TicketIcon} title={event.name} text={t(booking.status === 'Pending' ? 'ticket.nonePending' : 'pay.cancelled')}>
          {booking.status === 'Pending' && <ButtonLink to={`/bookings/${booking.id}/pay`}>{t('bookings.pay')}</ButtonLink>}
          <ButtonLink to="/bookings" variant="secondary">
            {t('nav.bookings')}
          </ButtonLink>
        </EmptyState>
      </div>
    );

  const tickets: TicketDetails[] = seats.flatMap((seat) => {
    const ticket = booking.tickets.find((candidate) => candidate.seatId === seat.id);
    return ticket ? [{ ticket, booking, event, seat, customer }] : [];
  });

  return (
    <div className="shell max-w-4xl pt-8">
      {justPaid && booking.status === 'Paid' ? (
        <>
          <div className="print:hidden">
            <BookingSteps current="ticket" />
          </div>
          <div role="status" className="mb-8 flex print:hidden items-center gap-5">
            <SuccessMark />
            <h1 className="text-2xl font-extrabold tracking-tight sm:text-4xl">{t('ticket.success')}</h1>
          </div>
        </>
      ) : (
        <PageHeader title={t('ticket.title')} />
      )}
      <div className="space-y-6">
        {tickets.map((details) => (
          <TicketCard key={details.ticket.id} {...details} />
        ))}
      </div>
      <p className="mt-5 flex gap-2 text-sm text-muted print:text-black">
        <Info className="mt-0.5 size-4 shrink-0" aria-hidden /> {t('ticket.demo')}
      </p>
      <div className="mt-6 flex flex-wrap gap-3 print:hidden">
        {booking.status === 'Paid' && <TicketActions tickets={tickets} />}
        <ButtonLink to="/bookings" variant="secondary">
          {t('ticket.viewBooking')}
        </ButtonLink>
        <ButtonLink to="/" variant="quiet">
          {t('ticket.home')}
        </ButtonLink>
      </div>
    </div>
  );
}
