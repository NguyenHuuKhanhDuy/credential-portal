import { generateKeyPairSync } from 'node:crypto'
import { describe, expect, it } from 'vitest'
import type { CredentialFieldSpec } from '@/shared/api/generated/models'
import i18n from '@/shared/i18n'
import { checkFields, emptyField, keyFromLabel, serverErrors, toInput, toSpec, uniqueKey } from './fields'
import { findJsonProblem } from './json'
import { readKey, shortFingerprint } from './keys'
import { checkValue } from './valueRules'

const t = i18n.getFixedT('vi', 'credentials')

describe('field keys', () => {
  it('makes a key from a Vietnamese label', () => {
    expect(keyFromLabel('Public key ký webhook')).toBe('public_key_ky_webhook')
    expect(keyFromLabel('Đường dẫn 2')).toBe('duong_dan_2')
    expect(keyFromLabel('2FA')).toBe('fa')
  })

  it('keeps keys apart', () => {
    expect(uniqueKey('api_key', ['api_key', 'api_key_2'])).toBe('api_key_3')
    expect(uniqueKey('', [])).toBe('field')
  })

  it('marks the second of two fields with one key', () => {
    const first = { ...emptyField(), label: 'API key', key: 'api_key' }
    const second = { ...emptyField(), label: 'Secret key', key: 'api_key' }
    const errors = checkFields([first, second], t)
    expect(errors[first.uid]).toBeUndefined()
    expect(errors[second.uid]?.key).toContain('API key')
  })

  it('always stores secrets in the vault and never public keys', () => {
    expect(toSpec({ ...emptyField(), type: 'Secret', secret: false }).secret).toBe(true)
    expect(toSpec({ ...emptyField(), type: 'PublicKey', secret: true }).secret).toBe(false)
  })

  it('puts server errors on their rows', () => {
    const field = { ...emptyField(), label: 'A', key: 'a' }
    const result = serverErrors(
      [
        { field: 'fields.0.key', errorMessage: 'bad key' },
        { field: 'values.a', errorMessage: 'bad value' },
        { field: 'title', errorMessage: 'no title' },
      ],
      [field],
    )
    expect(result.byField[field.uid]).toEqual({ key: 'bad key', value: 'bad value' })
    expect(result.rest).toEqual([{ field: 'title', message: 'no title' }])
  })
})

describe('readKey', () => {
  it('reads a pasted public key and shortens its fingerprint', async () => {
    const { publicKey } = generateKeyPairSync('rsa', { modulusLength: 2048 })
    const read = await readKey(publicKey.export({ type: 'spki', format: 'pem' }).toString())
    expect(read?.info).toBe('RSA 2048')
    expect(shortFingerprint(read!.fingerprint)).toMatch(/^SHA256:.{4}….{4}$/)
  })

  it('says nothing about half a paste', async () => {
    expect(await readKey('-----BEGIN PUBLIC KEY-----\nMIIB')).toBeNull()
  })
})

describe('value rules', () => {
  const limits = { maxFileMb: 10, extensions: ['.pem', '.pfx'] }
  const given = (text: string, passphrase = '') => ({ text, file: null, passphrase })
  const problem = async (spec: CredentialFieldSpec, text: string) =>
    (await checkValue(spec, given(text), limits, 'Port', t))?.text

  it('keeps whole numbers whole and counts decimals without rounding', async () => {
    const port: CredentialFieldSpec = { type: 'Number', min: 1, max: 65535 }
    expect(await problem(port, '22.5')).toBe('Phải là số nguyên từ 1 đến 65535.')
    expect(await problem(port, '2222')).toBeUndefined()

    const fee: CredentialFieldSpec = { type: 'Number', numberFormat: 'Decimal', decimalPlaces: 2, max: 100 }
    expect(await problem(fee, '1,25')).toBeUndefined()
    expect(await problem(fee, '1.25')).toBeUndefined()
    expect(await problem(fee, '1,255')).toBe('Tối đa 2 chữ số sau dấu phẩy.')
    expect(await problem(fee, '101')).toBe('Phải là số không quá 100.')
    expect(toInput({ key: 'fee', type: 'Number', value: '1,25', file: null, passphrase: '' }).text).toBe(
      '1.25',
    )
  })

  it('takes https addresses only', async () => {
    expect(await problem({ type: 'Url' }, 'http://api.test.vn')).toBe('Phải bắt đầu bằng https://.')
    expect(await problem({ type: 'Url' }, 'https://api.test.vn')).toBeUndefined()
  })

  it('names the line and column where JSON breaks', async () => {
    const text = '{\n  "region": "ap-southeast-1"\n  "timeout": 30\n}'
    expect(findJsonProblem(text)).toEqual({ line: 3, column: 3, reason: 'comma' })
    expect(await problem({ type: 'Json' }, text)).toBe('Dòng 3, cột 3: thiếu dấu phẩy.')
    expect(findJsonProblem('{"a": [1, 2]}')).toBeNull()
  })

  it('asks for the passphrase of an encrypted key and refuses a public one', async () => {
    const { publicKey, privateKey } = generateKeyPairSync('rsa', {
      modulusLength: 2048,
      publicKeyEncoding: { type: 'spki', format: 'pem' },
      privateKeyEncoding: { type: 'pkcs8', format: 'pem', cipher: 'aes-256-cbc', passphrase: 'sesame' },
    })
    const spec: CredentialFieldSpec = { type: 'PrivateKey', required: true }
    expect(await checkValue(spec, given(privateKey), limits, 'Key', t)).toMatchObject({ on: 'passphrase' })
    expect(await checkValue(spec, given(privateKey, 'sesame'), limits, 'Key', t)).toBeUndefined()
    expect(await problem(spec, publicKey)).toBe('Đây là public key. Trường này cần private key.')
  })

  it('refuses a file of another type or over the size', async () => {
    const spec: CredentialFieldSpec = { type: 'File', extensions: ['.pfx'], maxSizeMb: 1 }
    const file = (name: string, size: number) => ({
      text: '',
      passphrase: '',
      file: { name, size, base64: '' },
    })
    const check = async (name: string, size: number) =>
      (await checkValue(spec, file(name, size), limits, 'File', t))?.text
    expect(await check('certs.zip', 10)).toBe('Không nhận file .zip. Chỉ nhận .pfx.')
    expect(await check('cert.pfx', 2 * 1024 * 1024)).toBe('File quá lớn. Tối đa 1 MB.')
    expect(await check('cert.pfx', 4096)).toBeUndefined()
  })
})
