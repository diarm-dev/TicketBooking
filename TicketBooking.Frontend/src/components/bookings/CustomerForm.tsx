import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import { toast } from 'sonner';
import { z } from 'zod';
import { ApiError } from '../../api/client';
import { useRegisterCustomer } from '../../hooks/useApi';
import { apiErrorText } from '../../i18n/apiErrorText';
import { useI18n } from '../../i18n/context';
import type { TextKey } from '../../i18n/dictionary';
import type { Customer } from '../../types/api';
import { Field } from '../common/Field';
import { Button } from '../common/ui';

// Messages are translation keys, so they change together with the language.
const schema = z.object({
  fullName: z.string().trim().min(3, 'register.errName').regex(/\S\s+\S/, 'register.errName'),
  email: z.string().trim().pipe(z.email('register.errEmail')),
  phone: z
    .string()
    .trim()
    .refine((value) => value === '' || /^\+?[\d\s()/-]{6,20}$/.test(value), 'register.errPhone'),
  isStudent: z.boolean(),
});

type FormValues = z.infer<typeof schema>;

export function CustomerForm({ onRegistered }: { onRegistered?: (customer: Customer) => void }) {
  const { t } = useI18n();
  const { submit, isPending } = useRegisterCustomer();
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors },
  } = useForm<FormValues>({ resolver: zodResolver(schema), defaultValues: { fullName: '', email: '', phone: '', isStudent: false } });

  const message = (key?: string) => (key ? t(key as TextKey) : undefined);

  const onSubmit = handleSubmit(async ({ phone, ...values }) => {
    try {
      const customer = await submit({ ...values, phone: phone || undefined });
      if (!customer) return;
      toast.success(t('register.success', { name: customer.fullName }));
      onRegistered?.(customer);
    } catch (error) {
      if (error instanceof ApiError && error.message === 'email already exists') setError('email', { message: 'register.errDuplicate' }, { shouldFocus: true });
      else toast.error(apiErrorText(error, t));
    }
  });

  return (
    <form noValidate onSubmit={(event) => void onSubmit(event)} className="space-y-5">
      <Field label={t('register.fullName')} error={message(errors.fullName?.message)}>
        <input autoComplete="name" className="field" {...register('fullName')} />
      </Field>
      <Field label={t('register.email')} error={message(errors.email?.message)}>
        <input type="email" autoComplete="email" className="field" {...register('email')} />
      </Field>
      <Field label={t('register.phone')} hint={t('register.optional')} error={message(errors.phone?.message)}>
        <input type="tel" autoComplete="tel" className="field" {...register('phone')} />
      </Field>
      <label className="flex cursor-pointer gap-3 rounded-xl border border-line p-4 transition-colors hover:border-muted/50 has-checked:border-accent has-checked:bg-accent/10">
        <input type="checkbox" className="mt-0.5 size-5 accent-accent" {...register('isStudent')} />
        <span>
          <span className="block font-semibold">{t('register.student')}</span>
          <span className="text-sm text-muted">{t('register.studentText')}</span>
        </span>
      </label>
      <Button type="submit" busy={isPending} className="w-full">
        {t(isPending ? 'register.submitting' : 'register.submit')}
      </Button>
      <p className="text-sm text-muted">{t('register.hint')}</p>
    </form>
  );
}
