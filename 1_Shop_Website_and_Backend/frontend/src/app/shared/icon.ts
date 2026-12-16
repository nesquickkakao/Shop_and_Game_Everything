import { Component, computed, inject, input } from '@angular/core';
import { DomSanitizer } from '@angular/platform-browser';

const PATHS: Record<string, string> = {
  bag: '<path d="M5 8.5h14l-1 11.5H6L5 8.5z"/><path d="M9 8.5V7a3 3 0 0 1 6 0v1.5"/>',
  cart: '<circle cx="9.5" cy="20" r="1.5"/><circle cx="17.5" cy="20" r="1.5"/><path d="M3 4h2.4l2.1 11h10.2l2-8.2H6.2"/>',
  game: '<rect x="2.5" y="7" width="19" height="11" rx="5.5"/><path d="M7.2 10.4v4.2M5.1 12.5h4.2"/><circle cx="15.6" cy="11.6" r="1.1"/><circle cx="18.1" cy="14" r="1.1"/>',
  coin: '<circle cx="12" cy="12" r="9"/><circle cx="12" cy="12" r="5.6"/><path d="M12 9.2v5.6"/>',
  sliders: '<path d="M4 7h9M17 7h3M4 17h3M11 17h9"/><circle cx="15" cy="7" r="2"/><circle cx="9" cy="17" r="2"/>',
  sun: '<circle cx="12" cy="12" r="4"/><path d="M12 2.5v2.2M12 19.3v2.2M2.5 12h2.2M19.3 12h2.2M5.3 5.3l1.6 1.6M17.1 17.1l1.6 1.6M18.7 5.3l-1.6 1.6M6.9 17.1l-1.6 1.6"/>',
  moon: '<path d="M20 14.6A8.2 8.2 0 1 1 9.4 4a6.6 6.6 0 0 0 10.6 10.6z"/>',
  card: '<rect x="3" y="5.5" width="18" height="13" rx="2.6"/><path d="M3 10h18M7 15h4"/>',
  cash: '<rect x="2.5" y="6.5" width="19" height="11" rx="2.2"/><circle cx="12" cy="12" r="2.6"/><path d="M6 10v4M18 10v4"/>',
  star: '<path d="M12 3.2l2.6 5.5 6 .8-4.4 4.1 1.1 5.9L12 16.6 6.7 19.5l1.1-5.9L3.4 9.5l6-.8L12 3.2z"/>',
  check: '<path d="M5 12.6l4.4 4.4L19 7.6"/>',
  mail: '<rect x="3" y="5" width="18" height="14" rx="2.6"/><path d="M3.6 7.2l8.4 6 8.4-6"/>',
  arrow: '<path d="M5 12h14M13.5 6l6 6-6 6"/>',
  user: '<circle cx="12" cy="8.5" r="3.8"/><path d="M4.5 20c.8-4 3.9-6 7.5-6s6.700 2 7.500 6"/>',
  gift: '<rect x="3.5" y="9.5" width="17" height="10.5" rx="1.8"/><path d="M3 9.5h18M12 9.5V20"/><path d="M12 9.5C10 5 6.5 5.600 7 7.800 7.300 9.200 9.500 9.500 12 9.500zM12 9.500C14 5 17.500 5.600 17 7.800 16.700 9.200 14.500 9.500 12 9.500z"/>',
  phone: '<rect x="7" y="2.5" width="10" height="19" rx="2.6"/><path d="M10.700 18.500h2.600"/>',
  laptop: '<rect x="4.500" y="5" width="15" height="10.500" rx="1.800"/><path d="M2.500 19h19"/>',
  headphones: '<path d="M4 15v-3a8 8 0 0 1 16 0v3"/><rect x="3.500" y="14" width="4" height="6.500" rx="1.700"/><rect x="16.500" y="14" width="4" height="6.500" rx="1.700"/>',
  tv: '<rect x="3" y="4.500" width="18" height="12.500" rx="2.200"/><path d="M8 21h8M12 17v4"/>',
  plug: '<path d="M9 3v5M15 3v5"/><path d="M6.500 8h11v3a5.500 5.500 0 0 1-11 0V8z"/><path d="M12 16.500V21"/>',
  shirt: '<path d="M8.500 4L3 7l2.500 4 2.500-1.200V20h8V9.800l2.500 1.200L21 7l-5.500-3a3.500 3.500 0 0 1-7 0z"/>',
  dress: '<path d="M9 3l1 4.500L6.500 21h11L14 7.500 15 3"/><path d="M9.800 7.500h4.400"/>',
  shoe: '<path d="M3 17.500v-5.500l4.500 1.800L10 10.500l3 2.500c2.600 1.600 7 1 8 4v.500a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1z"/>',
  glasses: '<circle cx="7" cy="14.500" r="3.500"/><circle cx="17" cy="14.500" r="3.500"/><path d="M10.500 14.500h3M3.700 13.500L5 8M20.300 13.500L19 8"/>',
  search: '<circle cx="11" cy="11" r="6.500"/><path d="M16 16l4.500 4.500"/>',
  tag: '<path d="M3.500 12.500V4.500a1 1 0 0 1 1-1h8l8 8-9 9-8-8z"/><circle cx="8" cy="8" r="1.200"/>',
  sparkle: '<path d="M12 3l1.800 5.200L19 10l-5.200 1.800L12 17l-1.800-5.200L5 10l5.200-1.800L12 3zM19 16l.8 2.200L22 19l-2.200.8L19 22l-.8-2.200L16 19l2.200-.8L19 16z"/>',
  shield: '<path d="M12 3l7.500 3v5.500c0 4.500-3 8-7.500 9.500-4.500-1.500-7.500-5-7.500-9.500V6L12 3z"/><path d="M9 12l2.300 2.300L15.500 10"/>',
  truck: '<path d="M2.500 6.500h11v9h-11zM13.500 9.500h4l3 3v3h-7"/><circle cx="7" cy="17.500" r="1.800"/><circle cx="17" cy="17.500" r="1.800"/>',
  chat: '<path d="M4 5.500h16v10.500H10l-4.500 3.500V16H4z"/>'
};

@Component({
  selector: 'app-icon',
  template: `<svg viewBox="0 0 24 24" [attr.width]="size()" [attr.height]="size()" fill="none" stroke="currentColor"
                  stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true" [innerHTML]="html()"></svg>`,
  styles: `:host { display: inline-flex; vertical-align: middle; line-height: 0; flex: none; }`
})
export class Icon {
  name = input.required<string>();
  size = input(20);
  private sanitizer = inject(DomSanitizer);
  html = computed(() => this.sanitizer.bypassSecurityTrustHtml(PATHS[this.name()] ?? PATHS['bag']));
}
