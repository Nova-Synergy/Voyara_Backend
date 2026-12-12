# testLocaol

ملخص التعديلات اللي اتعملت عشان الـ sign in / sign up يشتغلوا في التست المحلي من غير Redis.

## المشكلة

- أي طلب على `/api/v1/auth/*` بيعدّي على `DistributedRateLimitMiddleware`، وده بيكلّم Redis.
- لو Redis مش شغّال على `localhost:6379`، الـ middleware بيرجّع **503** برسالة `"Please try again later."`.
- الفرونت بيعرض الـ `detail` بتاع الرد، فبتظهر الرسالة دي في الـ sign in والـ sign up.

## التعديلات في الباك إند

| الملف | التعديل |
|---|---|
| `src/Voyara.Infrastructure/RateLimiting/InMemoryRateLimitStore.cs` | **ملف جديد.** نسخة من الـ rate limiter بتخزّن العدّادات في ذاكرة التطبيق بدل Redis (fixed window زي نسخة Redis). |
| `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs` | لو `RateLimiting:Provider` = `InMemory` بيسجّل `InMemoryRateLimitStore`، وإلا بيسجّل `RedisRateLimitStore` زي الأول. |
| `src/Voyara.Api/appsettings.Development.json` | أضفت `"RateLimiting": { "Provider": "InMemory" }`. |

**ملاحظات:**
- الإعداد موجود في `appsettings.Development.json` بس، فالـ Production لسه بيستخدم Redis. متحطّوش القيمة دي في `appsettings.json` أو في إعدادات الإنتاج.
- الـ cache (`RedisCacheService`) أصلاً بيشتغل من غير Redis، فمفيش حاجة تانية اتغيّرت.
- العدّادات بتتصفّر مع كل restart للباك إند، ومش بتتشارك بين أكتر من instance.

## التعديلات في الفرونت

| الملف | التعديل |
|---|---|
| `src/features/auth/schemas.ts` | أضفت شرط **رمز خاص** في الباسورد، لأن الباك إند بيطلبه (`Password must contain a non-alphanumeric character`). |
| `src/api/client.ts` | طلبات `/auth/*` اللي بترجع 401 مبقتش بتمسح التوكن وتعمل reload للصفحة، فرسالة الخطأ بتفضل ظاهرة في الفورم. |
| `src/api/errors.ts` | بقى بيقرأ رسائل `errors` اللي بيرجّعها ASP.NET عند فشل الـ model binding، مش الـ title بس. |
| `src/i18n/locales/account.en.json` و `account.ar.json` | حدّثت رسائل قواعد الباسورد (`passwordRules`, `ruleMix`, `newSubtitle`) عشان تذكر الرمز الخاص. |

## طريقة التست المحلي

1. تأكد إن SQL Server شغّال (الـ connection string في `appsettings.Development.json`).
2. تأكد إن `Jwt:SigningKey` متحط في user-secrets (مش أقل من 32 byte). من فولدر `src/Voyara.Api`:
   ```
   dotnet user-secrets set "Jwt:SigningKey" "حط-هنا-مفتاح-طويل-عشوائي-32-حرف-على-الأقل"
   ```
3. شغّل الباك إند بالـ profile بتاع `http` (البورت 5010):
   ```
   dotnet run --launch-profile http --project src/Voyara.Api
   ```
4. شغّل الفرونت:
   ```
   npm install
   npm run dev
   ```
   الفرونت بيعمل proxy لـ `/api` على `http://localhost:5010`.
5. جرّب Sign up بباسورد فيه حرف كبير وصغير ورقم ورمز خاص، مثلاً `Test@1234`.
6. جرّب Sign in بنفس البيانات.

## لو حبيت ترجع لـ Redis

امسح الجزء ده من `appsettings.Development.json`:

```json
"RateLimiting": {
  "Provider": "InMemory"
},
```

وشغّل Redis:

```
docker run -d --name voyara-redis -p 6379:6379 redis:7
```
