using System;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.Linq;
using System.Reflection;
using Object = UnityEngine.Object;

[InitializeOnLoad]
public static class AbyssalChecks
{
    const string Key = "Abyss/Test";
    static int stage;
    static int frame;
    static float started;
    static PlayerController player;
    static WorldController world;
    static WorldContentGenerator content;
    static ModuleController modules;
    static BathyscapheController hull;
    static CockpitController cockpit;
    static ChestController chest;
    static Transform lid;
    static Vector3 pivot;
    static Vector3 fishStart;
    static FishController shark;

    static int failures;

    static float frontHeight;

    static AbyssalChecks()
    {
        if (Application.isBatchMode && SessionState.GetBool(Key, false))
            EditorApplication.update += Tick;
    }

    public static void Run()
    {
        if (!Application.isBatchMode || !Application.dataPath.EndsWith("/Abyssal Survival AI/Assets") ||
            EditorApplication.isPlaying)
            throw new Exception(Application.dataPath);
        var definition = AssetDatabase.LoadAssetAtPath<WorldDefinition>("Assets/!AbyssalSurvivalAI/Settings/WorldDefinition.asset");
        UnityEngine.Random.InitState(401);
        float worst = 0f;
        for (int i = 0; i < 64; i++)
        {
            var origin = definition.SeedOffset(definition.ChooseSeed());
            float highest = definition.Height(origin);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    highest = Mathf.Max(highest, definition.Height(origin + new Vector2(x * 2.5f, z * 5)));
            float drop = highest + 6.63f - definition.Height(origin + new Vector2(4.5f, 5));
            worst = Mathf.Max(worst, Mathf.Sqrt(drop * drop + 26.21f));
        }
        if (worst > 14f)
            throw new InvalidOperationException("Error: Ошибка размещения первого сундука " + worst);
        Debug.Log("[Проверка] Выборка из 64 стартов, максимальная расчётная дальность " + worst);
        EditorSceneManager.OpenScene("Assets/!AbyssalSurvivalAI/Scenes/Game.unity");
        if (One<GameManager>())
            throw new InvalidOperationException("Error: Ошибка изоляции теста, в Game найден GameManager");
        SessionState.SetBool(Key, true);
        EditorApplication.EnterPlaymode();
    }

    static void Check(bool yes, string note)
    {
        if (!yes)
            failures++;
        Debug.Log("[Проверка] " + (yes ? "OK " : "FAIL ") + note);
    }

    static T One<T>()
        where T : Component => Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
    static T[] Many<T>()
        where T : Component => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
    static object Call(object owner, string name, params object[] parameters) =>
        owner.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(owner, parameters);
    static void Finish(int code)
    {
        SessionState.EraseBool(Key);
        EditorApplication.update -= Tick;
        EditorApplication.ExitPlaymode();
        EditorApplication.Exit(code);
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || Time.frameCount < 4 || frame == Time.frameCount)
            return;
        if (Time.realtimeSinceStartup > 180f)
        {
            Debug.LogError("Error: Ошибка ожидания шага " + stage);
            Finish(3);
            return;
        }
        frame = Time.frameCount;
        try
        {
            if (stage == 0)
            {
                CheckEntry();
                stage++;
            }
            else if (stage == 1 && Time.time - started > .08f)
            {
                CollectChest();
                stage++;
            }
            else if (stage == 2 && Time.time - started > .24f)
            {
                CheckHinge();
                stage++;
            }
            else if (stage == 3 && Time.time - started > 1)
            {
                InstallModules();
                stage++;
            }
            else if (stage == 4)
            {
                UseConsole();
                stage++;
            }
            else if (stage == 5 && Time.time - started > .95f)
            {
                SharkAttack();
                stage++;
            }
            else if (stage == 6 && Time.time - started > .2f)
            {
                CheckEmergencyAndTerrain();
                stage++;
            }
            else if (stage == 7)
            {
                Debug.Log("[Проверка] Всего ошибок " + failures);
                Finish(failures == 0 ? 0 : 1);
            }
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            Finish(2);
        }
    }

    static void CheckEntry()
    {
        player = One<PlayerController>();
        hull = One<BathyscapheController>();
        cockpit = One<CockpitController>();
        world = One<WorldController>();
        content = One<WorldContentGenerator>();
        modules = One<ModuleController>();
        Check(player.IsInitialized && content.IsInitialized && modules.IsInitialized && hull.IsInitialized &&
                  world.IsInitialized,
              "геймплей готов");
        Check(GameManager.Instance == null, "изолированный запуск без записи PlayerPrefs");
        var growth = AssetDatabase.LoadAssetAtPath<Material>("Assets/!AbyssalSurvivalAI/Materials/Reef.mat");
        var kelp = AssetDatabase.LoadAssetAtPath<Material>("Assets/!AbyssalSurvivalAI/Materials/Kelp.mat");
        Check(growth.GetFloat("_Growth") == 1 && kelp.GetFloat("_Growth") == 1, "защита от рифов и растений");
        var plants = content.Resources().Where(r => r.ResourceType == ResourceType.Plant).ToArray();
        Physics.SyncTransforms();
        int overlap = 0;
        int solid = 0;
        foreach (var herb in plants)
        {
            var box = herb.GetComponent<BoxCollider>();
            if (!box || !box.enabled)
                continue;
            var bounds = box.bounds;
            if (Physics.OverlapBox(bounds.center, bounds.extents, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore).Any(c => c.name == "RockVolumes"))
                overlap++;
            if (Physics.OverlapBox(bounds.center, Vector3.Scale(box.size, herb.transform.lossyScale) * .5f,
                herb.transform.rotation, ~0, QueryTriggerInteraction.Ignore).Any(c => c.name == "RockVolumes"))
                solid++;
        }
        Check(solid == 0, $"объёмы растений в скалах {solid} из {plants.Length}, грубое пересечение {overlap}");
        var limited = (Vector2)Call(cockpit, "LimitAim", new Vector2(1f, -.8f));
        Check((limited - new Vector2(.35f,-.35f)).sqrMagnitude < .00001f, "граница указателя 35%");
        var old = new GameData();
        Check(old.TryLoad("{\"version\":1,\"leftMotorLevel\":1,\"rightMotorLevel\":2}") &&
              old.Cruise == .75f && old.Altitude == 6, "старые уровни в общую тягу");
        old.SetHelm(.37f, 9, true);
        Check(old.TryLoad(old.ToJson()) && old.Cruise == .37f && old.ManualDepth && old.Altitude == 9,
              "продолжение с регулятором");
        old.Current.ended = true;
        Check(!new GameData().TryLoad(old.ToJson()), "нет продолжения после гибели");
        old.NewGame(53);
        Check(!old.Current.ended && old.Seed == 53 && old.Cruise == 0 && old.Altitude == 6,
              "сброс рейса");
        var sample = new GameObject("AirTest").AddComponent<SurvivalController>();
        sample.Initialize();
        sample.SetSwimming(true);
        sample.ConsumeOxygen(80f);
        sample.SetSwimming(false);
        Call(sample, "Tick", 9f);
        Check(Mathf.Abs(sample.Oxygen - 50) < .001f, "док за 9 секунд заряжает 30%");
        sample.SetSwimming(true);
        Check(Mathf.Abs(sample.Oxygen - 50) < .001f, "ранний выход с частичным баллоном");
        sample.SetSwimming(false);
        Call(sample, "Tick", 15f);
        Check(sample.Oxygen == 100f && sample.Food == 0 && !sample.Ended, "полный баллон, пустой запас еды");
        string reason = "";
        sample.Died += cause => reason = cause;
        Call(sample, "Tick", 500f);
        Check(sample.Ended && reason == "Истощение", "гибель от голода в кресле");
        sample.Initialize();
        sample.SetSwimming(true);
        sample.Wound(false);
        Check(sample.Health == 2 && !sample.Ended, "первый укус");
        sample.Wound(false);
        Check(sample.Health == 1 && !sample.Ended, "второй укус");
        sample.Wound(false);
        Check(sample.Ended && reason == "Нападение акулы", "гибель от акулы");
        sample.Initialize();
        sample.SetSwimming(true);
        sample.Wound(true);
        sample.Wound(false);
        Call(sample, "Tick", 12f);
        Check(sample.Health == 1, "неполная сытость без лечения");
        sample.SetSwimming(false);
        sample.TryAddResource(ResourceType.Plant, 3, "rations");
        Check(sample.TryCookFood() && sample.TryEatFood() && sample.FullSeconds == 30, "полное питание");
        Call(sample, "Tick", 9.9f);
        Check(sample.Health == 1, "раннего лечения нет");
        Call(sample, "Tick", .2f);
        Check(sample.Health == 2, "одна ячейка за десять секунд");
        var voyage = new GameData();
        voyage.SetExpedition(sample);
        voyage.Current.discoveries.Add(new Vector2Int(-3, 5));
        Check(voyage.TryLoad(voyage.ToJson()) && voyage.Health == 2 && voyage.Current.fullSeconds > 19 &&
              voyage.Current.discoveries.Single() == new Vector2Int(-3,5), "загрузка здоровья и открытий");
        Call(sample, "Tick", 21f);
        Check(sample.Health == 3 && sample.FullSeconds == 0 && sample.Hunger < 100, "полное излечение и расход");
        sample.SetSwimming(true);
        for (int i = 0; i < 3; i++)
            sample.Wound(true);
        Check(sample.Ended && reason == "Ядовитые шипы", "отравление");
        Object.DestroyImmediate(sample.gameObject);
        CheckSites();
        var pilot = hull.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PlayerModel");
        var helmet = hull.GetComponentsInChildren<Transform>(true).Single(t => t.name == "PlayerHelmet");
        var cylinder = hull.transform.Find("InstrumentBank/AirDock/AirCylinder");
        var suit = Many<CockpitControl>().Single(c => c.ControlType == CockpitControlType.DiveSuit);
        Check(suit.isActiveAndEnabled && suit.HitArea.isTrigger && suit.transform.position.z < cylinder.position.z,
              "подвеска справа за кислородом");
        var pause = One<UIWindowPause>();
        player.Pause();
        Check(pilot.gameObject.activeSelf && helmet.gameObject.layer == 2 && cylinder.gameObject.activeSelf,
              "пилот и баллон в кресле во время паузы");
        Check(player.Paused && pause.IsOpen && Time.timeScale == 0 && AudioListener.pause && !cockpit.enabled,
              "пауза в рубке");
        player.Resume();
        Check(!player.Paused && !pause.IsOpen && Time.timeScale == 1 && !AudioListener.pause && cockpit.enabled,
              "возврат к приборам");
        Check(Many<ReefSchool>().Count(s => s.enabled) >= 2, "группы обитателей рифа");
        var rock = Many<BoxCollider>().First(c => c.name == "RockVolumes");
        Check(!rock.isTrigger && rock.bounds.size.magnitude > 1, "физическое ядро рифа");
        var shipBox = hull.GetComponent<BoxCollider>();
        var cast = Physics.BoxCastAll(rock.bounds.center - Vector3.forward * 14, shipBox.size * .5f,
                                      Vector3.forward, Quaternion.identity, 20f, ~0, QueryTriggerInteraction.Ignore);
        Check(cast.Any(hit => hit.collider == rock && hit.distance < 10f), "преграда на пути корпуса");
        var activeReef = Many<ReefSchool>().First(r => r.enabled);
        Check(activeReef.GetComponent<Renderer>().bounds.extents.magnitude is > .5f and < 11f, "масштаб донного сада");
        var point = hull.AvoidHull(hull.transform.position + hull.transform.forward * 5.2f, 1.5f, out var away);
        Check(hull.DistanceToHull(point) >= 1.49f && Vector3.Dot(away, hull.transform.forward) > .99f,
              "уклонение перед носом");
        Check(hull.Velocity.magnitude < .01f, "начальная скорость " + hull.Velocity);
        Check(!player.IsSwimming && Many<AudioListener>().Count(x => x.isActiveAndEnabled) == 1, "камера");
        foreach (float sign in new[] { -1f, 1f })
        {
            Vector3 end = hull.transform.position + hull.transform.forward * sign;
            float gap = hull.DistanceToHull(hull.transform.position + hull.transform.forward * (sign * 6f));
            Check(Mathf.Abs(gap - 1f) < .01f, "расстояние у торца " + gap);
            Check(hull.DistanceToHull(end + hull.transform.forward * (sign * 10f)) > 5f, "вне зоны возврата");
        }
        var f = Many<FishController>();
        shark = f.First(item => item.name == "StarterFish_5");
        fishStart = shark.transform.position;
        Check(f.Length > 100 && shark.IsPredator,
              "рыбы " + f.Length + " растения " + content.PlantCount + " сундуки " + content.ChestCount);
        var save = new GameData();
        Check(save.TryLoad("{\"version\":1,\"seed\":465}") && save.Seed == 465 && !save.HasPlayerState, "старый сейв");
        save.MarkResourceCollected("Chest:starter:0");
        save.MarkModulePurchased("speed");
        var restored = new GameData();
        Check(restored.TryLoad(save.ToJson()) && restored.IsResourceCollected("Chest:starter:0") &&
                  restored.IsModulePurchased("speed"),
              "JSON v1");
        var device = Many<ModuleSlot>().Single(slot => slot.Definition.Interior);
        Call(cockpit,"DriveKeys",1,1,.4f);
        Check(!modules.HasKeyboard && hull.Cruise == 0 && hull.RightPower == 0 && hull.LeftPower == 0,
            "клавиши до установки не управляют двигателями");
        Check(device.Definition.Cost == 15 && !device.IsPurchased && !device.Previewing, "гнездо WASD в рубке");
        var danger = shark.GetComponent<ResourceCollectible>();
        var input = One<InteractionController>();
        CheckSelection(input);
        hull.HighlightEntry(true);
        Check(Shader.GetGlobalFloat("_BoardFocus") == 1, "подсветка корпуса");
        hull.HighlightEntry(false);
        Check(Shader.GetGlobalFloat("_BoardFocus") == 0, "возврат цвета корпуса");
        Call(input, "SetTarget", danger, null);
        Check(danger.Dangerous && !danger.Collect() && !input.CollectCurrent(), "акулу нельзя взять как добычу");
        Call(input, "SetTarget", null, null);
        Call(cockpit, "Activate", suit);
        Check(!suit.gameObject.activeSelf && suit.transform.parent.Find("SuitRack").gameObject.activeSelf,
              "при выходе снят костюм, оставлена стойка");
        Check(!pilot.gameObject.activeSelf && !helmet.gameObject.activeSelf && !cylinder.gameObject.activeSelf,
              "пустое кресло и док из воды");
        Check(player.IsSwimming && player.WithinReach && !player.CanReturn && world.Observer == player.Swimmer.transform &&
                  Many<AudioListener>().Count(x => x.isActiveAndEnabled) == 1,
              "выход");
        CheckSharkTags();
        var survival = player.Survival;
        float o2 = survival.Oxygen;
        survival.Boosting = true;
        Call(survival, "Update");
        Check(Mathf.Abs(o2 - survival.Oxygen - 2*Time.deltaTime) < .001f, "двойной расход воздуха");
        survival.Boosting = false;
        var field = hull.transform.Find("SafeField");
        Check(player.Protected && field.gameObject.activeSelf && field.localScale.x == 28f &&
              field.GetComponent<Collider>() == null, "защитное поле от центра");
        player.Pause();
        Check(!player.TryHit(18, true) && player.Paused && pause.IsOpen, "пауза пловца");
        player.Resume();
        Check(Many<FishController>()
                  .Where(x => x.gameObject.activeInHierarchy)
                  .All(x => x.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh &&
                            x.GetComponentInChildren<SkinnedMeshRenderer>().bones.Length == 4),
              "сетки и кости");
        var f1 = Many<FishController>().First(x => x.name == "StarterFish_0");
        var sk = f1.GetComponentInChildren<SkinnedMeshRenderer>();
        var tail = sk.bones.First(x => x.name == "Tail");
        Check(Vector3.Dot(f1.transform.forward, tail.position - f1.transform.position) < 0, "хвост за центром");
        var anim = f1.GetComponent<Animator>();
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        anim.Play("Walk", 0, 0);
        anim.Update(.05f);
        var angle0 = tail.localRotation;
        anim.Update(.32f);
        Check(Quaternion.Angle(angle0, tail.localRotation) > .1f,
              "Walk поворот хвоста " + Quaternion.Angle(angle0, tail.localRotation));
        Check(content.Resources().Count(r => r.ResourceId.StartsWith("Chest:starter:")) == 2,
              "две цели с независимыми ID");
        var nursery = Many<ReefSchool>().Where(r => r.enabled && r.name.StartsWith("Nursery"))
                         .OrderBy(r => Vector3.Distance(r.transform.position, hull.transform.position)).First();
        var swim = player.Swimmer;
        var start = swim.transform.position;
        swim.RestoreState(nursery.transform.TransformPoint(Vector3.up * 1.65f), swim.Yaw, swim.Pitch);
        Call(nursery, "LateUpdate");
        Check(nursery.Shelter > 0, "коньки уходят в коралл");
        swim.RestoreState(start, swim.Yaw, swim.Pitch);
        float hidden = nursery.Shelter;
        Call(nursery, "LateUpdate");
        Check(nursery.Shelter < hidden, "коньки выходят обратно");
        var target = content.StarterChest;
        chest = target.GetComponent<ChestController>();
        lid = chest.transform.Find("Lid");
        pivot = lid.position;
        frontHeight = lid.TransformPoint(0, 0, -1.08f).y;
        var aim = player.ActiveCamera;
        var ray = aim.ViewportPointToRay(new Vector3(.5f, .5f, 0));
        var hitOk = Physics.Raycast(ray, out var hit, 20, ~0, QueryTriggerInteraction.Collide);
        Check(hitOk && hit.collider.gameObject == target.gameObject,
              "выходной луч " + hit.collider + " дальность " + hit.distance);
        player.Swimmer.RestoreState(player.Swimmer.transform.position + ray.direction * Mathf.Max(0, hit.distance - 4),
                                    player.Swimmer.Yaw, player.Swimmer.Pitch);
        Physics.SyncTransforms();
        started = Time.time;
    }

    static void CheckSelection(InteractionController interaction)
    {
        Vector3 eye = new Vector3(0, 60, 0);
        var leaf = new GameObject("TestLeaf").AddComponent<BoxCollider>();
        var pickup = new GameObject("TestPickup").AddComponent<BoxCollider>();
        try
        {
            var target = pickup.gameObject.AddComponent<ResourceCollectible>();
            pickup.isTrigger = true;
            pickup.size = new Vector3(.35f, .5f, .2f);
            target.Configure("Plant:test", ResourceType.Plant, 1, false);
            var ray = new Ray(eye, Vector3.forward);
            leaf.isTrigger = true;
            leaf.transform.position = eye + Vector3.forward;
            pickup.transform.position = eye + Vector3.forward * 3f;
            Physics.SyncTransforms();
            Call(interaction, "Aim", ray);
            Check(interaction.CurrentTarget == target, "сбор среди декоративных триггеров");
            var weed = leaf.gameObject.AddComponent<ResourceCollectible>();
            weed.Configure("Plant:cover", ResourceType.Plant, 1, false);
            target.Configure("Chest:test", ResourceType.Chest, 25, false);
            Call(interaction,"Aim",ray);
            Check(interaction.CurrentTarget == target, "листва не забирает нажатие с сундука");
            Call(interaction,"Aim",new Ray(eye,(Vector3.forward + Vector3.right * .32f).normalized));
            Check(interaction.CurrentTarget == weed, "наведение в сторону выбирает листья");
            Call(interaction,"SetTarget",null,null);
            Object.DestroyImmediate(weed);
            target.Configure("Plant:test", ResourceType.Plant, 1, false);
            pickup.transform.position += Vector3.right * .24f;
            Physics.SyncTransforms();
            Call(interaction, "Aim", ray);
            Check(interaction.CurrentTarget == target, "близкий край найден, допуск 13 см");
            leaf.isTrigger = false;
            Physics.SyncTransforms();
            Call(interaction, "Aim", ray);
            Check(!interaction.CurrentTarget, "допуск не проходит сквозь стену");
            pickup.transform.position = eye;
            Physics.SyncTransforms();
            Call(interaction, "Aim", ray);
            Check(interaction.CurrentTarget == target, "пловец внутри зоны сбора");
            pickup.transform.position = eye + Vector3.forward * 6.5f;
            leaf.enabled = false;
            Physics.SyncTransforms();
            Call(interaction, "Aim", ray);
            Check(!interaction.CurrentTarget, "дистанция за 6 м");
        }
        finally
        {
            Object.DestroyImmediate(leaf.gameObject);
            Object.DestroyImmediate(pickup.gameObject);
        }
    }

    static void CheckSites()
    {
        var data = new GameData();
        Check(data.TryLoad("{\"version\":1,\"hasPlayerState\":true}") && data.Health == 3 && data.Current.discoveries.Count == 0,
              "старый рейс получает полное здоровье и пустую карту");
        var tank = new GameObject("AirRecovery").AddComponent<SurvivalController>();
        tank.Initialize();
        tank.SetSwimming(true);
        tank.Rebreather = true;
        Call(tank, "Tick", 10f);
        Check(Mathf.Abs(tank.Oxygen - 93.5f) < .001f, "регенератор экономит 35% воздуха");
        Object.DestroyImmediate(tank.gameObject);
        Check(One<DepthChart>().MarkCount == 0 && !modules.TriggerScan(), "до покупки и сканирования карта без меток");
        var catalog = AssetDatabase.LoadAssetAtPath<WorldContentDefinition>("Assets/!AbyssalSurvivalAI/Settings/WorldContentDefinition.asset");
        var points = world.Survey.Around(Vector2.zero, 500).ToArray();
        Check(points.Select(p => p.Kind).Distinct().Count() == 11, "один квадрат включает все виды");
        foreach (var point in points.GroupBy(s => s.Kind).Select(g => g.OrderBy(p => p.Position.sqrMagnitude).First()))
        {
            Vector3 at = new Vector3(point.Position.x, 0, point.Position.y);
            at.y = world.SampleSurfaceHeight(at);
            Debug.Log($"[Место] {point.Kind} {at.x} {at.y:F3} {at.z} {point.Heading}");
            var copy = Object.Instantiate(catalog.Sites[(int)point.Kind], at, Quaternion.Euler(0,point.Heading,0));
            copy.Initialize(point, player, world);
            Physics.SyncTransforms();
            var solid = copy.GetComponent<MeshCollider>();
            Check(Mathf.Abs(point.Height - at.y) < .02f && solid.bounds.size.magnitude > 6 &&
                  copy.Loot.Length > 0 && copy.Loot.Select(t => t.ResourceId).Distinct().Count() == copy.Loot.Length &&
                  copy.Loot.All(t => t.GetComponent<Collider>().isTrigger && t.GetComponent<Collider>().enabled),
                  "опора и награды " + point.Kind);
            if (point.Ship || point.Ruins)
            {
                var side = point.Ship ? copy.transform.right : copy.transform.forward;
                var start = at - side * (point.Ship ? 7 : 12) + Vector3.up * 2.85f;
                bool blocked = Physics.CapsuleCastAll(start - Vector3.up * .5f, start + Vector3.up * .5f, .35f,
                                                     side, point.Ship ? 14 : 11, ~0, QueryTriggerInteraction.Ignore)
                                      .Any(hit => hit.collider == solid);
                Check(!blocked && solid.Raycast(new Ray(at + Vector3.up * 2.85f, Vector3.down), out _, 4),
                      "капсула входит, пол твёрдый " + point.Kind);
                if (point.Ship)
                    Check(copy.InsideHold(at + Vector3.up * 2.5f) && !copy.InsideHold(start) &&
                          solid.Raycast(new Ray(at + Vector3.up * 2.5f, Vector3.up), out _, 4),
                          "фонарь и крыша " + point.Kind);
                else
                    Check(copy.Loot.Count(t => t.ResourceType == ResourceType.Chest) == 1 &&
                          copy.GetComponentsInChildren<ReefSchool>().Length == 5 &&
                          world.Survey.Sanctuary(point.Position, out _), "оазис " + point.Kind);
            }
            if (point.Kind is SiteKind.Impact or SiteKind.Saucer or SiteKind.Rift)
            {
                var thorn = copy.transform.Find("Finds/Venom0");
                Check(copy.Poisonous(thorn.position + Vector3.up) &&
                      !copy.Poisonous(thorn.position + Vector3.up * 4f), "яд у шипов " + point.Kind);
            }
            var reward = copy.Loot[0];
            if (reward.ResourceType == ResourceType.Chest)
                Check(!reward.Collect() && reward.OpenChest() && !reward.OpenChest(), "отдельное открытие в руинах");
            foreach (var thorn in copy.Loot.Where(r => r.ResourceType == ResourceType.Thorns))
                Check(thorn.Dangerous && !thorn.CanTake && !thorn.Collect(), "нет сбора шипов");
            var key = reward.ResourceId;
            data.MarkResourceCollected(key);
            var recovered = new GameData();
            Check(recovered.TryLoad(data.ToJson()) && recovered.IsResourceCollected(key) &&
                  reward.Collect() && !reward.Collect(), "однократность находки " + point.Kind);
            Object.DestroyImmediate(copy.gameObject);
        }
    }

    static void CollectChest()
    {
        var i = One<InteractionController>();
        var cache = content.StarterChest;
        var scale = cache.transform.localScale;
        var gold = cache.transform.Find("Gold");
        Check(i.CurrentTarget == cache && i.CollectCurrent() && player.Survival.Coins == 0 &&
              chest.IsOpen && chest.HasGold && gold.gameObject.activeSelf && !cache.IsCollected &&
              cache.GetComponent<Collider>().enabled, "открытие без выплаты");
        Check(i.CurrentTarget == cache && cache.transform.localScale == scale, "наведение не меняет габариты сундука");
        var data = new GameData();
        data.OpenChest(cache.ResourceId);
        var loaded = new GameData();
        Check(loaded.TryLoad(data.ToJson()) && loaded.IsChestOpen(cache.ResourceId) &&
            !loaded.IsResourceCollected(cache.ResourceId), "открытый сундук с монетами в JSON");
        loaded.MarkResourceCollected(cache.ResourceId);
        Check(loaded.IsChestOpen(cache.ResourceId) && loaded.Current.openedChests.Count == 0 &&
            loaded.TryLoad("{\"version\":1,\"collectedResources\":[\"Chest:starter:0\"]}") &&
            loaded.IsResourceCollected(cache.ResourceId) && loaded.IsChestOpen(cache.ResourceId),
            "старый собранный сундук пуст");
        started = Time.time;
    }

    static void CheckHinge()
    {
        Check((lid.position - pivot).magnitude < .001f && lid.TransformPoint(0, 0, -1.08f).y > frontHeight,
              "передняя кромка поднимается, петля неподвижна " + lid.localEulerAngles);
    }

    static void InstallModules()
    {
        var interaction = One<InteractionController>();
        Check(interaction.CurrentTarget == content.StarterChest && interaction.CollectCurrent() &&
              !interaction.CollectCurrent() && player.Survival.Coins == 25 && !chest.HasGold &&
              !chest.transform.Find("Gold").gameObject.activeSelf,"второе E опустошает сундук, повтора нет");
        var predator = shark.GetComponent<ResourceCollectible>();
        Call(interaction, "SetTarget", predator, null);
        var highlight = new MaterialPropertyBlock();
        predator.GetComponentInChildren<SkinnedMeshRenderer>().GetPropertyBlock(highlight);
        Check(!interaction.CollectCurrent() && highlight.GetFloat("_Focus") < 0 && !predator.IsCollected,
              "предупреждение об акуле, отказ по E");
        Call(interaction, "SetTarget", null, null);
        var inside = Many<ModuleSlot>().Single(slot => slot.Definition.Interior);
        modules.OpenPurchase(inside);
        Check(!player.Shopping && modules.NearestSlot(inside.transform.position) != inside, "пульт недоступен пловцу");
        Check(Quaternion.Angle(lid.localRotation, Quaternion.Euler(105, 0, 0)) < .01f && !chest.enabled &&
                  !content.StarterChest.GetComponent<Collider>().enabled,
              "крышка " + lid.localEulerAngles);
        Check(chest.transform.Find("Base").TryGetComponent<BoxCollider>(out var solid) && solid.enabled && !solid.isTrigger,
              "основание открытого сундука твёрдое");
        Check(Vector3.Distance(shark.transform.position, fishStart) > .01f, "движение рыб");
        player.Survival.TryAddResource(ResourceType.Chest, 250, "credits");
        player.Survival.TryAddResource(ResourceType.Plant, 6, "algae");
        Check(!player.UseGalley(true), "кухня недоступна снаружи");
        Check(!content.StarterChest.transform.Find("GoldMotes").gameObject.activeSelf, "сигнал пропал при открытии");
        foreach (var slot in Many<ModuleSlot>().Where(s => !s.Definition.Interior))
        {
            slot.SetHovered(true);
            var view = slot.GetComponentsInChildren<MeshRenderer>().Single();
            Check(slot.Previewing && view.sharedMaterial.shader.name == "Abyss/Preview",
                  slot.name + " проекция");
            slot.SetHovered(false);
            Check(!slot.Previewing, slot.name + " уход с места монтажа");
            modules.OpenPurchase(slot);
            Check(slot.Previewing, slot.name + " проекция при покупке");
            if (slot.Definition.Plan != Blueprint.None)
            {
                Check(!modules.PurchaseCurrent(), "без схемы монтаж недоступен " + slot.name);
                var life = player.Survival;
                life.TryAddResource(slot.Definition.Plan == Blueprint.Field ? ResourceType.FieldPlan :
                    slot.Definition.Plan == Blueprint.Air ? ResourceType.AirPlan : ResourceType.BoostPlan, 1, slot.name);
                Check(!modules.PurchaseCurrent(), "без материалов монтаж недоступен " + slot.name);
                life.TryAddResource(ResourceType.Wood, slot.Definition.Wood, "wood");
                life.TryAddResource(ResourceType.Metal, slot.Definition.Metal, "metal");
                life.TryAddResource(ResourceType.Crystal, slot.Definition.Crystals, "crystal");
            }
            Check(player.Shopping && player.enabled && modules.PurchaseCurrent() && !modules.PurchaseCurrent(),
                  slot.Definition.Id + " покупка");
            Check(!slot.Previewing && view.sharedMaterial.shader.name == "Abyss/Reef" && view.gameObject.activeSelf,
                  slot.name + " установлен тот же объект");
            modules.ClosePurchase();
            var bounds = slot.GetComponentsInChildren<MeshRenderer>().First(r => r.gameObject.activeInHierarchy).bounds;
            Check(bounds.size.magnitude < 7 && bounds.size.magnitude > .4f,
                  "видимый модуль " + slot.name + " " + bounds.size + " центр " +
                      (bounds.center - hull.transform.position));
        }
        Call(modules, "ApplyEffects");
        Check(player.Radius == 20 && player.Survival.Rebreather && Mathf.Approximately(hull.Acceleration, 6f) &&
              player.Survival.Wood == 0 && player.Survival.Metal == 0 && player.Survival.Crystals == 0,
              "три схемы и однократное списание сырья");
        Check(hull.MaximumSpeed == 6 && hull.MaximumTurnSpeed == 45 && player.Survival.NutritionMultiplier == 1.5f,
              "эффекты");
        CheckBoarding();
        player.Swimmer.RestoreState(hull.transform.position + hull.transform.forward * 6f, hull.Yaw + 180f, 0);
        Check(player.TryReturnToCockpit(), "возврат у носа");
        Check(Many<CockpitControl>().Single(c => c.ControlType == CockpitControlType.DiveSuit).isActiveAndEnabled,
              "скафандр вернулся на крепление");
    }

    static void CheckBoarding()
    {
        var swimmer = player.Swimmer;
        var origin = hull.transform.position;
        foreach (var direction in new[] { Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
        {
            float reach = direction.z == 0 ? 3.8f : 6f;
            Vector3 position = origin + direction * reach;
            float yaw = Mathf.Atan2(-direction.x, -direction.z) * Mathf.Rad2Deg;
            swimmer.RestoreState(position, yaw + 180f, 0);
            Physics.SyncTransforms();
            Check(player.WithinReach && !player.TryReturnToCockpit(), "нет входа спиной к корпусу " + direction);
            swimmer.RestoreState(position, yaw, 0);
            Physics.SyncTransforms();
            Check(player.CanReturn, "посадка по прицелу " + direction);
        }
        swimmer.RestoreState(origin + Vector3.right * 8, -90f, 0);
        Physics.SyncTransforms();
        Check(!player.CanReturn, "не сесть по направлению дальше 5 м");
        swimmer.RestoreState(origin + Vector3.right * 5, -90f, 0);
        var screen = new GameObject("BoardingBarrier").AddComponent<BoxCollider>();
        screen.transform.position = origin + Vector3.right * 3.7f;
        screen.size = new Vector3(.3f, 4f, 2f);
        Physics.SyncTransforms();
        Check(!player.CanReturn && player.WithinReach, "вход закрыт преградой");
        Object.DestroyImmediate(screen.gameObject);
        Physics.SyncTransforms();
        Check(player.CanReturn, "проход к борту открыт");
    }

    static void CheckSharkTags()
    {
        var hud = One<SwimmerHUD>();
        var sharks = Many<FishController>().Where(x => x.IsPredator && x.isActiveAndEnabled).ToArray();
        var original = sharks.Select(x => x.transform.position).ToArray();
        var origin = player.Swimmer.transform.position;
        var eye = player.ActiveCamera.transform;
        var tags = hud.GetComponentsInChildren<RectTransform>(true).Where(t => t.name.StartsWith("Shark")).ToArray();
        Check(tags.Length == 10 && sharks.Length >= 3, "запас меток акул");
        try
        {
            foreach (var fish in sharks)
                fish.transform.position = origin + Vector3.right * 40;
            Call(hud, "ShowSharks", true);
            Check(tags.All(t => !t.gameObject.activeSelf), "дальние акулы без меток");
            sharks[0].transform.position = eye.position + eye.forward * 10;
            sharks[1].transform.position = eye.position + eye.forward * 12;
            sharks[2].transform.position = eye.position - eye.forward * 15 + eye.right * 2;
            Call(hud, "ShowSharks", true);
            var active = tags.Where(t => t.gameObject.activeSelf).ToArray();
            Check(active.Length == 3, "показаны три ближайшие акулы");
            Check(active.All(t => t.GetComponentInChildren<TMPro.TMP_Text>(true).text.Contains("АКУЛА")),
                  "каждая опасность подписана");
            Check(active.All(t => active.All(other => other == t ||
                  Mathf.Abs(other.anchoredPosition.y - t.anchoredPosition.y) >= 49f ||
                  Mathf.Abs(other.anchoredPosition.x - t.anchoredPosition.x) >= 219f)),
                  "метки не перекрывают друг друга");
            Check(active.Any(t => t.anchoredPosition.x > 300f), "направление акулы за правым плечом");
            sharks[1].gameObject.SetActive(false);
            Call(hud, "ShowSharks", true);
            Check(tags.Count(t => t.gameObject.activeSelf) == 2, "неактивная акула пропала");
            Call(hud, "ShowSharks", false);
            Check(tags.All(t => !t.gameObject.activeSelf), "скрытие меток вне плавания");
        }
        finally
        {
            for (int i = 0; i < sharks.Length; i++)
            {
                sharks[i].transform.position = original[i];
                sharks[i].gameObject.SetActive(true);
            }
        }
    }

    static void CheckChartView(Transform bank)
    {
        Transform chart = bank.Find("Chart/Depth");
        Transform eye = player.ActiveCamera.transform;
        int covered = 0;
        var probe = new GameObject("Sight").AddComponent<MeshCollider>();
        try
        {
            foreach (var filter in hull.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.transform == chart || filter.gameObject.layer == 2 || !filter.sharedMesh ||
                    filter.GetComponent<TMPro.TMP_Text>() || filter.name == "Viewport" || filter.name == "SafeField")
                    continue;
                probe.transform.SetPositionAndRotation(filter.transform.position, filter.transform.rotation);
                probe.transform.localScale = filter.transform.lossyScale;
                probe.sharedMesh = filter.sharedMesh;
                Physics.SyncTransforms();
                int blocked = 0;
                for (int x = -5; x <= 5; x++)
                for (int y = -5; y <= 5; y++)
                {
                    Vector3 pixel = chart.TransformPoint(x * .098f, y * .098f, 0);
                    Vector3 delta = pixel - eye.position;
                    if (probe.Raycast(new Ray(eye.position, delta.normalized), out var hit, delta.magnitude - .006f))
                        blocked++;
                }
                covered += blocked;
            }
            Check(covered == 0, "перекрытия по сетке 11 × 11 из кресла " + covered);
        }
        finally
        {
            Object.DestroyImmediate(probe.gameObject);
        }
    }

    static void CheckInstruments()
    {
        Transform bank = hull.transform.Find("InstrumentBank");
        float maximum = 0;
        int outside = 0;
        int total = 0;
        foreach (var filter in bank.GetComponentsInChildren<MeshFilter>(true))
        {
            if (filter.GetComponent<TMPro.TMP_Text>() || filter.name == "Viewport")
                continue;
            var matrix = hull.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            using var data = MeshUtility.AcquireReadOnlyMeshData(filter.sharedMesh);
            using var points = new Unity.Collections.NativeArray<Vector3>(
                data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(points);
            int before = outside;
            foreach (var vertex in points)
            {
                var point = matrix.MultiplyPoint3x4(vertex);
                float radius = new Vector2(point.x / 2.185f, point.y / 1.605f).magnitude;
                maximum = Mathf.Max(maximum, radius);
                if (radius > .998f || point.z > 2.1f || point.z < -2.6f)
                    outside++;
            }
            if (outside > before)
                Check(false, filter.name + " выступает за обшивку");
            total += points.Length;
        }
        CheckChartView(bank);
        Check(total > 0 && outside == 0, $"приборы за внутренним бортом {outside}/{total} профиль {maximum:F5}");
    }

    static void UseConsole()
    {
        var camera = player.ActiveCamera;
        CheckInstruments();
        Check((float)Call(cockpit,"EdgeAxis",.349f,1f,.016f) > .75f &&
              (float)Call(cockpit,"EdgeAxis",.3f,1f,.016f) == 0f &&
              (float)Call(cockpit,"EdgeAxis",-.35f,1f,.016f) < 0f,
              "плавная граница и смена направления");
        foreach (int side in new[] { -1, 1 })
        {
            var position = new Vector2(Screen.width * (.5f + side), Screen.height * .5f);
            Call(cockpit, "UpdateCamera", position);
            float yaw = Mathf.DeltaAngle(0f, camera.transform.localEulerAngles.y);
            Check(side * yaw > 0f && Call(cockpit, "FindControl", position) == null,
                  "при захвате край указателя вращает голову " + side);
            cockpit.ResetView();
            Vector2 spill = (Vector2)Call(cockpit, "MovePointer", new Vector2(side * .55f, .43f));
            Check(Mathf.Abs(spill.x - side * .2f) < .001f && Mathf.Abs(spill.y - .08f) < .001f,
                  "без захвата учитывается только избыток движения " + side);
            Call(cockpit, "RotateView", Vector2.Scale(spill, new Vector2(220, 140)));
            Quaternion pose = camera.transform.localRotation;
            var idle = (Vector2)Call(cockpit, "MovePointer", Vector2.zero);
            Call(cockpit, "RotateView", idle);
            Check(idle == Vector2.zero && Quaternion.Angle(pose, camera.transform.localRotation) < .01f,
                  "остановка на обеих осях при неподвижной мыши " + side);
            Vector2 back = (Vector2)Call(cockpit, "MovePointer", new Vector2(-side * .04f, -.01f));
            Check(back == Vector2.zero, "обратный ход сразу уводит указатель с края " + side);
            cockpit.ResetView();
        }
        Physics.SyncTransforms();
        foreach (var c in Many<CockpitControl>().OrderBy(c => c.ControlType))
        {
            bool kitchen = c.ControlType is CockpitControlType.Cook or CockpitControlType.Eat;
            bool suit = c.ControlType == CockpitControlType.DiveSuit;
            if (c.ControlType == CockpitControlType.Keypad)
                camera.transform.localRotation = Quaternion.Euler(30f,-28f,0);
            else if (suit)
                camera.transform.localRotation = Quaternion.Euler(24f, 115f, 0);
            else if (kitchen)
                camera.transform.localRotation = Quaternion.Euler(32f, -70f, 0);
            else
                cockpit.ResetView();
            var screen = camera.WorldToScreenPoint(c.GetComponent<Collider>().bounds.center);
            var hit = Call(cockpit, "FindControl", (Vector2)screen) as CockpitControl;
            Check(c == hit && screen.z > 0 && screen.x > 0 && screen.x < Screen.width && screen.y > 0 &&
                      screen.y < Screen.height,
                  c.name + "->" + hit + " " + screen + " размер " + c.HitArea.bounds.size);
            if (c.ControlType == CockpitControlType.Keypad)
            {
                var socket = c.GetComponent<ModuleSlot>();
                c.Indicate(true, true);
                Check(socket.Previewing, "силуэт клавиатуры");
                c.Indicate(false, true);
                Check(!socket.Previewing,"скрытие проекции");
                int coins = player.Survival.Coins;
                Check(player.Survival.TrySpendCoins(coins - 14), "баланс 14 перед покупкой");
                Call(cockpit, "Activate", c);
                Check(socket.Previewing && player.Shopping && !player.IsSwimming && !modules.PurchaseCurrent(),
                    "нельзя установить за 14");
                player.Survival.TryAddResource(ResourceType.Chest, 1, "extra");
                Check(modules.PurchaseCurrent() && !modules.PurchaseCurrent() && player.Survival.Coins == 0 &&
                    modules.HasKeyboard && socket.IsPurchased, "WASD стоит ровно 15");
                modules.ClosePurchase();
                Check(!player.IsSwimming && !player.Shopping && cockpit.enabled, "возврат в кресло после установки");
                player.Survival.TryAddResource(ResourceType.Chest, coins - 15, "rest");
                Call(cockpit,"DriveKeys",1,0,.8f);
                float forward = hull.Cruise;
                Call(cockpit,"DriveKeys",0,-1,.1f);
                Check(forward > .4f && hull.LeftPower < hull.RightPower, "клавиши W и A");
                Call(cockpit,"DriveKeys",0,1,.1f);
                Check(hull.LeftPower > hull.RightPower, "поворот D");
                Call(cockpit,"ReleaseKeys");
                Check(hull.Cruise == forward && hull.RightPower == forward && hull.LeftPower == forward, "клавиши сохраняют ход");
                Call(cockpit,"DriveKeys",-1,0,.9f);
                Call(cockpit,"ReleaseKeys");
                Check(hull.Cruise == 0, "S до остановки");
                continue;
            }
            if (suit)
            {
                var projection = camera.ScreenToViewportPoint(screen);
                Check(Mathf.Abs(projection.x - .5f) <= .175f && Mathf.Abs(projection.y - .5f) <= .175f,
                      "доступ скафандра при предельном повороте " + projection);
                continue;
            }
            if (kitchen)
            {
                var point = camera.ScreenToViewportPoint(screen);
                Check(Mathf.Abs(point.x - .5f) <= .175f && Mathf.Abs(point.y - .5f) <= .175f, "доступ кухни " + point);
            }
            if (c.ControlType is CockpitControlType.Cruise or CockpitControlType.LeftMotor or CockpitControlType.RightMotor)
                continue;
            Call(cockpit, "Activate", c);
            if (kitchen)
            {
                Call(cockpit, "RefreshInstruments");
                var dish = hull.transform.Find("InstrumentBank/Galley/Burger");
                Check(dish.gameObject.activeSelf == (c.ControlType == CockpitControlType.Cook), "бургер в печи");
            }
            if (c.ControlType == CockpitControlType.Cook)
                Check(player.Survival.Food == 1 && player.Survival.Biomass == 3, "готовка");
            if (c.ControlType == CockpitControlType.Eat)
                Check(player.Survival.Food == 0 && player.Survival.Hunger > 99, "еда");
            if (c.ControlType == CockpitControlType.Ascend)
                Check(hull.VerticalInput == 1, "подъём");
            if (c.ControlType == CockpitControlType.Descend)
                Check(hull.VerticalInput == -1, "спуск");
        }
        cockpit.ResetView();
        Call(cockpit, "RefreshInstruments");
        var cashbox = hull.transform.Find("InstrumentBank/Purse");
        var gold = cashbox.Find("GoldLoad").gameObject;
        using (var data = MeshUtility.AcquireReadOnlyMeshData(gold.GetComponent<MeshFilter>().sharedMesh))
        {
            using var colors = new Unity.Collections.NativeArray<Color32>(
                data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetColors(colors);
            var ids = colors.ToArray().Select(c => (int)c.a).Distinct().OrderBy(i => i);
            Check(ids.SequenceEqual(Enumerable.Range(1, 90)), "сохранены индексы девяноста монет");
        }
        var counter = cashbox.Find("Coins").GetComponent<TMPro.TMP_Text>();
        int balance = player.Survival.Coins;
        Check(balance > 0 && gold.activeSelf && counter.text == balance.ToString(), "монеты у левой ноги");
        player.Survival.TrySpendCoins(balance);
        cockpit.ResetView();
        Call(cockpit, "RefreshInstruments");
        Check(!gold.activeSelf && counter.text == "0", "пустой сундук");
        Check(One<DepthChart>().MarkCount == world.Survey.Around(Vector2.zero,500).Count(), "метки карты после скана");
        Check(modules.ScanActive && !modules.TriggerScan() && !modules.SonarReady && !modules.TriggerSonar(),
              "скан и импульс");
        hull.SetVerticalInput(0);
        Check(hull.LeftPower == 0f && hull.RightPower == 0f, "Stop");
        Check((float)Call(hull, "VerticalSpeed", 11f) < 0 && (float)Call(hull, "VerticalSpeed", 3f) > 0,
              "возврат к высоте после сопки");
        var grab = typeof(CockpitController).GetField("captured", BindingFlags.NonPublic | BindingFlags.Instance);
        foreach (var type in new[] {CockpitControlType.Cruise, CockpitControlType.LeftMotor, CockpitControlType.RightMotor})
        {
            var control = Many<CockpitControl>().Single(x => x.ControlType == type);
            Call(cockpit,"RotateView",new Vector2(32f, 15f));
            grab.SetValue(cockpit, control);
            Call(cockpit, "Activate", control);
            Check(Quaternion.Angle(camera.transform.localRotation, Quaternion.Euler(9f,0,0)) < .01f &&
                  cockpit.Engaged, "при захвате взгляд вперёд " + type);
            Call(cockpit, "Drag", .45f);
            Call(hull, "FixedUpdate");
            float spin = hull.GetComponent<Rigidbody>().angularVelocity.y;
            Check(type == CockpitControlType.Cruise ? hull.LeftPower == .45f && hull.RightPower == .45f :
                  type == CockpitControlType.LeftMotor ? spin > 0 : spin < 0, "перетягивание " + type);
            Call(cockpit, "Release");
            Check(hull.LeftPower == .45f && hull.RightPower == .45f && hull.GetComponent<Rigidbody>().angularVelocity == Vector3.zero,
                  "возврат к курсу " + type);
        }
        hull.Stop();
        Check(shark.ApplyScare(shark.transform.position, 2, .2f) && shark.IsScared, "отпугивание");
        player.ExitBathyscaphe();
        Check(!player.TryHit(18, true), "защита возле люка");
        player.Swimmer.RestoreState(hull.transform.position + Vector3.up * 13.95f, 0, 0);
        Check(player.Protected && !player.CanReturn && !player.InDanger && !player.TryHit(18,true),
              "защита продолжается за пределами посадки");
        player.Swimmer.RestoreState(hull.transform.position + Vector3.up * 20.05f, 0, 0);
        Check(!player.Protected && player.InDanger && player.SafeMargin < 0, "пересечение поля");
        player.Swimmer.RestoreState(hull.transform.position + Vector3.right * 21, 0, 0);
        Call(content, "Update");
        Check(!content.Hunter, "выход за поле сбоку вне досягаемости патруля");
        player.Swimmer.RestoreState(shark.transform.position + Vector3.up * 11, 0, 0);
        started = Time.time;
    }

    static void SharkAttack()
    {
        float oxygen = player.Survival.Oxygen;
        var alarm = player.Feedback.GetComponents<AudioSource>().Single(t => t.clip && t.clip.name == "Pursuit");
        Check(!alarm.loop && alarm.volume > 0 && alarm.clip.length is > 1f and < 2f && !alarm.playOnAwake,
              "короткая однократная тревога при сближении");
        alarm.Stop();
        alarm.volume = 0;
        Call(player.Feedback,"AlertPursuit",true);
        Check(alarm.volume == 0, "продолжение охоты не повторяет сигнал");
        Call(player.Feedback,"AlertPursuit",false);
        Call(player.Feedback,"AlertPursuit",true);
        Check(alarm.volume == 0, "мгновенная смена акулы не дублирует тревогу");
        var hunter = content.Hunter;
        Check(hunter && hunter.Hunting, "выбор патруля после выхода за рубеж");
        if (!hunter)
            throw new Exception("Error: Ошибка поиска патруля");
        float gap = Vector3.Distance(hunter.transform.position, player.Swimmer.transform.position);
        Call(hunter, "ApplyMotion", .1f);
        Check(Vector3.Distance(hunter.transform.position, player.Swimmer.transform.position) < gap,
              "погоня сокращает расстояние " + gap);
        shark = hunter;
        Check(hunter.Hunting && player.InDanger && player.Survival.Oxygen <= oxygen, "опасность вне поля");
        var eye = player.ActiveCamera.transform;
        var source = eye.position - eye.forward * 2f;
        Check(player.TryHit(18, true, source) && player.Survival.Health == 2 &&
              Vector3.Dot(eye.forward, (source - eye.position).normalized) > .999f && !player.TryHit(18, true, source),
              "укус разворачивает на акулу и не повторяется за кадр");
        hunter.ApplyScare(hunter.transform.position, 2f, 20f);
        player.Swimmer.RestoreState(hull.transform.position + hull.transform.right * 3.4f, hull.Yaw - 90f, 0);
        Check(player.TryReturnToCockpit(), "возврат перед переносом");
        started = Time.time;
    }

    static void CheckEmergencyAndTerrain()
    {
        hull.transform.position = new Vector3(500.1f, -36f, 0);
        Physics.SyncTransforms();
        float absolute = hull.transform.position.x;
        world.RecenterObserver();
        Check(Math.Abs(hull.transform.position.x + world.WorldOffset.x - absolute) < .01f,
              "перенос корпуса " + world.WorldOffset + " " + world.LastGenerationMilliseconds + " мс");
        var chart = One<DepthChart>();
        Call(chart, "Render", false);
        var retained = world.Survey.Around(Vector2.zero, 500)
                            .Where(p => Mathf.Abs(p.Position.x - absolute) <= 500).ToArray();
        Check(chart.MarkCount == retained.Length && retained.Length > 0,
              "перенос карты сохраняет только открытые метки в пределах квадрата");
        var marker = retained.First();
        var local = new Vector3(marker.Position.x - world.WorldOffset.x, 0, marker.Position.y);
        Check(Mathf.Abs(marker.Height - world.SampleSurfaceHeight(local)) < .02f,
              "перенос не меняет дно у открытой метки");
        var plants = content.Resources()
                         .Where(r => r.ResourceType == ResourceType.Plant && r.ResourceId.StartsWith("Plant:") && r.transform.position.x > 400)
                         .ToList();
        var err =
            plants.Max(r => Mathf.Abs(r.transform.position.y - world.SampleSurfaceHeight(r.transform.position) - .02f));
        Check(err < .01f, "новые растения " + plants.Count + " максимальная ошибка " + err);
        player.ExitBathyscaphe();
        player.Swimmer.RestoreState(hull.transform.position + Vector3.up * 23f, 0, 0);
        float oxygen = player.Survival.Oxygen;
        typeof(PlayerController).GetField("protectedUntil", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(player, 0f);
        Check(player.TryHit(8, false) && !player.TryHit(8, false) && player.Survival.Oxygen == oxygen - 8,
              "крылатка и пауза между ударами");
        var slot = Many<ModuleSlot>().First(s => !s.Definition.Interior);
        slot.SetPurchased(false);
        modules.OpenPurchase(slot);
        player.Pause();
        Check(player.Shopping && player.Paused && !modules.PurchaseCurrent(), "пауза закрывает ввод в покупку");
        player.Resume();
        Check(player.Shopping && One<UIWindowModule>().IsOpen, "возврат в покупку");
        player.Survival.ConsumeOxygen(200);
        player.Resume();
        Check(!player.Shopping && player.Paused && player.GameOver && !player.TryReturnToCockpit() &&
              !One<UIWindowModule>().IsOpen && One<UIWindowPause>().IsOpen && !slot.Previewing,
              "гибель в окне покупки, нет автоматического возврата");

    }
}
