import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { Api, errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { CartService } from '../core/cart.service';
import { Game, Product } from '../core/models';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-game',
  imports: [RouterLink, CurrencyPipe, DatePipe, Icon],
  template: `
    @if (error()) {
      <p class="empty">{{ error() }}</p>
    } @else if (game(); as g) {
      <section class="stage rise">
        <div class="stage-art" aria-hidden="true">
          <span class="orb o1"></span><span class="orb o2"></span><span class="orb o3"></span>
          <app-icon name="game" [size]="110" />
          <span class="float f1"><app-icon name="coin" [size]="30" /></span>
          <span class="float f2"><app-icon name="coin" [size]="22" /></span>
          <span class="float f3"><app-icon name="star" [size]="24" /></span>
        </div>

        <div class="stage-info">
          <p class="eyebrow">Our game</p>
          <h1>{{ g.name }}</h1>
          <p class="lead">{{ g.description }}</p>
          <p class="price-line">
            <span class="coin-pill"><app-icon name="coin" [size]="18" /> {{ g.priceCoins }} special coins</span>
            <span class="muted">coins are the only way to pay for it</span>
          </p>

          @if (!g.loggedIn) {
            <div class="note">
              <p><strong>You need an account to get coins and buy the game.</strong></p>
              <div class="row">
                <a routerLink="/register" class="btn btn-primary">Create a free account</a>
                <a routerLink="/login" [queryParams]="{ returnUrl: '/game' }" class="btn btn-ghost">I already have one</a>
              </div>
            </div>
          } @else if (g.owned) {
            <div class="note ok">
              <app-icon name="check" [size]="22" />
              <div>
                <strong>You own {{ g.name }}.</strong>
                @if (g.purchasedAt) { <span class="muted"> Bought on {{ g.purchasedAt | date: 'mediumDate' }}.</span> }
              </div>
            </div>
          } @else {
            <p class="coins">Your coins: <strong>{{ g.coinBalance }}</strong></p>

            @if (!confirming()) {
              <button class="btn btn-primary btn-lg buy" data-test="buy-game" [disabled]="buying() || g.coinBalance < g.priceCoins"
                      (click)="confirming.set(true)">
                <app-icon name="game" [size]="20" /> Buy {{ g.name }} for {{ g.priceCoins }} coins
              </button>
              @if (g.coinBalance < g.priceCoins) {
                <p class="error-text">You need {{ g.priceCoins - g.coinBalance }} more coins. Buy our products to earn them.</p>
              }
            } @else {
              <div class="note">
                <p>Spend <strong>{{ g.priceCoins }} coins</strong> on {{ g.name }}? You will have {{ g.coinBalance - g.priceCoins }} coins left.</p>
                <div class="row">
                  <button class="btn btn-primary" data-test="confirm-buy" [disabled]="buying()" (click)="buy()">{{ buying() ? 'Buying...' : 'Yes, buy it' }}</button>
                  <button class="btn btn-ghost" [disabled]="buying()" (click)="confirming.set(false)">Cancel</button>
                </div>
              </div>
            }
          }
        </div>
      </section>

      @if (!g.owned) {
        <section class="section">
          <p class="eyebrow">Coins</p>
          <h2>How to get coins</h2>
          <p class="muted">Coins are not sold on their own. You earn <strong>{{ g.coinsPerTenDollars ?? 5 }} coins for every $10</strong> you spend on our other products, added to your account as soon as the order is paid.</p>
          <a class="btn btn-primary" routerLink="/shop"><app-icon name="coin" [size]="18" /> Shop and earn coins</a>
        </section>
      }
      <section class="section">
        <p class="eyebrow">In the game</p>
        <h2>Game points</h2>
        <p class="muted">Once you play, you earn points by surviving the nights and spend them at the fox merchant for potions and food. You can also <strong>buy game points here in the shop</strong>; they are added to the same account you use in the game.</p>
        <a class="btn btn-ghost" routerLink="/shop"><app-icon name="star" [size]="18" /> See the game points packs</a>
      </section>
    } @else {
      <p class="empty">Loading...</p>
    }
  `,
  styles: `
    .stage { display: grid; grid-template-columns: 1fr 1.25fr; gap: 2.5rem; align-items: center; }
    .stage-art {
      position: relative; min-height: 330px; border-radius: 28px; display: flex; align-items: center; justify-content: center; overflow: hidden;
      color: var(--accent); background: linear-gradient(150deg, var(--accent-soft), color-mix(in srgb, var(--primary) 14%, var(--surface)));
      border: 1px solid var(--border); box-shadow: var(--shadow);
    }
    .orb { position: absolute; border-radius: 50%; border: 2px solid color-mix(in srgb, var(--accent) 25%, transparent); }
    .o1 { width: 300px; height: 300px; } .o2 { width: 200px; height: 200px; } .o3 { width: 110px; height: 110px; background: color-mix(in srgb, var(--accent) 10%, transparent); }
    .stage-art > app-icon { position: relative; filter: drop-shadow(0 12px 18px color-mix(in srgb, var(--accent) 35%, transparent)); }
    .float { position: absolute; color: var(--gold); animation: bob 4s ease-in-out infinite; }
    .f1 { left: 14%; top: 18%; } .f2 { right: 16%; top: 26%; animation-delay: -1.3s; } .f3 { right: 22%; bottom: 16%; animation-delay: -2.4s; color: var(--primary); }
    @keyframes bob { 0%, 100% { transform: translateY(0) rotate(-6deg); } 50% { transform: translateY(-12px) rotate(6deg); } }
    .stage-info h1 { margin-bottom: .6rem; }
    .price-line { display: flex; align-items: center; gap: .8rem; flex-wrap: wrap; }
    .coin-pill { display: inline-flex; align-items: center; gap: .45rem; padding: .4rem .95rem; border-radius: 999px; background: var(--gold-soft); font-weight: 750; color: color-mix(in srgb, var(--gold) 55%, var(--text)); }
    .coins { font-size: 1.05rem; }
    .note { margin-top: .9rem; padding: 1rem 1.15rem; border-radius: 16px; background: var(--primary-soft); }
    .note p { margin: 0 0 .7rem; }
    .note.ok { display: flex; gap: .7rem; align-items: center; background: color-mix(in srgb, var(--success) 14%, transparent); color: var(--text); }
    .note.ok app-icon { color: var(--success); }
    .packs { grid-template-columns: repeat(auto-fit, minmax(240px, 1fr)); margin-top: 1.1rem; }
    .pack { position: relative; display: flex; flex-direction: column; gap: .35rem; transition: transform .2s, box-shadow .2s; }
    .pack:hover { transform: translateY(-4px); box-shadow: var(--shadow); }
    .pack.best { border-color: var(--gold); background: linear-gradient(170deg, var(--gold-soft), var(--surface) 55%); }
    .best-tag { position: absolute; right: 1rem; top: 1rem; background: var(--gold); color: #2b1d00; }
    .coins-stack { width: 64px; height: 64px; border-radius: 50%; background: var(--gold-soft); color: var(--gold); display: flex; align-items: center; justify-content: center; }
    @media (max-width: 800px) { .stage { grid-template-columns: 1fr; } .stage-art { min-height: 240px; } }
  `
})
export class GamePage {
  private api = inject(Api);
  private auth = inject(AuthService);
  private cart = inject(CartService);
  private toast = inject(ToastService);
  private router = inject(Router);

  game = signal<Game | null>(null);
  products = signal<Product[]>([]);
  error = signal('');
  confirming = signal(false);
  buying = signal(false);
  adding = signal<number | null>(null);

  packs = computed(() =>
    this.products().filter(p => p.type === 'GameCurrency' && (p.coinAmount ?? 0) > 0)
      .sort((a, b) => (a.coinAmount ?? 0) - (b.coinAmount ?? 0)));

  constructor() {
    this.load();
    this.api.products().subscribe({ next: p => this.products.set(p) });
  }

  private load() {
    this.api.game().subscribe({
      next: g => this.game.set(g),
      error: e => this.error.set(errorMessage(e))
    });
  }

  buy() {
    this.buying.set(true);
    this.api.buyGame().subscribe({
      next: g => {
        this.buying.set(false);
        this.confirming.set(false);
        this.game.set(g);
        this.auth.refreshBalance();
        this.toast.show(`You bought ${g.name}. Enjoy!`, 'success');
      },
      error: e => {
        this.buying.set(false);
        this.confirming.set(false);
        this.toast.show(errorMessage(e), 'error');
        this.load();
      }
    });
  }

  addPack(p: Product) {
    if (!this.auth.isLoggedIn()) {
      this.toast.show('Please log in to buy coins.', 'info');
      this.router.navigate(['/login'], { queryParams: { returnUrl: '/game' } });
      return;
    }
    this.adding.set(p.id);
    this.cart.add(p.id, 1).subscribe({
      next: () => { this.adding.set(null); this.toast.show(`${p.name} added to your cart. Open the cart to pay.`, 'success'); },
      error: e => { this.adding.set(null); this.toast.show(errorMessage(e), 'error'); }
    });
  }
}
