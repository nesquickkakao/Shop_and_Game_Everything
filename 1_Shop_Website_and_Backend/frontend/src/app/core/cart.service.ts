import { Injectable, computed, effect, inject, signal, untracked } from '@angular/core';
import { tap } from 'rxjs';
import { Api } from './api';
import { AuthService } from './auth.service';
import { Cart, PaymentMethod } from './models';

@Injectable({ providedIn: 'root' })
export class CartService {
  private api = inject(Api);
  private auth = inject(AuthService);

  readonly cart = signal<Cart | null>(null);
  readonly count = computed(() => this.cart()?.items.reduce((n, i) => n + i.quantity, 0) ?? 0);

  constructor() {
    effect(() => {
      const loggedIn = this.auth.isLoggedIn();
      untracked(() => {
        if (loggedIn) this.load().subscribe({ error: () => this.cart.set(null) });
        else this.cart.set(null);
      });
    });
  }

  load() { return this.api.cart().pipe(tap(c => this.cart.set(c))); }
  add(productId: number, quantity = 1) {
    return this.api.addToCart(productId, quantity).pipe(tap(c => this.cart.set(c)));
  }
  setQuantity(productId: number, quantity: number) {
    return this.api.setCartQuantity(productId, quantity).pipe(tap(c => this.cart.set(c)));
  }
  remove(productId: number) {
    return this.api.removeFromCart(productId).pipe(tap(c => this.cart.set(c)));
  }
  clear() { return this.api.clearCart().pipe(tap(() => this.load().subscribe())); }
  checkout(address: string | null, redemptionId: number | null, method: PaymentMethod, cashGiven: number | null) {
    return this.api.checkout(address, redemptionId, method, cashGiven).pipe(
      tap(() => { this.load().subscribe(); this.auth.refreshBalance(); })
    );
  }
}
