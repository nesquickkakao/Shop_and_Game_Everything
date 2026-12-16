import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { ToastService } from '../core/toast.service';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-register',
  imports: [FormsModule, RouterLink, Icon],
  template: `
    <div class="split rise">
      <aside class="side">
        <span class="logo"><app-icon name="sparkle" [size]="26" /></span>
        <h2>Let's get you set up.</h2>
        <p>An account is free. With one you can:</p>
        <ul>
          <li><app-icon name="check" [size]="18" /> Use the same account in our game</li>
          <li><app-icon name="check" [size]="18" /> Pay with cash or your card</li>
          <li><app-icon name="check" [size]="18" /> Earn points on every order</li>
          <li><app-icon name="check" [size]="18" /> Follow your orders</li>
        </ul>
      </aside>

      <form class="card form" (ngSubmit)="submit()" #f="ngForm">
        <h1>Create account</h1>
        <p class="muted">It only takes a minute.</p>
        <div class="field">
          <label for="email">E-mail</label>
          <input id="email" name="email" type="email" required maxlength="150" autocomplete="email" [(ngModel)]="email" />
        </div>
        <div class="field">
          <label for="username">User name <span class="muted">(3-20 letters, numbers or _; also your name in our game)</span></label>
          <input id="username" name="username" required minlength="3" maxlength="20" pattern="[A-Za-z0-9_]+" autocomplete="username" [(ngModel)]="username" />
        </div>
        <div class="field">
          <label for="password">Password <span class="muted">(at least 8 characters)</span></label>
          <input id="password" name="password" type="password" required minlength="8" maxlength="100"
                 autocomplete="new-password" [(ngModel)]="password" />
        </div>
        @if (error()) { <p class="error-text">{{ error() }}</p> }
        <button class="btn btn-primary btn-lg btn-block" [disabled]="f.invalid || busy()">
          {{ busy() ? 'Creating...' : 'Sign up' }}
        </button>
        <p class="muted center">Already have an account? <a routerLink="/login">Log in</a></p>
      </form>
    </div>
  `,
  styles: `
    .split { display: grid; grid-template-columns: 1fr 1.1fr; max-width: 880px; margin: 1.5rem auto; border-radius: 26px; overflow: hidden; box-shadow: var(--shadow); border: 1px solid var(--border); }
    .side { padding: 2.4rem 2rem; color: #fff; background: linear-gradient(155deg, #2b7a78, #3d5a8a 130%); display: flex; flex-direction: column; gap: .4rem; }
    .side .logo { width: 52px; height: 52px; border-radius: 16px; background: rgba(255,255,255,.18); display: inline-flex; align-items: center; justify-content: center; margin-bottom: 1rem; transform: rotate(6deg); }
    .side h2 { font-size: 2rem; color: #fff; }
    .side p { opacity: .92; }
    .side ul { list-style: none; padding: 0; margin: .8rem 0 0; display: grid; gap: .6rem; }
    .side li { display: flex; gap: .6rem; align-items: center; }
    .form { border: 0; border-radius: 0; box-shadow: none; padding: 2.4rem 2rem; }
    .center { text-align: center; margin: 1.1rem 0 0; }
    @media (max-width: 720px) { .split { grid-template-columns: 1fr; } .side { padding: 1.6rem; } }
  `
})
export class RegisterPage {
  private auth = inject(AuthService);
  private router = inject(Router);
  private toast = inject(ToastService);

  email = signal('');
  username = signal('');
  password = signal('');
  busy = signal(false);
  error = signal('');

  submit() {
    this.busy.set(true);
    this.error.set('');
    this.auth.register(this.email().trim(), this.username().trim(), this.password()).subscribe({
      next: () => {
        this.toast.show('Account created. You can log in to our game with the same user name and password.', 'success');
        this.router.navigate(['/']);
      },
      error: e => { this.busy.set(false); this.error.set(errorMessage(e)); }
    });
  }
}
