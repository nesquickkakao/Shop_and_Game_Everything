import { CurrencyPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api, errorCode, errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { CartService } from '../core/cart.service';
import { imageSrc } from '../core/config';
import { CardInfo, PaymentMethod, Redemption, Reward } from '../core/models';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-cart',
  imports: [CurrencyPipe, FormsModule, RouterLink, Icon],
  template: `
    <p class="eyebrow">Almost there</p>
    <h1>Your cart</h1>
    @if (cartService.cart(); as cart) {
      @if (cart.items.length === 0) {
        <div class="empty card">
          <app-icon name="cart" [size]="42" />
          <p>Your cart is empty. It is waiting for something nice.</p>
          <a routerLink="/shop" class="btn btn-primary">Browse products</a>
        </div>
      } @else {
        <div class="layout">
          <section class="card items rise">
            @for (i of cart.items; track i.productId) {
              <div class="item">
                <span class="mini">
                  @if (src(i.imageUrl); as s) { <img [src]="s" alt="" loading="lazy" /> }
                  @else { <app-icon name="bag" [size]="22" /> }
                </span>
                <div class="grow">
                  <a [routerLink]="['/product', i.productId]" class="name">{{ i.productName }}</a>
                  <div class="muted">{{ i.unitPrice | currency }} each</div>
                  @if (!i.inStock) { <span class="badge bad">Only {{ i.availableStock }} in stock</span> }
                </div>
                <div class="qty">
                  <button class="btn btn-ghost btn-sm" (click)="setQty(i.productId, i.quantity - 1)"
                          [disabled]="i.quantity <= 1 || busy()" aria-label="Less">-</button>
                  <span>{{ i.quantity }}</span>
                  <button class="btn btn-ghost btn-sm" (click)="setQty(i.productId, i.quantity + 1)"
                          [disabled]="i.quantity >= i.availableStock || busy()" aria-label="More">+</button>
                </div>
                <strong class="line">{{ i.lineTotal | currency }}</strong>
                <button class="btn btn-danger btn-sm" (click)="remove(i.productId)" [disabled]="busy()" aria-label="Remove">Remove</button>
              </div>
            }
            <button class="btn btn-ghost btn-sm clear" (click)="clear()" [disabled]="busy()">Empty cart</button>
          </section>

          <aside class="card summary rise-2">
            <h2>Summary</h2>
            <div class="row spread"><span>Items</span><span>{{ cart.totalAmount | currency }}</span></div>
            @if (discount() > 0) {
              <div class="row spread ok"><span>Reward discount</span><span>-{{ discount() | currency }}</span></div>
            }
            <div class="row spread total"><span>Total</span><span>{{ payable() | currency }}</span></div>

            @if (rewardOptions().length > 0) {
              <div class="field top">
                <label for="reward">Use a reward</label>
                <select id="reward" [(ngModel)]="redemptionId">
                  <option [ngValue]="null">No reward</option>
                  @for (r of rewardOptions(); track r.id) { <option [ngValue]="r.id">{{ r.rewardName }}</option> }
                </select>
              </div>
            }

            <div class="field top">
              <label for="addr">Shipping address</label>
              <textarea id="addr" rows="3" maxlength="300" placeholder="Street, city, country" [(ngModel)]="address"></textarea>
            </div>

            <fieldset class="pay top">
              <legend>How would you like to pay?</legend>
              @if (requiresCard()) {
                <p class="muted note" data-test="card-only">Your cart has game points. They can only be bought by card.</p>
              } @else {
              <label class="opt" [class.on]="method() === 'Cash'">
                <input type="radio" name="pay" value="Cash" [checked]="method() === 'Cash'" (change)="method.set('Cash')" data-test="pay-cash" />
                <app-icon name="cash" [size]="22" />
                <span><strong>With cash</strong><small>Tell us what you will hand over, we work out the change</small></span>
              </label>
              }
              <label class="opt" [class.on]="method() === 'Card'">
                <input type="radio" name="pay" value="Card" [checked]="method() === 'Card'" (change)="method.set('Card')" data-test="pay-card" />
                <app-icon name="card" [size]="22" />
                <span><strong>With card</strong><small>Uses the card saved in your settings; the money is taken from your balance</small></span>
              </label>

              @if (method() === 'Cash') {
                <div class="field top">
                  <label for="cash">How much cash will you hand over?</label>
                  <input id="cash" type="number" min="0" step="0.01" inputmode="decimal" placeholder="For example 50"
                         [ngModel]="cash()" (ngModelChange)="cash.set($event)" data-test="cash-input" />
                  @if (cash() !== null) {
                    @if (cashNumber() >= payable()) {
                      <p class="ok-text" data-test="change-due">Your change: <strong>{{ cashNumber() - payable() | currency }}</strong></p>
                    } @else {
                      <p class="error-text" data-test="cash-low">That is {{ payable() - cashNumber() | currency }} short of the total.</p>
                    }
                  }
                </div>
              }

              @if (method() === 'Card') {
                <p class="cardline" data-test="balance-line"><app-icon name="cash" [size]="18" /> Your balance: {{ balance() | currency }}</p>
                @if (balance() < payable()) {
                  <p class="error-text" data-test="balance-low">Your balance is not enough: this order is {{ payable() | currency }}. <a routerLink="/settings" fragment="balance">Top up your balance</a> to pay by card.</p>
                }
                @if (card(); as c) {
                  @if (c.hasCard && !c.expired) {
                    <p class="cardline" data-test="card-line"><app-icon name="card" [size]="18" /> {{ c.brand }} •••• {{ c.last4 }} · expires {{ pad(c.expMonth) }}/{{ c.expYear }}</p>
                  } @else if (c.hasCard && c.expired) {
                    <p class="error-text">Your {{ c.brand }} card ending {{ c.last4 }} has expired. <a routerLink="/settings" [queryParams]="{ returnUrl: '/cart' }">Add a new card</a></p>
                  } @else {
                    <p class="error-text">No card is linked to your account yet. <a routerLink="/settings" [queryParams]="{ returnUrl: '/cart' }">Add a card</a></p>
                  }
                }
              }
            </fieldset>

            @if (!cart.allItemsInStock) { <p class="error-text">Some items are not available in the quantity you chose.</p> }

            <button class="btn btn-primary btn-lg btn-block top" data-test="place-order"
                    [disabled]="busy() || !cart.allItemsInStock || !method() || (method() === 'Cash' && cashNumber() < payable()) || (method() === 'Card' && balance() < payable())"
                    (click)="placeOrder()">
              {{ busy() ? 'Placing order...' : 'Place order' }}
            </button>
            @if (!method()) { <p class="muted note">Choose cash or card to continue.</p> }
          </aside>
        </div>
      }
    } @else {
      <p class="empty">Loading your cart...</p>
    }

    @if (cardPopup()) {
      <div class="overlay" (click)="cardPopup.set(false)">
        <div class="modal card" role="dialog" aria-modal="true" aria-labelledby="cp-title" (click)="$event.stopPropagation()" data-test="card-popup">
          <span class="modal-icon"><app-icon name="card" [size]="28" /></span>
          <h2 id="cp-title">You need to add a card</h2>
          <p>{{ popupText() }}</p>
          <div class="row">
            <button class="btn btn-primary" (click)="goAddCard()" data-test="popup-add">Add my card</button>
            <button class="btn btn-ghost" (click)="cardPopup.set(false)" data-test="popup-cancel">Not now</button>
          </div>
          <p class="muted small">You can also pay with cash, or add your card any time in Settings.</p>
        </div>
      </div>
    }
  `,
  styles: `
    .layout { display: grid; grid-template-columns: 1fr 380px; gap: 1.2rem; align-items: start; }
    .item { display: flex; align-items: center; gap: 1rem; padding: .95rem 0; border-bottom: 1px solid var(--border); }
    .mini { flex: none; width: 56px; height: 56px; border-radius: 14px; overflow: hidden; background: var(--hover); color: var(--muted); display: inline-flex; align-items: center; justify-content: center; }
    .mini img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .name { font-weight: 700; color: var(--text); text-decoration: none; font-size: 1.05rem; }
    .name:hover { color: var(--primary); }
    .qty { display: flex; align-items: center; gap: .5rem; font-weight: 700; }
    .qty span { min-width: 1.5rem; text-align: center; }
    .line { min-width: 84px; text-align: right; font-variant-numeric: tabular-nums; }
    .clear { margin-top: 1rem; }
    .summary { position: sticky; top: 84px; }
    .summary .row { margin-bottom: .5rem; }
    .total { font-size: 1.3rem; font-weight: 800; font-family: var(--font-display); border-top: 1px solid var(--border); padding-top: .7rem; }
    .ok { color: var(--success); }
    .ok-text { margin: .4rem 0 0; }
    .top { margin-top: 1.1rem; }
    .note { font-size: .85rem; text-align: center; margin: .6rem 0 0; }
    .pay { border: 1.5px solid var(--border); border-radius: 16px; padding: .9rem; }
    .pay legend { font-weight: 700; padding: 0 .5rem; font-family: var(--font-display); }
    .opt { display: flex; align-items: center; gap: .75rem; padding: .7rem .85rem; border: 1.5px solid var(--border); border-radius: 14px; margin-bottom: .55rem; cursor: pointer; font-weight: 400; transition: border-color .15s, background .15s; }
    .opt:hover { border-color: var(--muted); }
    .opt.on { border-color: var(--primary); background: var(--primary-soft); }
    .opt input { margin: 0; }
    .opt app-icon { color: var(--primary); }
    .opt span { display: flex; flex-direction: column; line-height: 1.3; }
    .opt small { color: var(--muted); font-size: .8rem; }
    .cardline { display: flex; align-items: center; gap: .5rem; font-weight: 600; margin: .6rem 0 0; }
    .empty app-icon { color: var(--muted); }
    .overlay { position: fixed; inset: 0; background: rgba(20, 12, 8, .6); backdrop-filter: blur(3px); display: flex; align-items: center; justify-content: center; z-index: 60; padding: 1rem; }
    .modal { max-width: 460px; width: 100%; box-shadow: var(--shadow); animation: rise .25s ease both; }
    .modal-icon { width: 56px; height: 56px; border-radius: 18px; display: inline-flex; align-items: center; justify-content: center; background: var(--primary-soft); color: var(--primary); margin-bottom: .6rem; }
    .small { font-size: .85rem; }
    @media (max-width: 860px) { .layout { grid-template-columns: 1fr; } .summary { position: static; } .item { flex-wrap: wrap; } }
  `
})
export class CartPage {
  private api = inject(Api);
  private toast = inject(ToastService);
  private router = inject(Router);
  protected cartService = inject(CartService);
  private auth = inject(AuthService);

  busy = signal(false);
  address = signal('');
  redemptionId = signal<number | null>(null);
  method = signal<PaymentMethod | null>(null);
  cash = signal<number | null>(null);
  card = signal<CardInfo | null>(null);
  cardPopup = signal(false);
  popupText = signal('');
  private rewards = signal<Reward[]>([]);
  private redemptions = signal<Redemption[]>([]);

  rewardOptions = computed(() => this.redemptions().filter(r => r.status === 'Active'));
  discount = computed(() => {
    const total = this.cartService.cart()?.totalAmount ?? 0;
    const chosen = this.redemptions().find(r => r.id === this.redemptionId());
    const reward = this.rewards().find(r => r.id === chosen?.rewardId);
    return reward?.rewardType === 'Discount' ? Math.min(reward.value, total) : 0;
  });
  requiresCard = computed(() => this.cartService.cart()?.requiresCard ?? false);
  balance = computed(() => this.cartService.cart()?.userBalance ?? 0);
  payable = computed(() => Math.round(((this.cartService.cart()?.totalAmount ?? 0) - this.discount()) * 100) / 100);
  cashNumber = computed(() => Number(this.cash() ?? 0) || 0);

  constructor() {
    this.cartService.load().subscribe();
    effect(() => { if (this.requiresCard() && this.method() !== 'Card') this.method.set('Card'); });
    this.api.rewards().subscribe({ next: r => this.rewards.set(r) });
    this.api.myRedemptions().subscribe({ next: r => this.redemptions.set(r) });
    this.api.card().subscribe({ next: c => this.card.set(c), error: () => this.card.set({ hasCard: false, expired: false }) });
  }

  pad(n?: number | null) { return (n ?? 0).toString().padStart(2, '0'); }

  src = imageSrc;

  private run(call: { subscribe: (o: any) => unknown }, done?: () => void) {
    this.busy.set(true);
    call.subscribe({
      next: () => { this.busy.set(false); done?.(); },
      error: (e: unknown) => { this.busy.set(false); this.toast.show(errorMessage(e), 'error'); }
    });
  }

  setQty(productId: number, qty: number) { this.run(this.cartService.setQuantity(productId, qty)); }
  remove(productId: number) { this.run(this.cartService.remove(productId)); }
  clear() { this.run(this.cartService.clear()); }

  placeOrder() {
    const method = this.method();
    if (!method) return;

    if (method === 'Card') {
      const c = this.card();
      if (!c || !c.hasCard) { this.showCardPopup('No card is linked to your account yet. Add your card first, then come back to pay.'); return; }
      if (c.expired) { this.showCardPopup(`Your ${c.brand} card ending ${c.last4} has expired. Please add a new card.`); return; }
    }

    this.busy.set(true);
    const cash = method === 'Cash' ? this.cashNumber() : null;
    this.cartService.checkout(this.address().trim() || null, this.redemptionId(), method, cash).subscribe({
      next: order => {
        this.busy.set(false);
        let text = 'Order placed. Thank you!';
        if (order.paymentMethod === 'Cash' && (order.changeDue ?? 0) > 0)
          text += ` Please give us ${this.money(order.cashGiven ?? 0)} - your change is ${this.money(order.changeDue ?? 0)}.`;
        if (order.paymentMethod === 'Card') text += ' It was paid from your balance.';
        if ((order.gamePointsGranted ?? 0) > 0) text += ` ${order.gamePointsGranted} game points are already in your game account.`;
        this.auth.refreshBalance();
        if (order.coinsGranted > 0) text += ` ${order.coinsGranted} coins were added to your account.`;
        this.toast.show(text, 'success');
        this.router.navigate(['/orders']);
      },
      error: (e: unknown) => {
        this.busy.set(false);
        const code = errorCode(e);
        if (code === 'CARD_REQUIRED' || code === 'CARD_EXPIRED') this.showCardPopup(errorMessage(e));
        else this.toast.show(errorMessage(e), 'error');
      }
    });
  }

  private money(n: number) { return '$' + n.toFixed(2); }

  private showCardPopup(text: string) {
    this.popupText.set(text);
    this.cardPopup.set(true);
  }

  goAddCard() {
    this.cardPopup.set(false);
    this.router.navigate(['/settings'], { queryParams: { returnUrl: '/cart' } });
  }
}
