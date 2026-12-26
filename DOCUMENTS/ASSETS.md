# Откуда взяты графика и звук

Пути в первой колонке даны от `Abyssal Survival AI/Assets/!AbyssalSurvivalAI`. Все новые активы этой редакции созданы для проекта. Внешние наборы текстур, шрифтов и аудиозаписей не загружались.

| Актив | Происхождение и воспроизведение | Где используется |
|---|---|---|
| `Art/Expedition.png` | Оригинальная иллюстрация OpenAI ImageGen, 1672×941, 26.12.2026. Сохранён исходный PNG. Композиция и рецепт в [ART](ART.md) | RawImage Expedition в UIWindowMainMenu. Clamp, без mipmaps, сохранение пропорций |
| `Textures/Ripples.png` | Авторский периодический тайл 512×512, seed 481, волны и зерно. Генератор Editor/AbyssalTextures.cs | SeabedTerrainLayer → Seafloor.mat. sRGB, Repeat, Trilinear, mipmaps, 12,5 м на повтор |
| `Textures/Mote.png`, `Gauge.png` | Радиальная альфа 32×32 и сплошной спрайт 8×8. Тот же генератор | Plankton.mat для взвеси и частиц золота, заполнение шкал O2 и сытости |
| `Models/World`, `Models/Modules`, `Models/Fish` | Авторская геометрия и цвета вершин из [генераторов Blender](../Blender/README.md) | Материалы Reef, Kelp, Fish, Equipment, Treasure и Keys используют Abyss/Reef. sRGB-цвет FBX преобразуется в шейдере |
| `Models/BathyscapheCockpit.fbx` | Собственный Blender-исходник на основе исходной [схемы](REFERENCES/CockpitScheme.png) | Вложенный корпус в Bathyscaphe, материалы Sub_* на URP/Lit по именам частей |
| `Models/Modules/SuitStand.fbx` | Авторские сечения костюма, шлем, стёкла, перчатки и страховочная арматура из [generate_suit.py](../Blender/World/generate_suit.py) | InstrumentBank → SuitStand. Снятие костюма сохраняет стойку на борту. Цвета вершин, материал Steel |
| `Prefabs/UI/SharkBearing.prefab` | Производная навигационной метки UIWindowGame с отдельным цветом и полосой опасности | Связанные экземпляры Shark0–Shark9. Обновляются через AbyssalDiveKit.Refresh |
| `Models/Modules/Bridge.fbx` | Авторская геометрия из generate_bridge.py. Бортовые щитки, опоры и кабели следуют [профилю рубки](../Blender/README.md). Цвет металла, риски, тумблеры и лампы в вершинах. Процедурный рисунок на стали | InstrumentBank, материал Steel, шейдер Abyss/Steel. Стрелки отдельно от шкал |
| `Models/World/Shoal.fbx` и Nursery, Seagrass, Anemones | Авторская геометрия generate_world_content.py. Мелкая рыба и морской конёк используют отдельные сетки в одном FBX | WorldContentDefinition → Gardens → ReefSchool. Scales с инстансингом, Reef для сада |
| `Materials/Preview.mat` | Процедурный шейдер Abyss/Preview с локальной координатной сеткой, кромкой по углу взгляда и сканирующей полосой | Реальный MeshRenderer каждого модуля до установки. При смене цели восстанавливается Equipment |
| `Materials/OvenWindow.mat` | Прозрачное стекло с мягким бликом и затемнением к краям без сетки | Окно микроволновки, за ним отдельный Burger |
| `Materials/Viewport.mat` | Авторский шейдер прозрачного остекления с градиентом по краю и бликом | Сетка Viewport в Bridge.fbx. Панорамная оболочка от переборки до носа. Настроить позицию глаз при изменении места кресла |
| `Materials/SafeField.mat` | Прозрачный процедурный шейдер SafeField | Сфера в префабе батискафа, радиус задаёт PlayerController |
| `Audio/*.wav` | Авторский синтез PCM mono 24 кГц, 16 бит, seed 137. Запуск из корня `python3 -B Tools/generate_sounds.py` | Water — фон, Switch — приборы, Bubbles — награда, Warning — опасность. Привязка в Game через DiveFeedback |
| LiberationSans SDF | Существующие ресурсы TextMesh Pro проекта, включая кириллический fallback | uGUI и 3D-надписи на клавишах |

## Обновление

Команда редактора «Abyssal → Обновить песок и маски» воспроизводит три процедурных PNG по тем же путям. Она перезаписывает их, поэтому ручной альтернативный вариант сначала сохранить под отдельным именем. Устаревший Textures/Sand.png не управляет текущим дном. Материал слоя и шаблон Terrain проверяются вместе. Координаты узора кратны сдвигу 500 м.

При смене источника обновить эту таблицу и выполнить [проверку текстур](../skills/unity-textures/SKILL.md). Для чужого актива добавить конкретную карточку, автора, условия повторного распространения и файл лицензии, если он требуется.

## Приборы кухни и корабельный запас

Модели Refrigerator, Oven, OvenWindow, Burger, Purse и GoldLoad создаются в Blender/World/generate_bridge.py. Для эмали используются мятный #91CBBB и тёплый #E9C9A0 в цвете вершин. Гладкое стекло печи имеет отдельный материал. В GoldLoad каждому кружку монеты присвоен одинаковый номер на всех вершинах этой монеты. Альфа хранит номер от 1 до 90 в байте. Steel принимает _Coins через MaterialPropertyBlock. У остальных деталей Steel оставить альфа-канал равным 255. Проверять после реимпорта в AbyssalChecks.Run.

Пилот, шлем и кормовая переборка формируются в Blender/Cockpit/generate_cockpit.py. Рендер CockpitPreview.png проверяет базовую посадку. Полная рубка собирается в префабе с отдельной геометрией Bridge. Сверять её следует на игровых кадрах.

## Находки экспедиции

- Авторские статические FBX брига, парохода, трёх дисков, трёх руин, танка, вертолёта, военного батискафа, шипов, контейнера, древесины, металла и кристалла создаёт [генератор Blender](../Blender/World/generate_sites.py). Этот же файл отвечает за новые модели Field, Air и Boost в Modules. Цвета вершин в sRGB, материалы Wreck и Luminous используют Abyss/Reef с налётом и светящимися участками. Следовать [инструкции экспорта](../Blender/README.md).
- Изображение карты создаёт DepthChart в памяти как RGBA32 320 × 320 с шагом 3,125 м. Материал Depth использует URP/Unlit и индивидуальную _BaseMap. Внешних карт и загрузок нет. Свет в трюме рассчитывает Ocean.hlsl по направлению камеры, без дополнительных источников URP.
