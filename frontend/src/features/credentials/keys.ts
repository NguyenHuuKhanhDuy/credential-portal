export type KeyDescription = {
  info: string
  fingerprint: string
  kind: 'public' | 'private' | 'certificate'
  /** Private keys only; null when the block does not tell (PGP). */
  encrypted: boolean | null
}

const PEM = /^-----BEGIN ([A-Z0-9 ]+)-----\r?\n([\s\S]+?)\r?\n-----END \1-----/

function decode(base64: string): Uint8Array<ArrayBuffer> | null {
  // Armoured PGP blocks carry headers and a checksum line around the data.
  const body = base64
    .split('\n')
    .map((line) => line.trim())
    .filter((line) => !line.includes(':') && !line.startsWith('='))
    .join('')
  try {
    const raw = atob(body)
    return raw.length > 0 ? Uint8Array.from(raw, (c) => c.charCodeAt(0)) : null
  } catch {
    return null
  }
}

async function fingerprint(data: Uint8Array<ArrayBuffer>): Promise<string> {
  const hash = new Uint8Array(await crypto.subtle.digest('SHA-256', data))
  return `SHA256:${btoa(String.fromCharCode(...hash)).replace(/=+$/, '')}`
}

async function publicAlgorithm(data: Uint8Array<ArrayBuffer>): Promise<string | null> {
  try {
    const key = await crypto.subtle.importKey('spki', data, { name: 'RSA-OAEP', hash: 'SHA-256' }, true, [
      'encrypt',
    ])
    return `RSA ${(key.algorithm as RsaKeyAlgorithm).modulusLength}`
  } catch {
    // Not an RSA key; try the elliptic curves.
  }
  for (const namedCurve of ['P-256', 'P-384', 'P-521']) {
    try {
      await crypto.subtle.importKey('spki', data, { name: 'ECDSA', namedCurve }, true, ['verify'])
      return `ECDSA ${namedCurve}`
    } catch {
      // Try the next curve.
    }
  }
  return null
}

function sshName(type: string): string {
  if (type === 'ssh-ed25519') {
    return 'ED25519'
  }
  return type.startsWith('ecdsa-') ? 'ECDSA' : type.toUpperCase()
}

function sshParts(blob: Uint8Array): Uint8Array[] {
  const parts: Uint8Array[] = []
  let offset = 0
  while (offset + 4 <= blob.length) {
    const length = new DataView(blob.buffer, blob.byteOffset + offset).getUint32(0)
    offset += 4
    if (length > blob.length - offset) {
      break
    }
    parts.push(blob.slice(offset, offset + length))
    offset += length
  }
  return parts
}

/** The same signs the server looks for. */
function isEncrypted(label: string, body: string, data: Uint8Array): boolean | null {
  if (label.startsWith('PGP')) {
    return null
  }
  if (label === 'ENCRYPTED PRIVATE KEY' || body.includes('Proc-Type: 4,ENCRYPTED')) {
    return true
  }
  if (!label.startsWith('OPENSSH')) {
    return false
  }
  // "openssh-key-v1\0", then the name of the cipher; "none" for a key without a passphrase.
  const cipher = sshParts(data.slice('openssh-key-v1\0'.length))[0]
  return cipher ? new TextDecoder().decode(cipher) !== 'none' : null
}

/**
 * Says what a pasted key is, for the person who pasted it. The server reads it again and decides;
 * this only answers "did the paste arrive whole".
 */
export async function readKey(text: string): Promise<KeyDescription | null> {
  const trimmed = text.trim()
  if (trimmed.startsWith('ssh-') || trimmed.startsWith('ecdsa-')) {
    const [type = '', body = ''] = trimmed.split(/\s+/)
    const blob = decode(body)
    if (!blob) {
      return null
    }
    const parts = sshParts(blob)
    if (new TextDecoder().decode(parts[0]) !== type) {
      return null
    }
    let info = sshName(type)
    if (type === 'ssh-rsa') {
      const modulus = parts[2]
      if (!modulus) {
        return null
      }
      info = `RSA ${(modulus.length - (modulus[0] === 0 ? 1 : 0)) * 8}`
    }
    return { info, fingerprint: await fingerprint(blob), kind: 'public', encrypted: false }
  }

  const block = PEM.exec(trimmed)
  const data = block ? decode(block[2] ?? '') : null
  if (!block || !data) {
    return null
  }
  const label = block[1] ?? ''
  const isPrivate = label.endsWith('PRIVATE KEY') || label.endsWith('PRIVATE KEY BLOCK')
  let kind: KeyDescription['kind']
  if (label === 'CERTIFICATE') {
    kind = 'certificate'
  } else if (isPrivate) {
    kind = 'private'
  } else if (label === 'PUBLIC KEY' || label === 'RSA PUBLIC KEY' || label.startsWith('PGP PUBLIC')) {
    kind = 'public'
  } else {
    return null
  }

  let info: string | null = 'PEM'
  if (label.startsWith('PGP')) {
    info = 'PGP'
  } else if (label === 'CERTIFICATE') {
    info = 'Certificate'
  } else if (label.startsWith('OPENSSH')) {
    const content = new TextDecoder().decode(data)
    info = content.includes('ssh-ed25519') ? 'ED25519' : content.includes('ssh-rsa') ? 'RSA' : 'OpenSSH'
  } else if (label === 'PUBLIC KEY') {
    info = await publicAlgorithm(data)
  }
  if (!info) {
    return null
  }
  const encrypted = kind === 'private' ? isEncrypted(label, block[2] ?? '', data) : false
  return { info, fingerprint: await fingerprint(data), kind, encrypted }
}

/** "SHA256:7Qm4…Lx9e" */
export function shortFingerprint(value: string): string {
  const [prefix, body = ''] = value.split(':')
  return body.length > 10 ? `${prefix}:${body.slice(0, 4)}…${body.slice(-4)}` : value
}

export const keyInfoText = (key: Pick<KeyDescription, 'info' | 'fingerprint'>) =>
  `${key.info} · ${shortFingerprint(key.fingerprint)}`
