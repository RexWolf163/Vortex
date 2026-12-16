# ConditionsLogic (Unity)

**Namespace:** `Vortex.Unity.ConditionsLogic.Model`
**Сборка:** `ru.vortex.unity.conditionslogic`

## Назначение

Unity-слой над Core-`ConditionsLogic`: сериализуемые группы условий и составное условие (гейт) для настройки в инспекторе через `[SerializeReference]`, плюс база доменных условий с подписью в инспекторе. Логика схем, свёртки, подписок и наблюдения — в Core-README (`Vortex/Core/ConditionsLogic/README.ru.md`); здесь только хранение и представление.

## Зависимости

- `ru.vortex.core.conditionslogic` — `ConditionLogic`, схемы групп, `ConditionsFold`, `GroupMode`, `ConditionMode`
- **Odin Inspector** — атрибуты инспектора

## Иерархия условий

```
ConditionLogic                  Core   Check / InitListeners / DisposeListeners
└─ UnityConditionLogic          Unity  подпись типа в инспекторе
   ├─ LogicGateCondition        Unity  составное условие
   ├─ QuestConditionLogic       SDK    уровень абстракции квестов (контракт INV-7)
   └─ прочие доменные условия   SDK+
```

Доменные условия наследуют `UnityConditionLogic` (или свой доменный уровень над ним): так у элемента списка в инспекторе всегда есть подпись, и список не схлопывается у условий без полей.

## Компоненты

| Класс | База (Core) | Назначение |
|---|---|---|
| `UnityConditionLogic` | `ConditionLogic` | База доменных условий: подпись в инспекторе — имя типа; наследник может переопределить `GetLabel()` |
| `LogicGateCondition` | `UnityConditionLogic` | Составное условие: `mode : ConditionMode` (OR / NOT=NOR / XOR / AND) + вложенные `conditions`. Свёртка — `ConditionsFold.Gate`; подписывается на все вложенные. Вкладывается в группы и в другие гейты |
| `LazyAndConditions` | `LazyAndGroup` | Группа с ленивым AND без возврата: подписан только первый невыполненный |
| `StrictConditions` | `StrictGroup` | Группа AND/OR (`mode`) с проверкой всей цепочки и подпиской на все условия |
| `OneShotConditions` | `OneShotGroup` | Группа AND/OR (`mode`) без подписок — проверка только по вызову владельца |

Поля групп: `name` (организационное имя, на логику не влияет), `mode` (у строгой и разовой), `conditions` (`[SerializeReference] ConditionLogic[]`). Публично — только чтение: `Name`, `Mode`, `Conditions`.

## Использование

```csharp
// Реактивный блок: свитчер включён, пока выполнены все условия; ловит и откат
[SerializeField] private StrictConditions conditions = new();

private void OnEnable()  { Refresh(); }           // Check() подписывает все условия
private void OnDisable() { conditions.DisposeListeners(); }
private void Refresh()   { switcher.Set(conditions.Check() ? SwitcherState.On : SwitcherState.Off); }
// Refresh вызывается из точки перепроверки, которую будят подписки условий
```

```csharp
// Разовая проверка: блок товаров витрины, AND между группами — у владельца
[SerializeField] private OneShotConditions[] groups = new OneShotConditions[0];

public bool IsOpen() => groups.All(g => g.Check());
```

Гейт внутри группы — например, «квест A завершён И (есть предмет X ИЛИ выиграна миниигра)»:
`LazyAndConditions{ [ QuestCompleted(A), LogicGateCondition{ Or, [ HasItem(X), WonMiniGame ] } ] }`.

## Контракт

- Хранение условий — свежий массив на экземпляр (`new ConditionLogic[0]`), не `Array.Empty<>()`: общий экземпляр при `[SerializeReference]` даёт алиас между группами (Odin показывает «Reference to …»).
- Имена сериализованных полей (`name`, `mode`, `conditions`) — часть формата ассетов; переименование ломает существующие данные.
- Порядок значений `ConditionMode` не менять — режим гейта сериализуется числом.

## Граничные случаи

| Ситуация | Поведение |
|---|---|
| Пустая группа | Выполнена (любая схема, любой режим) |
| Пустой гейт | По логике режима: `Or`/`Xor` — `false`, `Not`/`And` — `true` |
| `null` в `conditions` | `NullReferenceException` при проверке — пустой слот в инспекторе нужно удалить |
| Условие без полей в списке | Отображается подписью типа (`UnityConditionLogic`); условие, наследующее `ConditionLogic` напрямую, подписи не имеет |
