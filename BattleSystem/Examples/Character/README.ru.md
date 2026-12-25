# Character (BattleSystem Examples)

**Пространство имён:** `Vortex.BattleSystem.Examples.Character` (`.Abstractions`, `.Controllers`, `.Logics`, `.Model`, `.Presets`, `.Settings`)
**Сборка:** `ru.vortex.battle.examples.character`
**Платформа:** Unity (образец слоя проекта)
**Статус:** образец

---

## Назначение

Персонаж вне боя: описание в базе данных, текущий уровень, характеристики и способности на этом уровне. Одно описание — на всех персонажей этого вида, героев и мобов.

Возможности:

- **Пресет персонажа** — класс, рост шести характеристик, обычная атака, остальные способности с уровнями открытия
- **Характеристики по уровню** — считает формула роста из слота настроек
- **Открытые способности** — на текущем уровне
- **Врождённые черты и стартовые баффы** — общие списки для всех персонажей
- **Расширения пресета** — данные других пакетов в пресете персонажа
- **Сохранение** — Id, guid описания и уровень
- **Предпросмотр в инспекторе** — характеристики и способности на выбранном уровне

Вне пакета:

- Опыт, отряд и эволюция — [Squad](../Squad/README.ru.md)
- Участие в бою — [Character battle](../CharacterBattle/README.ru.md)
- Смысл класса: пакет хранит только его ключ

---

## Зависимости

- `ru.vortex.battle.traits`, `ru.vortex.battle.impactrules` — описания способностей, баффов и черт, фиксированная точка, поиск ассета настроек
- `ru.vortex.battle.examples.vocabulary` — ключи характеристик
- `ru.vortex.database`, `ru.vortex.unity.database` — записи базы и их выбор в инспекторе
- `ru.vortex.unity.CoreAssetsSystem` — автосоздание ассета настроек
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools`, `ru.vortex.unity.extensions`, `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`

Сборка компилируется только с define-символами `USING_VORTEX_EXAMPLES_BATTLE` и `USING_VORTEX_BATTLE_IMPACTS`.

---

## Использование

Пресеты: **Create → Database → Battle → Character** и **Create → Database → Battle → Innate Trait**. Запись персонажа — только одиночная (Singleton).

Создать персонажа, узнать числа, сменить уровень:

```csharp
var character = ExampleCharacterController.Create(definitionGuid, level: 3);
if (character == null)
    return;                                                            // причина в логе

var attack = character.GetCharacteristic(ExampleParameterKeys.Attack) / 100;   // ответ ×100
foreach (var abilityGuid in character.GetOpenAbilities())              // первая — обычная атака
    Show(abilityGuid);

character.SetLevel(4);                                                 // понизить тоже можно; подписчики Level оповещены
```

После загрузки игры — до первого обращения:

```csharp
if (!character.Restore())
    Drop(character);                                                   // описания в базе больше нет
```

Своя формула роста:

```csharp
[Serializable, Preserve]
public sealed class SquareGrowth : GrowthFormula
{
    public override string Description => "Значение = K + бонус × (уровень − 1)², вниз до целого";

    public override long Calculate(int k, float bonus, int level) =>
        (long)Math.Floor(k + (decimal)bonus * (level - 1) * (level - 1));     // decimal: дробь бонуса не теряется
}
```

Свои данные в пресете персонажа:

```csharp
[Serializable, Preserve]
public sealed class VoiceExtension : CharacterPresetExtension
{
    [SerializeField] private string voiceKey;

    public override string Description => "Голос персонажа";
    public string VoiceKey => voiceKey;
}

var voice = character.Definition.GetExtension<VoiceExtension>()?.VoiceKey;    // null — расширения нет
```

---

## Архитектура

```
ExampleCharacterController           — операции: создать, уровень, восстановить, характеристика, способности
ExampleCharacter                     — персонаж: Id, guid описания, уровень; сохраняется
ExampleCharacterDefinition           — описание: рабочая копия пресета в базе
ExampleCharacterPreset               — пресет персонажа, его самопроверка и предпросмотр
InnateTraitPreset, InnateTraitDefinition — врождённая черта
CharacterComposition, CharacterAbility — состав пресета: рост, способности, расширения
GrowthFormula → LinearGrowthFormula  — формула роста и комплектная реализация
CharacterPresetExtension             — основа расширений пресета
BattleSystemCharacterSettings        — ассет настроек
Controllers (internal)               — расчёт характеристики, доступ к настройкам
```

---

## Контракт

### Персонаж

- Уровень пишут только операции пакета, под ключом владельца. Наименьший — 1, верхнего предела здесь нет.
- Характеристики и открытые способности персонаж не хранит: они считаются от текущего уровня при каждом вызове.
- Загруженный персонаж пригоден только после `Restore`. До него `Definition` даёт исключение. Восстановление подписчиков уровня не оповещает: после загрузки уровень перечитывают.
- Имя типа `ExampleCharacter`, его пространство имён, сборка и имена `Id`, `DefinitionGuid`, `Level` — формат сохранения: не менять.
- Операции `Create` и `Restore` ищут описание в базе: она должна быть загружена, а вызывать их каждый кадр не стоит.

### Характеристики

| Характеристика | Ключ | Наименьшее значение |
|---|---|---|
| Здоровье | `hp.max` | 1 |
| Мана | `mana.max` | 0 |
| Атака | `attack` | 0 |
| Сила способностей | `ability` | 0 |
| Удача | `luck` | 0 |
| Скорость | `speed` | 0 |

- У каждой — K и бонус за уровень. Комплектная формула: `K + вниз(бонус × (уровень − 1))`.
- Здоровье дополнительно умножается на коэффициент здоровья из настроек.
- Формула отвечает в целых единицах. Ответ меньше наименьшего значения — исключение.

### Способности

- Обычная атака обязательна и открыта с первого уровня. В списках она всегда первая.
- Способность, указанная дважды, стоит в списке дважды.

### Расширения пресета

Пакет их только хранит и отдаёт по точному типу. Наследник `CharacterPresetExtension`:

- свой `[Serializable]`, конструктор без параметров, `[Preserve]` для IL2CPP;
- в пресете — не больше одного каждого типа;
- данные копируются глубоко: `ReadOnlyCollection`, делегаты, события, `AnimationCurve` и `Gradient` в полях недопустимы;
- перенос и переименование — только с `[MovedFrom]`.

### Настройки

Ассет `BattleSystemCharacterSettings`; редактор сам создаёт его в `Resources/Settings`.

| Поле | Правило | По умолчанию |
|---|---|---|
| `classes` | непустой список без пустых строк и повторов; регистр важен | `Soldier`, `Guardian`, `Trikster`, `Support`, `Heal`, `Mage` |
| `growthFormula` | обязательна | `LinearGrowthFormula` |
| `healthCoefficient` | сколько здоровья даёт единица характеристики; не меньше 1 | 4 |
| `innateTraits` | врождённые черты всех персонажей; без пустых строк и повторов | пусто |
| `startBuffs` | баффы, с которыми каждый начинает бой; без пустых строк и повторов. Бафф, которому силу передаёт способность, не подходит: бой остановится на старте | пусто |

### Проверки

| Где | Что проверяется |
|---|---|
| самопроверка пресета, под полями и в **Self Checks** | запись одиночная; класс есть в настройках; данные доходят до рабочей копии; рост не меньше допустимого; способности заданы и есть в базе; расширения не повторяются |
| самопроверка ассета настроек | ассет один; правила таблицы выше |
| Data Tests **Battle** ([DataTests](../DataTests/README.ru.md)) | в обычной атаке персонажа ровно один удар обычной атаки |

---

## Ограничения

- Переименованный в настройках класс нужно выбрать в пресетах заново.
- Самопроверка ищет способности в базе, загруженной в память: только что созданную она может ещё не видеть.
- Уровень из сохранения не проверяется.

---

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| Уровень меньше 1 | `Create` — `null`, `SetLevel` — `false` и прежний уровень; ошибка в лог |
| Описания нет в базе | `Create` — `null`, `Restore` — `false`; ошибка в лог |
| Уровень тот же | `true`, оповещения нет |
| Ключ не из шести характеристик | исключение |
| Нет ассета настроек, формулы роста или коэффициент меньше 1 | ошибка в лог и исключение |
| Характеристика не умещается в число | исключение |
