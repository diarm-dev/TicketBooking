import { CalendarCheck, Info, UserRound } from 'lucide-react';
import { ApiError } from '../api/client';
import { BookingCard } from '../components/bookings/BookingCard';
import { ButtonLink, EmptyState, ErrorState, LoadingRegion, PageHeader, Skeleton } from '../components/common/ui';
import { useActiveCustomer, useSessionBookings } from '../hooks/useApi';
import { useI18n } from '../i18n/context';
import { useSession } from '../services/session';
import { shortId } from '../utils/format';

export function BookingsPage() {
  const { t } = useI18n();
  const { activeCustomerId } = useSession();
  const { data: customer } = useActiveCustomer();
  const { ids, results } = useSessionBookings();

  return (
    <div className="shell max-w-5xl pt-10">
      <PageHeader title={t('bookings.title')} text={customer?.fullName} />
      {!activeCustomerId ? (
        <EmptyState icon={UserRound} title={t('bookings.noCustomer')} text={t('bookings.noCustomerText')}>
          <ButtonLink to="/register">{t('nav.register')}</ButtonLink>
        </EmptyState>
      ) : (
        <>
          <p className="mb-6 flex gap-2 text-sm text-muted">
            <Info className="mt-0.5 size-4 shrink-0" aria-hidden /> {t('bookings.note')}
          </p>
          {ids.length === 0 && (
            <EmptyState icon={CalendarCheck} title={t('bookings.none')} text={t('bookings.noneText')}>
              <ButtonLink to="/events">{t('hero.cta')}</ButtonLink>
            </EmptyState>
          )}
          <ul className="space-y-5">
            {results.map((result, index) => (
              <li key={ids[index]}>
                {result.data ? (
                  <BookingCard booking={result.data} />
                ) : result.error instanceof ApiError && result.error.status === 404 ? (
                  <p className="panel p-5 text-muted">{t('bookings.missing', { id: shortId(ids[index]) })}</p>
                ) : result.error ? (
                  <ErrorState error={result.error} onRetry={() => void result.refetch()} />
                ) : (
                  <LoadingRegion>
                    <Skeleton className="h-52" />
                  </LoadingRegion>
                )}
              </li>
            ))}
          </ul>
        </>
      )}
    </div>
  );
}
