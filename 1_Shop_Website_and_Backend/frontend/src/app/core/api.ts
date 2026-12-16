import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API_URL } from './config';
import {
  AuthResponse, Cart, CardInfo, Category, Game, LoyaltyBalance, Order, PaymentMethod, PointTransaction,
  Product, Redemption, Reward, SaveCardRequest, SiteUpdate, User
} from './models';

export function errorMessage(e: unknown): string {
  if (!(e instanceof HttpErrorResponse)) return 'Something went wrong.';
  if (e.status === 0) return 'Cannot reach the server. Is the back end running?';
  const body = e.error;
  if (body?.message) {
    const details: string[] = Array.isArray(body.details) ? body.details : [];
    return details.length ? `${body.message} ${details.join(' ')}` : body.message;
  }
  if (body?.errors) {
    const first = Object.values(body.errors as Record<string, string[]>)[0];
    if (first?.length) return first[0];
  }
  if (e.status === 401) return 'Please log in.';
  if (e.status === 403) return 'You are not allowed to do that.';
  if (e.status === 404) return 'Not found.';
  if (e.status === 429) return 'Too many requests. Please wait a minute and try again.';
  return 'Something went wrong.';
}

export function errorCode(e: unknown): string | null {
  return e instanceof HttpErrorResponse && typeof e.error?.code === 'string' ? e.error.code : null;
}

@Injectable({ providedIn: 'root' })
export class Api {
  private http = inject(HttpClient);
  private url = (path: string) => `${API_URL}/${path}`;

  register(email: string, username: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(this.url('auth/register'), { email, username, password });
  }
  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(this.url('auth/login'), { email, password });
  }

  products(): Observable<Product[]> { return this.http.get<Product[]>(this.url('products')); }
  product(id: number): Observable<Product> { return this.http.get<Product>(this.url(`products/${id}`)); }
  categories(): Observable<Category[]> { return this.http.get<Category[]>(this.url('categories')); }

  cart(): Observable<Cart> { return this.http.get<Cart>(this.url('cart')); }
  addToCart(productId: number, quantity: number): Observable<Cart> {
    return this.http.post<Cart>(this.url('cart/items'), { productId, quantity });
  }
  setCartQuantity(productId: number, quantity: number): Observable<Cart> {
    return this.http.put<Cart>(this.url(`cart/items/${productId}/quantity`), { quantity });
  }
  removeFromCart(productId: number): Observable<Cart> {
    return this.http.delete<Cart>(this.url(`cart/items/${productId}`));
  }
  clearCart(): Observable<void> { return this.http.delete<void>(this.url('cart')); }
  checkout(
    shippingAddress: string | null, redemptionId: number | null,
    paymentMethod: PaymentMethod, cashGiven: number | null
  ): Observable<Order> {
    return this.http.post<Order>(this.url('cart/checkout'), { shippingAddress, redemptionId, paymentMethod, cashGiven });
  }

  myOrders(): Observable<Order[]> { return this.http.get<Order[]>(this.url('orders/mine')); }

  user(id: number): Observable<User> { return this.http.get<User>(this.url(`users/${id}`)); }
  topUp(amount: number): Observable<User> { return this.http.post<User>(this.url('users/topup'), { amount }); }
  updateUser(id: number, fullName: string, email: string): Observable<void> {
    return this.http.put<void>(this.url(`users/${id}`), { fullName, email });
  }

  card(): Observable<CardInfo> { return this.http.get<CardInfo>(this.url('card')); }
  saveCard(card: SaveCardRequest): Observable<CardInfo> { return this.http.put<CardInfo>(this.url('card'), card); }
  removeCard(): Observable<void> { return this.http.delete<void>(this.url('card')); }

  game(): Observable<Game> { return this.http.get<Game>(this.url('game')); }
  buyGame(): Observable<Game> { return this.http.post<Game>(this.url('game/purchase'), {}); }

  updates(): Observable<SiteUpdate[]> { return this.http.get<SiteUpdate[]>(this.url('updates')); }
  sendContact(name: string, email: string, subject: string, message: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(this.url('contact'), { name, email, subject, message });
  }

  loyaltyBalance(): Observable<LoyaltyBalance> { return this.http.get<LoyaltyBalance>(this.url('loyalty/balance')); }
  loyaltyTransactions(): Observable<PointTransaction[]> {
    return this.http.get<PointTransaction[]>(this.url('loyalty/transactions'));
  }
  rewards(): Observable<Reward[]> { return this.http.get<Reward[]>(this.url('rewards')); }
  redeem(rewardId: number): Observable<Redemption> {
    return this.http.post<Redemption>(this.url(`rewards/${rewardId}/redeem`), {});
  }
  myRedemptions(): Observable<Redemption[]> { return this.http.get<Redemption[]>(this.url('rewards/mine')); }
}
