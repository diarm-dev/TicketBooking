import { useEffect, useId, useRef, type ReactNode } from 'react';
import { Button } from './ui';

interface Props {
  open: boolean;
  title: string;
  confirmLabel: string;
  busyLabel?: string;
  cancelLabel: string;
  busy?: boolean;
  onConfirm: () => void;
  onClose: () => void;
  children: ReactNode;
}

/** The native dialog traps focus, closes with Escape and returns focus to the button that opened it. */
export function ConfirmDialog({ open, title, confirmLabel, busyLabel, cancelLabel, busy = false, onConfirm, onClose, children }: Props) {
  const ref = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const dialog = ref.current!;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);

  return (
    <dialog
      ref={ref}
      aria-labelledby={titleId}
      onClose={onClose}
      onCancel={(event) => busy && event.preventDefault()}
      className="panel m-auto max-h-[90dvh] w-[calc(100%-2rem)] max-w-lg overflow-y-auto p-6 text-ink sm:p-8"
    >
      {open && (
        <>
          <h2 id={titleId} className="text-2xl font-bold">
            {title}
          </h2>
          <div className="mt-3 text-muted">{children}</div>
          <div className="mt-7 flex flex-col-reverse gap-3 sm:flex-row sm:justify-end">
            <Button variant="secondary" onClick={onClose} disabled={busy}>
              {cancelLabel}
            </Button>
            <Button variant="danger" onClick={onConfirm} busy={busy}>
              {busy ? (busyLabel ?? confirmLabel) : confirmLabel}
            </Button>
          </div>
        </>
      )}
    </dialog>
  );
}
