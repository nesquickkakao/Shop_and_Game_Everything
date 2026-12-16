import { Component, computed, effect, input, signal } from '@angular/core';
import { imageSrc } from '../core/config';
import { Category, Product } from '../core/models';
import { artFor } from './util';
import { Icon } from './icon';

@Component({
  selector: 'app-product-art',
  imports: [Icon],
  template: `
    @if (src() && !broken()) {
      <div class="photo" [style.height]="height()">
        <img [src]="src()!" [alt]="product().name" loading="lazy" (error)="broken.set(true)" />
      </div>
    } @else {
      <div class="art" [style.--h]="art().hue" [style.height]="height()">
        <span class="ring r1"></span><span class="ring r2"></span>
        <app-icon [name]="art().icon" [size]="iconSize()" />
      </div>
    }
  `,
  styles: `
    :host { display: block; }
    .photo { overflow: hidden; border-radius: 14px; background: var(--hover); }
    .photo img { width: 100%; height: 100%; object-fit: cover; display: block; transition: transform .35s; }
    :host-context(.product:hover) .photo img, :host-context(.pick:hover) .photo img { transform: scale(1.05); }
    .art {
      position: relative; overflow: hidden; display: flex; align-items: center; justify-content: center; border-radius: 14px;
      color: hsl(var(--h) 45% var(--art-fg));
      background: linear-gradient(145deg, hsl(var(--h) var(--art-s) var(--art-l1)), hsl(calc(var(--h) + 28) var(--art-s) var(--art-l2)));
    }
    .ring { position: absolute; border-radius: 50%; border: 2px solid hsl(var(--h) 50% var(--art-fg) / .18); }
    .r1 { width: 140%; aspect-ratio: 1; left: -35%; top: -75%; }
    .r2 { width: 90%; aspect-ratio: 1; right: -30%; bottom: -55%; }
    app-icon { position: relative; filter: drop-shadow(0 6px 10px hsl(var(--h) 50% 30% / .18)); }
  `
})
export class ProductArt {
  product = input.required<Product>();
  categories = input<Category[]>([]);
  height = input('150px');
  iconSize = input(58);

  broken = signal(false);
  src = computed(() => imageSrc(this.product().imageUrl));
  art = computed(() => artFor(this.product(), this.categories()));

  constructor() {
    effect(() => { this.src(); this.broken.set(false); });
  }
}
