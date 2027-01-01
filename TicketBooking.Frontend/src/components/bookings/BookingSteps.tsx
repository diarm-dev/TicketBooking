import { Check } from 'lucide-react';
import { useI18n } from '../../i18n/context';

const steps = ['event', 'seats', 'customer', 'confirm', 'payment', 'ticket'] as const;

export function BookingSteps({ current }: { current: (typeof steps)[number] }) {
  const { t } = useI18n();
  const active = steps.indexOf(current);
  return (
    <ol aria-label={t('step.label')} className="mb-8 grid grid-cols-6 gap-1.5 sm:gap-3">
      {steps.map((step, index) => (
        <li key={step} aria-current={index === active ? 'step' : undefined} className={index <= active ? 'text-ink' : 'text-muted'}>
          <span className={`block h-1 rounded-full ${index <= active ? 'bg-accent' : 'bg-line'}`} />
          <span className={`mt-2 items-center gap-1 text-sm font-semibold ${index === active ? 'flex whitespace-nowrap' : 'hidden sm:flex'}`}>
            {index < active && <Check className="size-4 text-lilac" aria-hidden />}
            {t(`step.${step}`)}
          </span>
        </li>
      ))}
    </ol>
  );
}
