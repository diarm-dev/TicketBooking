import { ChevronDown, Plus, Trash2, UserRound } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { Link } from 'react-router';
import { toast } from 'sonner';
import { useActiveCustomer, useCustomer } from '../../hooks/useApi';
import { useI18n } from '../../i18n/context';
import { session, useSession } from '../../services/session';
import { ConfirmDialog } from '../common/ConfirmDialog';
import { ButtonLink } from '../common/ui';

function CustomerOption({ id, onSelect }: { id: string; onSelect: () => void }) {
  const { activeCustomerId } = useSession();
  const { data } = useCustomer(id);
  if (!data) return null;
  return (
    <button
      type="button"
      aria-pressed={id === activeCustomerId}
      onClick={() => {
        session.selectCustomer(id);
        onSelect();
      }}
      className="w-full rounded-xl px-3 py-2.5 text-left hover:bg-raised aria-pressed:bg-raised"
    >
      <span className="block truncate font-semibold">{data.fullName}</span>
      <span className="block truncate text-sm text-muted">{data.email}</span>
    </button>
  );
}

export function CustomerMenu() {
  const { t } = useI18n();
  const { customerIds } = useSession();
  const { data: customer } = useActiveCustomer();
  const [open, setOpen] = useState(false);
  const [clearing, setClearing] = useState(false);
  const root = useRef<HTMLDivElement>(null);

  useEffect(() => {
    if (!open) return;
    const onPointer = (event: PointerEvent) => !root.current?.contains(event.target as Node) && setOpen(false);
    const onKey = (event: KeyboardEvent) => event.key === 'Escape' && setOpen(false);
    document.addEventListener('pointerdown', onPointer);
    document.addEventListener('keydown', onKey);
    return () => {
      document.removeEventListener('pointerdown', onPointer);
      document.removeEventListener('keydown', onKey);
    };
  }, [open]);

  if (!customer)
    return (
      <ButtonLink to="/register" className="min-h-11 px-4">
        {t('nav.register')}
      </ButtonLink>
    );

  return (
    <div ref={root} className="relative">
      <button
        type="button"
        aria-expanded={open}
        aria-label={`${t('session.title')}: ${customer.fullName}`}
        onClick={() => setOpen(!open)}
        className="flex min-h-11 items-center gap-2 rounded-xl border border-line bg-raised/70 px-3 font-semibold hover:border-muted/60"
      >
        <UserRound className="size-5 text-lilac" aria-hidden />
        <span className="hidden max-w-32 truncate sm:block">{customer.fullName.split(' ')[0]}</span>
        <ChevronDown className="size-4 text-muted" aria-hidden />
      </button>
      {open && (
        <div className="panel absolute right-0 mt-2 w-76 p-3 shadow-2xl shadow-black/50">
          <p className="px-3 pt-1 font-bold">{t('session.title')}</p>
          <p className="px-3 pt-1 pb-3 text-sm text-muted">{t('session.note')}</p>
          <div className="max-h-64 overflow-y-auto">
            {customerIds.map((id) => (
              <CustomerOption key={id} id={id} onSelect={() => setOpen(false)} />
            ))}
          </div>
          <div className="mt-2 border-t border-line pt-2">
            <Link to="/register" onClick={() => setOpen(false)} className="flex min-h-11 items-center gap-2 rounded-xl px-3 hover:bg-raised">
              <Plus className="size-4" aria-hidden /> {t('session.add')}
            </Link>
            <button type="button" onClick={() => setClearing(true)} className="flex min-h-11 w-full items-center gap-2 rounded-xl px-3 text-[#fca5a5] hover:bg-raised">
              <Trash2 className="size-4" aria-hidden /> {t('session.clear')}
            </button>
          </div>
        </div>
      )}
      <ConfirmDialog
        open={clearing}
        title={t('session.clearTitle')}
        confirmLabel={t('session.clear')}
        cancelLabel={t('close')}
        onClose={() => setClearing(false)}
        onConfirm={() => {
          setClearing(false);
          setOpen(false);
          session.clear();
          toast.success(t('session.cleared'));
        }}
      >
        {t('session.clearText')}
      </ConfirmDialog>
    </div>
  );
}
