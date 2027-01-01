import { Compass } from 'lucide-react';
import { ButtonLink, EmptyState } from '../components/common/ui';
import { useI18n } from '../i18n/context';

export function NotFoundPage() {
  const { t } = useI18n();
  return (
    <div className="shell pt-10">
      <EmptyState icon={Compass} title={t('error.page')} text={t('error.pageText')}>
        <ButtonLink to="/">{t('nav.home')}</ButtonLink>
      </EmptyState>
    </div>
  );
}
