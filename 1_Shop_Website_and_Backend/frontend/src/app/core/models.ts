export interface AuthResponse {
  userId: number;
  fullName: string;
  username?: string;
  email: string;
  role: string;
  balance: number;
  coinBalance?: number;
  token: string;
  expiresAt: string;
}

export interface User {
  id: number;
  fullName: string;
  username?: string;
  email: string;
  role: string;
  balance: number;
  coinBalance: number;
  createdAt: string;
}

export interface Category {
  id: number;
  name: string;
  parentId: number | null;
  description?: string | null;
  image?: string | null;
}

export interface Product {
  id: number;
  name: string;
  description?: string | null;
  price: number;
  stock: number;
  minStock: number;
  categoryId?: number | null;
  category?: string | null;
  type: string;
  coinAmount?: number;
  gamePointsAmount?: number;
  status: string;
  imageUrl?: string | null;
  images?: ProductImage[];
}

export interface ProductImage {
  id: number;
  url: string;
  sortOrder: number;
  isMain: boolean;
}

export interface CartItem {
  productId: number;
  productName: string;
  unitPrice: number;
  quantity: number;
  availableStock: number;
  imageUrl?: string | null;
  lineTotal: number;
  inStock: boolean;
}

export interface Cart {
  cartId: number;
  items: CartItem[];
  totalAmount: number;
  allItemsInStock: boolean;
  userBalance: number;
  canAfford: boolean;
  requiresCard?: boolean;
}

export interface OrderItem {
  productId: number;
  productName: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface Order {
  id: number;
  orderDate: string;
  totalAmount: number;
  discountAmount: number;
  status: string;
  pointsEarned: number;
  pointsUsed: number;
  shippingAddress?: string | null;
  paymentMethod: string;
  cashGiven?: number | null;
  changeDue?: number | null;
  cardBrand?: string | null;
  cardLast4?: string | null;
  coinsGranted: number;
  gamePointsGranted?: number;
  gamePointsOnly?: boolean;
  items: OrderItem[];
}

export type PaymentMethod = 'Cash' | 'Card';

export interface CardInfo {
  hasCard: boolean;
  brand?: string | null;
  last4?: string | null;
  holderName?: string | null;
  expMonth?: number | null;
  expYear?: number | null;
  expired: boolean;
}

export interface SaveCardRequest {
  cardNumber: string;
  holderName: string;
  expMonth: number;
  expYear: number;
  cvv: string;
}

export interface Game {
  name: string;
  description: string;
  priceCoins: number;
  coinsPerTenDollars?: number;
  loggedIn: boolean;
  owned: boolean;
  coinBalance: number;
  purchasedAt?: string | null;
}

export interface SiteUpdate {
  id: number;
  title: string;
  body: string;
  createdAt: string;
  updatedAt?: string | null;
  authorName?: string | null;
}

export interface LoyaltyBalance {
  pointsBalance: number;
  totalEarned: number;
  updatedAt: string;
}

export interface PointTransaction {
  id: number;
  orderId?: number | null;
  type: string;
  points: number;
  createdAt: string;
}

export interface Reward {
  id: number;
  name: string;
  description?: string | null;
  pointsCost: number;
  rewardType: string;
  value: number;
  isActive: boolean;
}

export interface Redemption {
  id: number;
  rewardId: number;
  rewardName: string;
  pointsSpent: number;
  status: string;
  createdAt: string;
}
