import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { Api } from './api';
import { AuthResponse } from './models';

const KEY = 'shop.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private api = inject(Api);
  private router = inject(Router);

  readonly session = signal<AuthResponse | null>(this.load());
  readonly isLoggedIn = computed(() => this.session() !== null);
  readonly token = computed(() => this.session()?.token ?? null);
  readonly coins = computed(() => this.session()?.coinBalance ?? 0);
  readonly balance = computed(() => this.session()?.balance ?? 0);

  constructor() {
    if (this.session()) setTimeout(() => this.refreshBalance());
  }

  login(email: string, password: string) {
    return this.api.login(email, password).pipe(tap(r => this.save(r)));
  }

  register(email: string, username: string, password: string) {
    return this.api.register(email, username, password).pipe(tap(r => this.save(r)));
  }

  logout(redirect = true) {
    this.session.set(null);
    try { localStorage.removeItem(KEY); } catch {  }
    if (redirect) this.router.navigate(['/login']);
  }

  patch(changes: Partial<AuthResponse>) {
    const s = this.session();
    if (!s) return;
    this.save({ ...s, ...changes });
  }

  refreshBalance() {
    const s = this.session();
    if (!s) return;
    this.api.user(s.userId).subscribe({
      next: u => this.patch({ balance: u.balance, coinBalance: u.coinBalance, fullName: u.fullName, email: u.email }),
      error: () => {  }
    });
  }

  private save(r: AuthResponse) {
    this.session.set(r);
    try { localStorage.setItem(KEY, JSON.stringify(r)); } catch {  }
  }

  private load(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(KEY);
      if (!raw) return null;
      const s = JSON.parse(raw) as AuthResponse;
      return new Date(s.expiresAt).getTime() > Date.now() ? s : null;
    } catch {
      return null;
    }
  }
}
