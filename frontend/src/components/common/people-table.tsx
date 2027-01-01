import type { ReactNode } from 'react'

interface Column<T> {
  title: string
  /** For screen readers when the heading should not be seen. */
  hiddenTitle?: boolean
  cell: (row: T) => ReactNode
}

/** A table on wide screens and stacked rows on a phone. */
export function PeopleTable<T>({ label, columns, rows, rowKey }: { label: string; columns: Column<T>[]; rows: T[]; rowKey: (row: T) => string }) {
  return (
    <div className="overflow-hidden rounded-[18px] border border-line bg-surface">
      <table aria-label={label} className="w-full text-left max-sm:block">
        <thead className="small bg-bg text-muted max-sm:sr-only">
          <tr>
            {columns.map((column) => (
              <th key={column.title} scope="col" className="px-6 py-3 font-semibold">
                <span className={column.hiddenTitle ? 'sr-only' : undefined}>{column.title}</span>
              </th>
            ))}
          </tr>
        </thead>
        <tbody className="max-sm:block">
          {rows.map((row) => (
            <tr key={rowKey(row)} className="border-t border-line max-sm:grid max-sm:gap-2 max-sm:p-4">
              {columns.map((column, index) => (
                <td key={column.title} className="px-6 py-3.5 empty:hidden max-sm:flex max-sm:justify-between max-sm:gap-4 max-sm:p-0 max-sm:text-right max-sm:first:text-left">
                  {index > 0 && !column.hiddenTitle && <span aria-hidden="true" className="small text-muted sm:hidden">{column.title}</span>}
                  {column.cell(row)}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
