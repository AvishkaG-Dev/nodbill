import { cva, type VariantProps } from 'class-variance-authority'
import { Slot } from 'radix-ui'
import type { ComponentProps } from 'react'
import { cn } from '@/lib/utils'

const styles = cva(
  'inline-flex min-h-12 items-center justify-center gap-2 rounded-xl border px-5 text-center transition-colors disabled:opacity-60 aria-disabled:opacity-60',
  {
    variants: {
      variant: {
        main: 'border-act bg-act text-on hover:border-acth hover:bg-acth',
        second: 'border-edge bg-surface text-ink hover:bg-quiet',
        danger: 'border-bad bg-surface text-bad hover:bg-badbg',
      },
      size: { normal: '', small: 'min-h-11 px-3.5' },
    },
    defaultVariants: { variant: 'main', size: 'normal' },
  },
)

interface Props extends ComponentProps<'button'>, VariantProps<typeof styles> {
  asChild?: boolean
  pending?: boolean
}

export function Button({ asChild, pending, variant, size, className, disabled, type = 'button', ...props }: Props) {
  const Tag = asChild ? Slot.Root : 'button'
  return <Tag className={cn(styles({ variant, size }), className)} {...(asChild ? {} : { type, disabled: disabled || pending, 'aria-busy': pending })} {...props} />
}
