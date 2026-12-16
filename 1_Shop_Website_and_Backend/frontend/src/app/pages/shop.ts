import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Api, errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { CartService } from '../core/cart.service';
import { Category, Product } from '../core/models';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';
import { ProductArt } from '../shared/product-art';

@Component({
  selector: 'app-shop',
  imports: [FormsModule, RouterLink, CurrencyPipe, Icon, ProductArt],
  template: `
    <div class="row spread head rise">
      <div>
        <p class="eyebrow">The shop</p>
        <h1>Find something you like</h1>
      </div>
      <span class="muted count">{{ filtered().length }} of {{ products().length }} items</span>
    </div>

    <div class="card filters rise-2">
      <div class="search">
        <app-icon name="search" [size]="18" />
        <input type="search" placeholder="Search by name or description" [(ngModel)]="search" aria-label="Search" />
      </div>
      <select [(ngModel)]="sort" aria-label="Sort">
        <option value="name">Name A to Z</option>
        <option value="priceAsc">Price: low to high</option>
        <option value="priceDesc">Price: high to low</option>
      </select>
      <input class="price-input" type="number" min="0" placeholder="Max price" [(ngModel)]="maxPrice" aria-label="Maximum price" />
      <label class="check"><input type="checkbox" [(ngModel)]="inStockOnly" /> In stock only</label>
    </div>

    <div class="chips" role="tablist" aria-label="Categories">
      <button class="pill" [class.on]="category() === null" (click)="category.set(null)">All</button>
      @for (c of roots(); track c.id) {
        <button class="pill" [class.on]="activeRoot()?.id === c.id" (click)="category.set(c.id)">{{ c.name }}</button>
      }
    </div>
    @if (activeRoot(); as root) {
      <div class="chips sub">
        <button class="pill small" [class.on]="category() === root.id" (click)="category.set(root.id)">All {{ root.name }}</button>
        @for (c of childrenOf(root.id); track c.id) {
          <button class="pill small" [class.on]="category() === c.id" (click)="category.set(c.id)">{{ c.name }}</button>
        }
      </div>
    }

    @if (loading()) {
      <p class="empty">Loading the shelves...</p>
    } @else if (error()) {
      <div class="empty">
        <p>{{ error() }}</p>
        <button class="btn btn-primary" (click)="load()">Try again</button>
      </div>
    } @else if (filtered().length === 0) {
      <div class="empty">
        <p>Nothing matches that. Try fewer filters.</p>
      </div>
    } @else {
      <div class="grid">
        @for (p of filtered(); track p.id) {
          <article class="card product">
            <a class="thumb" [routerLink]="['/product', p.id]" [attr.aria-label]="'View ' + p.name">
              <app-product-art [product]="p" [categories]="categories()" height="150px" />
            </a>
            <div class="body">
              <span class="muted small">{{ p.category }}</span>
              <h3><a [routerLink]="['/product', p.id]">{{ p.name }}</a></h3>
              <div class="row spread">
                <span class="price">{{ p.price | currency }}</span>
                @if (p.stock === 0) { <span class="badge bad">Sold out</span> }
                @else if (p.stock <= 5) { <span class="badge warn">Only {{ p.stock }} left</span> }
                @else { <span class="badge ok">In stock</span> }
              </div>
            </div>
            <button class="btn btn-primary btn-block" [disabled]="p.stock === 0 || adding() === p.id" (click)="add(p)">
              <app-icon name="cart" [size]="17" />
              {{ adding() === p.id ? 'Adding...' : 'Add to cart' }}
            </button>
          </article>
        }
      </div>
    }
  `,
  styles: `
    .head { margin-bottom: 1.1rem; align-items: flex-end; }
    .head h1 { margin: 0; }
    .count { font-size: .92rem; }
    .filters { display: flex; gap: .75rem; flex-wrap: wrap; align-items: center; margin-bottom: 1rem; padding: .9rem 1rem; }
    .search { flex: 1; min-width: 220px; position: relative; display: flex; align-items: center; }
    .search app-icon { position: absolute; left: .85rem; color: var(--muted); }
    .search input { padding-left: 2.5rem; }
    .filters select { width: auto; }
    .price-input { width: 130px; }
    .check { display: flex; align-items: center; gap: .45rem; margin: 0; font-weight: 600; white-space: nowrap; }
    .chips { display: flex; gap: .5rem; flex-wrap: wrap; margin-bottom: .75rem; }
    .pill { padding: .42rem 1rem; border-radius: 999px; border: 1.5px solid var(--border); background: var(--surface); color: var(--text); font: inherit; font-weight: 600; font-size: .92rem; cursor: pointer; transition: background .15s, border-color .15s; }
    .pill:hover { background: var(--hover); border-color: var(--muted); }
    .pill.on { background: var(--primary); border-color: var(--primary); color: var(--on-primary); }
    .pill.small { font-size: .85rem; padding: .28rem .8rem; }
    .sub { margin-top: -.15rem; margin-bottom: 1.2rem; }
    .product { display: flex; flex-direction: column; gap: .8rem; padding: .75rem; transition: transform .2s, box-shadow .2s; }
    .product:hover { transform: translateY(-4px); box-shadow: var(--shadow); }
    .thumb { display: block; border-radius: 14px; }
    .body { flex: 1; display: flex; flex-direction: column; gap: .3rem; padding-inline: .25rem; }
    .body h3 { margin: 0; font-size: 1.08rem; font-family: inherit; font-weight: 700; }
    .body h3 a { color: var(--text); text-decoration: none; }
    .body h3 a:hover { color: var(--primary); }
    .small { font-size: .8rem; }
  `
})
export class ShopPage {
  private api = inject(Api);
  private auth = inject(AuthService);
  private cart = inject(CartService);
  private toast = inject(ToastService);
  private router = inject(Router);

  products = signal<Product[]>([]);
  categories = signal<Category[]>([]);
  loading = signal(true);
  error = signal('');
  adding = signal<number | null>(null);

  search = signal('');
  sort = signal('name');
  maxPrice = signal<number | null>(null);
  inStockOnly = signal(false);
  category = signal<number | null>(null);

  roots = computed(() => this.categories().filter(c => c.parentId === null));
  childrenOf = (id: number) => this.categories().filter(c => c.parentId === id);

  activeRoot = computed(() => {
    const sel = this.category();
    if (sel === null) return null;
    const cats = this.categories();
    let c = cats.find(x => x.id === sel);
    while (c?.parentId != null) c = cats.find(x => x.id === c!.parentId);
    return c ?? null;
  });

  private selectedIds = computed(() => {
    const sel = this.category();
    if (sel === null) return null;
    const ids = new Set<number>([sel]);
    let added = true;
    while (added) {
      added = false;
      for (const c of this.categories())
        if (c.parentId !== null && ids.has(c.parentId) && !ids.has(c.id)) { ids.add(c.id); added = true; }
    }
    return ids;
  });

  filtered = computed(() => {
    const text = this.search().trim().toLowerCase();
    const ids = this.selectedIds();
    const max = this.maxPrice();
    let list = this.products().filter(p =>
      (!text || p.name.toLowerCase().includes(text) || (p.description ?? '').toLowerCase().includes(text)) &&
      (ids === null || (p.categoryId != null && ids.has(p.categoryId))) &&
      (max == null || p.price <= max) &&
      (!this.inStockOnly() || p.stock > 0));
    const sort = this.sort();
    list = [...list].sort((a, b) =>
      sort === 'priceAsc' ? a.price - b.price :
      sort === 'priceDesc' ? b.price - a.price :
      a.name.localeCompare(b.name));
    return list;
  });

  constructor() {
    this.load();
  }

  load() {
    this.loading.set(true);
    this.error.set('');
    this.api.categories().subscribe({ next: c => this.categories.set(c) });
    this.api.products().subscribe({
      next: p => { this.products.set(p); this.loading.set(false); },
      error: e => { this.error.set(errorMessage(e)); this.loading.set(false); }
    });
  }

  add(p: Product) {
    if (!this.auth.isLoggedIn()) {
      this.toast.show('Please log in to add items to your cart.', 'info');
      this.router.navigate(['/login'], { queryParams: { returnUrl: '/shop' } });
      return;
    }
    this.adding.set(p.id);
    this.cart.add(p.id, 1).subscribe({
      next: () => { this.adding.set(null); this.toast.show(`${p.name} is in your cart`, 'success'); },
      error: e => { this.adding.set(null); this.toast.show(errorMessage(e), 'error'); }
    });
  }
}
