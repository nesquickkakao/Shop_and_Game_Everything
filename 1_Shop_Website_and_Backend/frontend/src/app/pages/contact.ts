import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Api, errorMessage } from '../core/api';
import { AuthService } from '../core/auth.service';
import { Icon } from '../shared/icon';

@Component({
  selector: 'app-contact',
  imports: [FormsModule, RouterLink, Icon],
  template: `
    <div class="wrap">
      <aside class="intro rise">
        <p class="eyebrow">Say hello</p>
        <h1>We would love to hear from you</h1>
        <p class="lead">A question, an idea, a problem with an order or the game - just write it down. We read every message and answer by e-mail.</p>
        <ul>
          <li><app-icon name="mail" [size]="20" /><span>Replies come to the e-mail address you give us.</span></li>
          <li><app-icon name="chat" [size]="20" /><span>The more detail you share, the faster we can help.</span></li>
          <li><app-icon name="shield" [size]="20" /><span>Your message is only read by the shop team.</span></li>
        </ul>
      </aside>

      @if (sent()) {
        <div class="card done rise-2">
          <span class="big-check"><app-icon name="check" [size]="34" /></span>
          <h2>Message sent</h2>
          <p>Thank you! We will reply to <strong>{{ email() }}</strong>.</p>
          <div class="row">
            <button class="btn btn-ghost" (click)="again()">Send another message</button>
            <a routerLink="/" class="btn btn-primary">Back to home</a>
          </div>
        </div>
      } @else {
        <form class="card form rise-2" (ngSubmit)="send()" #f="ngForm">
          <div class="two">
            <div class="field">
              <label for="name">Your name</label>
              <input id="name" name="name" required maxlength="100" autocomplete="name" [(ngModel)]="name" />
            </div>
            <div class="field">
              <label for="email">Your e-mail</label>
              <input id="email" name="email" type="email" email required maxlength="150" autocomplete="email" [(ngModel)]="email" />
            </div>
          </div>
          <div class="field">
            <label for="subject">Subject</label>
            <input id="subject" name="subject" required maxlength="150" [(ngModel)]="subject" />
          </div>
          <div class="field">
            <label for="message">Message <span class="muted">(at least 10 characters)</span></label>
            <textarea id="message" name="message" rows="6" required minlength="10" maxlength="2000" [(ngModel)]="message"></textarea>
            <div class="muted count">{{ message().length }} / 2000</div>
          </div>
          @if (error()) { <p class="error-text">{{ error() }}</p> }
          <button class="btn btn-primary btn-lg" [disabled]="f.invalid || busy()">{{ busy() ? 'Sending...' : 'Send message' }}</button>
        </form>
      }
    </div>
  `,
  styles: `
    .wrap { display: grid; grid-template-columns: 1fr 1.25fr; gap: 3rem; align-items: start; }
    .intro ul { list-style: none; padding: 0; margin: 1.6rem 0 0; display: grid; gap: .9rem; }
    .intro li { display: flex; gap: .8rem; align-items: flex-start; color: var(--muted); }
    .intro li app-icon { color: var(--primary); margin-top: 2px; }
    .two { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; }
    .count { text-align: right; font-size: .8rem; }
    .done { text-align: center; padding: 2.4rem 1.5rem; }
    .done .row { justify-content: center; }
    .big-check { width: 68px; height: 68px; border-radius: 50%; display: inline-flex; align-items: center; justify-content: center; background: color-mix(in srgb, var(--success) 16%, transparent); color: var(--success); margin-bottom: .8rem; }
    @media (max-width: 860px) { .wrap { grid-template-columns: 1fr; gap: 1.5rem; } }
    @media (max-width: 600px) { .two { grid-template-columns: 1fr; } }
  `
})
export class ContactPage {
  private api = inject(Api);
  private auth = inject(AuthService);

  name = signal(this.auth.session()?.fullName ?? '');
  email = signal(this.auth.session()?.email ?? '');
  subject = signal('');
  message = signal('');
  busy = signal(false);
  sent = signal(false);
  error = signal('');

  send() {
    this.busy.set(true);
    this.error.set('');
    this.api.sendContact(this.name().trim(), this.email().trim(), this.subject().trim(), this.message().trim()).subscribe({
      next: () => { this.busy.set(false); this.sent.set(true); },
      error: e => { this.busy.set(false); this.error.set(errorMessage(e)); }
    });
  }

  again() {
    this.subject.set('');
    this.message.set('');
    this.sent.set(false);
  }
}
