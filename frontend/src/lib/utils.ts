import { clsx, type ClassValue } from 'clsx'
import { format, parseISO } from 'date-fns'
import { twMerge } from 'tailwind-merge'

export const cn = (...values: ClassValue[]) => twMerge(clsx(values))

export const initials = (name: string) =>
  name.split(/\s+/).filter(Boolean).slice(0, 2).map((word) => word.charAt(0)).join('').toUpperCase()

/** 2027-02-26 becomes 26 Feb 2027. */
export const formatDate = (iso: string) => format(parseISO(iso), 'd MMM yyyy')

/** 3200 becomes USD 3,200.00. The code is clearer than a symbol, because several countries use "$". */
export const formatMoney = (amount: number, currency: string) =>
  `${currency} ${amount.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`

/** 2 becomes CR-02. */
export const changeNumber = (number: number) => `CR-${String(number).padStart(2, '0')}`

/** 1 becomes 1 hour, 1.5 becomes 1.5 hours. */
export const formatHours = (hours: number) => `${hours.toLocaleString('en-US', { maximumFractionDigits: 2 })} ${hours === 1 ? 'hour' : 'hours'}`

/** 1536 becomes 1.5 KB. */
export const formatSize = (bytes: number) =>
  bytes < 1024 ? `${bytes} bytes` : bytes < 1024 * 1024 ? `${(bytes / 1024).toFixed(1)} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`

/** The same text always picks the same number, so a color stays with its owner. */
export const pick = (text: string, count: number) =>
  [...text].reduce((sum, character) => (sum * 31 + character.charCodeAt(0)) >>> 0, 7) % count

/** Only a path inside this app. Refuses links that would lead to another site. */
export const safePath = (path: string | undefined) => (path && /^\/(?![/\\])/.test(path) ? path : undefined)
