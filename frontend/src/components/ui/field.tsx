import { useId, type ComponentProps, type ReactNode } from 'react'

export const inputStyle =
  'min-h-12 w-full rounded-xl border border-edge bg-surface px-3 text-ink aria-invalid:border-bad'

export const fileInputStyle = `${inputStyle} py-2 file:mr-3 file:cursor-pointer file:rounded-lg file:border file:border-solid file:border-edge file:bg-quiet file:px-3 file:py-1 file:text-ink`

interface Props {
  label: string
  help?: string | undefined
  error?: string | undefined
  children: (props: Pick<ComponentProps<'input'>, 'id' | 'aria-describedby' | 'aria-invalid'>) => ReactNode
}

export function Field({ label, help, error, children }: Props) {
  const id = useId()
  const noteId = `${id}-note`
  return (
    <div className="grid gap-1.5">
      <label htmlFor={id} className="font-semibold">{label}</label>
      {children({ id, 'aria-describedby': error || help ? noteId : undefined, 'aria-invalid': error ? true : undefined })}
      {(error || help) && <p id={noteId} role={error ? 'alert' : undefined} className={error ? 'small text-bad' : 'small text-muted'}>{error ?? help}</p>}
    </div>
  )
}

export const Checkbox = ({ label, ...props }: ComponentProps<'input'> & { label: string }) => (
  <label className="flex min-h-11 cursor-pointer items-center gap-2.5">
    <input type="checkbox" className="size-5 accent-act" {...props} />
    {label}
  </label>
)
