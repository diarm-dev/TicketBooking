import { Menu, Search, X } from 'lucide-react';
import { useState } from 'react';
import { Link, NavLink, useNavigate } from 'react-router';
import { useI18n } from '../../i18n/context';
import type { TextKey } from '../../i18n/dictionary';
import { CustomerMenu } from './CustomerMenu';
import { Logo } from './Logo';

const links: { to: string; key: TextKey }[] = [
  { to: '/', key: 'nav.home' },
  { to: '/events', key: 'nav.events' },
  { to: '/bookings', key: 'nav.bookings' },
  { to: '/tickets', key: 'nav.tickets' },
  { to: '/management', key: 'nav.management' },
];

function SearchForm({ className, onDone }: { className: string; onDone?: () => void }) {
  const { t } = useI18n();
  const navigate = useNavigate();
  return (
    <form
      role="search"
      className={`relative ${className}`}
      action={(data) => {
        const query = String(data.get('q') ?? '').trim();
        void navigate(query ? `/events?q=${encodeURIComponent(query)}` : '/events');
        onDone?.();
      }}
    >
      <Search className="pointer-events-none absolute top-1/2 left-3.5 size-4 -translate-y-1/2 text-muted" aria-hidden />
      <input name="q" type="search" aria-label={t('events.searchShort')} placeholder={t('events.searchShort')} className="field h-11 pl-10 text-sm" />
    </form>
  );
}

export function Header() {
  const { t, language, setLanguage } = useI18n();
  const [open, setOpen] = useState(false);

  const navLinks = (className: string) =>
    links.map(({ to, key }) => (
      <NavLink key={to} to={to} end={to === '/'} onClick={() => setOpen(false)} className={className}>
        {t(key)}
      </NavLink>
    ));

  return (
    <header className="sticky top-0 print:hidden z-40 border-b border-line/70 bg-night/85 backdrop-blur-md">
      <div className="shell flex h-18 items-center gap-3">
        <Link to="/" aria-label="TicketBooking" className="mr-auto rounded-lg xl:mr-4">
          <Logo />
        </Link>
        <nav aria-label={t('nav.main')} className="mr-auto hidden items-center xl:flex">
          {navLinks('rounded-lg px-3 py-2.5 text-[15px] font-medium text-muted transition-colors hover:text-ink aria-[current=page]:text-ink')}
        </nav>
        <SearchForm className="hidden w-52 lg:block" />
        <button
          type="button"
          aria-label={t('nav.language')}
          onClick={() => setLanguage(language === 'sq' ? 'en' : 'sq')}
          className="hidden size-11 rounded-xl text-sm font-bold text-muted hover:text-ink sm:block"
        >
          {language === 'sq' ? 'EN' : 'SQ'}
        </button>
        <CustomerMenu />
        <button type="button" aria-expanded={open} aria-controls="mobile-menu" aria-label={t(open ? 'nav.close' : 'nav.menu')} onClick={() => setOpen(!open)} className="grid size-11 place-items-center rounded-xl xl:hidden">
          {open ? <X aria-hidden /> : <Menu aria-hidden />}
        </button>
      </div>
      {open && (
        <div id="mobile-menu" className="shell border-t border-line/70 py-4 xl:hidden">
          <SearchForm className="mb-3 lg:hidden" onDone={() => setOpen(false)} />
          <nav aria-label={t('nav.main')} className="grid">
            {navLinks('flex min-h-12 items-center rounded-xl px-3 font-semibold text-muted aria-[current=page]:bg-raised aria-[current=page]:text-ink')}
          </nav>
          <button type="button" onClick={() => setLanguage(language === 'sq' ? 'en' : 'sq')} className="flex min-h-12 w-full items-center rounded-xl px-3 font-semibold text-muted sm:hidden">
            {language === 'sq' ? 'English' : 'Shqip'}
          </button>
        </div>
      )}
    </header>
  );
}
