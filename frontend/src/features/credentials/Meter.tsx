import { Progress } from '@/shared/ui/controls'

/** How many of the views of a share link are used up. */
export function Meter({ used, max }: { used: number; max: number }) {
  return <Progress percent={(100 * used) / (max || 1)} />
}
