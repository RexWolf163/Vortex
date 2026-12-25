# Enemy squads (BattleSystem Examples)

**Пространство имён:** `Vortex.BattleSystem.Examples.EnemySquads` (`.Controllers`, `.Model`, `.Settings`)
**Сборка:** `ru.vortex.battle.examples.enemysquads`
**Платформа:** Unity (образец слоя проекта)
**Статус:** образец

---

## Назначение

Отряды противника: ключ и список «персонаж — уровень» в ассете настроек. По ключу пакет собирает готовую сторону для боя.

Вне пакета:

- Запуск боя и выбор отряда
- Описания персонажей — [Character](../Character/README.ru.md)
- Места на поле: в настройках хранится только порядок участников

---

## Зависимости

- `ru.vortex.battle.examples.battle` — участник боя, предел пешек на сторону
- `ru.vortex.battle.examples.character`, `ru.vortex.battle.examples.characterbattle` — персонаж и участник-моб из него
- `ru.vortex.battle.impactrules` — поиск ассета настроек
- `ru.vortex.database`, `ru.vortex.unity.database` — описания персонажей и их выбор в инспекторе
- `ru.vortex.unity.CoreAssetsSystem` — автосоздание ассета настроек
- `ru.vortex.unity.datatests.selfcheck`, `ru.vortex.unity.editortools`, `ru.vortex.logger`, `ru.vortex.system`

Сборка компилируется только с define-символами `USING_VORTEX_EXAMPLES_BATTLE` и `USING_VORTEX_BATTLE_IMPACTS`.

---

## Использование

```csharp
var enemies = EnemySquadController.CreateSide("wolves");
if (enemies == null)
    return;                                            // отряда нет или он не собран: причина в логе
var setup = new BattleSetup(players, enemies);
```

База данных к этому моменту должна быть загружена.

---

## Архитектура

```
EnemySquadController               — сторона противника по ключу отряда
EnemySquad, EnemySquadMember (internal) — отряд: ключ и участники; участник: персонаж и уровень
BattleSystemEnemySquadsSettings    — ассет настроек: список отрядов и самопроверка
```

---

## Контракт

- Участники идут в порядке настроек. Каждый вызов создаёт персонажей заново.
- Все участники — мобы: результат боя им не отдаётся.
- Номера мобов идут от 1 и различают их только внутри отряда. У моба из того же персонажа на другой стороне номер может совпасть.
- Неполной сторона не бывает: не создался один участник — ответ `null`.

### Настройки

Ассет `BattleSystemEnemySquadsSettings`; редактор сам создаёт его в `Resources/Settings`.

| Поле | Правило | По умолчанию |
|---|---|---|
| `key` | не пуст, не повторяется; регистр важен | — |
| `members` | от 1 до предела пешек на сторону в настройках боя | пусто |
| `character` | описание персонажа есть в базе | — |
| `level` | не меньше 1 | 1 |

### Проверки

Самопроверка ассета (**Self Checks**): ассет один в папках `Resources`, и соблюдены правила таблицы выше.

---

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| Отряда с таким ключом нет | `null`, ошибка в лог |
| В отряде нет участников | `null`, ошибка в лог |
| Описания персонажа нет в базе или уровень меньше 1 | `null`, ошибка в лог с номером участника |
| Ключ повторяется | берётся первый отряд |
| Ассета настроек нет или их несколько | исключение |
