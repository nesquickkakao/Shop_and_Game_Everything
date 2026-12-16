import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api } from '../core/api';
import { AuthService } from '../core/auth.service';
import { Category, Game, Product, SiteUpdate } from '../core/models';
import { Icon } from '../shared/icon';
import { ProductArt } from '../shared/product-art';

@Component({
  selector: 'app-home',
  imports: [RouterLink, DatePipe, CurrencyPipe, Icon, ProductArt],
  template: `
    <section class="hero">
      <div class="hero-text rise">
        <p class="eyebrow">{{ greeting() }}</p>
        <h1>
          @if (auth.session()) { Good to see you again, {{ firstName() }}. }
          @else { Come on in, and have a look around. }
        </h1>
        <p class="lead">
          @if (auth.session()) {
            Your cart is where you left it, and the game is waiting.
            You have <strong>{{ auth.coins() }} coins</strong> to play with.
          } @else {
            This is a small online shop for everyday things - phones, clothes, gadgets - and it is also the home of
            <strong>{{ game()?.name ?? 'our game' }}</strong>, our own game application. Browse, pick what you like,
            and pay the way that suits you: cash or card.
          }
        </p>
        <div class="row">
          <a routerLink="/shop" class="btn btn-primary btn-lg">Browse the shop <app-icon name="arrow" [size]="18" /></a>
          <a routerLink="/game" class="btn btn-ghost btn-lg">See the game</a>
          @if (!auth.isLoggedIn()) {
            <a routerLink="/register" class="btn btn-ghost btn-lg">Create a free account</a>
          }
        </div>
        <ul class="ticks">
          <li><app-icon name="cash" [size]="18" /> Pay with cash or card</li>
          <li><app-icon name="star" [size]="18" /> Points on every order</li>
          <li><app-icon name="game" [size]="18" /> The game is paid with coins</li>
        </ul>
      </div>

      <div class="hero-art rise-2" aria-hidden="true">
        @for (p of featured(); track p.id; let i = $index) {
          <div class="tile" [class]="'tile t' + i">
            <app-product-art [product]="p" [categories]="categories()" height="100%" [iconSize]="46" />
          </div>
        }
        <div class="coin-badge">
          <app-icon name="coin" [size]="26" />
          <div><strong>Coins</strong><span>earned with every order</span></div>
        </div>
      </div>
    </section>

    <section class="stats rise-3">
      <div><strong>{{ productCount() }}</strong><span>things in the shop</span></div>
      <div><strong>{{ topCategoryCount() }}</strong><span>departments to wander</span></div>
      <div><strong>1 point</strong><span>for every $5 you spend</span></div>
    </section>

    <section class="section">
      <p class="eyebrow">What this place is</p>
      <h2>Two things, one place</h2>
      <div class="two">
        <article class="card panel">
          <span class="panel-icon"><app-icon name="bag" [size]="30" /></span>
          <h3>The shop</h3>
          <p class="muted">
            Phones, laptops, clothes, shoes and little extras. Put what you like in the cart, choose cash or card, and
            collect loyalty points you can spend on rewards.
          </p>
          <a routerLink="/shop" class="btn btn-ghost btn-sm">Go to the shop <app-icon name="arrow" [size]="16" /></a>
        </article>
        <article class="card panel game">
          <span class="panel-icon"><app-icon name="game" [size]="30" /></span>
          <h3>{{ game()?.name ?? 'Our game' }}</h3>
          <p class="muted">
            {{ game()?.description ?? 'Our game application.' }}
            It is paid with special coins only{{ game() ? ' (' + game()!.priceCoins + ' coins)' : '' }}.
            Coins are sold right here in the shop, and you need an account to get them.
          </p>
          <a routerLink="/game" class="btn btn-primary btn-sm">Get the game <app-icon name="arrow" [size]="16" /></a>
        </article>
      </div>
    </section>

    <section class="section">
      <p class="eyebrow">Getting started</p>
      <h2>How it works</h2>
      <ol class="steps">
        <li><span class="num">1</span><div><strong>Make an account</strong><p class="muted">Free, and it takes a minute. You need it to get coins.</p></div></li>
        <li><span class="num">2</span><div><strong>Shop and earn coins</strong><p class="muted">Coins are not for sale. Every order of our products earns them. Pay with cash or card.</p></div></li>
        <li><span class="num">3</span><div><strong>Spend them on the game</strong><p class="muted">One click on the game page. Coins are the only way to pay for it.</p></div></li>
        <li><span class="num">4</span><div><strong>Keep collecting</strong><p class="muted">Every order earns points you can turn into rewards.</p></div></li>
      </ol>
    </section>

    @if (picks().length > 0) {
      <section class="section">
        <div class="row spread">
          <div><p class="eyebrow">Take a look</p><h2 style="margin:0">From the shelves</h2></div>
          <a routerLink="/shop" class="btn btn-ghost btn-sm">See everything <app-icon name="arrow" [size]="16" /></a>
        </div>
        <div class="grid picks">
          @for (p of picks(); track p.id) {
            <a class="card pick" [routerLink]="['/product', p.id]">
              <app-product-art [product]="p" [categories]="categories()" height="120px" [iconSize]="46" />
              <span class="muted small">{{ p.category }}</span>
              <strong>{{ p.name }}</strong>
              <span class="price">{{ p.price | currency }}</span>
            </a>
          }
        </div>
      </section>
    }

    @if (latest().length > 0) {
      <section class="section">
        <div class="row spread">
          <div><p class="eyebrow">News</p><h2 style="margin:0">Latest updates</h2></div>
          <a routerLink="/updates">See all</a>
        </div>
        <div class="two news">
          @for (u of latest(); track u.id) {
            <article class="card">
              <span class="muted small">{{ u.createdAt | date: 'mediumDate' }}</span>
              <h3>{{ u.title }}</h3>
              <p class="muted preview">{{ u.body }}</p>
            </article>
          }
        </div>
      </section>
    }

    <section class="card contact-cta">
      <span class="panel-icon"><app-icon name="chat" [size]="28" /></span>
      <div class="grow">
        <h3 style="margin:0 0 .15rem">Something on your mind?</h3>
        <span class="muted">A question, an idea, a problem with an order - write to us. We read every message.</span>
      </div>
      <a routerLink="/contact" class="btn btn-primary">Write to us</a>
    </section>
  `,
  styles: `
    .hero { display: grid; grid-template-columns: 1.15fr 1fr; gap: 2.5rem; align-items: center; padding-block: 1rem 0; }
    .hero h1 { font-size: clamp(2.2rem, 5vw, 3.4rem); margin-bottom: 1rem; }
    .ticks { list-style: none; padding: 0; margin: 1.6rem 0 0; display: flex; flex-wrap: wrap; gap: .5rem 1.4rem; color: var(--muted); font-size: .92rem; }
    .ticks li { display: flex; align-items: center; gap: .45rem; }
    .ticks app-icon { color: var(--accent); }

    .hero-art { position: relative; min-height: 380px; }
    .tile { position: absolute; width: 46%; height: 44%; border-radius: 22px; box-shadow: var(--shadow); border: 5px solid var(--surface); overflow: hidden; background: var(--surface); }
    .tile app-product-art { height: 100%; }
    .t0 { left: 2%; top: 4%; transform: rotate(-5deg); }
    .t1 { right: 2%; top: 0; transform: rotate(4deg); }
    .t2 { left: 9%; bottom: 3%; transform: rotate(3deg); }
    .t3 { right: 7%; bottom: 8%; transform: rotate(-4deg); }
    .coin-badge {
      position: absolute; left: 50%; top: 50%; transform: translate(-50%, -50%) rotate(-3deg); z-index: 2;
      display: flex; gap: .6rem; align-items: center; padding: .7rem 1.1rem; border-radius: 999px;
      background: var(--gold-soft); color: color-mix(in srgb, var(--gold) 65%, var(--text)); box-shadow: var(--shadow); border: 2px solid var(--surface);
    }
    .coin-badge div { display: flex; flex-direction: column; line-height: 1.15; color: var(--text); }
    .coin-badge span { font-size: .8rem; color: var(--muted); }

    .stats { display: grid; grid-template-columns: repeat(3, 1fr); margin-top: 2.5rem; border-block: 1px solid var(--border); }
    .stats div { padding: 1.2rem 1rem; text-align: center; display: flex; flex-direction: column; }
    .stats div + div { border-left: 1px solid var(--border); }
    .stats strong { font-family: var(--font-display); font-size: 1.8rem; color: var(--primary); }
    .stats span { color: var(--muted); font-size: .9rem; }

    .two { display: grid; grid-template-columns: repeat(auto-fit, minmax(300px, 1fr)); gap: 1.1rem; }
    .panel { display: flex; flex-direction: column; align-items: flex-start; gap: .1rem; padding: 1.6rem; }
    .panel-icon { width: 52px; height: 52px; border-radius: 16px; display: inline-flex; align-items: center; justify-content: center; background: var(--primary-soft); color: var(--primary); margin-bottom: .8rem; }
    .panel.game { background: linear-gradient(160deg, var(--accent-soft), var(--surface) 70%); border-color: color-mix(in srgb, var(--accent) 45%, var(--border)); }
    .panel.game .panel-icon { background: var(--accent); color: #fff; }
    :root[data-theme='dark'] .panel.game .panel-icon { color: #0b1f1e; }
    .panel p { flex: 1; }

    .steps { list-style: none; margin: 0; padding: 0; display: grid; grid-template-columns: repeat(auto-fit, minmax(230px, 1fr)); gap: 1.2rem; counter-reset: s; }
    .steps li { display: flex; gap: .9rem; align-items: flex-start; }
    .steps p { margin: .15rem 0 0; font-size: .92rem; }
    .num { flex: none; width: 38px; height: 38px; border-radius: 50%; background: var(--primary); color: var(--on-primary); display: flex; align-items: center; justify-content: center; font-family: var(--font-display); font-weight: 800; font-size: 1.1rem; box-shadow: 0 5px 12px color-mix(in srgb, var(--primary) 30%, transparent); }

    .picks { margin-top: 1.2rem; }
    .pick { display: flex; flex-direction: column; gap: .15rem; text-decoration: none; color: var(--text); padding: .8rem; transition: transform .2s, box-shadow .2s; }
    .pick:hover { transform: translateY(-4px); box-shadow: var(--shadow); color: var(--text); }
    .pick app-product-art { margin-bottom: .6rem; }
    .small { font-size: .82rem; }

    .news .card h3 { margin: .2rem 0 .4rem; }
    .preview { display: -webkit-box; -webkit-line-clamp: 3; -webkit-box-orient: vertical; overflow: hidden; margin: 0; }
    .contact-cta { margin-top: 3rem; display: flex; align-items: center; gap: 1.2rem; flex-wrap: wrap; padding: 1.5rem; background: linear-gradient(120deg, var(--primary-soft), var(--surface)); }
    .contact-cta .panel-icon { margin: 0; }

    @media (max-width: 860px) {
      .hero { grid-template-columns: 1fr; }
      .hero-art { min-height: 300px; }
      .stats { grid-template-columns: 1fr; }
      .stats div + div { border-left: 0; border-top: 1px solid var(--border); }
    }
  `
})
export class HomePage {
  protected auth = inject(AuthService);
  private api = inject(Api);

  game = signal<Game | null>(null);
  categories = signal<Category[]>([]);
  products = signal<Product[]>([]);
  private updates = signal<SiteUpdate[]>([]);

  latest = computed(() => this.updates().slice(0, 2));
  private sellable = computed(() => this.products().filter(p => p.type !== 'GameCurrency' && p.stock > 0));
  productCount = computed(() => this.sellable().length || this.products().length);
  topCategoryCount = computed(() => this.categories().filter(c => c.parentId === null && c.name.toLowerCase() !== 'game coins').length);
  cheapestCoins = computed(() => {
    const prices = this.products().filter(p => p.type === 'GameCurrency').map(p => p.price);
    return prices.length ? Math.min(...prices) : null;
  });

  featured = computed(() => this.onePerCategory(4, 0));
  picks = computed(() => this.onePerCategory(4, 1));

  firstName = computed(() => (this.auth.session()?.fullName ?? '').split(' ')[0]);
  greeting = computed(() => {
    const h = new Date().getHours();
    return h < 12 ? 'Good morning' : h < 18 ? 'Good afternoon' : 'Good evening';
  });

  constructor() {
    this.api.game().subscribe({ next: g => this.game.set(g), error: () => {  } });
    this.api.updates().subscribe({ next: u => this.updates.set(u), error: () => {  } });
    this.api.categories().subscribe({ next: c => this.categories.set(c), error: () => {  } });
    this.api.products().subscribe({ next: p => this.products.set(p), error: () => {  } });
  }

  private onePerCategory(count: number, group: number): Product[] {
    const firsts = new Map<number, Product>();
    for (const p of this.sellable()) if (p.categoryId != null && !firsts.has(p.categoryId)) firsts.set(p.categoryId, p);
    return [...firsts.values()].slice(group * count, group * count + count);
  }
}
