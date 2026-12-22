/** Lower-cases and strips diacritics so Vietnamese search matches with or without accents. */
export function fold(value: string): string {
  return value.normalize('NFD').replace(/\p{M}/gu, '').replace(/đ/g, 'd').toLowerCase()
}
