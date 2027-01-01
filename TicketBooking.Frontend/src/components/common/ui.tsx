import { AlertTriangle, LoaderCircle, type LucideIcon } from 'lucide-react';
import type { ButtonHTMLAttributes, ReactNode } from 'react';
import { Link, type LinkProps } from 'react-router';
import { useI18n } from '../../i18n/context';
import { apiErrorText } from '../../i18n/apiErrorText';
import type { BookingStatus, EventType } from '../../types/api';

type Variant = 'primary' | 'secondary' | 'quiet' | 'danger';

const base =
  'inline-flex min-h-12 items-center justify-center gap-2 rounded-xl px-5 text-[15px] font-semibold transition-colors disabled:opacity-50';
const variants: Record<Variant, string> = {
  primary: 'bg-accent text-white enabled:hover:bg-accent-hover [a&]:hover:bg-accent-hover',
  secondary: 'border border-line bg-raised/70 text-ink enabled:hover:border-muted/60 [a&]:hover:border-muted/60',
  quiet: 'px-3 text-muted enabled:hover:text-ink [a&]:hover:text-ink',
  danger: 'bg-[#dc2626] text-white enabled:hover:bg-[#b91c1c]',
};

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: Variant;
  busy?: boolean;
}

export function Button({ variant = 'primary', busy = false, className = '', children, disabled, type = 'button', ...rest }: ButtonProps) {
  return (
    <button type={type} disabled={disabled || busy} aria-busy={busy} className={`${base} ${variants[variant]} ${className}`} {...rest}>
      {busy && <LoaderCircle className="size-5 animate-spin" aria-hidden />}
      {children}
    </button>
  );
}

export function ButtonLink({ variant = 'primary', className = '', ...rest }: LinkProps & { variant?: Variant }) {
  return <Link className={`${base} ${variants[variant]} ${className}`} {...rest} />;
}

const typeColors: Record<EventType, string> = {
  Concert: 'bg-[#5b21b6] text-white',
  Conference: 'bg-[#155e75] text-white',
  Match: 'bg-[#166534] text-white',
};

export function TypeBadge({ type }: { type: EventType }) {
  const { t } = useI18n();
  return <span className={`inline-block rounded-full px-3 py-1 text-xs font-bold ${typeColors[type]}`}>{t(`type.${type}`)}</span>;
}

const statusColors: Record<BookingStatus, string> = {
  Pending: 'bg-warn/15 text-[#fbbf24]',
  Paid: 'bg-ok/15 text-[#4ade80]',
  Cancelled: 'bg-bad/15 text-[#fca5a5]',
};

export function StatusBadge({ status }: { status: BookingStatus }) {
  const { t } = useI18n();
  return <span className={`inline-block rounded-full px-3 py-1 text-xs font-bold ${statusColors[status]}`}>{t(`status.${status}`)}</span>;
}

export function Skeleton({ className }: { className: string }) {
  return <div className={`animate-pulse rounded-card bg-card ${className}`} />;
}

export function LoadingRegion({ children }: { children: ReactNode }) {
  const { t } = useI18n();
  return (
    <div role="status" aria-label={t('loading')}>
      {children}
    </div>
  );
}

export function EmptyState({ icon: Icon, title, text, children }: { icon: LucideIcon; title: string; text: string; children?: ReactNode }) {
  return (
    <div className="panel flex flex-col items-center px-6 py-14 text-center">
      <Icon className="mb-4 size-10 text-lilac" strokeWidth={1.5} aria-hidden />
      <h2 className="text-xl font-bold">{title}</h2>
      <p className="mt-2 mb-6 max-w-md text-muted">{text}</p>
      <div className="flex flex-wrap justify-center gap-3">{children}</div>
    </div>
  );
}

export function ErrorState({ error, onRetry }: { error: unknown; onRetry?: () => void }) {
  const { t } = useI18n();
  return (
    <div role="alert">
      <EmptyState icon={AlertTriangle} title={t('error.title')} text={apiErrorText(error, t)}>
        {onRetry ? <Button onClick={onRetry}>{t('error.retry')}</Button> : <ButtonLink to="/events">{t('event.back')}</ButtonLink>}
      </EmptyState>
    </div>
  );
}

export function PageHeader({ title, text, children }: { title: string; text?: string; children?: ReactNode }) {
  return (
    <header className="mb-8 flex flex-wrap items-end justify-between gap-4">
      <div>
        <h1 className="text-3xl font-extrabold tracking-tight sm:text-4xl">{title}</h1>
        {text && <p className="mt-2 max-w-2xl text-muted">{text}</p>}
      </div>
      {children}
    </header>
  );
}
