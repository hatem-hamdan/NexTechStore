# إعداد PayPal Sandbox للـBackend

ملف إعدادات PayPal موجود في:

`NexTechStore/appsettings.json`

ستجد:

```json
"PayPal": {
  "BaseUrl": "https://api-m.sandbox.paypal.com/",
  "ClientId": "",
  "ClientSecret": ""
}
```

## أين أضع بيانات PayPal؟

### Client ID

ضع **Sandbox Client ID** في:

`PayPal:ClientId`

### Client Secret

ضع **Sandbox Client Secret** في:

`PayPal:ClientSecret`

> لا ترسل Client Secret في المحادثة ولا ترفعه إلى GitHub.

## الحساب المستخدم للدفع التجريبي

استخدم Sandbox Personal Account كمشتري، وحساب Sandbox Business كتاجر.


### عنوان الشحن
العنوان الكامل يتم حفظه في قاعدة البيانات ويُرسل إلى PayPal عند إنشاء طلب الدفع.
