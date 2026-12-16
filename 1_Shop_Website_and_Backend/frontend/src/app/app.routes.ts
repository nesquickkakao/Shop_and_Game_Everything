import { Routes } from '@angular/router';
import { authGuard } from './core/guards';

export const routes: Routes = [
  { path: '', title: 'Home', loadComponent: () => import('./pages/home').then(m => m.HomePage) },
  { path: 'shop', title: 'Shop', loadComponent: () => import('./pages/shop').then(m => m.ShopPage) },
  { path: 'product/:id', title: 'Product', loadComponent: () => import('./pages/product').then(m => m.ProductPage) },
  { path: 'game', title: 'Our game', loadComponent: () => import('./pages/game').then(m => m.GamePage) },
  { path: 'updates', title: 'Updates', loadComponent: () => import('./pages/updates').then(m => m.UpdatesPage) },
  { path: 'contact', title: 'Contact us', loadComponent: () => import('./pages/contact').then(m => m.ContactPage) },
  { path: 'login', title: 'Log in', loadComponent: () => import('./pages/login').then(m => m.LoginPage) },
  { path: 'register', title: 'Create account', loadComponent: () => import('./pages/register').then(m => m.RegisterPage) },
  { path: 'cart', title: 'Cart', canActivate: [authGuard], loadComponent: () => import('./pages/cart').then(m => m.CartPage) },
  { path: 'orders', title: 'My orders', canActivate: [authGuard], loadComponent: () => import('./pages/orders').then(m => m.OrdersPage) },
  { path: 'rewards', title: 'Rewards', canActivate: [authGuard], loadComponent: () => import('./pages/rewards').then(m => m.RewardsPage) },
  { path: 'settings', title: 'Settings', canActivate: [authGuard], loadComponent: () => import('./pages/settings').then(m => m.SettingsPage) },
  { path: 'account', redirectTo: 'settings' },
  { path: '**', redirectTo: '' }
];
