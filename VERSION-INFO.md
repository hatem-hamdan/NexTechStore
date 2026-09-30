# NexTech Store Backend - PayPal Sandbox v3

هذه النسخة تصلح خطأ البناء المتعلق بـ CountryCode في Order و OrderDto.

- إضافة CountryCode إلى Entity Order.
- إضافة CountryCode إلى OrderDto.
- قاعدة البيانات تحتوي أصلًا على Orders.CountryCode في ملف SQL.
- لم يتم تغيير تدفق PayPal في هذه النسخة.


## v4 إصلاح إضافي
- إصلاح ربط AddressLine مع عمود قاعدة البيانات Address لمنع خطأ 500 في /api/addresses.


## الإصدار v5
تمت إضافة `Database/UPDATE-ADDRESSES.sql` لتحديث قاعدة البيانات الحالية إلى مخطط العناوين الجديد.
