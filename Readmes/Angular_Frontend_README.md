# Shop client (Angular 20)

Customer-side web site for the Shop Web API: an online shop plus the home of our game application
(bought with special coins). Light and dark mode, no extra UI libraries.

## Run
1. Start the back end (`shop project`, "http" profile -> http://localhost:5007).
2. In this folder: `npm install` (first time only), then `npm start`.
3. Open http://localhost:4200

The API address is in `src/app/core/config.ts`. The back end only accepts browser calls from the
origins listed in `Cors:AllowedOrigins` (`appsettings.Development.json`), currently http://localhost:4200.

## Pages
| Route | What it does | Login needed |
|---|---|---|
| `/` | Home: greeting, what the site is for (shop + game), how it works, latest updates | no |
| `/shop` | Product list: search, category + sub-category chips, max price, in-stock, sort | no |
| `/product/:id` | Product details, choose quantity, add to cart | no |
| `/game` | The game: price in coins, **Buy** button (coins only), coin packs to buy | no (buying: yes) |
| `/updates` | Posts about the web site (written in the Admin site) | no |
| `/contact` | Contact form (max 5 messages per minute) | no |
| `/login`, `/register` | Log in / create a customer account | no |
| `/cart` | Quantities, reward, address, **pay with cash (type the amount, see the change) or card** | yes |
| `/orders` | Order history: status, how it was paid, points and coins | yes |
| `/rewards` | Points balance, redeem rewards, points history | yes |
| `/settings` | Add / replace / remove the payment card, profile (`/account` redirects here) | yes |

Paying by card needs a card on the account. If there is none, the cart shows a pop-up that sends the
customer to Settings and back. Test card: `4242 4242 4242 4242` (any future expiry, 3-digit code).

## Design
No emojis: line icons live in `src/app/shared/icon.ts`, product pictures are drawn tiles
(`shared/product-art.ts`, colours per department in `shared/util.ts`). Colours, fonts and the dark theme are
the variables at the top of `src/styles.css`.

## Code map (`src/app`)
- `core/api.ts` - every call to the API, one method per endpoint
- `core/auth.service.ts`, `interceptors.ts`, `guards.ts` - login session (incl. coins), token header, protected pages
- `core/cart.service.ts` - shared cart state (header badge + cart page)
- `core/theme.service.ts` - dark / light mode (saved in the browser, defaults to the system setting)
- `shared/util.ts` - emoji pictures, status colours, card number checks (Luhn, brand)
- `pages/*` - one file per page
