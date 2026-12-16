import { CurrencyPipe } from '@angular/common';
import { Component, DestroyRef, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { Api, errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { CartService } from '../core/cart.service';
import { imageSrc } from '../core/config';
import { Category, Product } from '../core/models';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';
import { ProductArt } from '../shared/product-art';

@Component({
  selector: 'app-product',
  imports: [CurrencyPipe, RouterLink, Icon, ProductArt],
  template: `
    <a routerLink="/shop" class="back"><app-icon name="arrow" [size]="16" /> Back to the shop</a>
    @if (loading()) {
      <p class="empty">Loading...</p>
    } @else if (error()) {
      <p class="empty">{{ error() }}</p>
    } @else if (product(); as p) {
      <div class="detail card rise">
        <div class="gallery">
          @if (pictures().length > 0) {
            <div class="main-photo">
              <img [src]="pictures()[selected()]" [alt]="p.name" data-test="main-photo" />
            </div>
            @if (pictures().length > 1) {
              <div class="thumbs">
                @for (src of pictures(); track src; let i = $index) {
                  <button type="button" class="t" [class.on]="i === selected()" (click)="selected.set(i)" [attr.aria-label]="'Show picture ' + (i + 1)">
                    <img [src]="src" alt="" loading="lazy" />
                  </button>
                }
              </div>
            }
          } @else {
            <app-product-art [product]="p" [categories]="categories()" height="320px" [iconSize]="120" />
          }
        </div>

        <div class="info">
          <span class="badge">{{ p.category }}</span>
          <h1>{{ p.name }}</h1>
          <p class="desc">{{ p.description || 'No description yet.' }}</p>
          <p class="price big">{{ p.price | currency }}</p>
          @if (p.stock === 0) { <span class="badge bad">Sold out</span> }
          @else if (p.stock <= 5) { <span class="badge warn">Only {{ p.stock }} left</span> }
          @else { <span class="badge ok">In stock ({{ p.stock }})</span> }
          @if (p.type === 'GamePoints') {
            <p class="coin-note"><app-icon name="star" [size]="18" /> Gives you <strong>{{ p.gamePointsAmount }} game points</strong> to spend at the fox merchant in our game.</p>
          }
          @if (p.type === 'GameCurrency') {
            <p class="coin-note"><app-icon name="coin" [size]="18" /> Gives you <strong>{{ p.coinAmount }} coins</strong> for our game.</p>
          }
          <div class="row buy">
            <div class="qty">
              <button class="btn btn-ghost btn-sm" (click)="change(-1)" [disabled]="qty() <= 1" aria-label="Less">-</button>
              <span>{{ qty() }}</span>
              <button class="btn btn-ghost btn-sm" (click)="change(1, p.stock)" [disabled]="qty() >= p.stock" aria-label="More">+</button>
            </div>
            <button class="btn btn-primary" [disabled]="p.stock === 0 || busy()" (click)="add(p)">
              <app-icon name="cart" [size]="17" />
              {{ busy() ? 'Adding...' : 'Add to cart' }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: `
    .back { display: inline-flex; align-items: center; gap: .4rem; margin-bottom: 1rem; text-decoration: none; font-weight: 600; }
    .back app-icon { transform: rotate(180deg); }
    .detail { display: grid; grid-template-columns: minmax(240px, 1.1fr) 1.2fr; gap: 2rem; padding: 1.5rem; }
    .main-photo { border-radius: 18px; overflow: hidden; background: var(--hover); aspect-ratio: 4 / 3; }
    .main-photo img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .thumbs { display: flex; gap: .55rem; margin-top: .7rem; flex-wrap: wrap; }
    .t { width: 70px; height: 56px; padding: 0; border-radius: 12px; overflow: hidden; border: 2px solid var(--border); background: var(--hover); cursor: pointer; opacity: .75; transition: opacity .15s, border-color .15s; }
    .t:hover { opacity: 1; }
    .t.on { border-color: var(--primary); opacity: 1; }
    .t img { width: 100%; height: 100%; object-fit: cover; display: block; }
    .info h1 { margin: .6rem 0; }
    .desc { color: var(--muted); font-size: 1.05rem; }
    .price.big { font-size: 2rem; margin: .6rem 0; font-family: var(--font-display); }
    .coin-note { display: flex; align-items: center; gap: .5rem; margin-top: 1rem; padding: .7rem .9rem; border-radius: 12px; background: var(--gold-soft); }
    .buy { margin-top: 1.4rem; }
    .qty { display: flex; align-items: center; gap: .6rem; font-weight: 700; }
    .qty span { min-width: 1.6rem; text-align: center; }
    @media (max-width: 700px) { .detail { grid-template-columns: 1fr; } }
  `
})
export class ProductPage {
  private api = inject(Api);
  private auth = inject(AuthService);
  private cart = inject(CartService);
  private toast = inject(ToastService);
  private router = inject(Router);

  product = signal<Product | null>(null);
  categories = signal<Category[]>([]);
  loading = signal(true);
  error = signal('');
  qty = signal(1);
  busy = signal(false);
  selected = signal(0);

  pictures = computed(() => (this.product()?.images ?? []).map(i => imageSrc(i.url)!).filter(Boolean));

  constructor() {
    this.api.categories().subscribe({ next: c => this.categories.set(c) });
    inject(ActivatedRoute).paramMap.pipe(takeUntilDestroyed(inject(DestroyRef))).subscribe(params => {
      this.loading.set(true);
      this.error.set('');
      this.qty.set(1);
      this.selected.set(0);
      this.api.product(Number(params.get('id'))).subscribe({
        next: p => { this.product.set(p); this.loading.set(false); },
        error: e => { this.error.set(errorMessage(e)); this.loading.set(false); }
      });
    });
  }

  change(delta: number, max = 1000) {
    this.qty.update(q => Math.min(max, Math.max(1, q + delta)));
  }

  add(p: Product) {
    if (!this.auth.isLoggedIn()) {
      this.toast.show('Please log in to add items to your cart.', 'info');
      this.router.navigate(['/login'], { queryParams: { returnUrl: this.router.url } });
      return;
    }
    this.busy.set(true);
    this.cart.add(p.id, this.qty()).subscribe({
      next: () => { this.busy.set(false); this.toast.show(`${p.name} is in your cart`, 'success'); },
      error: e => { this.busy.set(false); this.toast.show(errorMessage(e), 'error'); }
    });
  }
}
