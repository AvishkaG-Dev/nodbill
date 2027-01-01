// Runs before the first paint, so a dark page never flashes white.
;(() => {
  let choice = null
  try {
    choice = localStorage.getItem('nodbill.theme')
  } catch {
    // Storage is blocked. Follow the device.
  }
  const dark = choice === 'dark' || (choice !== 'light' && matchMedia('(prefers-color-scheme: dark)').matches)
  document.documentElement.dataset.theme = dark ? 'dark' : 'light'
})()
