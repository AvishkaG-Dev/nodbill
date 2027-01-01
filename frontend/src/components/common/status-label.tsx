import { cn } from '@/lib/utils'

const tones = { ok: 'bg-okbg text-ok', wait: 'bg-waitbg text-wait', quiet: 'bg-quiet text-ink', info: 'bg-infobg text-info', bad: 'bg-badbg text-bad' }
export type Tone = keyof typeof tones

export const StatusLabel = ({ tone, children }: { tone: Tone; children: string }) => (
  <span className={cn('small inline-flex items-center gap-1.5 rounded-full px-2.5 py-0.5 font-semibold', tones[tone])}>
    <span aria-hidden="true" className="size-1.5 rounded-full bg-current" />
    {children}
  </span>
)
