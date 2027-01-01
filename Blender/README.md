# Исходники моделей

FBX уже лежат в Unity. Повторный экспорт нужен при правке геометрии. Рабочая версия Blender для этой редакции — 5.3.1. Генераторы создают чистую сцену, поэтому запускать их отдельно от открытого файла художника. Из корня репозитория запустить команду нужной области.

| Исходник | Выход в `Assets/!AbyssalSurvivalAI/Models` | Скилл |
|---|---|---|
| `Cockpit/generate_cockpit.py` | BathyscapheCockpit.fbx, рядом с исходником обновляются .blend и рендер из кресла | [Кабина](../skills/unity-cockpit-modeling/SKILL.md) |
| `World/generate_modules.py` | Modules, шесть внешних моделей, Station и Instruments | [Оборудование](../skills/unity-bathyscaphe-modules/SKILL.md) |
| `World/generate_helm.py` | Modules/HelmBase и HelmModule, основание и внутренний модуль WASD | [Оборудование](../skills/unity-bathyscaphe-modules/SKILL.md) |
| `World/generate_suit.py` | Modules/SuitStand.fbx, крепление SuitRack и отдельный скафандр Suit | [Кабина](../skills/unity-cockpit-modeling/SKILL.md) |
| `World/generate_bridge.py` | Modules/Bridge, угловые секции консоли, крепления, приборы и стрелки | [Кабина](../skills/unity-cockpit-modeling/SKILL.md) |
| `World/generate_world_content.py` | World, четыре растения, три группы рифов, три донных сада, Shoal и описание твёрдых объёмов ReefVolumes.json | [Мир](../skills/unity-world-content/SKILL.md) |
| `World/generate_sites.py` | World, 11 мест с сетками Structure, добыча и ядовитые растения. Modules, три обвеса по схемам | [Разведка](../skills/unity-survey-sites/SKILL.md) |
| `World/generate_chest.py` | World/Chest.fbx, отдельные Base, LidMesh и Gold | [Сундук](../skills/unity-resource-interaction/SKILL.md) |
| `World/generate_rigged_fish.py` | Fish, десять скелетных видов и клипы | [Рыбы](../skills/unity-fish-content/SKILL.md) |

```bash
blender -b --factory-startup --python-exit-code 1 -P Blender/Cockpit/generate_cockpit.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_modules.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_bridge.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_suit.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_world_content.py
blender -b --factory-startup --python-exit-code 1 -P Blender/World/generate_sites.py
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

В редакции с панорамным остеклением перегородка AftWall расположена на Z −1,745, а носовая капсула Viewport начинается на Z −0,695 и закрывает нос до Z 4,919. Из кресла видны отдельные педали, направляющие и открытое пространство между ними. Внешние кольца, лыжи, модули и шлем пилота скрыты от камеры рубки слоем 2. Снаружи видны кресло и оборудование за стеклом. Внешний каркас и внутреннюю оболочку из generate_cockpit.py проверять вместе с Viewport из generate_bridge.py. Для уменьшенного контрольного профиля приборов в AbyssalChecks.CheckInstruments применены полуоси 2,185 и 1,605 м, сама оболочка в эту выборку не входит.

В префабе Bathyscaphe у левого борта в InstrumentBank/Galley находятся холодильник, печь, смотровое стекло, блюдо и исходные Cook и Eat. Привязка всех частей к одной системе координат позволяет перемещать кухню вместе с кнопками. Ниже расположен Purse с крышкой, загрузкой GoldLoad и счётчиком. Это представление кошелька, оно не участвует в подборе ресурсов. Впереди у Pantry компактная пиктограмма бургера. У правого борта док AirDock с отдельным манометром и щиток Side1. Рычаг Throttle двигается отдельно от направляющей. Данные и числа привязаны к 3D-текстам в префабе. При изменении порядка материалов сопоставить материалы Sub_* по именам в источнике. Проверить обе стороны и вид из воды в WebGL.

## Столкновения рифов

Вместе с FBX скрипт generate_world_content.py перезаписывает ReefVolumes.json. После импорта выбрать в Unity «Abyssal → Обновить коллайдеры скал». Команда обновляет только компоненты BoxCollider специально выделенных узлов RockVolumes. Для нового типа создать узел с единичным масштабом в нуле префаба. Проверить корпус на подходе к каждому типу и проход у стартового сундука. Малые сады, полипы и коньки не перекрывают путь. Изменения модели, описания и префабов хранить вместе.

## Экспедиционные объекты

После импорта generate_sites.py запустить в Unity «Abyssal → Обновить точки интереса» или AbyssalSites.Refresh. Команда пересобирает содержимое Finds в каждом Prefabs/World/Sites, обновляет сетку, MeshCollider и ссылки WorldContentDefinition. Ручные добавления под Finds при этом теряются. Править раскладку в Editor/AbyssalSites.cs. Визуальный слой g содержит детали и цвет, wall хранит только конструкцию. Оставлять свободную полосу поперёк судна на Y Blender = 0 и путь вдоль Z Unity в руинах. Проверить капсулой диаметра 0,7 и высоты 1,7 м. В корпусе сборки менять только исходники и привязки префаба.

В generate_bridge.py находятся корпус картографа ChartCase и прибор Medic. Depth — плоскость с единичной исходной шириной, центр в нуле, лицевая сторона смотрит в локальную −Z. Масштабировать вместе с охватом рамки. Луч сверяется с плоскостью с учётом этого масштаба.

## Выход с правого борта

При повторном экспорте скафандра сохранить имена Suit и SuitRack и общий ноль. После импорта выполнить Abyssal → Обновить скафандр и метки акул. Команда AbyssalDiveKit.Refresh обновляет связанные префабы Bathyscaphe и UIWindowGame и сверяет привязки Game. Положение и поворот задаются в Mount. Оба меша используют Steel с цветами вершин. Визор набран из выпуклых сечений с бликом в цвете вершин. Надпись «ВЫХОД» установлена в Unity. Проверять отдельно пустую стойку, стык с баллоном, высоту края крепления и световой проём карты.
