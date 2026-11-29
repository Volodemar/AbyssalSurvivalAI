---
name: unity-fish-content
description: Использовать для десяти финальных видов рыб Abyssal Survival AI со скелетом, анимациями Idle/Walk, определениями видов и поведением в мире.
metadata:
  status: fixed
---

# Финальные рыбы и скелетные анимации

## Статус

`fixed`. Десять ригованных видов, определения, Idle/Walk и Sonar проверены в Blender и Unity,
WebGL-сборка успешна. Полный браузерный цикл проверяется следующим скиллом выпуска.

## Виды

ReefFishBlue, ReefFishGold, ReefFishAngel, Clownfish, BlueTang, Butterflyfish, Lionfish, Grouper, Shark, Ray.
Обязательны разные размеры и окраски, красивая мелкая рыба, акула и скат.

## Blender и скелет

- Исходник `Blender/World/generate_rigged_fish.py` не содержит комментариев и воспроизводимо создаёт FBX.
- Каждый вид имеет armature и кости Root, Tail, FinL, FinR.
- Меши имеют веса вершин и Armature modifier. Движение объекта без скелета не считается ригом.
- Idle анимирует хвост и плавники спокойно, Walk — с большей амплитудой.
- Оба действия экспортируются как AnimationClip с именами Idle и Walk.
- Shark остаётся единственным обязательным хищником текущего Sonar.

## Unity

- ModelImporter использует Generic rig и импорт анимации. Для каждого вида проверяются avatar и клипы.
- AnimatorController содержит состояния Idle и Walk и параметр Walking.
- FishController переключает Idle/Walk, а при испуге ускоряет Walk. Ручное вращение Tail из заглушки удаляется.
- `FishDefinition` содержит название, prefab, масштаб, скорость, радиус, диапазон высоты, признак хищника
  и ценность биомассы.
- `WorldContentDefinition.FishDefinitions` содержит все десять видов в зафиксированном порядке.
- Генератор использует определения для масштаба, движения, высоты и награды, сохраняя стабильные ID.

## Проверки в Blender и Unity

1. Все десять FBX и определений существуют, Shark и Ray присутствуют.
2. Каждый импорт содержит armature, кости Root/Tail/FinL/FinR и клипы Idle/Walk.
3. Generic avatar создаётся без ошибок, AnimatorController назначен.
4. В Play кость Tail реально меняет rotation, состояния Idle/Walk переключаются.
5. Sonar по-прежнему отпугивает Shark, сбор не ломается, ошибок Console нет.
6. Выполняется контрольная WebGL-сборка после компиляции.

## Завершение

Записать результаты импорта и проверки, перевести скилл в `fixed` и синхронизировать с NewProjectWithAI.

## Результаты проверки

Проверено 2026-11-29 в Blender 5.2.3 LTS и Unity 6000.3.14f1:

- Созданы все десять FBX с armature и весами вершин. Blender экспортирует Idle и Walk через
  bake_anim_use_all_actions.
- У каждого вида подтверждены Root, Tail, FinL, FinR, Generic avatar и два AnimationClip.
- Все клипы имеют loopTime=true и назначены в AnimatorController с переходами по Walking.
- В Play подтверждены состояния Idle и Walk, Tail реально меняет rotation между кадрами.
- FishDefinition содержит prefab, масштаб, скорость, радиус, диапазон высоты, хищность и биомассу.
- Генератор создаёт 155 рыб по десяти определениям; стартовые акула и скат присутствуют.
- Sonar переводит Shark в испуг и устанавливает animator.speed=2,5, Walking=true.
- Ошибок Unity Console нет.

Ограничение: проверка полного игрового цикла в браузере выполняется следующим этапом выпуска.

Контрольная WebGL-сборка: 14,67 МБ, 224 с, ошибок 0, предупреждений 8. Ошибок Unity Console после сборки нет.
