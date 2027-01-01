import QRCode from 'qrcode';
import type { TicketDetails } from '../components/tickets/TicketCard';
import type { Translate } from '../i18n/context';
import type { Language } from '../i18n/dictionary';
import { eventImage } from '../utils/eventImages';
import { formatDate, formatTime, shortId } from '../utils/format';

/** The built-in PDF fonts cover only Latin-1 (ë and ç are fine, š or č are not). */
const latin1 = (text: string) =>
  text.replace(/[^\x20-\xff]/g, (char) => char.normalize('NFD').replace(/\p{Diacritic}/gu, '').replace(/[^\x20-\xff]/g, '?'));

async function imageAsJpeg(url: string, ratio: number): Promise<string> {
  const image = new Image();
  image.src = url;
  await image.decode();
  const canvas = document.createElement('canvas');
  canvas.width = 1200;
  canvas.height = Math.round(canvas.width / ratio);
  const scale = Math.max(canvas.width / image.width, canvas.height / image.height);
  const [width, height] = [image.width * scale, image.height * scale];
  canvas.getContext('2d')!.drawImage(image, (canvas.width - width) / 2, (canvas.height - height) / 2, width, height);
  return canvas.toDataURL('image/jpeg', 0.85);
}

export async function createTicketPdf(tickets: TicketDetails[], t: Translate, language: Language) {
  // jsPDF is large and needed only for a download.
  const { jsPDF } = await import('jspdf');
  const pdf = new jsPDF({ unit: 'mm', format: 'a4' });
  const left = 15;
  const width = 180;
  const imageHeight = 62;

  for (const [index, { ticket, booking, event, seat, customer }] of tickets.entries()) {
    if (index > 0) pdf.addPage();
    const text = (value: string, x: number, y: number, size: number, bold: boolean, color: string, maxWidth?: number) => {
      pdf.setFont('helvetica', bold ? 'bold' : 'normal').setFontSize(size).setTextColor(color);
      pdf.text(maxWidth ? (pdf.splitTextToSize(latin1(value), maxWidth) as string[]) : latin1(value), x, y);
    };

    text('TicketBooking', left, 18, 15, true, '#7c3aed');
    pdf.addImage(await imageAsJpeg(eventImage(event), width / imageHeight), 'JPEG', left, 24, width, imageHeight);
    text(event.name, left, 98, 22, true, '#0f1524', width);
    text(t(`type.${event.type}`), left, 114, 11, false, '#5b6478');

    const details: [string, string][] = [
      [t('event.date'), formatDate(event.date, language)],
      [t('event.time'), formatTime(event.date)],
      [t('event.venue'), event.venue],
      [t('ticket.seat'), `${seat.number}, ${seat.category}`],
      [t('ticket.holder'), customer.fullName],
      [t('ticket.booking'), shortId(booking.id)],
    ];
    details.forEach(([label, value], i) => {
      const x = left + (i % 2) * 56;
      const y = 128 + Math.floor(i / 2) * 19;
      text(label, x, y, 9, false, '#5b6478');
      text(value, x, y + 6, 12, true, '#0f1524', 52);
    });

    pdf.setDrawColor('#c4cad6').setLineDashPattern([2, 2], 0).line(132, 122, 132, 186).setLineDashPattern([], 0);

    const { modules } = QRCode.create(ticket.code, { errorCorrectionLevel: 'M' });
    const cell = 44 / modules.size;
    pdf.setFillColor('#080b14');
    for (let y = 0; y < modules.size; y++)
      for (let x = 0; x < modules.size; x++) if (modules.get(y, x)) pdf.rect(142 + x * cell, 122 + y * cell, cell + 0.02, cell + 0.02, 'F');
    text(ticket.code, 142, 175, 15, true, '#0f1524');
    text(t('ticket.paid', { method: t(`pay.${booking.paymentMethod ?? 'Card'}`) }), 142, 182, 10, false, '#166534');

    text(t('ticket.demo'), left, 200, 9, false, '#5b6478', width);
    text(t('pay.simulated'), left, 210, 9, false, '#5b6478', width);
  }
  return pdf;
}

export async function downloadTicketPdf(tickets: TicketDetails[], t: Translate, language: Language): Promise<void> {
  const pdf = await createTicketPdf(tickets, t, language);
  await pdf.save(`TicketBooking-${shortId(tickets[0].booking.id)}.pdf`, { returnPromise: true });
}
