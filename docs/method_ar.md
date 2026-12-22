# طريقة الكلادينج بالبليت المنحني (Tekla 2025)

الملف ده بيلخص طريقة اتنفذت على موديل فعلي بسماكة 3 مم. الكود اللي في `src/` مكتوب من جديد على نفس الطريقة.

## 1. المدخلات
- البيم الأساسي: PL50×1500 (البيم اللي بيتعمل عليه الكلادينج)
- الكلادينج: 4 جدران (A, B, C, D) + بليت علوي (TOP)
- سمك البليت: 3 mm (والتقصير = السمك × 1.1 = 3.3 mm)

## 2. التقصير (Shortening)
- البليت العلوي بيتقصّر 3.3 mm من كل ناحية.
- الأطراف (الجدران الأربعة) بتتقصّر من أعلى: الحد العلوي لكل جدار عند Z = -3.3.
- نصف القطر: سيب الافتراضي في Tekla.
- ما فيش بليت سفلي.

## 3. مسح البيم
- بعد ما الجدران والبليت العلوي يتعملوا، البيم الأساسي (PL50×1500) بيتمسح.

## 4. الانحناء: ترتيب التنفيذ
- **A وB بالوجوه** (`CreateBentPlateByFaces`):
  - قبل كل انحناء، **أعيد قراءة** البليت العلوي والجدار بالـ GUID.
  - الوجه بيتختار **بالموقع** مش بالاتجاه بس: الوجه اللي كل رؤوسه على نفس الإحداثي (Y للوجه، Y الأدنى لـ A والأقصى لـ B)، وعدد رؤوسه = 4.
  - الجدار: وجه +Z عدد رؤوسه = 4.
  - لو ما لقيتش زوج وجوه نظيف، أوقف ومتكملش.
- **C وD بالـ Parts** (`CreateBentPlateByParts`، Cylindrical).

الترتيب ده مهم: الانحناء بالوجوه بيشتغل على A وB بعد التقصير مباشرة. لو الوجه الجانبي للبليت العلوي بقى فيه أكتر من 4 رؤوس (زي ما حصل بعد انحناء B مع C وD)، الوجوه مش هتشتغل وتحتاج Parts.

## 5. الكود (نمط مختصر)
```csharp
var model = new Model();
var top = model.SelectModelObject(new Identifier("<GUID البليت العلوي>")) as Part;
var wall = model.SelectModelObject(new Identifier("<GUID الجدار>")) as Part;
// اختيار الوجه بالموقع + التحقق من 4 رؤوس
// (التفاصيل في src/CladdingCommon.cs: FindFaceAt)
Tekla.Structures.Model.Operations.Operation.CreateBentPlateByFaces(top, topFace, wall, wallFace, BentPlate.BendShape.Cylindrical);
model.CommitChanges();

// للـ C وD:
Tekla.Structures.Model.Operations.Operation.CreateBentPlateByParts(top, wall, BentPlate.BendShape.Cylindrical);
model.CommitChanges();
```
ملاحظة: `allowMutations=true` مطلوبة في tekla_run_csharp.

## 6. ملاحظات مهمة
- Tekla API 2025 مفيهاش `Narrow` كقيمة لـ BendShape. القيم المتاحة: `Cylindrical` و`Conical`.
- الـ Undo (Ctrl+Z) في Tekla بيرجع الخطوات، وبعدها لازم أعيد قراءة الـ GUIDs والوجوه قبل أي تنفيذ جديد.
- الخطوة اللي بتفشل: `The selected face has a number of corner points other than four` معناها إن الوجه الجانبي اتدمج مع انحناء قبله. الحل: Undo للخطوات، ونعمل A وB الأول بالوجوه.
- نفّذ خطوة بخطوة، واتأكد من النتيجة بعد كل خطوة.

## 7. النتيجة
- البليت العلوي: انحناءات A وB بالوجوه، وC وD بالـ Parts.
- النتيجة كانت مقبولة.
