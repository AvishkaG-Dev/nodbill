import { Check, Moon } from 'lucide-react'
import { DropdownMenu } from 'radix-ui'
import { useTheme, type Theme } from '@/providers/theme-provider'

const choices: [Theme, string][] = [['light', 'Light'], ['dark', 'Dark'], ['system', 'Same as my device']]

export function ThemeMenu() {
  const { theme, setTheme } = useTheme()
  return (
    <DropdownMenu.Root>
      <DropdownMenu.Trigger aria-label="Colors" className="grid size-11 place-items-center rounded-xl hover:bg-quiet">
        <Moon aria-hidden="true" size={19} />
      </DropdownMenu.Trigger>
      <DropdownMenu.Portal>
        <DropdownMenu.Content align="end" className="z-50 min-w-56 rounded-xl border border-line bg-surface p-1.5 shadow-xl">
          <DropdownMenu.RadioGroup value={theme} onValueChange={(value) => setTheme(value as Theme)}>
            {choices.map(([value, label]) => (
              <DropdownMenu.RadioItem key={value} value={value} className="flex min-h-11 items-center justify-between rounded-lg px-3 outline-none data-highlighted:bg-quiet">
                {label}
                <DropdownMenu.ItemIndicator><Check aria-hidden="true" size={18} /></DropdownMenu.ItemIndicator>
              </DropdownMenu.RadioItem>
            ))}
          </DropdownMenu.RadioGroup>
        </DropdownMenu.Content>
      </DropdownMenu.Portal>
    </DropdownMenu.Root>
  )
}
