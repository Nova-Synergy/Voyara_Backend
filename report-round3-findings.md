# نتايج الفحص المبدئي: صفحات الـ User مقابل الباك (الجولة 3، لسه مفيش تعديلات)

**الحالة:** ده فحص بالقراءة بس (static)، ومفيش أي كود اتعدّل في الجولة دي. الفحص الموازي لباقي الصفحات وقف بسبب حد الاستخدام (5-hour limit) وبيتجدد الساعة 10 الصبح بتوقيت القاهرة.

المقارنة تمت بين ملفات `src/features/*/api/*.ts` في الفرونت وبين الـ controllers في الباك.

## طلبات الفرونت اللي مفيش ليها endpoint في الباك (مؤكدة)

| الصفحة | الفرونت بيطلب | الموجود في الباك |
|---|---|---|
| My Journey / Trip Hub | `GET /journey` | `GET /trips`، `GET /journeys/{id}` |
| My Journey | `POST /journey/{id}/days` (إضافة يوم) | مفيش مقابل مباشر |
| My Journey | `POST /journey/{id}/days/{dayId}/stops` | `POST /journeys/{id}/items` |
| My Journey | `DELETE /journey/stops/{id}` | `DELETE /journeys/{id}/items/{itemId}` |
| My Journey | `POST /journey/regenerate` | `POST /journeys/{id}/customize` |
| AI Assistant | `POST /assistant/chat` | `POST /assistant/conversations` ثم `/conversations/{id}/messages` |
| AI Assistant | `POST /assistant/generate` | `POST /journeys/generate` |

## طلبات محتاجة تتأكد من شكلها (مش مؤكدة لسه)

- **Guide chat:** الفرونت بيبعت `/chat-threads/{guideId}/messages` والباك عايز `threadId` مش `guideId`.
- **Guide request:** الـ payload (`guideProfileId`, `startTime`, `durationHours`, `partySize`...) لازم يتطابق مع `CreateGuideRequestRequest` والـ validators.
- **Place suggestions:** الفرونت بيبعت `photo` كجزء من JSON، والـ status المتوقع `pending|approved|revision|rejected`.
- **Favorites:** الفرونت بيعمل request لكل destination لوحده (N+1)، ومحتاج يتأكد من محتوى `GET /favorites`.
- **My reviews:** الفرونت حاططها `[]` ثابتة، ومحتاج يتأكد إن فيه endpoint في `ReviewsController`.
- **Destinations:** الفرونت بيبعت `lang, countryId, sortBy, sortDirection, currency...` ولازم تتطابق مع `SearchDestinationsRequest`.
- **Notifications:** النقطة الحمرا على الجرس في الـ Navbar ظاهرة دايماً حتى لو مفيش إشعارات.
- **Guides:** فيه `GuidesController` مكرر (في `Controllers/Guide` و`Controllers/Guides`) بنفس الـ route، ومحتاج يتأكد إنه مش بيعمل ambiguous route.

## الخطوة الجاية

بعد 10 الصبح أكمّل الإصلاح على 4 مجموعات: الكتالوج والمعلومات، المجتمع (مفضلة/ريفيوز/اقتراحات/بلاغات/إشعارات)، الجايدز، والرحلات مع الـ AI. بعدها أدمج النتيجة في `report.md`.
