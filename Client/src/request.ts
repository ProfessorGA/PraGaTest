import {operations} from './progress';
export async function request(path: string, data?: any) {
  const form = data instanceof FormData;
  const response = await operations.fetch(path, {
    method: data === undefined ? 'GET' : 'POST',
    headers: {
      'X-Forge': '1',
      ...(!form && data !== undefined ? { 'Content-Type': 'application/json' } : {}),
    },
    body: form ? data : JSON.stringify(data),
  });
  const text = await response.text();
  let result: any;
  try {
    result = JSON.parse(text);
  } catch {
    if (text && response.ok) throw new Error('Unexpected service response. Refresh and try again.');
  }
  if (!response.ok)
    throw new Error(
      result?.error ||
        (
          {
            401: 'Sign in again to continue.',
            403: 'Access denied.',
            429: 'Too many requests. Wait a minute and retry.',
          } as any
        )[response.status] ||
        'Could not complete this request.',
    );
  return result;
}
