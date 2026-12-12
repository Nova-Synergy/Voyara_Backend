# Report: أخطاء صفحات الـ Login بعد الدخول بحساب User

**طريقة الفحص:** تتبّع ثابت للكود (static trace) في الباك والفرونت، من غير تشغيل التطبيق. مفيش `dotnet build` ولا `npm run build` ولا أي تست اتشغّل من عندي، فكل التعديلات لازم تتجرّب عندك (الخطوات في آخر الملف).

**تنبيه مهم:** نص الإيرور نفسه (رسالة الصفحة، أو status وresponse من تبويب Network) ماوصلنيش، فمقدرتش أحدد سبب واحد مؤكد. اللي عملته: فحصت كل الفلو بعد الـ login، وصلّحت كل مشكلة لقيتها في الكود فعلاً، وقايمة "اللي اتأكدت إنه سليم" تحت بتساعدك تستبعد أسباب. لو الإيرور لسه موجود، ابعتلي الـ status والـ response body (الخطوات في آخر الملف).

---

# الجولة الثانية (الحالية)

## الفلو اللي اتفحص بعد الدخول بحساب User

```
POST /api/v1/auth/login  ->  { accessToken, refreshToken }
signIn() -> يحفظ التوكن في localStorage/sessionStorage
        -> Navbar بيعمل GET /profile  (سياسة TouristOnly)
        -> /destinations أو /onboarding أو /profile أو /notifications أو /favorites
```

## المشاكل اللي اتلاقت واتصلّحت

| # | الخطورة | المشكلة | الحالة |
|---|---|---|---|
| 12 | عالية | **صورة البروفايل مش بتظهر وبتعمل request فاشل في كل صفحة:** الباك بيرجّع في `photoUrl` مجرد مفتاح تخزين (`tourist-<guid>-<guid>.jpg`)، والفرونت كان بيحطه في `<img src>` مباشرة. المسار نسبي فبيروح للـ Vite بدل الباك، والصورة الفعلية موجودة بس على `GET /profile/photo` اللي محتاج Bearer token (الـ `<img>` مبيبعتوش). النتيجة: أيقونة صورة مكسورة في الـ Navbar وصفحة Profile لأي مستخدم رفع صورة | اتحل |
| 13 | عالية | **الـ React Query cache مكنش بيتمسح عند الدخول/الخروج:** لو سجّلت خروج ودخلت بحساب تاني، بيظهر profile والإشعارات والمفضلة بتاعة الحساب اللي قبله لحد ما الـ cache يقدم. كمان أي query فشلت قبل الـ login (مثلاً profile بـ 401/404) كانت بتفضل محفوظة بحالة error | اتحل |
| 14 | متوسطة | **الـ Navbar بيطلب `/profile` لأي حساب مسجّل، حتى الأدمن:** الـ endpoint ده `TouristOnly` في الباك، فحساب الأدمن بيرجع 403 في كل صفحة ويطلع إيرور في الـ console | اتحل |
| 15 | متوسطة (وقائي) | **`UseHttpsRedirection` شغّال في Development:** لو شغّلت الباك بـ profile الـ `https`، الـ Vite proxy بيكلّم `http://localhost:5010` فبيرجع redirect لـ `https://localhost:7217` (origin تاني). المتصفح بيتبعه من غير CORS headers فكل الـ requests (الـ login كمان) بتفشل بـ Network Error | اتحل |

## تفاصيل الحلول

### 12. صورة البروفايل (`src/features/profile/api/profile.ts`)
- دالة جديدة `loadAvatar`: لو الـ profile فيه `photoUrl`، بتنزّل الصورة من `GET /profile/photo` كـ `blob` (بالـ token عن طريق الـ axios instance) وبتعمل `URL.createObjectURL`.
- الـ `avatarUrl` بقى object URL محلي. الـ URL القديم بيتعمله `revokeObjectURL` بعد ما الجديد يتجهز (عشان مفيش ذاكرة تتسرّب ومفيش وميض).
- لو تنزيل الصورة فشل لأي سبب، بيرجع `null` والـ UI بيعرض الحروف الأولى بدل ما الـ profile كله يفشل.

### 13. مسح الـ cache (`src/features/auth/AuthProvider.tsx`)
- `signIn` و `signOut` بيستدعوا `queryClient.removeQueries()`.
- استخدمت `removeQueries` مش `clear()` عشان الأخيرة بتمسح كمان الـ mutations، ومنها mutation الـ login اللي لسه شغّال وقت `onSuccess`.

### 14. الـ Navbar (`src/components/layout/Navbar.tsx`)
- `useProfile(isAuthenticated && !isAdmin)`: الأدمن مبيطلبش `/profile`.

### 15. HTTPS redirection (`src/Voyara.Api/Program.cs`)
- `app.UseHttpsRedirection()` بقى بيشتغل خارج الـ Development بس. الإنتاج زي ما هو.

## اللي اتأكدت إنه سليم (مفيش تعديل)

- **التوكن والصلاحيات:** `JwtTokenService` بيكتب الـ roles في claim اسمها `role`، والـ `JwtBearer` معمول له `RoleClaimType = "role"` و `MapInboundClaims = false`، فـ `RequireRole("Tourist")` و `ICurrentUser.IsInRole` شغالين. `UserRepository.GetByEmailAsync` بيعمل `Include(Roles)` فالتوكن مش بيطلع من غير roles.
- **شكل الـ response:** الفرونت بيقرأ `accessToken` و `refreshToken` وده بالظبط اللي `AuthTokensResponse` بيرجّعه.
- **Seed:** الـ `Order` للـ modules هو 10 / 20 / 30 / 35 / 40 (مفيش تكرار، والـ `DatabaseSeeder` كان هيرمي exception لو فيه تكرار). الـ roles (Tourist, TourGuide, Admin) متزرعة عن طريق `HasData` في `RoleConfiguration`.
- **الـ Profile:** `TouristProfile.UserId` مرتبط بـ `User`، والـ repository بيعمل `Include(User)` و `Include(Interests)`، فـ `ToResponse()` مش هيرمي `NullReference`.
- **الاتصال:** الـ Vite proxy الافتراضي `http://localhost:5010` متطابق مع profile الـ `http` في `launchSettings.json`. `Cors:AllowedOrigins` فيه `http://localhost:5173`. مفيش ملف `.env` بيغيّر `VITE_API_URL`.
- **الـ Rate limit:** في Development بيستخدم `InMemoryRateLimitStore`. حد الـ `/auth/*` هو 20 طلب في الدقيقة لكل IP، فلو جرّبت كتير ورا بعض هتشوف 429 `Please wait before trying again`، وده طبيعي.

## اللي لسه مش متحل أو غير مؤكد

- **السبب الدقيق للإيرور عندك مش مؤكد** (شوف التنبيه فوق). التعديلات اللي فوق بتغطي كل اللي لقيته في الكود، لكن لو عندك سبب تاني (database مش متحدّثة، Redis، إلخ) هيظهر بس في الـ logs.
- **`dotnet build` لسه مجرّبش:** تعديلات الجولة الأولى في الباك (`InMemoryRateLimitStore`، `InterestsSeedModule`، `CreateTouristProfile`...) مبنيّة على قراءة الكود بس. لو فيه compile error أو الـ seed فشل وقت التشغيل، الباك مش هيشتغل في Development (الـ `Program.cs` بيوقف الـ startup عند فشل الـ seed). الـ log هيقولك السبب.
- **تغيير اللغة من تبويب Personal Info:** بيغيّر لغة الموقع بس ومبيتحفظش في الباك. الباك بيحفظ اللغة من `PUT /profile/preferences` بس، واللي بيبعت `profileLanguage` المخزّنة وقت قراءة الـ profile. محتاج قرار منك لو عايز تتحفظ.
- **Forgot / Reset password:** لسه الباك مفيهوش endpoints ليها (نفس #10 من الجولة الأولى).
- **حسابات Admin / Guide:** `/profile` و `PUT /profile/*` متاحين للـ Tourist بس، فصفحة Profile هتفضل بترجّع 403 لأي حساب غير Tourist.
- **Seed الـ Development فقط:** نفس ملاحظة الجولة الأولى عن الإنتاج (Interests و Languages محتاجين seed/migration مستقل).

## الملفات اللي اتغيّرت في الجولة دي

**الفرونت:**
- `src/features/auth/AuthProvider.tsx`
- `src/components/layout/Navbar.tsx`
- `src/features/profile/api/profile.ts`

**الباك إند:**
- `src/Voyara.Api/Program.cs`

## خطوات التأكد (Manual Test)

1. من فولدر الباك: `dotnet build`. لو فيه error ابعتهولي.
2. شغّل الباك بـ profile الـ `http`، وتأكد في الـ console من الرسائل: `Seeded interests` و `Seeded development accounts`.
3. من فولدر الفرونت: `npm run build` (بيشغّل `tsc -b`، يكشف أي type error) وبعدها `npm run dev`.
4. افتح الموقع، سجّل دخول بـ `ziad@gmail.com` / `Ziad@12345` ← لازم تفضل داخل وتفتح `/profile` و `/notifications` و `/favorites` من غير error.
5. ارفع صورة من Profile > Personal Info (JPEG أو PNG) ← لازم تظهر في الـ Navbar والـ Profile، ومفيش request فاشل لـ `/profile/...jpg` في تبويب Network.
6. سجّل خروج ودخّل بحساب تاني ← لازم تظهر بيانات الحساب التاني بس.
7. **لو الإيرور لسه موجود:** افتح DevTools (F12) > Network، اضغط على الـ request الأحمر وابعتلي: الـ URL و الـ status و الـ Response body، وكمان سطر `[api] 401 from ...` من الـ Console لو موجود، وآخر سطور الـ log في نافذة الباك.

---

# الجولة الأولى (سابقاً): فلو Login / Sign up بين الباك والفرونت

## الفلو اللي اتفحص

```
Sign up (/register)
  SignUpPage -> POST /api/v1/auth/register {fullName, email, password}
  -> RegisterUserCommandValidator -> RegisterUserCommandHandler (User + دور Tourist)
  -> 201 -> redirect /login (registrationComplete)

Sign in (/login)
  SignInPage -> POST /api/v1/auth/login {email, password}
  -> LoginCommandHandler -> {accessToken, refreshToken}
  -> signIn() يحفظ التوكن -> /onboarding (بعد التسجيل) أو /destinations

Onboarding / Profile
  GET /profile/... و PUT /profile/preferences  (سياسة TouristOnly)

Refresh / Logout
  401 -> POST /auth/refresh (rotation) -> إعادة الطلب
  Logout -> POST /auth/logout {refreshToken}
```

## المشاكل اللي اتلاقت

| # | الخطورة | المشكلة | الحالة |
|---|---|---|---|
| 1 | عالية | **الباسورد:** الباك بيطلب رمز خاص والفرونت لا، فالـ sign up بيرجّع 400 | اتحل |
| 2 | عالية | **Redis:** الـ `/auth/*` عليه rate limiter على Redis، ولو مش شغّال بيرجّع 503 `Please try again later` | اتحل للتطوير المحلي |
| 3 | عالية | **مفيش Tourist Profile:** لا التسجيل ولا الـ seed بينشئوه، فـ `/profile` و`PUT /profile/preferences` بيرجّعوا 404 `TouristProfile.NotFound` لأي حساب (منهم `ziad@gmail.com`) | اتحل |
| 4 | عالية | **جدول Interests فاضي:** مفيش seed ولا `HasData` للـ interests، فحفظ الـ onboarding بيفشل بـ `Unknown interests: history, ...` | اتحل للتطوير |
| 5 | متوسطة | **الـ interceptor:** أي 401 على أي endpoint كان بيمسح الجلسة ويعمل reload على `/login`، حتى بعد تجديد التوكن بنجاح | اتحل |
| 6 | متوسطة | **الـ interceptor:** 401 على `/auth/login` مع توكن قديم في الـ storage كان بيعمل reload فرسالة الخطأ بتضيع | اتحل |
| 7 | منخفضة | الـ interceptor: لو فيه طلبات متعلّقة في انتظار الـ refresh وفشل، كانت بتفضل معلّقة للأبد | اتحل |
| 8 | منخفضة | الـ interceptor: بعد الـ refresh التوكنات كانت بتتحفظ دايماً في `localStorage` حتى لو "Remember me" مقفول | اتحل |
| 9 | منخفضة | `getErrorMessage` كان بيتجاهل `errors` اللي بيرجّعها ASP.NET عند فشل الـ model binding | اتحل |
| 10 | معلومة | **Forgot / Reset password:** الباك مفيهوش endpoints ليها، والفرونت بيرمي error ثابت | **مش متحل** (محتاج feature في الباك) |
| 11 | معلومة | سبب الـ 401 اللي كان بيطردك بعد الـ login بالظبط لسه **مش مؤكد** | محتاج تأكيد منك |

## تفاصيل الحلول

### 1. الباسورد
- `src/features/auth/schemas.ts`: أضفت `regex(/[^a-zA-Z0-9]/)`.
- `account.en.json` و `account.ar.json`: الرسائل بتذكر الرمز الخاص دلوقتي.

### 2. Redis
- ملف جديد `Voyara.Infrastructure/RateLimiting/InMemoryRateLimitStore.cs`.
- `InfrastructureServiceExtensions.cs`: لو `RateLimiting:Provider` = `InMemory` بيستخدم الـ store الجديد.
- `appsettings.Development.json`: `"RateLimiting": { "Provider": "InMemory" }`. الإنتاج لسه على Redis.

### 3. Tourist Profile
- `User.cs`: method جديدة `CreateTouristProfile(nationality, language, budget)`.
- `RegisterUserCommandHandler.cs`: بتنشئ profile مع الحساب بقيم افتراضية: الجنسية `EG`، اللغة `en`، الميزانية `Standard`.
- `DevelopmentAccountsSeedModule.cs`: الحسابات الجديدة بتاخد profile، وكمان بيعمل **backfill** لأي مستخدم Tourist موجود من غير profile (زي `ziad@gmail.com` وأي حساب سجّلته قبل كده). بيشتغل مع كل تشغيل للباك في الـ Development.

### 4. Interests
- ملف جديد `Seeding/InterestsSeedModule.cs` (Order = 35) بيزرع الـ 11 كود اللي الفرونت بيعرضهم: `history, museums, beaches, adventure, food, shopping, nature, religious, architecture, nightlife, culture`.
- اتسجّل في `InfrastructureServiceExtensions.cs`.

### 5 إلى 8. الـ interceptor (`src/api/client.ts` و `src/lib/storage.ts`)
- مبقاش بيمسح الجلسة لو الطلب اتعاد بعد refresh ناجح وفضل 401.
- طلبات `/auth/*` مستثناة من الـ redirect.
- الطلبات المتعلّقة بتتـreject لو الـ refresh فشل.
- الـ refresh بيحافظ على نوع التخزين (`isRemembered()` جديدة).
- بيطبع `[api] 401 from <endpoint>` في الـ console للتشخيص.

### 9. رسائل الخطأ
- `src/api/errors.ts`: بيجمّع رسائل `errors` لو موجودة.

## ملفات الجولة الأولى

**الباك إند:**
- `src/Voyara.Domain/Entities/Identity/User.cs`
- `src/Voyara.Application/Identity/Commands/RegisterUser/RegisterUserCommandHandler.cs`
- `src/Voyara.Infrastructure/Seeding/DevelopmentAccountsSeedModule.cs`
- `src/Voyara.Infrastructure/Seeding/InterestsSeedModule.cs` (جديد)
- `src/Voyara.Infrastructure/RateLimiting/InMemoryRateLimitStore.cs` (جديد)
- `src/Voyara.Infrastructure/DependencyInjection/InfrastructureServiceExtensions.cs`

**الفرونت:**
- `src/api/client.ts`
- `src/lib/storage.ts`
- `src/api/errors.ts`
- `src/features/auth/schemas.ts`
