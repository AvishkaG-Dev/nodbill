import type { ReactNode } from 'react'
import { StatusLabel } from '@/components/common/status-label'
import { formatHours } from '@/lib/utils'
import type { HoursLevel } from '../types/time.types'

/** Words first: the color alone never carries the warning. */
export const LevelLabel = ({ level }: { level: HoursLevel | null }) =>
  level === 'low' ? <StatusLabel tone="wait">Running low</StatusLabel> : level === 'full' ? <StatusLabel tone="wait">No hours left</StatusLabel> : level === 'over' ? <StatusLabel tone="bad">Over the agreed hours</StatusLabel> : null

/** Used hours against planned hours. The text says the same as the bar. */
export const HoursBar = ({ name, used, planned, children }: { name: ReactNode; used: number; planned: number | null; children?: ReactNode }) => (
  <div>
    <div className="flex flex-wrap items-baseline justify-between gap-x-4">
      <div className="min-w-0 wrap-anywhere">{name}</div>
      <p>{planned === null ? formatHours(used) : <><strong>{used}</strong> of {formatHours(planned)}</>}</p>
    </div>
    {planned !== null && (
      <div aria-hidden="true" className="mt-1.5 h-2.5 overflow-hidden rounded bg-quiet">
        <div className={used > planned ? 'h-full bg-bad' : 'h-full rounded bg-act'} style={{ width: `${Math.min(100, (used / planned) * 100)}%` }} />
      </div>
    )}
    {children}
  </div>
)
