import credits from '../assets/photo-credits.json';
import { PageHeader } from '../components/common/ui';
import { useI18n } from '../i18n/context';

export function CreditsPage() {
  const { t } = useI18n();
  return (
    <div className="shell max-w-4xl pt-10">
      <PageHeader title={t('credits.title')} text={t('credits.text')} />
      <ul className="divide-y divide-line">
        {credits.map((credit) => (
          <li key={credit.file} className="flex items-center gap-4 py-4">
            <img src={`/images/${credit.file}`} alt="" loading="lazy" className="h-16 w-24 rounded-lg object-cover" />
            <div className="min-w-0">
              <a href={credit.page} target="_blank" rel="noreferrer" className="font-semibold break-words underline underline-offset-4 hover:text-lilac">
                {credit.title}
              </a>
              <p className="text-sm text-muted">
                {credit.author},{' '}
                <a href={credit.licenseUrl} target="_blank" rel="noreferrer" className="underline underline-offset-4">
                  {credit.license}
                </a>
              </p>
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
}
