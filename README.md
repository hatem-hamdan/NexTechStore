# NexTech Store Backend

ASP.NET Core Web API for the NexTech single-vendor electronics store.

## Technology

- .NET 8
- ASP.NET Core Web API
- EF Core 8
- SQL Server
- JWT Authentication
- Refresh Tokens
- HttpOnly Cookies
- Google Login / Register
- Frankfurter exchange-rate API
- PayPal Orders API (server-side)
- Role Authorization: Admin / Customer
- Built-in Rate Limiting
- ASP.NET Core DataAnnotations validation
- ILogger logging

## Architecture

```text
NexTechStore
├── NexTechStore
│   ├── Controllers
│   ├── Middleware
│   ├── Program.cs
│   └── DatabaseSeeder.cs
│
├── NexTechStoreBusiness
│   ├── DTOs
│   ├── Interfaces
│   └── Services
│
└── NexTechStoreDataAccess
    ├── Context
    └── Entities
```

The structure intentionally stays simple:

`Controllers -> Business Services -> DbContext -> SQL Server`

## First setup

1. Run `Database/NexTechStoreDB.sql` in SQL Server Management Studio.
2. Make sure SQL Server is available as `localhost\\SQLEXPRESS`.
3. Open `NexTechStore.sln` in Visual Studio.
4. Restore NuGet packages.
5. Run the `NexTechStore` API project.

The SQL script is idempotent for the main schema and contains upgrade statements for an existing NexTechStoreDB. The upgrade removes the old VAT fields and adds Google/currency/PayPal fields.

## Configuration

For local development, fill the following values when you are ready to connect the real providers:

```json
"Google": {
  "ClientId": ""
},
"PayPal": {
  "BaseUrl": "https://api-m.sandbox.paypal.com/",
  "ClientId": "",
  "ClientSecret": "",
  "Currency": "USD"
}
```

For production, move JWT, Google, PayPal and database secrets into environment variables or a secret manager instead of committing them to `appsettings.json`.

## Demo accounts

- Admin: `admin@nextech.sa` / `Admin@12345`
- Customer: `customer@nextech.sa` / `Customer@12345`

Change these passwords and the JWT key before any real deployment.

## Authentication

Access and refresh tokens are stored in HttpOnly cookies.

Google login does not replace JWT authentication. Google only proves the customer's identity; after verification, the backend creates/links the local account and issues the same JWT + refresh-token cookies used by normal login.

Google-only accounts may have an empty phone number and no local password. The customer can provide a phone number later during checkout/profile completion.

## Currency

Product prices in SQL Server are always stored in **SAR**.

The backend can resolve a default currency from a country code, or accept a manually selected currency. Frankfurter is used to obtain the reference rate and the backend performs the conversion.

The converted amount is saved on the order as a checkout snapshot so the amount shown for that order does not change later when exchange rates update.

## PayPal

PayPal credentials are kept on the backend. The frontend only receives a PayPal order ID and the calculated payment amount.

The PayPal flow is:

```text
Frontend
   -> POST /api/payments/paypal/create-order
Backend recalculates the cart from SQL Server
   -> PayPal creates AUTHORIZE order
Frontend opens PayPal checkout
   -> POST /api/payments/paypal/capture-order/{id}
Backend rechecks inventory
   -> PayPal authorization
   -> PayPal capture
   -> local order is stored as Paid
```

PayPal is intentionally limited to foreign customers. Saudi customers cannot create a PayPal checkout session. Canada is charged in CAD; every other foreign customer is charged in USD. The backend decides this from the customer's country and the PayPal checkout amount uses the same currency and amount shown for that PayPal payment flow.

## Tax

VAT/tax has been removed from the backend completely. Order totals are:

`SubTotal + ShippingCost = Total`

There is no tax calculation or tax field in the current domain model.

## Rate limiting

Sensitive endpoints are rate limited:

- Register
- Login
- Google login
- Refresh
- Review creation

Normal product/category browsing is not unnecessarily rate limited.

## التعديلات الأخيرة

- الواجهة المحلية تعمل على `https://localhost:5173`.
- الباك إند يسمح بأصل الواجهة HTTPS ويستخدم Cookies مع `Secure=true` و`SameSite=Lax`.
- العنوان الآن يحتوي على الاسم الكامل، رقم الجوال، الدولة، المدينة، الولاية/المنطقة/المقاطعة، العنوان، و`PostalCode`.
- `Confirm Phone Number` يتم التحقق منه في الواجهة فقط ولا يُحفظ في قاعدة البيانات.
- عند الولايات المتحدة يظهر في الواجهة `ZIP Code` بينما اسم حقل قاعدة البيانات يبقى `PostalCode`.
- PayPal يستقبل عنوان الشحن نفسه من الباك إند عند إنشاء طلب Sandbox.
