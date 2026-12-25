# Battlefields (BattleSystem Examples)

**Пространство имён:** `Vortex.BattleSystem.Examples.Battlefields` (`.Controllers`, `.Model`, `.Settings`)
**Сборка:** `ru.vortex.battle.examples.battlefields`
**Платформа:** Unity (образец слоя проекта)
**Статус:** образец

---

## Назначение

Поля боя: список «ключ — префаб фона» и поле, выбранное для идущего боя.

Возможности:

- **Список полей** в ассете настроек; префаб — прямой ссылкой или через Addressables (`AssetHandle<GameObject>`)
- **Поле боя** (`BattlefieldData`) — расширение боя: ключ задают при старте, он сохраняется вместе с боем
- **Ссылка по ключу** — `BattlefieldController.GetPrefab`

Вне пакета:

- Загрузка, показ и освобождение фона — представление боя
- Какое поле выбрать — тот, кто запускает бой

---

## Зависимости

- `ru.vortex.battle.examples.battle` — `IBattleExtension`, состав старта боя
- `ru.vortex.battle.impactrules` — поиск ассета настроек
- `ru.vortex.core.assethandle` — ссылка на префаб
- `ru.vortex.unity.CoreAssetsSystem` — автосоздание ассета настроек
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools` — самопроверка и подписи в инспекторе
- `ru.vortex.extensions`, `ru.vortex.logger`, `ru.vortex.system`, `UniTask`

Сборка компилируется только с define-символами `USING_VORTEX_EXAMPLES_BATTLE` и `USING_VORTEX_BATTLE_IMPACTS`.

**Обязательная настройка:** `BattlefieldData` должна стоять в списке расширений боя (`battleExtensions`) в `BattleSystemBattleSettings`.

---

## Использование

Выбрать поле при старте боя:

```csharp
var setup = new BattleSetup(players, enemies, new IBattleExtension[] { new BattlefieldData("forest") });
```

Показать фон идущего боя:

```csharp
var key = BattleBus.Data.GetExtension<BattlefieldData>().Key;
if (key.Length == 0)
    return;                                            // бой без фона
var handle = BattlefieldController.GetPrefab(key);
if (handle == null)
    return;                                            // причина уже в логе
var prefab = await handle.LoadAsync(token);
// ... показать; убрав фон, отпустить: handle.Release()
```

---

## Архитектура

```
BattlefieldController              — ссылка на префаб по ключу
BattlefieldData                    — расширение боя: ключ выбранного поля
Battlefield (internal)             — строка настроек: ключ и ссылка
BattleSystemBattlefieldsSettings   — ассет настроек: список полей и самопроверка
```

---

## Контракт

- Ключ поля задаётся при создании `BattlefieldData` и дальше не меняется. Поле не передали — ключ пуст, бой идёт без фона.
- Есть ли поле с таким ключом, `BattlefieldData` не проверяет: об этом скажет `GetPrefab`.
- `GetPrefab` отдаёт одну и ту же ссылку на все вызовы с этим ключом. Поэтому загружает и отпускает её один владелец, а отпускает — только после окончания загрузки.
- Имя типа `BattlefieldData`, его пространство имён, сборка и имя свойства — формат сохранения: не менять.

### Настройки

Ассет `BattleSystemBattlefieldsSettings`; редактор сам создаёт его в `Resources/Settings`.

| Поле | Правило |
|---|---|
| `key` | не пуст, не повторяется; регистр важен |
| `prefab` | способ загрузки выбран, префаб указан |

### Проверки

Самопроверка ассета (**Self Checks**): ассет один в папках `Resources`, ключи заданы и не повторяются, ссылки на префабы заданы.

---

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| Поля с таким ключом нет | `null`, ошибка в лог |
| Способ загрузки не выбран | `null`, ошибка в лог |
| Ключ повторяется | берётся первое поле |
| Ассета настроек нет или их несколько | исключение |
| `BattlefieldData` нет в списке расширений боя | `GetExtension` даёт исключение |
