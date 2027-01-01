import { cn } from '@/lib/utils'

// The letter d. Mirrored, it is also the letter b.
const d = 'M77.3 7h3.4v17h-3.3v-1.6c-.8 1.3-2.1 1.9-3.7 1.9-3.1 0-5.1-2.6-5.1-6.35s2-6.35 5.1-6.35c1.6 0 2.9.6 3.6 1.8Zm-2.6 7.4c-3.7 0-3.7 7.1 0 7.1s3.7-7.1 0-7.1Z'

/** The Nodbill logo. The letters take the text color around them, so it works in light and dark mode. */
export const Logo = ({ className }: { className?: string }) => (
  <svg role="img" aria-label="Nodbill" viewBox="0 0 112 31" className={cn('h-[31px] w-auto shrink-0', className)}>
    <rect width="30" height="31" rx="9" fill="var(--logo-tile)" />
    <path d="M5.6 22V8h3.8l8.1 8.5 4.6-9 3.6 1.8L19 22h-3.7l-5.7-6.3V22Z" fill="var(--logo-mark)" />
    <g fill="currentColor" fillRule="evenodd">
      <path d="M39 24V8h3.2l7.4 10.2V8H53v16h-3.1l-7.5-10.3V24Z" />
      <path d="M61.1 11.6a6.1 6.35 0 1 0 0 12.7 6.1 6.35 0 1 0 0-12.7m0 2.8c3.7 0 3.7 7.1 0 7.1s-3.7-7.1 0-7.1Z" />
      <path d={d} />
      <path d={d} transform="translate(164 0) scale(-1 1)" />
      <circle cx="99.2" cy="8.55" r="1.85" />
      <path d="M97.5 12h3.4v12h-3.4ZM103 7h3.4v17H103Zm5.5 0h3.4v17h-3.4Z" />
    </g>
  </svg>
)
