import { describe, expect, it } from 'vitest'
import { checkHtml } from './htmlRules'

const context = {
  variables: ['ten_cong_ty', 'link_nhan_loi_moi', 'han_loi_moi'],
  required: ['link_nhan_loi_moi', 'han_loi_moi'],
  links: ['link_nhan_loi_moi'],
}
const GOOD = '<p>{{ten_cong_ty}}</p>\n<a href="{{link_nhan_loi_moi}}">Open</a>\n<p>{{han_loi_moi}}</p>'

describe('checkHtml', () => {
  it('accepts html that uses the required variables', () => {
    expect(checkHtml(GOOD, context)).toEqual([])
  })

  it('reports forbidden tags and attributes with their line', () => {
    const issues = checkHtml(`${GOOD}\n<script>x</script>\n<p onclick="x()">a</p>`, context)
    expect(issues).toContainEqual({ code: 'forbiddenTag', variable: 'script', line: 4 })
    expect(issues).toContainEqual({ code: 'forbiddenAttribute', variable: 'onclick', line: 5 })
  })

  it('sees through entities and spacing in a script url', () => {
    const issues = checkHtml(`${GOOD}\n<p style="a" title="jav&#x61;script&colon;x">a</p>`, context)
    expect(issues.some((issue) => issue.code === 'forbiddenUrl')).toBe(true)
  })

  it('requires a link to be a variable of the template', () => {
    const issues = checkHtml(GOOD.replace('{{link_nhan_loi_moi}}', 'https://a.example'), context)
    expect(issues).toContainEqual({ code: 'linkMustBeVariable', suggestion: 'link_nhan_loi_moi', line: 2 })
    expect(issues).toContainEqual({ code: 'missing', variable: 'link_nhan_loi_moi' })
  })

  it('suggests the closest variable for a typo', () => {
    const issues = checkHtml(`${GOOD}\n{{ten_cong_t}}`, context)
    expect(issues).toContainEqual({
      code: 'unknown',
      variable: 'ten_cong_t',
      suggestion: 'ten_cong_ty',
      line: 4,
    })
  })

  it('limits the size and rejects empty html', () => {
    expect(checkHtml('', context)).toEqual([{ code: 'required' }])
    expect(checkHtml(`${GOOD}<!--${'a'.repeat(101 * 1024)}-->`, context).map((i) => i.code)).toContain(
      'tooLarge',
    )
  })
})
