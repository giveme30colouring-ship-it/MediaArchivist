/**
 * Only allow explicit HTTP(S) server roots. URLs with passwords, tokens,
 * arbitrary paths, queries or hashes are never stored or launched.
 */
function isPrivateHttp(host) {
  if (host === 'localhost' || host === '[::1]') return true;
  // WHATWG URL has already normalized and bracketed IPv6 addresses.
  if (/^\[(?:fc|fd)[0-9a-f]{2}:/i.test(host)) return true; // IPv6 unique-local
  if (!/^\d+\.\d+\.\d+\.\d+$/.test(host)) return false;
  const [a,b,c,d] = host.split('.').map(Number);
  if ([a,b,c,d].some(n => n < 0 || n > 255)) return false;
  return a === 127 || a === 10 || (a === 172 && b >= 16 && b <= 31)
    || (a === 192 && b === 168);
}
export function parseServer(raw,{allowHttp=false}={}) {
  if (typeof raw !== 'string' || !raw.trim()) throw new Error('Enter your MediaArchivist server address.');
  const value = raw.trim();
  if (value.length > 512 || /[\u0000-\u0020\u007f\\]/.test(value) || !/^https?:\/\//i.test(value))
    throw new Error('Enter a full HTTP or HTTPS server address, without spaces.');
  const remainder=value.replace(/^https?:\/\//i,'');
  const authority=remainder.split(/[/?#]/,1)[0];
  if (remainder.slice(authority.length)!=='' && remainder.slice(authority.length)!=='/')
    throw new Error('Use only the server root address, without paths or parameters.');
  // Prevent browser URL shorthand and ambiguous authority normalization.
  if (!authority || authority.endsWith(':') || authority.includes('@') || authority.includes('%')) throw new Error('Do not include usernames, passwords or escaped characters in the address.');
  let url;
  try { url = new URL(value); } catch { throw new Error('This server address is not valid. Check the host and port.'); }
  if (url.username || url.password || url.search || url.hash || /[?#]/.test(value) || (url.pathname !== '/' && url.pathname !== ''))
    throw new Error('Use only the server root address. Do not include paths, login details, tokens, or parameters.');
  if (url.protocol !== 'http:' && url.protocol !== 'https:' || !url.hostname || url.hostname === '0.0.0.0' || url.hostname === '[::]' || url.hostname.endsWith('.'))
    throw new Error('Enter a valid media server host.');
  if (url.port === '0') throw new Error('Port zero is not a server address.');
  // Disallow disguised IPv4 addresses, e.g. 2130706433 / 0x7f000001.
  const rawHostname = authority.startsWith('[') ? authority.slice(0,authority.indexOf(']')+1) : authority.split(':')[0];
  if (/^\d+\.\d+\.\d+\.\d+$/.test(url.hostname) && rawHostname !== url.hostname)
    throw new Error('Enter an IP address in normal dotted-decimal form.');
  if (!url.hostname.startsWith('[') && !url.hostname.split('.').every(label=>/^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$/i.test(label)))
    throw new Error('Enter a valid server host name or IP address.');
  if (url.protocol === 'http:') {
    if (!isPrivateHttp(url.hostname)) throw new Error('Plain HTTP is only supported for localhost or literal private IP addresses. Use HTTPS for other hosts.');
    if (!allowHttp) throw new Error('Confirm that this is your own trusted private network before saving HTTP.');
  }
  return { origin:url.origin, http:url.protocol==='http:' };
}
export function configuredServer(saved) {
  if (!saved || typeof saved !== 'object' || typeof saved.origin !== 'string' || ![true,false].includes(saved.http)) return null;
  try {
    const config=parseServer(saved.origin,{allowHttp:saved.http===true});
    return config.origin===saved.origin && config.http===saved.http ? config : null;
  } catch { return null; }
}
export function viewUrl(config,view) {
  const safeConfig=configuredServer(config);
  if (!safeConfig) throw new Error('Please save a valid server address first.');
  if (view==='dashboard') return safeConfig.origin+'/';
  if (view==='calendar') return safeConfig.origin+'/#calendar';
  throw new Error('Unsupported MediaArchivist view.');
}
