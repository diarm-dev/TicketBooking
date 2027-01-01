import type { ReactElement, ReactNode } from 'react';
import { cloneElement, useId } from 'react';

interface ControlProps {
  id?: string;
  'aria-invalid'?: boolean;
  'aria-describedby'?: string;
}

/** Connects a label, its input and the error message for assistive technology. */
export function Field({ label, hint, error, children }: { label: string; hint?: string; error?: string; children: ReactElement<ControlProps> }): ReactNode {
  const id = useId();
  return (
    <div>
      <label htmlFor={id} className="mb-1.5 block font-semibold">
        {label} {hint && <span className="font-normal text-muted">({hint})</span>}
      </label>
      {cloneElement(children, { id, 'aria-invalid': !!error, 'aria-describedby': error ? `${id}-error` : undefined })}
      {error && (
        <p id={`${id}-error`} role="alert" className="mt-1.5 text-sm text-[#fca5a5]">
          {error}
        </p>
      )}
    </div>
  );
}
