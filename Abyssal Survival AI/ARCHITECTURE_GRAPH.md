# ARCHITECTURE_GRAPH

> Сгенерировано: 2026-12-26T18:25:29
> Скрипт: script_graph.py v1.0.0
> Проект — Abyssal Survival AI

Автоматический снимок исходников и ссылок Unity. Сверяйте его с текущими файлами. [Карта владельцев](../DOCUMENTS/ARCHITECTURE.md) и [проверки](../DOCUMENTS/CHECKS.md) доступны без генератора снимка.

## Сводка

- Классов: **44**
  - MonoBehaviour: 26
  - Plain: 12
  - ScriptableObject: 5
  - Editor: 1
- Интерфейсов: **0**
- Структур: **1**
- Сцен (.unity): **4**
- Префабов с пользовательскими скриптами: **29** из 38
- Полей `[Inject]`: **0**
- Синглтонов (`static Instance`): **1**
- Шейдеров: **28** (22 .shader, 2 .hlsl, 0 .compute, 4 .shadergraph)

## Структура проекта

Подсчёт файлов по top-level папкам `Assets/`. Колонки: cs, shader+hlsl, prefab, unity, asset, mat, всего.

- `Assets/!AbyssalSurvivalAI/` — cs:39 sh:9 prefab:38 unity:3 asset:19 mat:34 всего:142
  - `Assets/!AbyssalSurvivalAI/Materials/` — cs:0 sh:0 prefab:0 unity:0 asset:0 mat:33 всего:33
  - `Assets/!AbyssalSurvivalAI/Prefabs/` — cs:0 sh:0 prefab:38 unity:0 asset:0 mat:0 всего:38
  - `Assets/!AbyssalSurvivalAI/Scripts/` — cs:35 sh:0 prefab:0 unity:0 asset:0 mat:0 всего:35
  - `Assets/!AbyssalSurvivalAI/Settings/` — cs:0 sh:0 prefab:0 unity:0 asset:19 mat:1 всего:20
  - `Assets/!AbyssalSurvivalAI/Shaders/` — cs:0 sh:9 prefab:0 unity:0 asset:0 mat:0 всего:9
- `Assets/Readme.asset/` — cs:0 sh:0 prefab:0 unity:0 asset:1 mat:0 всего:1
- `Assets/Scenes/` — cs:0 sh:0 prefab:0 unity:1 asset:0 mat:0 всего:1
- `Assets/Settings/` — cs:0 sh:0 prefab:0 unity:0 asset:7 mat:0 всего:7
- `Assets/TextMesh Pro/` — cs:0 sh:19 prefab:0 unity:0 asset:5 mat:2 всего:26
- `Assets/TutorialInfo/` — cs:2 sh:0 prefab:0 unity:0 asset:0 mat:0 всего:2

## Шейдеры

### `Assets/!AbyssalSurvivalAI/Shaders/` (9)
- `Assets/!AbyssalSurvivalAI/Shaders/Ocean.hlsl`
- `Assets/!AbyssalSurvivalAI/Shaders/OvenWindow.shader`
- `Assets/!AbyssalSurvivalAI/Shaders/Preview.shader`
- `Assets/!AbyssalSurvivalAI/Shaders/Reef.shader`
- `Assets/!AbyssalSurvivalAI/Shaders/SafeField.shader`
- `Assets/!AbyssalSurvivalAI/Shaders/Seafloor.shader`
- `Assets/!AbyssalSurvivalAI/Shaders/Steel.shader`
- `Assets/!AbyssalSurvivalAI/Shaders/Viewport.shader`
- `Assets/!AbyssalSurvivalAI/Shaders/WaterColumn.shader`

### `Assets/TextMesh Pro/Shaders/` (19)
- `Assets/TextMesh Pro/Shaders/SDFFunctions.hlsl`
- `Assets/TextMesh Pro/Shaders/TMP_Bitmap-Custom-Atlas.shader`
- `Assets/TextMesh Pro/Shaders/TMP_Bitmap-Mobile.shader`
- `Assets/TextMesh Pro/Shaders/TMP_Bitmap.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF Overlay.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF SSD.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile Masking.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile Overlay.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile SSD.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile-2-Pass.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Surface-Mobile.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-Surface.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF.shader`
- `Assets/TextMesh Pro/Shaders/TMP_Sprite.shader`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-HDRP LIT.shadergraph`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-HDRP UNLIT.shadergraph`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-URP Lit.shadergraph`
- `Assets/TextMesh Pro/Shaders/TMP_SDF-URP Unlit.shadergraph`

## Центральные классы (топ-25)

Метрика: сумма входящих ссылок (`[Inject]` + `.Instance` + статический доступ + сцены + префабы).

- **ResourceCollectible** — 20 (префабов×20)
- **FishController** — 15 (префабов×15)
- **GameManager** — 10 (`.Instance`×9, сцен×1)
- **GameData** — 6 (static×6)
- **SaveService** — 4 (static×4)
- **DivePointer** — 4 (static×4)
- **SceneLoader** — 3 (static×2, сцен×1)
- **ReefSchool** — 3 (префабов×3)
- **UIManager** — 2 (сцен×2)
- **UIWindowPause** — 2 (сцен×1, префабов×1)
- **UIWindowModule** — 2 (сцен×1, префабов×1)
- **UIWindowMainMenu** — 2 (сцен×1, префабов×1)
- **UIWindowLoading** — 2 (сцен×1, префабов×1)
- **UIWindow** — 2 (сцен×1, префабов×1)
- **ModuleController** — 2 (сцен×1, префабов×1)
- **CockpitController** — 2 (сцен×1, префабов×1)
- **BathyscapheController** — 2 (сцен×1, префабов×1)
- **SceneNames** — 1 (static×1)
- **WorldController** — 1 (сцен×1)
- **WorldContentGenerator** — 1 (сцен×1)
- **SwimmerController** — 1 (сцен×1)
- **SurvivalController** — 1 (сцен×1)
- **PlayerController** — 1 (сцен×1)
- **LevelController** — 1 (сцен×1)
- **InteractionController** — 1 (сцен×1)

## Иерархия наследования

Только классы. Интерфейсы и базы помечены отдельно.

- *MonoBehaviour* (внешний)
  - BathyscapheController
  - ChestController
  - CockpitControl
  - CockpitController
  - DiveFeedback
  - FishController
  - GameManager
  - InteractionController
  - LevelController
  - ModuleController
  - ModuleSlot
  - PlayerController
  - ReefSchool
  - ResourceCollectible
  - SceneLoader
  - SurvivalController
  - SwimmerController
  - SwimmerHUD
  - UIManager
  - UIWindow
    - UIWindowLoading
    - UIWindowMainMenu
    - UIWindowModule
    - UIWindowPause
  - WorldContentGenerator
  - WorldController

- *ScriptableObject* (внешний)
  - FishDefinition
  - ModuleDefinition
  - Readme
  - WorldContentDefinition
  - WorldDefinition

- *Editor* (внешний)
  - ReadmeEditor

**Классы без базы и без наследников (12):** AbyssalBuild, AbyssalChecks, AbyssalReefs, AbyssalTextures, DivePointer, GameData, Layout, Rock, SaveGameData, SaveService, SceneNames, Section

## Менеджеры, контроллеры, системы, сервисы

Авто-выборка по суффиксам имени (`*Manager`, `*Controller`, `*System`, `*Service`). Часто отражают «ролевую» архитектуру проекта независимо от количества входящих ссылок.

### *Manager (2)
- **GameManager** (`Assets/!AbyssalSurvivalAI/Scripts/Application/GameManager.cs`) — instance×9, сцен×1
- **UIManager** (`Assets/!AbyssalSurvivalAI/Scripts/UI/UIManager.cs`) — сцен×2

### *Controller (11)
- **BathyscapheController** (`Assets/!AbyssalSurvivalAI/Scripts/Vehicle/BathyscapheController.cs`) — сцен×1, префабов×1
- **ChestController** (`Assets/!AbyssalSurvivalAI/Scripts/Interaction/ChestController.cs`) — префабов×1
- **CockpitController** (`Assets/!AbyssalSurvivalAI/Scripts/Vehicle/CockpitController.cs`) — сцен×1, префабов×1
- **FishController** (`Assets/!AbyssalSurvivalAI/Scripts/World/FishController.cs`) — префабов×15
- **InteractionController** (`Assets/!AbyssalSurvivalAI/Scripts/Interaction/InteractionController.cs`) — сцен×1
- **LevelController** (`Assets/!AbyssalSurvivalAI/Scripts/Level/LevelController.cs`) — сцен×1
- **ModuleController** (`Assets/!AbyssalSurvivalAI/Scripts/Vehicle/ModuleController.cs`) — сцен×1, префабов×1
- **PlayerController** (`Assets/!AbyssalSurvivalAI/Scripts/Player/PlayerController.cs`) — сцен×1
- **SurvivalController** (`Assets/!AbyssalSurvivalAI/Scripts/Player/SurvivalController.cs`) — сцен×1
- **SwimmerController** (`Assets/!AbyssalSurvivalAI/Scripts/Player/SwimmerController.cs`) — сцен×1
- **WorldController** (`Assets/!AbyssalSurvivalAI/Scripts/World/WorldController.cs`) — сцен×1

### *Service (1)
- **SaveService** (`Assets/!AbyssalSurvivalAI/Scripts/Data/SaveService.cs`) — static×4

## Статические хабы

Классы к которым обращаются как `Class.Member` (не `.Instance`, не `[Inject]`). Типично — `EventManager`, статические утилиты, контейнеры данных, message-bus.

- **GameData** ← 6: BathyscapheController, ModuleController, PlayerController, SurvivalController, WorldContentGenerator, WorldController
- **SaveService** ← 4: BathyscapheController, GameManager, PlayerController, WorldController
- **DivePointer** ← 4: CockpitController, PlayerController, SwimmerController, SwimmerHUD
- **SceneLoader** ← 2: GameManager, LevelController

## Синглтоны и доступ через `.Instance`

### Объявленные `static Instance`:
- **GameManager** ← 9 потребителей: AbyssalChecks, BathyscapheController, LevelController, ModuleController, PlayerController, SurvivalController, UIWindowMainMenu, WorldContentGenerator и ещё 1

### Доступ через `.Instance` без явного объявления:
(унаследованная Instance, MonoBehaviour-singleton-template, или статический контейнер)

- **BindingFlags** *(внешний)* ← 1: AbyssalChecks

## Скрипты в сценах (.unity)

- `Assets/!AbyssalSurvivalAI/Scenes/Game.unity` (15): BathyscapheController, CockpitController, DiveFeedback, InteractionController, LevelController, ModuleController, PlayerController, SurvivalController, SwimmerController, UIManager, UIWindow, UIWindowModule и ещё 3
- `Assets/!AbyssalSurvivalAI/Scenes/MainMenu.unity` (2): UIManager, UIWindowMainMenu
- `Assets/!AbyssalSurvivalAI/Scenes/Preload.unity` (3): GameManager, SceneLoader, UIWindowLoading

## Скрипты в префабах (.prefab)

Только префабы с привязанными пользовательскими скриптами.
Сгруппировано по НАБОРУ скриптов: сначала повторяющиеся наборы, потом одиночные.
Путь без расширения; общий префикс `Assets/` опущен.

- **FishController, ResourceCollectible** (15): `!AbyssalSurvivalAI/Prefabs/Fish/` → BlueTang, Butterflyfish, Clownfish, Grouper, Lionfish, Ray, ReefFishAngel, ReefFishBlue, ReefFishGold, Shark · `!AbyssalSurvivalAI/Prefabs/World/Fish/` → Ray, ReefFishAngel и ещё 3
- **ResourceCollectible** (4): `!AbyssalSurvivalAI/Prefabs/World/Plants/` → CoralViolet, KelpEmerald, KelpTeal, SeaGrassGold
- **ReefSchool** (3): `!AbyssalSurvivalAI/Prefabs/World/` → Anemones, Nursery, Seagrass

Одиночные наборы, по папкам:

**`!AbyssalSurvivalAI/Prefabs/UI/`**
- UIWindowGame: SwimmerHUD, UIWindow
- UIWindowLoading: UIWindowLoading
- UIWindowMainMenu: UIWindowMainMenu
- UIWindowModule: UIWindowModule
- UIWindowPause: UIWindowPause
**`!AbyssalSurvivalAI/Prefabs/Vehicles/`**
- Bathyscaphe: BathyscapheController, CockpitControl, CockpitController, ModuleController, ModuleSlot
**`!AbyssalSurvivalAI/Prefabs/World/`**
- Chest: ChestController, ResourceCollectible

## Возможный мёртвый код

Классы имя которых не встречается ни в одном другом файле проекта.
Не учитывает: рефлексию, AssetBundle/Addressables-загрузку по строке, [MenuItem]-точки входа.
Editor/Tests папки исключены.

- **обычные классы** (1): Section

## Большие файлы (> 500 строк)

- `Assets/!AbyssalSurvivalAI/Scripts/World/WorldContentGenerator.cs` — 552 строк (главный класс: WorldContentGenerator)
- `Assets/!AbyssalSurvivalAI/Editor/AbyssalChecks.cs` — 541 строк (главный класс: AbyssalChecks)
