# Исходники моделей

FBX уже лежат в Unity. Повторный экспорт нужен при правке геометрии. Рабочая версия Blender для этой редакции — 5.3.1. Генераторы создают чистую сцену, поэтому запускать их отдельно от открытого файла художника. Из корня репозитория запустить команду нужной области.

| Исходник | Выход в `Assets/!AbyssalSurvivalAI/Models` | Скилл |
|---|---|---|
| `Cockpit/generate_cockpit.py` | BathyscapheCockpit.fbx, рядом с исходником обновляются .blend и рендер из кресла | [Кабина](../skills/unity-cockpit-modeling/SKILL.md) |
| `World/generate_modules.py` | Modules, шесть внешних моделей, Station и Instruments | [Оборудование](../skills/unity-bathyscaphe-modules/SKILL.md) |
| `World/generate_bridge.py` | Modules/Bridge, угловые секции консоли, крепления, приборы и стрелки | [Кабина](../skills/unity-cockpit-modeling/SKILL.md) |
| `World/generate_world_content.py` | World, четыре растения, три группы рифов, три донных сада, Shoal и описание твёрдых объёмов ReefVolumes.json | [Мир](../skills/unity-world-content/SKILL.md) |
| `World/generate_chest.py` | World/Chest.fbx, отдельные Base, LidMesh и Gold | [Сундук](../skills/unity-resource-interaction/SKILL.md) |
| `World/generate_rigged_fish.py` | Fish, десять скелетных видов и клипы | [Рыбы](../skills/unity-fish-content/SKILL.md) |

```bash
blender -b --factory-startup --python-exit-code 1 -P Blender/Cockpit/generate_cockpit.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_modules.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_bridge.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_world_content.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_chest.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_rigged_fish.py
```

## Выбор источника

Вносить повторяемые правки в генератор. Сохранить отдельно ручную версию .blend до регенерации. Скрипт кабины перезаписывает BathyscapheCockpit.blend и CockpitPreview.png. Игровая сборка содержит также вложенные префабы и приборы, которых нет в рендере одной кабины. В World общая библиотека geometry.py отвечает за построение замкнутых сечений, нормали, веса и цвет вершин. Её изменение требует проверить все зависимые FBX.

## Импорт

- Для новой статической геометрии World и Modules используется запечённая конвертация осей FBX_SCALE_ALL. Один метр в Blender соответствует одному в Unity при globalScale=1. В статических моделях Blender +Z переходит в Unity +Y, Blender +Y — в Unity −Z, Blender +X — в Unity −X. Это касается и смещения коллайдеров. Проверять по габаритам в префабе, особенно после обновления Blender.
- У рыб и корпуса другой экспорт с иерархией. Не переносить запекание статических осей на скелет. Сохранять локальные трансформации костей и инверсные матрицы привязки. Знак движения рыб задаётся носом по −Y в Blender, корпус развёрнут в Unity на 180°.
- Цвет статических мешей и рыб записан в атрибут Color. Для предпросмотра в Blender соединить Color Attribute с Base Color. В Unity использовать [материалы проекта](../DOCUMENTS/ASSETS.md). Перед заменой проверить имена мешей, клипы, кости и точки вращения. Существующие .meta остаются на месте.
- У скелетного префаба обновлять sharedMesh, bones в порядке из импортированного SkinnedMeshRenderer, rootBone, localBounds и аватар. У статических префабов сверять MeshFilter, sharedMaterials и поверхность триггера. Повторная генерация FBX не переставляет точки установки в префабах.
- После импорта выполнить [проверки](../DOCUMENTS/CHECKS.md). Визуальный контроль вести в Game и WebGL.

## Профиль рубки

Поперечное сечение отсека задано в generate_cockpit.py полуосями 2,185 и 1,605 м. Продольная координата в Unity от −2,60 до 2,10. Передняя часть имеет верхнюю прозрачную секцию. Стенки ниже неё и переборка под стеклом сплошные. Если меняется профиль, синхронно проверить размеры в AbyssalChecks.CheckInstruments. Допуск внутрь по нормированному радиусу учитывает грани 64-угольного сечения.

Панели Side0 и Side1 лежат вдоль бортов на X ±1,874 с поворотом по Y ±90°. Тыльная плита Fuseboard входит в крепление, тумблеры обращены к пилоту. Статические кабели и светильники с обеих сторон принадлежат Bridge, а рёбра — CabinStatic. После изменения порядка материалов CabinStatic сопоставить материалы Sub_* по именам в источнике. Использовать сохранённый префаб Bathyscaphe и проверить оба края из кресла в WebGL.

## Столкновения рифов

Вместе с FBX скрипт generate_world_content.py перезаписывает ReefVolumes.json. После импорта выбрать в Unity «Abyssal → Обновить коллайдеры скал». Команда обновляет только компоненты BoxCollider специально выделенных узлов RockVolumes. Для нового типа создать узел с единичным масштабом в нуле префаба. Проверить корпус на подходе к каждому типу и проход у стартового сундука. Малые сады, полипы и коньки не перекрывают путь. Изменения модели, описания и префабов хранить вместе.
