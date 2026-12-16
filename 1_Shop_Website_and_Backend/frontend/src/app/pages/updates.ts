import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { Api, errorMessage } from '../core/api';
import { SiteUpdate } from '../core/models';

@Component({
  selector: 'app-updates',
  imports: [DatePipe],
  template: `
    <p class="eyebrow">News</p>
    <h1>What is new</h1>
    <p class="lead">Little and big changes on the web site, newest first.</p>
    @if (loading()) {
      <p class="empty">Loading...</p>
    } @else if (error()) {
      <p class="empty">{{ error() }}</p>
    } @else if (items().length === 0) {
      <p class="empty card">Nothing has been posted yet. Check back soon.</p>
    } @else {
      <ol class="timeline">
        @for (u of items(); track u.id) {
          <li class="post-wrap rise">
            <span class="marker"></span>
            <div class="date">
              <strong>{{ u.createdAt | date: 'd MMM' }}</strong>
              <span class="muted">{{ u.createdAt | date: 'y' }}</span>
            </div>
            <article class="card post">
              <h2>{{ u.title }}</h2>
              <p class="body">{{ u.body }}</p>
              <div class="muted small">
                @if (u.authorName) { Posted by {{ u.authorName }} }
                @if (u.updatedAt) { · edited {{ u.updatedAt | date: 'mediumDate' }} }
              </div>
            </article>
          </li>
        }
      </ol>
    }
  `,
  styles: `
    .timeline { list-style: none; margin: 2rem 0 0; padding: 0 0 0 1rem; position: relative; }
    .timeline::before { content: ''; position: absolute; left: 7px; top: 8px; bottom: 8px; width: 2px; background: var(--border); }
    .post-wrap { position: relative; display: grid; grid-template-columns: 78px 1fr; gap: 1rem; margin-bottom: 1.4rem; padding-left: 1.2rem; }
    .marker { position: absolute; left: -2px; top: 8px; width: 16px; height: 16px; border-radius: 50%; background: var(--primary); border: 4px solid var(--bg); box-shadow: 0 0 0 2px var(--primary); }
    .date { display: flex; flex-direction: column; line-height: 1.2; padding-top: .2rem; }
    .date strong { font-family: var(--font-display); font-size: 1.15rem; }
    .post h2 { font-size: 1.3rem; margin-bottom: .5rem; }
    .body { white-space: pre-wrap; margin: 0 0 .7rem; }
    .small { font-size: .85rem; }
    @media (max-width: 600px) { .post-wrap { grid-template-columns: 1fr; gap: .3rem; } .date { flex-direction: row; gap: .4rem; } }
  `
})
export class UpdatesPage {
  items = signal<SiteUpdate[]>([]);
  loading = signal(true);
  error = signal('');

  constructor() {
    inject(Api).updates().subscribe({
      next: u => { this.items.set(u); this.loading.set(false); },
      error: e => { this.error.set(errorMessage(e)); this.loading.set(false); }
    });
  }
}
