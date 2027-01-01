import type { ReactNode } from 'react'
import { Hills } from '@/assets/hills'
import { Logo } from '@/assets/logo'

/** The picture beside every page a person sees before opening an agency. */
export const SplitLayout = ({ children }: { children: ReactNode }) => (
  <div className="grid min-h-dvh lg:grid-cols-2 max-lg:grid-rows-[220px_1fr]">
    <header className="relative overflow-hidden bg-hero text-white">
      <Hills className="absolute inset-0 size-full" />
      <div className="relative grid gap-6 p-6 lg:p-14">
        <Logo className="lg:h-9" />
        <strong className="max-w-[11ch] text-[28px] leading-[1.12] tracking-[-0.03em] lg:text-[46px]">Get the nod. Then send the bill.</strong>
      </div>
    </header>
    <main className="mx-auto grid w-full max-w-[428px] content-center gap-6 px-6 py-10 max-lg:content-start">{children}</main>
  </div>
)
