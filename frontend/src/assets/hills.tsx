/** The artwork from the design. Its colors are the same in both themes. */
export const Hills = ({ className }: { className?: string }) => (
  <svg aria-hidden="true" viewBox="0 0 760 300" preserveAspectRatio="xMidYMax slice" className={className}>
    <defs>
      <linearGradient id="hills-sky"><stop offset=".3" stopColor="#0B4A42" /><stop offset=".62" stopColor="#1B7A6C" /><stop offset="1" stopColor="#8FD0A8" /></linearGradient>
      <linearGradient id="hills-fade"><stop offset=".28" stopColor="#0B4A42" /><stop offset=".56" stopColor="#0B4A42" stopOpacity="0" /></linearGradient>
    </defs>
    <path d="M0 0h760v300H0z" fill="url(#hills-sky)" />
    <path d="M330 300V210l90-62 74 46 88-96 84 78 94-74v198z" fill="#7CC0A0" opacity=".75" />
    <path d="M250 300v-60l110-52 96 34 120-62 88 40 96-46v146z" fill="#3E9A83" />
    <path d="M200 300v-28q120-62 250-30t310-70v128z" fill="#1F7568" />
    <path d="M340 300q160-34 420-66v66z" fill="#12594F" />
    <path d="M480 300l280-26v26z" fill="#07362F" />
    <path d="M0 0h760v300H0z" fill="url(#hills-fade)" />
  </svg>
)
