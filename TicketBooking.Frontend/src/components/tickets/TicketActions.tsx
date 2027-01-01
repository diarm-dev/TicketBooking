import { Download, Printer } from 'lucide-react';
import { useState } from 'react';
import { toast } from 'sonner';
import { useI18n } from '../../i18n/context';
import { downloadTicketPdf } from '../../services/ticketPdf';
import { Button } from '../common/ui';
import type { TicketDetails } from './TicketCard';

export function TicketActions({ tickets }: { tickets: TicketDetails[] }) {
  const { t, language } = useI18n();
  const [busy, setBusy] = useState(false);

  const download = async () => {
    setBusy(true);
    try {
      await downloadTicketPdf(tickets, t, language);
    } catch {
      toast.error(t('ticket.pdfError'));
    } finally {
      setBusy(false);
    }
  };

  return (
    <>
      <Button busy={busy} onClick={() => void download()}>
        {!busy && <Download className="size-5" aria-hidden />}
        {t(busy ? 'ticket.pdfBusy' : 'ticket.pdf')}
      </Button>
      <Button variant="secondary" onClick={() => window.print()}>
        <Printer className="size-5" aria-hidden /> {t('ticket.print')}
      </Button>
    </>
  );
}
