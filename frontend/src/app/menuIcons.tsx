import type { ReactNode } from 'react'
import {
  IconActivity,
  IconBuilding,
  IconDashboard,
  IconGlobe,
  IconKey,
  IconShield,
  IconSliders,
  IconUsers,
} from '@/shared/ui/icons'

const ICONS: Record<string, ReactNode> = {
  users: <IconUsers />,
  shield: <IconShield />,
  activity: <IconActivity />,
  building: <IconBuilding />,
  dashboard: <IconDashboard />,
  sliders: <IconSliders />,
  globe: <IconGlobe />,
  key: <IconKey />,
}

/** Maps the icon key stored with a menu row to an icon; unknown keys fall back to the dashboard icon. */
export function menuIcon(key: string | null | undefined): ReactNode {
  return (key && ICONS[key]) || <IconDashboard />
}
