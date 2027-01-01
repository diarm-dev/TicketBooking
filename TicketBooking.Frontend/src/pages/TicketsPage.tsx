import { Info, Ticket as TicketIcon } from 'lucide-react';
import { ButtonLink, EmptyState, LoadingRegion, PageHeader, Skeleton } from '../components/common/ui';
import { TicketCard } from '../components/tickets/TicketCard';
import { useSessionBookings } from '../hooks/useApi';
import { useBookingDetails } from '../hooks/useBookingDetails';
import { useI18n } from '../i18n/context';

function BookingTickets({ id }: { id: string }) {
  const { t } = useI18n();
  const { booking, event, customer, seats } = useBookingDetails(id);
  if (!booking || !event || !customer) return <Skeleton className="h-72" />;
  return (
    <section aria-label={event.name} className="space-y-4">
      {seats.map((seat) => {
        const ticket = booking.tickets.find((candidate) => candidate.seatId === seat.id);
        return ticket && <TicketCard key={ticket.id} ticket={ticket} booking={booking} event={event} seat={seat} customer={customer} />;
      })}
      <ButtonLink to={`/bookings/${id}/tickets`} variant="secondary">
        {t('ticket.pdf')} / {t('ticket.print')}
      </ButtonLink>
    </section>
  );
}

export function TicketsPage() {
  const { t } = useI18n();
  const { results } = useSessionBookings();
  const paid = results.flatMap(({ data }) => (data?.status === 'Paid' ? [data.id] : []));

  return (
    <div className="shell max-w-4xl pt-10">
      <PageHeader title={t('nav.tickets')} />
      {results.some((result) => result.isPending) ? (
        <LoadingRegion>
          <Skeleton className="h-72" />
        </LoadingRegion>
      ) : paid.length === 0 ? (
        <EmptyState icon={TicketIcon} title={t('ticket.none')} text={t('ticket.noneText')}>
          <ButtonLink to="/events">{t('hero.cta')}</ButtonLink>
          <ButtonLink to="/bookings" variant="secondary">
            {t('nav.bookings')}
          </ButtonLink>
        </EmptyState>
      ) : (
        <>
          <div className="space-y-10">
            {paid.map((id) => (
              <BookingTickets key={id} id={id} />
            ))}
          </div>
          <p className="mt-8 flex gap-2 text-sm text-muted">
            <Info className="mt-0.5 size-4 shrink-0" aria-hidden /> {t('ticket.demo')}
          </p>
        </>
      )}
    </div>
  );
}
