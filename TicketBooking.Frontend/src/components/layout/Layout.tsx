import { useEffect } from 'react';
import { Link, Outlet, useLocation } from 'react-router';
import { Toaster } from 'sonner';
import { useI18n } from '../../i18n/context';
import { Header } from './Header';
import { Logo } from './Logo';

export function Layout() {
  const { t } = useI18n();
  const { pathname } = useLocation();

  useEffect(() => {
    window.scrollTo(0, 0);
  }, [pathname]);

  return (
    <div className="flex min-h-dvh flex-col">
      <a href="#content" className="sr-only focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-50 focus:rounded-lg focus:bg-accent focus:px-4 focus:py-2">
        {t('skip')}
      </a>
      <Header />
      <main id="content" key={pathname} tabIndex={-1} className="flex-1 animate-page outline-none">
        <Outlet />
      </main>
      <footer className="mt-20 print:hidden border-t border-line/70">
        <div className="shell flex flex-wrap items-center justify-between gap-x-8 gap-y-4 py-8 text-sm text-muted">
          <div className="text-ink">
            <Logo />
            <p className="mt-2 text-muted">{t('slogan')}</p>
          </div>
          <div className="max-w-md sm:text-right">
            <p>{t('footer.project')}</p>
            <Link to="/credits" className="inline-block py-1 underline underline-offset-4 hover:text-ink">
              {t('footer.credits')}
            </Link>
          </div>
        </div>
      </footer>
      <Toaster theme="dark" position="top-right" offset={88} mobileOffset={{ top: 84 }} toastOptions={{ style: { background: '#1d2640', borderColor: '#27314c', color: '#f8fafc', fontFamily: 'inherit', fontSize: 15 } }} />
    </div>
  );
}
