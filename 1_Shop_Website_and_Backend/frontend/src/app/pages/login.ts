import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-login',
  imports: [FormsModule, RouterLink, Icon],
  template: `
    <div class="split rise">
      <aside class="side">
        <span class="logo"><app-icon name="bag" [size]="26" /></span>
        <h2>Welcome back.</h2>
        <p>Your cart, your orders, your coins and your points are all where you left them.</p>
        <ul>
          <li><app-icon name="cart" [size]="18" /> Pick up your cart</li>
          <li><app-icon name="coin" [size]="18" /> Spend your coins on the game</li>
          <li><app-icon name="star" [size]="18" /> Use your reward points</li>
        </ul>
      </aside>

      <form class="card form" (ngSubmit)="submit()" #f="ngForm">
        <h1>Log in</h1>
        <p class="muted">Nice to see you. Use your e-mail or user name and your password.</p>
        <div class="field">
          <label for="email">E-mail or user name</label>
          <input id="email" name="email" type="text" required maxlength="150" autocomplete="username" [(ngModel)]="email" />
        </div>
        <div class="field">
          <label for="password">Password</label>
          <input id="password" name="password" type="password" required autocomplete="current-password" [(ngModel)]="password" />
        </div>
        @if (error()) { <p class="error-text">{{ error() }}</p> }
        <button class="btn btn-primary btn-lg btn-block" [disabled]="f.invalid || busy()">
          {{ busy() ? 'Logging in...' : 'Log in' }}
        </button>
        <p class="muted center">New here? <a routerLink="/register">Create an account</a></p>
      </form>
    </div>
  `,
  styles: `
    .split { display: grid; grid-template-columns: 1fr 1.1fr; max-width: 880px; margin: 1.5rem auto; border-radius: 26px; overflow: hidden; box-shadow: var(--shadow); border: 1px solid var(--border); }
    .side { padding: 2.4rem 2rem; color: #fff; background: linear-gradient(155deg, #c4513a, #8f3a5c 120%); display: flex; flex-direction: column; gap: .4rem; }
    .side .logo { width: 52px; height: 52px; border-radius: 16px; background: rgba(255,255,255,.18); display: inline-flex; align-items: center; justify-content: center; margin-bottom: 1rem; transform: rotate(-6deg); }
    .side h2 { font-size: 2rem; color: #fff; }
    .side p { opacity: .92; }
    .side ul { list-style: none; padding: 0; margin: 1rem 0 0; display: grid; gap: .6rem; }
    .side li { display: flex; gap: .6rem; align-items: center; }
    .form { border: 0; border-radius: 0; box-shadow: none; padding: 2.4rem 2rem; }
    .center { text-align: center; margin: 1.1rem 0 0; }
    @media (max-width: 720px) { .split { grid-template-columns: 1fr; } .side { padding: 1.6rem; } }
  `
})
export class LoginPage {
  private auth = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private toast = inject(ToastService);

  email = signal('');
  password = signal('');
  busy = signal(false);
  error = signal('');

  submit() {
    this.busy.set(true);
    this.error.set('');
    this.auth.login(this.email().trim(), this.password()).subscribe({
      next: r => {
        this.toast.show(`Welcome back, ${r.fullName}!`, 'success');
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        this.router.navigateByUrl(returnUrl && returnUrl.startsWith('/') ? returnUrl : '/');
      },
      error: e => { this.busy.set(false); this.error.set(errorMessage(e)); }
    });
  }
}
