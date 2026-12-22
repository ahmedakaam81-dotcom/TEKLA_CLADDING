# Tekla bent-plate cladding (Tekla Structures 2025 Open API)

[العربية تحت](#بالعربي)

C# code that wraps a flat plate beam (such as `PL60*1150`) in thin sheet cladding. It creates a top plate and four walls, then bends them into one bent plate.

> **Try it on a copy of your model first**, and check the result after every step. These scripts create, bend and delete parts.

## What has been tested

**The method works.** It has been used repeatedly in Tekla Structures 2025 on real beams, at 3 mm, 2 mm and 1 mm. The code here is a cleaned-up version of it: it builds, but this version has not been run on a model yet.

| Item | Status |
|---|---|
| The method at 3 mm and 2 mm | Works. Done in Tekla 2025 with an earlier version of the code |
| The method at 1 mm | Works. Done in Tekla 2025 on a test model. The steps that worked are in [docs/recipe_1mm.md](docs/recipe_1mm.md) |
| The C# files in `src/` | Cleaned-up version, rewritten from the method notes. Builds against the Tekla 2025 API, **not yet run on a model** |

**For 1 mm sheet:** do not use `bend-short`. It broke the plate at 1 mm. Follow [docs/recipe_1mm.md](docs/recipe_1mm.md) for the two short ends.

## What you need

- Windows with Tekla Structures 2025, running with a model open
- [.NET SDK](https://dotnet.microsoft.com/download) 8 or newer, or Visual Studio 2022
- A rectangular `PL` beam lying along the global X, Y or Z axes. Sloped beams are not supported.

## How to run it

**1. Download and build.** Use *Code > Download ZIP* on this page and unzip it, then open a terminal in that folder:

```
dotnet build -c Release
cd bin\Release\net48
```

If the program cannot connect to Tekla, set the `Tekla.Structures.Model` version in `TeklaCladding.csproj` to match your Tekla version and build again.

**2. Read the beam.** Select it in Tekla, then run:

```
.\TeklaCladding.exe read
```

This changes nothing. Copy the GUID it prints.

**3. Create the five plates.**

```
.\TeklaCladding.exe create <beamGuid> 1
```

The last number is `faceSide`, the face that gets the top plate: `1` for the higher-coordinate side of the beam's thickness, `-1` for the lower side. For a flat beam, `1` is the upper face.

It prints `widthAxis`, `thinAxis` and the GUIDs of `TOP`, `A`, `B`, `C` and `D`. Keep them.

**4. Bend the long sides, A and B.** Always do this before the short ends.

```
.\TeklaCladding.exe bend-long <TOP> <A> <B> <widthAxis> <thinAxis> <faceSide>
```

It prints a new GUID after each bend. Use the last one in the next step.

**5. Bend the short ends, C and D** (not for 1 mm).

```
.\TeklaCladding.exe bend-short <lastBentGuid> <C> <D>
```

**6. Check the result.** Select the finished plate and run `read` again. Its bounds should match the original beam. Bounds of zero mean a bend broke the plate, even if no error was shown: undo with Ctrl+Z.

**7. Delete the original beam**, only once the cladding is right.

```
.\TeklaCladding.exe delete <beamGuid>
```

After any Ctrl+Z, read the GUIDs again before continuing.

## Settings

At the top of `src/CladdingCommon.cs`. Build again after a change.

| Name | Default | Meaning |
|---|---|---|
| `T` | 2 mm | Sheet thickness |
| `S` | `T * 1.1` | Gap left at the edges for the bend |
| `Tol` | 0.5 mm | Tolerance for finding faces. Use 0.05 for 1 mm sheet |
| `Material` | `S235JR` | Must exist in your material catalog |

## Using it with Claude

[SKILL.md](SKILL.md) holds the method and code in one file for use as a Claude skill. Claude needs a connection to Tekla that can run C#.

---

<div dir="rtl">

## بالعربي

كود C# بيغلّف بيم بليت (زي `PL60*1150`) بكلادنج صاج رفيع. بيعمل بليت علوية وأربع جوانب، وبعدين يحنيهم لبليت واحدة منحنية.

**جرّبه على نسخة من الموديل الأول**، واتأكد من النتيجة بعد كل خطوة. الكود بيضيف ويحني ويمسح عناصر.

### إيه اللي اتجرب

**الطريقة شغالة**، واتجربت كذا مرة في Tekla 2025 على بيمات فعلية بسماكة 3 و2 و1 مم. الكود اللي هنا نسخة مترتبة منها: بيتبني من غير أخطاء، بس النسخة دي لسه ما اتشغلتش على موديل.

- **الطريقة بسماكة 3 مم و2 مم:** شغالة، واتنفذت في Tekla 2025 بنسخة أقدم من الكود.
- **الطريقة بسماكة 1 مم:** شغالة، واتنفذت في Tekla 2025 على موديل تجربة، والخطوات اللي نجحت في [docs/recipe_1mm.md](docs/recipe_1mm.md).
- **ملفات `src/`:** مكتوبة من جديد على نفس الطريقة. بتتبني من غير أخطاء على مكتبات Tekla 2025، لكن **الملفات دي نفسها لسه ما اتشغلتش على موديل**.

**لو الصاج 1 مم:** ما تستخدمش `bend-short` لأنه كسر البليت. اتبع [docs/recipe_1mm.md](docs/recipe_1mm.md) للطرفين القصيرين.

### محتاج إيه

- ويندوز وعليه Tekla Structures 2025 مفتوح وفيه موديل.
- [.NET SDK](https://dotnet.microsoft.com/download) نسخة 8 أو أحدث، أو Visual Studio 2022.
- بيم `PL` مستطيل ماشي مع محاور X أو Y أو Z. البيم المايل مش مدعوم.

### طريقة التشغيل

**1. نزّل الكود وابنيه.** من *Code > Download ZIP*، فك الضغط، وافتح Terminal جوه الفولدر:

</div>

```
dotnet build -c Release
cd bin\Release\net48
```

<div dir="rtl">

لو البرنامج مش عارف يتصل بـ Tekla، غيّر رقم نسخة `Tekla.Structures.Model` في `TeklaCladding.csproj` لنفس نسختك وابنيه تاني.

**2. اقرا البيم.** حدده في Tekla وشغّل الأمر ده. مش بيغيّر حاجة. انسخ الـ GUID اللي هيطلع.

</div>

```
.\TeklaCladding.exe read
```

<div dir="rtl">

**3. اعمل الخمس بليتات.** الرقم الأخير هو `faceSide`، يعني الوش اللي عليه البليت العلوية: `1` للناحية الأكبر في الإحداثيات (الوش اللي فوق لو البيم نايم)، و`-1` للناحية التانية. احتفظ بكل اللي هيطلع.

</div>

```
.\TeklaCladding.exe create <beamGuid> 1
```

<div dir="rtl">

**4. احني الجنبين الطوال A وB.** لازم قبل الطرفين القصيرين. خد آخر GUID يطلع للخطوة اللي بعدها.

</div>

```
.\TeklaCladding.exe bend-long <TOP> <A> <B> <widthAxis> <thinAxis> <faceSide>
```

<div dir="rtl">

**5. احني الطرفين القصيرين C وD** (مش لصاج 1 مم).

</div>

```
.\TeklaCladding.exe bend-short <lastBentGuid> <C> <D>
```

<div dir="rtl">

**6. اتأكد من النتيجة.** حدد البليت وشغّل `read` تاني. المفروض الحدود تبقى زي حدود البيم الأصلي. لو طلعت أصفار يبقى الانحناء كسر البليت حتى لو مفيش رسالة خطأ، فارجع بـ Ctrl+Z.

**7. امسح البيم الأصلي** بعد ما تتأكد إن الكلادنج مظبوط.

</div>

```
.\TeklaCladding.exe delete <beamGuid>
```

<div dir="rtl">

بعد أي Ctrl+Z اقرا الـ GUIDs من جديد قبل ما تكمل.

السماكة والمادة بيتغيروا من أول ملف `src/CladdingCommon.cs`، وبعدها ابني تاني. لصاج 1 مم خلي `T = 1.0` و`Tol = 0.05`.

شرح الطريقة بالتفصيل: [docs/method_ar.md](docs/method_ar.md) و[docs/order_2mm_ar.md](docs/order_2mm_ar.md).

</div>
