export function Logo() {
  return (
    <span className="flex items-center gap-2.5 text-lg font-extrabold tracking-tight">
      <svg viewBox="0 0 32 32" className="size-9" aria-hidden>
        <rect width="32" height="32" rx="9" className="fill-accent" />
        <path d="M7 11.5A1.5 1.5 0 0 1 8.5 10h15a1.5 1.5 0 0 1 1.5 1.5v2a2.5 2.5 0 0 0 0 5v2a1.5 1.5 0 0 1-1.5 1.5h-15A1.5 1.5 0 0 1 7 20.5v-2a2.5 2.5 0 0 0 0-5z" fill="#fff" />
        <path d="M18.5 12.5v7" className="stroke-accent" strokeWidth="1.6" strokeDasharray="1.8 1.4" />
      </svg>
      TicketBooking
    </span>
  );
}
