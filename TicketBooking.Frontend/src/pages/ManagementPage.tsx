import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { Link, useNavigate } from 'react-router';
import { toast } from 'sonner';
import { z } from 'zod';
import { Field } from '../components/common/Field';
import { Button, ErrorState, LoadingRegion, PageHeader, Skeleton, StatusBadge } from '../components/common/ui';
import { useCreateEvent, useEvents, useSessionBookings } from '../hooks/useApi';
import { apiErrorText } from '../i18n/apiErrorText';
import { useI18n } from '../i18n/context';
import type { TextKey } from '../i18n/dictionary';
import type { EventItem, SeatState } from '../types/api';
import { EVENT_TYPES } from '../utils/events';
import { formatDate, formatMoney } from '../utils/format';

const count = z.string().regex(/^\d{1,3}$/, 'manage.errCount').refine((value) => Number(value) <= 300, 'manage.errCount');
const price = z.string().regex(/^\d{1,6}([.,]\d{1,2})?$/, 'manage.errPrice');

const schema = z
  .object({
    name: z.string().trim().min(1, 'manage.errName'),
    type: z.enum(['Concert', 'Conference', 'Match']),
    date: z.string().refine((value) => new Date(value) > new Date(), 'manage.errDate'),
    venue: z.string().trim().min(1, 'manage.errVenue'),
    standardCount: count,
    standardPrice: price,
    vipCount: count,
    vipPrice: price,
  })
  .refine((values) => Number(values.standardCount) + Number(values.vipCount) > 0, { path: ['standardCount'], message: 'manage.errSeats' });

type FormValues = z.infer<typeof schema>;

const toNumber = (value: string) => Number(value.replace(',', '.'));

function EventForm() {
  const { t } = useI18n();
  const navigate = useNavigate();
  const { submit, isPending } = useCreateEvent();
  const {
    register,
    handleSubmit,
    formState: { errors },
  } = useForm<FormValues>({
    resolver: zodResolver(schema),
    defaultValues: { name: '', type: 'Concert', date: '', venue: '', standardCount: '80', standardPrice: '20', vipCount: '20', vipPrice: '40' },
  });
  const message = (field: keyof FormValues) => (errors[field]?.message ? t(errors[field].message as TextKey) : undefined);

  const onSubmit = handleSubmit(async (values) => {
    try {
      const event = await submit({
        name: values.name,
        type: values.type,
        venue: values.venue,
        date: new Date(values.date).toISOString(),
        seats: [
          { category: 'Standard' as const, count: Number(values.standardCount), price: toNumber(values.standardPrice) },
          { category: 'VIP' as const, count: Number(values.vipCount), price: toNumber(values.vipPrice) },
        ].filter((group) => group.count > 0),
      });
      if (!event) return;
      toast.success(t('manage.created', { name: event.name, count: event.seats.length }));
      void navigate(`/events/${event.id}`);
    } catch (error) {
      toast.error(apiErrorText(error, t));
    }
  });

  return (
    <form noValidate onSubmit={(event) => void onSubmit(event)} className="panel space-y-5 p-6 sm:p-8">
      <Field label={t('manage.name')} error={message('name')}>
        <input className="field" {...register('name')} />
      </Field>
      <div className="grid gap-5 sm:grid-cols-2">
        <Field label={t('manage.type')}>
          <select className="field" {...register('type')}>
            {EVENT_TYPES.map((type) => (
              <option key={type} value={type}>
                {t(`type.${type}`)}
              </option>
            ))}
          </select>
        </Field>
        <Field label={t('manage.date')} error={message('date')}>
          <input type="datetime-local" className="field" {...register('date')} />
        </Field>
      </div>
      <Field label={t('manage.venue')} error={message('venue')}>
        <input className="field" {...register('venue')} />
      </Field>
      {(['standard', 'vip'] as const).map((group) => (
        <fieldset key={group} className="grid grid-cols-2 gap-5">
          <legend className="mb-2 flex items-center gap-2 font-bold">
            <span className={`size-4 rounded-md ${group === 'vip' ? 'bg-seat-vip' : 'bg-seat-standard'}`} aria-hidden />
            {group === 'vip' ? 'VIP' : 'Standard'}
          </legend>
          <Field label={t('manage.count')} error={message(`${group}Count`)}>
            <input inputMode="numeric" className="field" {...register(`${group}Count`)} />
          </Field>
          <Field label={t('manage.price')} error={message(`${group}Price`)}>
            <input inputMode="decimal" className="field" {...register(`${group}Price`)} />
          </Field>
        </fieldset>
      ))}
      <Button type="submit" busy={isPending} className="w-full">
        {t(isPending ? 'manage.submitting' : 'manage.submit')}
      </Button>
    </form>
  );
}

function Overview({ events }: { events: EventItem[] }) {
  const { t } = useI18n();
  const seats = events.flatMap((event) => event.seats);
  const inState = (state: SeatState) => seats.filter((seat) => seat.state === state).length;
  const stats: [TextKey, number][] = [
    ['manage.events', events.length],
    ['manage.available', inState('Available')],
    ['manage.reserved', inState('Reserved')],
    ['manage.sold', inState('Sold')],
  ];
  return (
    <dl className="grid grid-cols-2 gap-x-6 gap-y-5">
      {stats.map(([key, value]) => (
        <div key={key}>
          <dt className="text-sm text-muted">{t(key)}</dt>
          <dd className="text-3xl font-extrabold">{value}</dd>
        </div>
      ))}
    </dl>
  );
}

export function ManagementPage() {
  const { t, language } = useI18n();
  const { data, error, isPending, refetch } = useEvents();
  const { results } = useSessionBookings();
  const recent = results.flatMap(({ data: booking }) => (booking ? [booking] : [])).slice(0, 5);

  return (
    <div className="shell pt-10">
      <PageHeader title={t('manage.title')} text={t('manage.text')} />
      <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_360px]">
        <EventForm />
        <div className="space-y-10 lg:pt-2">
          <section>
            <h2 className="text-xl font-bold">{t('manage.overview')}</h2>
            <p className="mb-5 text-sm text-muted">{t('manage.overviewText')}</p>
            {error ? (
              <ErrorState error={error} onRetry={() => void refetch()} />
            ) : isPending ? (
              <LoadingRegion>
                <Skeleton className="h-36" />
              </LoadingRegion>
            ) : (
              <Overview events={data} />
            )}
          </section>
          {recent.length > 0 && (
            <section>
              <h2 className="mb-2 text-xl font-bold">{t('manage.recent')}</h2>
              <ul className="divide-y divide-line">
                {recent.map((booking) => (
                  <li key={booking.id}>
                    <Link to="/bookings" className="flex items-center justify-between gap-3 py-3 hover:text-lilac">
                      <span className="min-w-0">
                        <span className="block truncate font-semibold">{data?.find((event) => event.id === booking.eventId)?.name}</span>
                        <span className="text-sm text-muted">
                          {formatDate(booking.createdAt, language)}, {formatMoney(booking.totalPrice, language)}
                        </span>
                      </span>
                      <StatusBadge status={booking.status} />
                    </Link>
                  </li>
                ))}
              </ul>
            </section>
          )}
        </div>
      </div>
    </div>
  );
}
