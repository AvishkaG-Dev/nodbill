import { Card } from '@/components/ui/card'
import { formatDate, formatHours } from '@/lib/utils'
import type { ProjectTime } from '../types/time.types'
import { LevelLabel } from './HoursBar'

/** Hours left, when this person may see them, and working days left. */
export function TimeCards({ time }: { time: ProjectTime }) {
  const { plannedHours, usedHours, hoursLeft, hoursOver, workingDaysLeft, dueDate } = time
  if (hoursLeft === null && workingDaysLeft === null) return null
  return (
    <div className="grid gap-4 sm:grid-cols-2">
      {hoursLeft !== null && plannedHours !== null && usedHours !== null && (
        <Card>
          <p className="h1">{hoursLeft}</p>
          <p className="font-semibold">{hoursLeft === 1 ? 'hour left' : 'hours left'}</p>
          <p className="small text-muted">{usedHours} of {formatHours(plannedHours)} used{hoursOver !== null && hoursOver > 0 && `, ${formatHours(hoursOver)} over`}</p>
          <div className="mt-2 empty:hidden"><LevelLabel level={time.level} /></div>
        </Card>
      )}
      {workingDaysLeft !== null && dueDate !== null && (
        <Card>
          <p className="h1">{workingDaysLeft}</p>
          <p className="font-semibold">{workingDaysLeft === 1 ? 'working day left' : 'working days left'}</p>
          <p className="small text-muted">Due {formatDate(dueDate)}. Public holidays are not counted.</p>
        </Card>
      )}
    </div>
  )
}
