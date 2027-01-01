import { api } from './client'

/** A normal link cannot carry the access token, so the file is loaded first and then handed to the browser to save. */
export async function saveFile(path: string, name: string) {
  const { data } = await api.get<Blob>(path, { responseType: 'blob', timeout: 300_000 })
  const url = URL.createObjectURL(data)
  const link = Object.assign(document.createElement('a'), { href: url, download: name })
  link.click()
  // Some browsers start the download a moment after the click.
  setTimeout(() => URL.revokeObjectURL(url), 10_000)
}
