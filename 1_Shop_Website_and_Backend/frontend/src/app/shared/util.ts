import { Category, Product } from '../core/models';

const ART: Record<string, { icon: string; hue: number }> = {
  phones: { icon: 'phone', hue: 14 },
  laptops: { icon: 'laptop', hue: 205 },
  audio: { icon: 'headphones', hue: 275 },
  tvs: { icon: 'tv', hue: 225 },
  'electronics accessories': { icon: 'plug', hue: 165 },
  "men's clothing": { icon: 'shirt', hue: 32 },
  "women's clothing": { icon: 'dress', hue: 335 },
  shoes: { icon: 'shoe', hue: 22 },
  'clothing accessories': { icon: 'glasses', hue: 48 },
  'game coins': { icon: 'coin', hue: 42 },
  'game points': { icon: 'star', hue: 285 },
  electronics: { icon: 'plug', hue: 190 },
  clothing: { icon: 'shirt', hue: 340 }
};

export function artFor(product: Product, categories: Category[]): { icon: string; hue: number } {
  const name = (categories.find(c => c.id === product.categoryId)?.name ?? product.category ?? '').toLowerCase();
  if (product.type === 'GameCurrency') return ART['game coins'];
  if (product.type === 'GamePoints') return ART['game points'];
  if (ART[name]) return ART[name];
  let h = 0;
  for (const ch of name) h = (h * 31 + ch.charCodeAt(0)) % 360;
  return { icon: 'bag', hue: h };
}

export function luhnOk(digits: string): boolean {
  let sum = 0, alt = false;
  for (let i = digits.length - 1; i >= 0; i--) {
    let d = digits.charCodeAt(i) - 48;
    if (d < 0 || d > 9) return false;
    if (alt) { d *= 2; if (d > 9) d -= 9; }
    sum += d; alt = !alt;
  }
  return digits.length > 0 && sum % 10 === 0;
}

export function cardBrand(digits: string): string {
  const p2 = Number(digits.slice(0, 2)), p4 = Number(digits.slice(0, 4));
  if (digits.startsWith('4')) return 'Visa';
  if ((p2 >= 51 && p2 <= 55) || (p4 >= 2221 && p4 <= 2720)) return 'Mastercard';
  if (p2 === 34 || p2 === 37) return 'American Express';
  if (p2 === 65 || p4 === 6011) return 'Discover';
  return 'Card';
}

export function statusClass(status: string): string {
  switch (status) {
    case 'Delivered': return 'ok';
    case 'Shipped': return '';
    case 'Cancelled': return 'bad';
    default: return 'warn';
  }
}
