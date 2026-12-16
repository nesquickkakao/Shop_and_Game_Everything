import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { Api, errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { CardInfo } from '../core/models';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';
import { cardBrand, luhnOk } from '../shared/util';

@Component({
  selector: 'app-settings',
  imports: [FormsModule, Icon],
  template: `
    <p class="eyebrow">Your corner</p>
    <h1>Settings</h1>
    <div class="cols">
      <section class="card rise">
        <h2>Payment card</h2>
        <p class="muted">Needed when you pay by card at checkout. We only keep the brand, the last 4 digits, the name and the expiry date - never the full number or the security code.</p>

        <div class="plastic" [class.empty-card]="!card()?.hasCard && !digits()" aria-hidden="true">
          <div class="chipmark"></div>
          <div class="pnum">{{ previewNumber() }}</div>
          <div class="prow"><span>{{ previewHolder() }}</span><span>{{ previewExp() }}</span></div>
          <div class="pbrand">{{ previewBrand() }}</div>
        </div>

        @if (loading()) {
          <p class="muted">Loading...</p>
        } @else {
          @if (card(); as c) {
            @if (c.hasCard) {
              <div class="linked" [class.expired]="c.expired" data-test="card-linked">
                <div class="brand"><app-icon name="check" [size]="18" /> {{ c.brand }} •••• {{ c.last4 }}</div>
                <div class="muted">{{ c.holderName }} · expires {{ pad(c.expMonth) }}/{{ c.expYear }}</div>
                @if (c.expired) { <div class="error-text">This card has expired. Please add a new one.</div> }
                <div class="row top">
                  <button class="btn btn-ghost btn-sm" (click)="editing.set(!editing())">{{ editing() ? 'Close' : 'Replace card' }}</button>
                  <button class="btn btn-danger btn-sm" [disabled]="busy()" (click)="remove()">Remove card</button>
                </div>
              </div>
            } @else {
              <p class="warn-box">No card is linked to your account yet.</p>
            }
          }

          @if (editing() || !card()?.hasCard) {
            <form (ngSubmit)="save()" #cf="ngForm" class="cardform" autocomplete="off">
              <div class="field">
                <label for="num">Card number</label>
                <input id="num" name="num" inputmode="numeric" autocomplete="cc-number" placeholder="1234 5678 9012 3456" maxlength="23"
                       [ngModel]="number()" (ngModelChange)="setNumber($event)" />
                @if (brand()) { <div class="muted small">{{ brand() }}</div> }
              </div>
              <div class="field">
                <label for="holder">Name on card</label>
                <input id="holder" name="holder" autocomplete="cc-name" maxlength="100" [(ngModel)]="holder" />
              </div>
              <div class="three">
                <div class="field">
                  <label for="mm">Month</label>
                  <select id="mm" name="mm" [(ngModel)]="expMonth">
                    @for (m of months; track m) { <option [ngValue]="m">{{ pad(m) }}</option> }
                  </select>
                </div>
                <div class="field">
                  <label for="yy">Year</label>
                  <select id="yy" name="yy" [(ngModel)]="expYear">
                    @for (y of years; track y) { <option [ngValue]="y">{{ y }}</option> }
                  </select>
                </div>
                <div class="field">
                  <label for="cvv">Security code</label>
                  <input id="cvv" name="cvv" type="password" inputmode="numeric" autocomplete="cc-csc" maxlength="4" [(ngModel)]="cvv" />
                </div>
              </div>
              @if (problem(); as p) { <p class="error-text" data-test="card-problem">{{ p }}</p> }
              @if (error()) { <p class="error-text">{{ error() }}</p> }
              <button class="btn btn-primary" [disabled]="!!problem() || busy()">{{ busy() ? 'Saving...' : (card()?.hasCard ? 'Replace card' : 'Add card') }}</button>
              <p class="muted small top">This is a demo shop: no real payment is made. Test number: 4242 4242 4242 4242.</p>
            </form>
          }
        }
      </section>

      <section class="card rise-2" id="balance" data-test="balance-box">
        <h2>Your balance</h2>
        <p class="bal">{{ auth.balance().toFixed(2) }}</p>
        <p class="muted">Card payments in the shop (and the game points packs) are taken from this balance. Add money to it from your saved card.</p>
        @if (card()?.hasCard && !card()?.expired) {
          <div class="quick">
            @for (a of quickAmounts; track a) { <button type="button" class="btn btn-ghost btn-sm" (click)="topAmount.set(a)">+{{ a }}</button> }
          </div>
          <div class="field">
            <label for="topup">Amount to add</label>
            <input id="topup" type="number" min="0.01" max="10000" step="0.01" inputmode="decimal" placeholder="For example 50"
                   [ngModel]="topAmount()" (ngModelChange)="topAmount.set($event)" [ngModelOptions]="{ standalone: true }" data-test="topup-input" />
          </div>
          @if (topError()) { <p class="error-text" data-test="topup-error">{{ topError() }}</p> }
          <button type="button" class="btn btn-primary" [disabled]="topping() || !topValid()" (click)="topUp()" data-test="topup-button">
            {{ topping() ? 'Adding...' : 'Add to my balance' }}
          </button>
          <p class="muted small top">Paid with {{ card()?.brand }} ending {{ card()?.last4 }}. This is a demo shop: no real money moves.</p>
        } @else {
          <p class="error-text" data-test="topup-needs-card">To top up your balance you first need a valid payment card. Add one in the card section above.</p>
        }
      </section>

      <form class="card rise-2" (ngSubmit)="saveProfile()" #f="ngForm">
        <h2>Profile</h2>
        <div class="field">
          <label for="name">Full name</label>
          <input id="name" name="name" required maxlength="100" [(ngModel)]="fullName" />
        </div>
        @if (auth.session()?.username) {
          <p class="muted">Your user name (shop and game): <strong>{{ auth.session()?.username }}</strong></p>
        }
        <div class="field">
          <label for="email">E-mail</label>
          <input id="email" name="email" type="email" email required maxlength="150" [(ngModel)]="email" />
        </div>
        @if (profileError()) { <p class="error-text">{{ profileError() }}</p> }
        <button class="btn btn-primary" [disabled]="f.invalid || saving()">{{ saving() ? 'Saving...' : 'Save changes' }}</button>
        <div class="coinbox top">
          <app-icon name="coin" [size]="22" />
          <span>Your special coins: <strong>{{ auth.coins() }}</strong></span>
        </div>
      </form>
    </div>
  `,
  styles: `
    .cols { display: grid; grid-template-columns: repeat(auto-fit, minmax(340px, 1fr)); gap: 1.2rem; align-items: start; }
    .plastic {
      position: relative; width: min(340px, 100%); aspect-ratio: 1.586; border-radius: 18px; padding: 1.1rem 1.2rem; margin: 1rem 0 1.2rem;
      color: #fff; background: linear-gradient(135deg, #3d2c52, #c4513a 130%); box-shadow: var(--shadow); display: flex; flex-direction: column; justify-content: space-between;
      font-variant-numeric: tabular-nums;
    }
    .plastic.empty-card { background: linear-gradient(135deg, #6f625a, #9c8e83); }
    .chipmark { width: 40px; height: 30px; border-radius: 7px; background: linear-gradient(135deg, #f1d98b, #c79b2f); }
    .pnum { font-size: 1.25rem; letter-spacing: .12em; }
    .prow { display: flex; justify-content: space-between; font-size: .8rem; letter-spacing: .06em; text-transform: uppercase; }
    .pbrand { position: absolute; right: 1.2rem; top: 1rem; font-weight: 800; font-style: italic; opacity: .9; }
    .linked { padding: .9rem 1rem; border-radius: 14px; background: var(--primary-soft); margin-bottom: 1rem; }
    .linked.expired { background: color-mix(in srgb, var(--danger) 14%, transparent); }
    .linked .brand { display: flex; align-items: center; gap: .4rem; font-weight: 800; font-size: 1.1rem; }
    .warn-box { padding: .8rem 1rem; border-radius: 14px; background: color-mix(in srgb, var(--warning) 16%, transparent); }
    .three { display: grid; grid-template-columns: 1fr 1fr 1.2fr; gap: .75rem; }
    .top { margin-top: .9rem; }
    .small { font-size: .85rem; }
    .coinbox { display: flex; align-items: center; gap: .6rem; padding: .8rem 1rem; border-radius: 14px; background: var(--gold-soft); }
    .coinbox app-icon { color: var(--gold); }
  `
})
export class SettingsPage {
  private api = inject(Api);
  private toast = inject(ToastService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  protected auth = inject(AuthService);

  card = signal<CardInfo | null>(null);
  loading = signal(true);
  editing = signal(false);
  busy = signal(false);
  error = signal('');
  number = signal('');
  holder = signal(this.auth.session()?.fullName ?? '');
  expMonth = signal(new Date().getMonth() + 1);
  expYear = signal(new Date().getFullYear() + 3);
  cvv = signal('');
  months = Array.from({ length: 12 }, (_, i) => i + 1);
  years = Array.from({ length: 16 }, (_, i) => new Date().getFullYear() + i);

  digits = computed(() => this.number().replace(/\D/g, ''));
  brand = computed(() => (this.digits().length >= 2 ? cardBrand(this.digits()) : ''));
  previewNumber = computed(() => {
    const c = this.card();
    if (this.digits()) return (this.number() + ' ' + '•••• •••• •••• ••••'.slice(this.number().length)).trim().slice(0, 23);
    return c?.hasCard ? `•••• •••• •••• ${c.last4}` : '•••• •••• •••• ••••';
  });
  previewBrand = computed(() => this.brand() || (this.card()?.hasCard ? this.card()!.brand ?? '' : ''));

  private showSaved = computed(() => !this.digits() && !!this.card()?.hasCard);
  previewHolder = computed(() => this.showSaved() ? (this.card()!.holderName ?? '') : (this.holder() || 'NAME ON CARD'));
  previewExp = computed(() => this.showSaved()
    ? `${this.pad(this.card()!.expMonth)}/${this.card()!.expYear}`
    : `${this.pad(this.expMonth())}/${this.expYear()}`);

  problem = computed(() => {
    const d = this.digits();
    if (d.length === 0) return 'Enter the card number.';
    if (d.length < 13 || d.length > 19) return 'The card number must have 13 to 19 digits.';
    if (!luhnOk(d)) return 'That card number does not look right. Please check the digits.';
    if (!this.holder().trim()) return 'Enter the name on the card.';
    const now = new Date();
    if (this.expYear() < now.getFullYear() || (this.expYear() === now.getFullYear() && this.expMonth() < now.getMonth() + 1))
      return 'That card has expired.';
    const need = cardBrand(d) === 'American Express' ? 4 : 3;
    if (this.cvv().length !== need) return `The security code has ${need} digits.`;
    return '';
  });

  quickAmounts = [10, 25, 50, 100];
  topAmount = signal<number | null>(null);
  topping = signal(false);
  topError = signal('');
  topValid = computed(() => { const a = Number(this.topAmount() ?? 0); return a >= 0.01 && a <= 10000; });

  topUp() {
    const amount = Math.round(Number(this.topAmount() ?? 0) * 100) / 100;
    if (!this.topValid()) return;
    this.topping.set(true); this.topError.set('');
    this.api.topUp(amount).subscribe({
      next: u => {
        this.topping.set(false); this.topAmount.set(null);
        this.auth.patch({ balance: u.balance, coinBalance: u.coinBalance });
        this.toast.show('Added ' + amount.toFixed(2) + ' to your balance. It is now ' + u.balance.toFixed(2) + '.', 'success');
      },
      error: e => { this.topping.set(false); this.topError.set(errorMessage(e)); }
    });
  }

  fullName = signal(this.auth.session()?.fullName ?? '');
  email = signal(this.auth.session()?.email ?? '');
  saving = signal(false);
  profileError = signal('');

  constructor() {
    this.auth.refreshBalance();
    this.api.card().subscribe({
      next: c => { this.card.set(c); this.loading.set(false); },
      error: e => { this.loading.set(false); this.error.set(errorMessage(e)); }
    });
  }

  pad(n?: number | null) { return (n ?? 0).toString().padStart(2, '0'); }

  setNumber(value: string) {
    const d = value.replace(/\D/g, '').slice(0, 19);
    this.number.set(d.replace(/(.{4})/g, '$1 ').trim());
  }

  save() {
    if (this.problem()) return;
    this.busy.set(true);
    this.error.set('');
    this.api.saveCard({
      cardNumber: this.digits(), holderName: this.holder().trim(),
      expMonth: this.expMonth(), expYear: this.expYear(), cvv: this.cvv()
    }).subscribe({
      next: c => {
        this.busy.set(false);
        this.card.set(c);
        this.number.set('');
        this.cvv.set('');
        this.editing.set(false);
        this.toast.show(`${c.brand} card ending ${c.last4} saved`, 'success');
        const back = this.route.snapshot.queryParamMap.get('returnUrl');
        if (back && back.startsWith('/')) this.router.navigateByUrl(back);
      },
      error: e => { this.busy.set(false); this.error.set(errorMessage(e)); }
    });
  }

  remove() {
    this.busy.set(true);
    this.api.removeCard().subscribe({
      next: () => {
        this.busy.set(false);
        this.card.set({ hasCard: false, expired: false });
        this.toast.show('Card removed', 'info');
      },
      error: e => { this.busy.set(false); this.toast.show(errorMessage(e), 'error'); }
    });
  }

  saveProfile() {
    const s = this.auth.session();
    if (!s) return;
    this.saving.set(true);
    this.profileError.set('');
    this.api.updateUser(s.userId, this.fullName().trim(), this.email().trim()).subscribe({
      next: () => {
        this.saving.set(false);
        this.auth.patch({ fullName: this.fullName().trim(), email: this.email().trim() });
        this.toast.show('Profile saved', 'success');
      },
      error: e => { this.saving.set(false); this.profileError.set(errorMessage(e)); }
    });
  }
}
