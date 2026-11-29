# Blender

Здесь хранятся исходные модели и сцены Blender для Abyssal Survival AI.

Модели и сцены создаются только после соответствующего профильного скилла. Файлы проекта Unity
остаются в `Abyssal Survival AI/`; экспортированные модели импортируются туда через Unity.

## Кабина

Папка `Cockpit/` содержит:

- `generate_cockpit.py` — воспроизводимая генерация модели без комментариев;
- `BathyscapheCockpit.blend` — редактируемый исходник;
- `CockpitPreview.png` — визуальная проверка из Blender.

Повторная генерация запускается из любого каталога:

```bash
blender --background --python "<repo>/Blender/Cockpit/generate_cockpit.py"
```

Скрипт сбрасывает сцену, создаёт корпус, кабину, кресло, сидящего персонажа, консоль, два рычага и
Stop, объединяет статические части для WebGL и экспортирует шесть renderer-объектов. Рычаги и Stop
остаются отдельными для следующего скилла управления. Передняя рама открыта до столешницы, а внутренняя
стенка заканчивается перед консолью и не закрывает обзор.

## Растения и рыбы

Папка `World/` содержит `generate_world_content.py`, который создаёт четыре вертикальных растения и пять
упрощённых рыб: три рифовых вида, акулу и ската. `generate_chest.py` создаёт сундук с отдельной крышкой
и золотом. FBX экспортируются в Unity и затем связываются в префабы профильными скиллами.

```bash
blender --background --python "<repo>/Blender/World/generate_world_content.py"
blender --background --python "<repo>/Blender/World/generate_chest.py"
blender --background --python "<repo>/Blender/World/generate_modules.py"
blender --background --python "<repo>/Blender/World/generate_rigged_fish.py"
```

`generate_modules.py` создаёт SpeedModule, TurnModule, VerticalModule, NutritionModule, ScannerModule и
SonarModule. Для Speed/Vertical/Nutrition/Scanner/Sonar используется `ModelImporter.globalScale=100`,
а для TurnModule — `globalScale=1` из-за структуры отдельных pod-объектов. Мировой размер проверяется в Unity.

После повторного экспорта растений в Unity сохраняется `ModelImporter.globalScale=200`, для сундука —
`ModelImporter.globalScale=100`; мировой размер префабов проверяется в Unity. `generate_rigged_fish.py` создаёт десять финальных рыб с armature,
весами вершин и зацикленными Idle/Walk, включая акулу и ската.
