import { cn, initials, pick } from '@/lib/utils'

const personColors = ['bg-okbg text-ok', 'bg-waitbg text-wait', 'bg-infobg text-info', 'bg-badbg text-bad']
const agencyColors = ['bg-(--agency-1)', 'bg-(--agency-2)', 'bg-(--agency-3)', 'bg-(--agency-4)', 'bg-(--agency-5)']

// The name is always beside these, so screen readers skip them.
export const PersonAvatar = ({ name, className }: { name: string; className?: string }) => (
  <span aria-hidden="true" className={cn('grid size-8 shrink-0 place-items-center rounded-full text-xs font-bold', personColors[pick(name, personColors.length)], className)}>
    {initials(name)}
  </span>
)

export const LetterTile = ({ name }: { name: string }) => (
  <span aria-hidden="true" className={cn('grid size-11 shrink-0 place-items-center rounded-xl font-bold', personColors[pick(name, personColors.length)])}>
    {name.charAt(0).toUpperCase()}
  </span>
)

export const AgencyTile = ({ id, name }: { id: string; name: string }) => (
  <span aria-hidden="true" className={cn('grid size-10 shrink-0 place-items-center rounded-[10px] font-bold text-white', agencyColors[pick(id, agencyColors.length)])}>
    {name.charAt(0).toUpperCase()}
  </span>
)
