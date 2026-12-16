import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api, errorMessage } from '../core/api';
import { Order } from '../core/models';
import { Icon } from '../shared/icon';
import { statusClass } from '../shared/util';

@Component({
  selector: 'app-orders',
  imports: [CurrencyPipe, DatePipe, RouterLink, Icon],
  template: `
    <p class="eyebrow">Your history</p>
    <h1>My orders</h1>
    @if (loading()) {
      <p class="empty">Loading orders...</p>
    } @else if (error()) {
      <p class="empty">{{ error() }}</p>
    } @else if (orders().length === 0) {
      <div class="empty card">
        <app-icon name="bag" [size]="42" />
        <p>You have not placed any orders yet.</p>
        <a routerLink="/shop" class="btn btn-primary">Start shopping</a>
      </div>
    } @else {
      @for (o of orders(); track o.id) {
        <article class="card order rise">
          <div class="row spread">
            <div>
              <strong class="num">Order #{{ o.id }}</strong>
              <span class="muted"> · {{ o.orderDate | date: 'medium' }}</span>
            </div>
            <span class="badge" [class]="'badge ' + cls(o.gamePointsOnly ? 'Paid' : o.status)" data-test="order-status">{{ o.gamePointsOnly ? 'Paid' : o.status }}</span>
          </div>

          @if (o.gamePointsOnly) {

          } @else if (o.status !== 'Cancelled') {
            <ol class="track" aria-label="Order progress">
              <li [class.done]="step(o) >= 0"><span class="dot"></span>Paid</li>
              <li [class.done]="step(o) >= 1"><span class="dot"></span>Shipped</li>
              <li [class.done]="step(o) >= 2"><span class="dot"></span>Delivered</li>
            </ol>
          } @else {
            <p class="muted cancelled">This order was cancelled.</p>
          }

          <table>
            <thead><tr><th>Product</th><th>Qty</th><th>Price</th><th>Total</th></tr></thead>
            <tbody>
              @for (i of o.items; track i.productId) {
                <tr>
                  <td>{{ i.productName }}</td><td>{{ i.quantity }}</td>
                  <td>{{ i.unitPrice | currency }}</td><td>{{ i.lineTotal | currency }}</td>
                </tr>
              }
            </tbody>
          </table>

          <div class="row spread foot">
            <span class="muted meta">
              @if (!o.gamePointsOnly) {
              <span data-test="pay-info">{{ payInfo(o) }}</span>
              @if (o.shippingAddress) { <span> · Ship to: {{ o.shippingAddress }}</span> }
              @if (o.pointsEarned > 0) { <span> · +{{ o.pointsEarned }} points</span> }
              @if (o.coinsGranted > 0) { <span> · +{{ o.coinsGranted }} coins</span> }
              }
            </span>
            <span>
              @if (o.discountAmount > 0) { <span class="muted">Discount -{{ o.discountAmount | currency }} · </span> }
              <strong class="price">{{ o.totalAmount | currency }}</strong>
            </span>
          </div>
        </article>
      }
    }
  `,
  styles: `
    .order { margin-bottom: 1.1rem; }
    .num { font-family: var(--font-display); font-size: 1.15rem; }
    .track { list-style: none; display: flex; margin: 1rem 0 .6rem; padding: 0; }
    .track li { flex: 1; display: flex; flex-direction: column; align-items: flex-start; gap: .35rem; position: relative; font-size: .82rem; color: var(--muted); font-weight: 600; }
    .track li::before { content: ''; position: absolute; left: 14px; right: -14px; top: 6px; height: 3px; background: var(--border); border-radius: 3px; }
    .track li:last-child::before { display: none; }
    .track li.done { color: var(--text); }
    .track li.done::before { background: var(--primary); }
    .dot { position: relative; z-index: 1; width: 15px; height: 15px; border-radius: 50%; background: var(--surface); border: 3px solid var(--border); }
    .track li.done .dot { border-color: var(--primary); background: var(--primary); }
    .cancelled { margin: .8rem 0; }
    .foot { margin-top: .8rem; font-size: .92rem; }
    .empty app-icon { color: var(--muted); }
  `
})
export class OrdersPage {
  private api = inject(Api);
  orders = signal<Order[]>([]);
  loading = signal(true);
  error = signal('');
  cls = statusClass;

  constructor() {
    this.api.myOrders().subscribe({
      next: o => { this.orders.set(o); this.loading.set(false); },
      error: e => { this.error.set(errorMessage(e)); this.loading.set(false); }
    });
  }

  step(o: Order): number {
    return o.status === 'Delivered' ? 2 : o.status === 'Shipped' ? 1 : 0;
  }

  payInfo(o: Order): string {
    const m = (n: number) => '$' + n.toFixed(2);
    if (o.paymentMethod === 'Cash')
      return `Paid with cash (you gave ${m(o.cashGiven ?? o.totalAmount)}, change ${m(o.changeDue ?? 0)})`;
    if (o.paymentMethod === 'Card')
      return `Paid by card ${o.cardBrand ?? ''} •••• ${o.cardLast4 ?? ''}`.replace('  ', ' ');
    return 'Paid from shop balance';
  }
}
