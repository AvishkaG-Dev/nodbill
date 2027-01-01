import { useMutation, useQueryClient } from '@tanstack/react-query'
import { toast } from 'sonner'
import { PeopleTable } from '@/components/common/people-table'
import { ErrorNote } from '@/components/common/states'
import { Button } from '@/components/ui/button'
import { formatDate, formatHours } from '@/lib/utils'
import { removeTime } from '../api/time.api'
import { workKey } from '../queries/time.queries'
import type { TimeEntry } from '../types/time.types'

interface Props {
  organizationId: string
  label: string
  entries: TimeEntry[]
  /** The column that tells entries apart on this page. */
  show?: 'person' | 'project'
}

export function EntryTable({ organizationId, label, entries, show }: Props) {
  const client = useQueryClient()
  const remove = useMutation({
    mutationFn: (entry: TimeEntry) => removeTime(organizationId, entry.id),
    onSuccess: () => toast.success('The hours were removed'),
    onSettled: () => client.invalidateQueries({ queryKey: workKey(organizationId) }),
  })
  return (
    <div className="grid gap-3">
      <ErrorNote error={remove.error} />
      <PeopleTable label={label} rows={entries} rowKey={(entry) => entry.id} columns={[
        { title: 'Work', cell: (entry) => <span className="wrap-anywhere"><span className="font-semibold">{entry.work}</span>{entry.note && <span className="small block text-muted">{entry.note}</span>}</span> },
        ...(show === 'person' ? [{ title: 'Person', cell: (entry: TimeEntry) => <span className="wrap-anywhere">{entry.person}</span> }] : []),
        ...(show === 'project' ? [{ title: 'Project', cell: (entry: TimeEntry) => <span className="wrap-anywhere">{entry.projectName}</span> }] : []),
        { title: 'Date', cell: (entry) => formatDate(entry.date) },
        { title: 'Hours', cell: (entry) => formatHours(entry.hours) },
        { title: 'Remove', hiddenTitle: true, cell: (entry) => entry.canRemove && (
          <Button variant="second" size="small" pending={remove.isPending && remove.variables.id === entry.id} aria-label={`Remove ${formatHours(entry.hours)} on ${formatDate(entry.date)} from ${entry.work}`} onClick={() => remove.mutate(entry)}>Remove</Button>
        ) },
      ]} />
      <p className="small text-muted">To correct an entry, remove it and add it again.{entries.length === 200 && ' These are the newest 200.'}</p>
    </div>
  )
}
