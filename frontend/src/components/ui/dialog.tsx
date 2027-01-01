import { X } from 'lucide-react'
import { Dialog as Radix } from 'radix-ui'
import type { ReactNode } from 'react'

interface Props {
  title: string
  description?: string
  agency: string
  onClose: () => void
  children: ReactNode
}

/** Radix keeps the focus inside, closes on Escape and gives the focus back. */
export function Dialog({ title, description, agency, onClose, children }: Props) {
  return (
    <Radix.Root open onOpenChange={(open) => !open && onClose()}>
      <Radix.Portal>
        <Radix.Overlay className="fixed inset-0 z-40 grid place-items-center overflow-y-auto bg-shade p-4 backdrop-blur-[2px]">
          <Radix.Content
            {...(description ? {} : { 'aria-describedby': undefined })}
            className="relative w-full max-w-[580px] rounded-[20px] bg-surface p-7 shadow-2xl max-sm:p-5"
          >
            <div className="mb-5 flex items-center justify-between gap-4">
              <p className="small font-bold text-act">
                Nodbill <span aria-hidden="true">&nbsp;/&nbsp;</span> {agency}
              </p>
              <Radix.Close aria-label="Close" className="grid size-11 place-items-center rounded-xl border border-edge hover:bg-quiet">
                <X aria-hidden="true" size={18} />
              </Radix.Close>
            </div>
            <Radix.Title className="h1">{title}</Radix.Title>
            {description && <Radix.Description className="mt-1 text-muted">{description}</Radix.Description>}
            <div className="mt-5">{children}</div>
          </Radix.Content>
        </Radix.Overlay>
      </Radix.Portal>
    </Radix.Root>
  )
}
