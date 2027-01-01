import { useNavigate } from 'react-router';
import { CustomerForm } from '../components/bookings/CustomerForm';
import { PageHeader } from '../components/common/ui';
import { useI18n } from '../i18n/context';

export function RegisterPage() {
  const { t } = useI18n();
  const navigate = useNavigate();
  return (
    <div className="shell pt-10">
      <div className="grid overflow-hidden rounded-card border border-line lg:grid-cols-2">
        <img src="/images/concert-crowd.webp" alt="" className="hidden size-full object-cover lg:block" />
        <div className="bg-card p-6 sm:p-10">
          <PageHeader title={t('register.title')} text={t('register.text')} />
          <CustomerForm onRegistered={() => void navigate('/events')} />
        </div>
      </div>
    </div>
  );
}
