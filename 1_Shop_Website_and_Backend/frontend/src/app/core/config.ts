export const API_URL = 'http://localhost:5007/api';

export const API_ORIGIN = API_URL.replace(/\/api\/?$/, '');

export function imageSrc(path?: string | null): string | null {
  return path ? API_ORIGIN + path : null;
}
