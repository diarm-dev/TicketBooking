import { useCallback, useEffect, useMemo, useState, type ReactNode } from 'react';
import { I18nContext, type Translate } from './context';
import { dictionary, type Language } from './dictionary';

const STORAGE_KEY = 'ticketbooking.language';

export function I18nProvider({ children }: { children: ReactNode }) {
  const [language, setLanguage] = useState<Language>(() => (localStorage.getItem(STORAGE_KEY) === 'en' ? 'en' : 'sq'));

  useEffect(() => {
    localStorage.setItem(STORAGE_KEY, language);
    document.documentElement.lang = language;
  }, [language]);

  const t = useCallback<Translate>(
    (key, values) => dictionary[language][key].replace(/\{(\w+)\}/g, (match, name: string) => String(values?.[name] ?? match)),
    [language],
  );

  const value = useMemo(() => ({ language, setLanguage, t }), [language, t]);
  return <I18nContext value={value}>{children}</I18nContext>;
}
