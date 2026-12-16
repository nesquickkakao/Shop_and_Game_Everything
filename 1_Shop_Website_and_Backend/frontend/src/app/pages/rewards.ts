import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { Api, errorMessage } from '../core/api';
import { LoyaltyBalance, PointTransaction, Redemption, Reward } from '../core/models';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-rewards',
  imports: [CurrencyPipe, DatePipe, RouterLink, Icon],
  template: `
    <p class="eyebrow">Thank you for shopping</p>
    <h1>Rewards</h1>
    <p class="lead">You earn 1 point for every full $5 you spend. Trade points for rewards, then use them at checkout.</p>

    <div class="stats rise">
      <div class="card stat"><app-icon name="star" [size]="26" /><span class="muted">Points balance</span><strong>{{ balance()?.pointsBalance ?? 0 }}</strong></div>
      <div class="card stat"><app-icon name="gift" [size]="26" /><span class="muted">Total earned</span><strong>{{ balance()?.totalEarned ?? 0 }}</strong></div>
    </div>

    <h2 class="gap">Available rewards</h2>
    @if (rewards().length === 0) {
      <p class="empty card">No rewards are available right now. Check back soon.</p>
    } @else {
      <div class="grid">
        @for (r of rewards(); track r.id) {
          <article class="card reward">
            <div class="row spread">
              <span class="ricon"><app-icon name="gift" [size]="22" /></span>
              <span class="badge">{{ r.rewardType }}</span>
            </div>
            <h3>{{ r.name }}</h3>
            <p class="muted grow">
              {{ r.description }}
              @if (r.rewardType === 'Discount') { <br />Value: {{ r.value | currency }} off }
            </p>
            <div class="row spread">
              <strong class="cost"><app-icon name="star" [size]="16" /> {{ r.pointsCost }} pts</strong>
              <button class="btn btn-primary btn-sm" [disabled]="busy() === r.id || (balance()?.pointsBalance ?? 0) < r.pointsCost"
                      (click)="redeem(r)">
                {{ (balance()?.pointsBalance ?? 0) < r.pointsCost ? 'Not enough points' : 'Redeem' }}
              </button>
            </div>
          </article>
        }
      </div>
    }

    <h2 class="gap">My rewards</h2>
    @if (mine().length === 0) {
      <p class="muted">You have not redeemed any rewards yet.</p>
    } @else {
      <div class="card">
        <table>
          <thead><tr><th>Reward</th><th>Points</th><th>Date</th><th>Status</th></tr></thead>
          <tbody>
            @for (m of mine(); track m.id) {
              <tr>
                <td>{{ m.rewardName }}</td><td>{{ m.pointsSpent }}</td><td>{{ m.createdAt | date: 'mediumDate' }}</td>
                <td><span class="badge" [class.ok]="m.status === 'Active'">{{ m.status }}</span></td>
              </tr>
            }
          </tbody>
        </table>
        <p class="muted note">Active rewards can be chosen in your <a routerLink="/cart">cart</a> at checkout.</p>
      </div>
    }

    <h2 class="gap">Points history</h2>
    @if (history().length === 0) {
      <p class="muted">No point activity yet. Place an order to earn points.</p>
    } @else {
      <div class="card">
        <table>
          <thead><tr><th>Date</th><th>Type</th><th>Order</th><th>Points</th></tr></thead>
          <tbody>
            @for (t of history(); track t.id) {
              <tr>
                <td>{{ t.createdAt | date: 'medium' }}</td><td>{{ t.type }}</td><td>{{ t.orderId ? '#' + t.orderId : '-' }}</td>
                <td [class.pos]="t.points > 0" [class.neg]="t.points < 0">{{ t.points > 0 ? '+' : '' }}{{ t.points }}</td>
              </tr>
            }
          </tbody>
        </table>
      </div>
    }
  `,
  styles: `
    .stats { display: grid; grid-template-columns: repeat(auto-fit, minmax(220px, 1fr)); gap: 1rem; margin-top: 1.2rem; }
    .stat { display: flex; flex-direction: column; gap: .15rem; }
    .stat app-icon { color: var(--gold); }
    .stat strong { font-family: var(--font-display); font-size: 2.4rem; line-height: 1.1; }
    .gap { margin-top: 2.2rem; }
    .reward { display: flex; flex-direction: column; gap: .25rem; transition: transform .2s, box-shadow .2s; }
    .reward:hover { transform: translateY(-3px); box-shadow: var(--shadow); }
    .ricon { width: 44px; height: 44px; border-radius: 14px; display: inline-flex; align-items: center; justify-content: center; background: var(--gold-soft); color: var(--gold); }
    .cost { display: inline-flex; align-items: center; gap: .3rem; }
    .cost app-icon { color: var(--gold); }
    .note { margin: .8rem 0 0; font-size: .9rem; }
    .pos { color: var(--success); font-weight: 700; }
    .neg { color: var(--danger); font-weight: 700; }
  `
})
export class RewardsPage {
  private api = inject(Api);
  private toast = inject(ToastService);

  balance = signal<LoyaltyBalance | null>(null);
  rewards = signal<Reward[]>([]);
  mine = signal<Redemption[]>([]);
  history = signal<PointTransaction[]>([]);
  busy = signal<number | null>(null);

  constructor() { this.load(); }

  private load() {
    this.api.loyaltyBalance().subscribe({ next: b => this.balance.set(b) });
    this.api.rewards().subscribe({ next: r => this.rewards.set(r.filter(x => x.isActive)) });
    this.api.myRedemptions().subscribe({ next: r => this.mine.set(r) });
    this.api.loyaltyTransactions().subscribe({ next: t => this.history.set(t) });
  }

  redeem(r: Reward) {
    this.busy.set(r.id);
    this.api.redeem(r.id).subscribe({
      next: () => { this.busy.set(null); this.toast.show(`Redeemed "${r.name}"`, 'success'); this.load(); },
      error: e => { this.busy.set(null); this.toast.show(errorMessage(e), 'error'); }
    });
  }
}
