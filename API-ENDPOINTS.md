# API Endpoints

## Authentication

| Method | Route | Access | Rate Limit |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Auth |
| POST | `/api/auth/login` | Public | Auth |
| POST | `/api/auth/google` | Public | Auth |
| POST | `/api/auth/refresh` | Public with refresh cookie | Auth |
| POST | `/api/auth/logout` | Public | No |
| GET | `/api/auth/me` | Logged in | No |
| PUT | `/api/auth/profile` | Logged in | No |
| PUT | `/api/auth/change-password` | Logged in | No |

### Google login

`POST /api/auth/google`

```json
{
  "credential": "GOOGLE_ID_TOKEN"
}
```

The backend validates the Google ID token against `Google:ClientId`, checks the verified email, finds/links the Google account, and then issues the same JWT + refresh-token cookies used by normal login.

## Currency

| Method | Route | Access |
|---|---|---|
| GET | `/api/currency/options` | Public |
| GET | `/api/currency/payment-options?countryCode=US` | Public |
| GET | `/api/currency/quote?amountSar=3999&countryCode=US` | Public |

Products and database prices remain in SAR. The backend uses Frankfurter to calculate the display amount in the requested currency.

Example:

`/api/currency/quote?amountSar=3999&countryCode=US`

The frontend can omit `currencyCode` to let the backend map the country to a default storefront currency, or send a manual `currencyCode` selected by the customer.

## Products / Categories

| Method | Route | Access |
|---|---|---|
| GET | `/api/products` | Public |
| GET | `/api/products/{id}` | Public |
| GET | `/api/products/admin` | Admin |
| POST | `/api/products` | Admin |
| PUT | `/api/products/{id}` | Admin |
| DELETE | `/api/products/{id}` | Admin |
| GET | `/api/categories` | Public |
| GET | `/api/categories/admin` | Admin |
| POST | `/api/categories` | Admin |
| PUT | `/api/categories/{id}` | Admin |
| DELETE | `/api/categories/{id}` | Admin |

Product filtering is available with query parameters:

`/api/products?search=iphone&categoryId=1&minPrice=500&maxPrice=5000`

## Customer

| Method | Route | Access |
|---|---|---|
| GET | `/api/addresses` | Customer |
| POST | `/api/addresses` | Customer |
| PUT | `/api/addresses/{id}` | Customer |
| DELETE | `/api/addresses/{id}` | Customer |
| POST | `/api/orders` | Customer (Cash on Delivery) |
| GET | `/api/orders/my-orders` | Customer |
| GET | `/api/orders/my-orders/{id}` | Customer |
| POST | `/api/orders/my-orders/{id}/cancel` | Customer |
| POST | `/api/reviews` | Customer, Rate Limited |
| GET | `/api/reviews/product/{productId}` | Public |
| DELETE | `/api/reviews/{id}` | Owner or Admin |

## PayPal

| Method | Route | Access |
|---|---|---|
| POST | `/api/payments/paypal/create-order` | Customer |
| POST | `/api/payments/paypal/capture-order/{paypalOrderId}` | Customer |

The backend calculates the final amount from the real product prices in SQL Server. The browser cannot choose the final amount.

PayPal checkout uses an authorization-then-capture flow so the backend can re-check inventory before the customer's funds are captured. PayPal credentials are server-side configuration only.

PayPal is intentionally limited to foreign customers. Saudi customers cannot create a PayPal checkout session. Canada is charged in CAD; every other foreign customer is charged in USD. The backend decides this from `CountryCode` and ignores any manual currency selection for the PayPal checkout. The amount and currency shown for the PayPal checkout are the same values sent to PayPal.

## Admin

| Method | Route | Access |
|---|---|---|
| GET | `/api/orders` | Admin |
| GET | `/api/orders/{id}` | Admin |
| PUT | `/api/orders/{id}/status` | Admin |
| GET | `/api/users` | Admin |
| GET | `/api/users/{id}` | Admin |
| PUT | `/api/users/{id}/status` | Admin |
| GET | `/api/dashboard` | Admin |
| GET | `/api/store-settings` | Public |
| PUT | `/api/store-settings` | Admin |
| GET | `/api/banners/admin/home` | Admin |
| GET | `/api/banners/admin/featured` | Admin |
| PUT | `/api/banners/admin/home/{id}` | Admin |
| PUT | `/api/banners/admin/featured/{id}` | Admin |
