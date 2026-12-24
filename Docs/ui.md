# Интерфейс

Весь интерфейс — на **UI Toolkit**; uGUI-канвасов в сценах и префабах нет
(переход закончен на [этапе 7](architecture-plan.md#этап-7-интерфейс)). Правила
слоёв, контроллеров и стилей — в [архитектуре](architecture.md#ui-toolkit); здесь —
как это устроено в проекте.

## Файлы

`Assets/UI Toolkit/`:

| Файл | Что это |
|---|---|
| `MainStyle.uss` | палитра в `:root` и утилитарные классы — единственная таблица стилей |
| `GameMain.uxml` | корень `Scene 5`: слои `WorldMarkers`, `Hud`, `BuildPanel`, `StructureWindow` |
| `DroneMain.uxml` | корень `SampleScene`: слои `WorldMarkers`, `DroneStats`, подсказка клавиш `DroneKeys`, статичный ромб центра `Boresight`, кольцо курсора `Scope` |
| `Hud.uxml` | прицел и подсказка `E` под ним, ресурсы, часы, здоровье игрока, инструменты на цифрах, подсказка режима стройки, панель строения под прицелом |
| `BuildPanel.uxml` | меню строительства |
| `StructureWindow.uxml` | окно строения по `E`: шапка (иконка, название, HP), вкладки BOTS, BASE, CRAFT, STORAGE, MODIFY и их страницы |
| `Templates/UpgradeRow.uxml` | строка модификации с описанием, ценой, статусом и кнопкой действия |
| `DroneStats.uxml` | телеметрия дрона |
| `WorldMarkers.uxml` | пустой слой для полосок здоровья над объектами |
| `Templates/ItemCard.uxml` | карточка выбора в магазине: иконка, название, цена отметками (бот, база, часть базы) |
| `Templates/ToolSlot.uxml` | ячейка панели инструментов и очереди станка: цифра и иконка |
| `Templates/BuildCard.uxml` | компактная карточка меню строительства (184 px, пять в ряд): иконка, название, цена отметками |
| `Templates/ResourceMarks.uxml` | количество ресурсов иконками с числами: цена, кошелёк, вместимость. Отметка названа как `ResourceKind`; иконки — классы `.icon-wood` … `.icon-gold-ingot` |
| `Templates/Notice.uxml` | строка уведомления вверху экрана |
| `Templates/HealthMarker.uxml` | полоска здоровья над объектом |
| `PanelSettings.asset` | масштаб **ScaleWithScreenSize 1920×1080**, по ширине — как был `CanvasScaler` |

Шаблоны динамических элементов собраны в ассете
[`Data/UITemplate.asset`](../Assets/Scripts/Config/UITemplate.cs), он в
`ProjectContext`. Что предлагают панели (боты, постройки, места под базу, части
базы — с иконками и названиями) — в `GameConfig`, секция Shop and building.

## Слои

На сцену — один `UIDocument` с корневым UXML. Каждый слой — `<ui:Instance>` с
классом `.fill` и `picking-mode="Ignore"`; порядок в файле — порядок отрисовки.
Панели (`BuildPanel`, `StructureWindow`) скрыты классом `.hidden`; открытая панель
снимает его и просит у `InputService` режим `Ui` — курсор свободен, игровые
клавиши выключены. Закрываются панели своей кнопкой, `Esc` или `Tab`; окно строения — ещё и `E`.

Стиль подключён и в корневом UXML, и в каждом слое: таблица слоя нужна UI
Builder для предпросмотра, а корневая — элементам, созданным из шаблонов в
рантайме (карточку кладут в панель без обёртки шаблона).

## Контроллеры

Обычные C#-классы в контейнере; элементы ищут в `Initialize` по `name`, без
null-проверок.

| Контроллер | Сцена | Что делает |
|---|---|---|
| `ResourcesHudController` | Scene 5 | запас и вместимость (`120/500`) из `ResourceWallet.OnChanged`; полный ресурс розовый; уголь и слитки появляются с первым полученным |
| `NoticeHudController` (`ITickable`) | Scene 5 | сообщения `Notices` под верхним краем: новое снизу, гаснет через 3 с; тот же текст не повторяется, а держится дольше |
| `ClockHudController` | Scene 5 | часы из `TimeManager.OnClockChanged` (`7:05`) и фаза суток из `DayCycle.OnPeriodEnter` |
| `WaveHudController` | Scene 5 | под часами: отсчёт до следующей волны или сколько врагов осталось, см. [Волны](time-and-waves.md#рост-счёт-и-награды) |
| `PlayerHealthHudController` | Scene 5 | здоровье игрока по `OnDamage`; от 30% и ниже полоса и число розовые |
| `ToolBarController` | Scene 5 | инструменты на цифрах внизу по центру, подсвечен тот, что в руках (`ToolsSwap.OnToolChanged`); иконка — `ToolTier.Icon` текущего уровня (`Equipment.OnChanged`) |
| `BuildPanelController` | Scene 5 | `Tab` → меню; вкладки категорий; карточка → `BuildService.Pick`; карточка под мышью описана внизу; недоступные по цене приглушены, но отвечают на мышь |
| `BuildHintController` (`ITickable`) | Scene 5 | клавиши режима стройки или разбора над панелью инструментов; если `F` не сработает, вместо него причина: `NO ROOM HERE` или `NOT ENOUGH RESOURCES` |
| `StructurePanelController` (`ITickable`) | Scene 5 | справа внизу: иконка, название и HP `Structure` под прицелом (луч 12 м). Под прицелом — что сделает `E`: ближе 2.5 м подписи вкладок окна, у ворот в их зоне `OPEN` или `CLOSE`, см. [Строительство](building.md#строения-имя-иконка-здоровье) |
| `StructureWindowController` | Scene 5 | окно строения: шапка, вкладки строения, открытие и закрытие; при улучшении переходит на новое строение, см. [Строительство](building.md#окно-строения) |
| `BotsTab`, `BaseTab`, `StorageTab`, `ModifyTab` | Scene 5 | вкладки окна строения (`IStructureTab`): боты → `ShopService` и `BotUpgrades`, база → `FortificationService`, склад → `StorageService`, улучшения → `StructureUpgrades` |
| `CraftTab` (`ITickable`) | Scene 5 | вкладка CRAFT станка: рецепты и очередь → `CraftingService` ([Станки](crafting.md)) |
| `WorldMarkersController` (`ILateTickable`) | обе | полоска над каждым `HealthBarAnchor`, см. ниже |
| `DroneHudController` (`ITickable`) | SampleScene | кольцо на невидимом курсоре, газ, телеметрия дрона |

`ResourceMarks` — заполняет элемент из шаблона `ResourceMarks`: цена (только то,
что просит, нехватка розовым, `FREE`) или кошелёк. Им пользуются меню
строительства, магазин и вкладки окна строения. Панель ресурсов в HUD — те же иконки
в том же порядке: она служит легендой к ценам.

`LevelRow` — строка `UpgradeRow` для того, что растёт по уровням (склад, вид ботов):
уровень, что изменится, цена следующего, `MAX LEVEL` на последнем. Шаблоны строк берутся
из скрытых `<ui:Instance>` (`UpgradeRowTemplate`, `NoticeTemplate`), а не из `UITemplate`.

`ItemCards` — помощник магазина: делает карточку из шаблона, заполняет иконку и
название; `ShowPrice` рисует цену через `ResourceMarks` и приглушает карточку, на
которую не хватает, `ShowStatus` — заменяет цену словом (BUILT, OPEN, FREE). Меню строительства делает
свои `BuildCard` само.

**Место панелей.** Меню строительства шириной 1320 занимает экран от 300 до 1620 px
(из 1920), поэтому панели HUD по бокам держим в пределах 280 px от края: иначе
они окажутся под меню.

## Метки над объектами

Полоска здоровья — экранный элемент, а не world-space канвас: каждый кадр
`WorldMarkersController` проецирует точку `HealthBarAnchor` через
`RuntimePanelUtils.CameraTransformWorldToPanel`, прячет полоску за спиной камеры и
дальше `GameConfig.HealthBarDistance` (30 м) и выставляет ширину заливки по
`currHP / maxHP`.

`HealthBarAnchor` стоит на префабе `HPbar/Centre`, вложенном в зомби, паука, обоих
ботов и турель; сам добавляется в сервис `HealthBars` в `OnEnable`.

## Стиль

Палитра (`:root` в `MainStyle.uss`):

```css
--accent:      rgb(0, 255, 213);        /* неоновая бирюза */
--accent-dim:  rgba(0, 255, 213, 0.3);  /* тонкая рамка */
--accent-line: rgba(0, 255, 213, 0.25); /* разделители */
--hot:         rgb(255, 46, 136);       /* розовый акцент */
--muted:       rgb(170, 225, 240);      /* подписи */
--surface:     rgba(4, 10, 16, 0.82);   /* тёмная подложка */
```

Классы — только утилитарные: `.fill .row .center .hidden`, `.bg-surface .bg-accent
.bg-hot`, `.bg-scrim` (затемнение игры за открытой панелью), `.frame .frame-lit-left .divider-bottom .outline-accent .outline-hot
.round`, `.text-accent .text-hot .text-muted`, `.text-sm/md/lg/xl .bold .heavy .tracking
.tracking-wide`, `.btn` (с `:hover :active :disabled`), `.btn-on` — выбранная
вкладка, `.btn-hot` — кнопка отмены. Размеры, позиции и отступы конкретного элемента — inline в UXML.
Классов под одну панель (`.shop-panel__title`) не заводим.

> В inline-стилях UXML не пишем `var(...)` — цвета берутся классами.

### Шрифт и читаемость

Шрифт — `Fonts/LiberationSans SDF.asset` (SDF-ассет TextCore из
`LiberationSans.ttf`, лицензия OFL рядом), задан в `:root`. Там же для **всего**
текста: жирное начертание, тёмная обводка каждой буквы
(`-unity-text-outline-width: 2px`) и мягкая тень — текст читается на ярком небе
и песке.

- Обводку и тень UI Toolkit рисует **только у SDF-шрифта**. Шрифт темы по
  умолчанию их молча игнорирует — поэтому свой ассет обязателен.
- Подписи (`STONE`, `SPEED`, `HEALTH`...) — класс `.heavy`: обводка в цвет самих
  букв утолщает штрих, жёсткая тень отделяет от фона. Цифры его не получают.
  Синтетический жирный (`m_BoldStyleWeight` ассета) почти не утолщает буквы —
  проверено, не помогает.
- Узкие (condensed) шрифты вроде BebasNeue не берём — их трудно читать.
- Размеры: `.text-sm` 24, `.text-md` 30, `.text-lg` 38, `.text-xl` 56, `.btn` 30 —
  под масштаб панели 1920×1080.

## Работа из кода

1. **Экранные координаты ≠ координаты панели.** У экрана Y растёт снизу, у панели
   — сверху, плюс панель масштабируется:
   ```csharp
   RuntimePanelUtils.ScreenToPanel(panel, new Vector2(p.x, Screen.height - p.y));
   ```
   Для точки мира — `RuntimePanelUtils.CameraTransformWorldToPanel`.
2. **`using UnityEngine.UIElements` конфликтует с `Cursor`.** Курсором владеет
   только `InputService`, где стоит алиас `using Cursor = UnityEngine.Cursor;`.
3. **В UI — `Time.unscaledDeltaTime`.** Иначе анимации меню застынут на паузе.
4. **Live Reload в редакторе.** Если поменять UXML/USS во время play mode,
   `UIDocument` пересоберёт дерево, а контроллеры останутся со ссылками на старые
   элементы — HUD перестанет обновляться до перезапуска play mode. В билде этого нет.

## Редактирование в UI Builder

UI Builder по умолчанию пишет стили **инлайном в UXML** — для правок, относящихся
к одному элементу, это и есть правильное место. Повторяющийся стиль — утилитарный
класс в `MainStyle.uss`: сделай таблицу активной (StyleSheets → сделать активной)
и навешивай класс, а не заполняй поля инспектора.

## EventSystem

В каждой сцене есть `EventSystem` с `InputSystemUIInputModule` — через него UI
Toolkit получает клики. **Не удалять**, хотя uGUI-канвасов больше нет.
