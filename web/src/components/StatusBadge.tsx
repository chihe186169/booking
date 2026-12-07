import type { ReactNode } from 'react'
import type { RoomStatus } from '../lib/api-client'
import { ROOM_STATUS_META, TONE_CLASS, type Tone } from '../lib/labels'

export function Badge({ tone, children, title }: { tone: Tone; children: ReactNode; title?: string }) {
  return (
    <span
      title={title}
      className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-xs font-medium whitespace-nowrap ring-1 ring-inset ${TONE_CLASS[tone]}`}
    >
      {children}
    </span>
  )
}

export function RoomStatusBadge({ status }: { status: RoomStatus }) {
  const meta = ROOM_STATUS_META[status]
  return <Badge tone={meta.tone}>{meta.label}</Badge>
}
