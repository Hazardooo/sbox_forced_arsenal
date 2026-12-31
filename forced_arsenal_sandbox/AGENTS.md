# Forced Arsenal — стандарты качества, архитектуры и разработки

Инструкция для аддона `forced_arsenal_sandbox.sbproj` (пути ниже даны от каталога аддона).
**Главное правило качества:** любая новая или переделываемая модель по уровню детализации, PBR-текстурам, рукам, анимациям, иконкам и коду обязана быть **не ниже эталона АК-47** (`Source/Rifles/ak47.blend`, `ForcedAk47.csx`, `Assets/materials/forced_finish/ak47/`, `Assets/ui/weapons/ak47_icon.png`).

---

## 1. Состав пака и статус моделей

| Оружие | Класс скрипта | Категория | Глушитель | Прицел | Текущий уровень модели |
| --- | --- | --- | :---: | :---: | --- |
| АК-47 | `ForcedAk47 : ArsenalRifle` | Автомат | Нет | Нет | **Эталон** (Blender + PBR + 2-костная IK + HUD-иконка) |
| Glock-17 | `ForcedGlock17 : ArsenalPistol` | Пистолет | Нет | Нет | Blender + PBR + 2-костная IK + HUD-иконка |
| USP | `ForcedUsp : ArsenalPistol` | Пистолет | Да | Нет | Blender + PBR + 2-костная IK + HUD-иконка |
| Magnum | `ForcedMagnum : ArsenalPistol` | Револьвер | Нет | Нет | Blender + PBR + 2-костная IK + HUD-иконка |
| M16A4 | `ForcedM16A4 : ArsenalRifle` | Автомат | Да | Голограф | Legacy `MeshComponent` (перевести на стандарт АК-47) |
| AWP | `ForcedAwp : ArsenalRifle` | Снайперка | Да | Встроенная оптика | Legacy `MeshComponent` (перевести на стандарт АК-47) |
| UMP-45 | `ForcedUmp45 : ArsenalRifle` | ПП | Да | Голограф | Legacy `MeshComponent` (перевести на стандарт АК-47) |
| UZI | `ForcedUzi : ArsenalRifle` | ПП | Да | Нет | Legacy `MeshComponent` (перевести на стандарт АК-47) |
| P-12 | `ArsenalPump : ArsenalShotgun` | Помповый дробовик | Нет | Нет | Legacy `MeshComponent` (перевести на стандарт АК-47) |
| Мини-обрез | `ArsenalCoach : ArsenalShotgun` | Двустволка | Нет | Нет | Legacy `MeshComponent` (перевести на стандарт АК-47) |

---

## 2. Архитектура кода (SOLID, DRY, оптимизация)

Все скрипты лежат в `Assets/weapons/forced/*.csx`. **Нельзя** менять имена существующих классов компонентов и имена их `[Property]`/`[Sync]`-полей — на них завязаны `.prefab` и `.sent`.

### Слои и ответственность (SRP / LSP / OCP)

| Файл | Класс(ы) | Ответственность |
| --- | --- | --- |
| `ArsenalCore.csx` | `AttachmentSlot`, `ArsenalCurves`, `ArmIkConfig` | Константы слотов (`Optic = 1`, `Suppressor = 2`), единая библиотека кривых (`Ease`, `Pulse`, `Impulse`, `Settle`, `Mix`, `Turn`), пресеты 2-костной IK (`ArmIkConfig.StockLeft`, `StockRight`, снятые со штатной M4A1). |
| `ArsenalShadow.csx` | `LocalWeaponShadow` | Локальная тень от первого лица (`ShadowsOnly`). Автоматически собирает и `MeshComponent`, и `ModelRenderer` без проверок конкретных типов. |
| `ArsenalRig.csx` | `ArsenalRig` | Процедурная 2-костная аналитическая IK локтей (с плавным смещением плеч по `AimBlend`), распределение скрутки `twist0/1/2` (`20% / 65% / 100%`), контакт пальцев, перевод рендереров ViewModel в `OverlayLayer`. |
| `ArsenalWeapon.csx` | `ArsenalWeapon : IronSightsWeapon` | Единый базовый класс **всего** оружия пака: переключение режимов (`H`), осмотр (`DirectInspectKey`, `ShowInspectAmmo`, `FormatInspectReserve`), кеширование `BaseWeaponModel`, локомоция ViewModel, привязка `LocalWeaponShadow` и `ArsenalRig`. |
| `ArsenalRifle.csx` | `ArsenalRifle : ArsenalWeapon` | База для магазинных винтовок, ПП и снайперок: `Magazine`, `Bolt carrier`, 1-тиковая синхронизация скининга, двуручный хват, досылание затвора. |
| `ArsenalPistol.csx` | `ArsenalPistol : ArsenalWeapon` | База для пистолетов и револьверов: общий `LowerForReload`, `PoseGrip`, `FiringHand`, `GripFinger` и параметризованный wrist-recoil (`UseWristRecoil`, `SlideBackTime`, `RecoilPitchHip/Aim`, `MagPullShift`, `MagPivot`). |
| `ArsenalShotgun.csx` | `ArsenalShotgun : ArsenalWeapon` | База для дробовиков с отсечкой одиночного нажатия (`ArsenalPump`, `ArsenalCoach`). |
| `ArsenalMount.csx` | `ArsenalMount` | Установка/снятие модулей (прицел, глушитель) на ViewModel, WorldModel и Dropped. Автоматически переводит локальные модули в `OverlayLayer`. |
| `ArsenalPouch.csx` | `ArsenalPouch`, `ArsenalPickup` | Карман запасных модулей игрока (по 1 на слот) и подбор с земли. |
| `ArsenalInspect.csx` | `ArsenalInspect`, `ArsenalSlots` | Единая система осмотра на `C` и HUD оснащения для любого `ArsenalWeapon` без `is`-проверок конкретных пушек. |

### Правила чистого кода и особенности Breen (`.csx` в s&box)

1. **DRY:** никаких копий `Settle`, `Impulse`, `Ease`, `Pulse` или дублирования `PoseAction` в дочерних скриптах — параметризуй базовый класс (`ArsenalRifle`, `ArsenalPistol`, `ArsenalShotgun`) через виртуальные свойства.
2. **OCP:** никогда не добавляй `if (gun is ForcedX)` в `ArsenalInspect`, `ArsenalSlots`, `ArsenalMount` или `LocalWeaponShadow` — расширяй поведение виртуальными свойствами/методами на `ArsenalWeapon`.
3. **Оптимизация в `OnPreRender` / `OnUpdate`:** никаких `GetComponent`/`First` на каждый кадр — кешируй ссылки при смене `ViewModel` / `gunRoot` / `Owner` (пример: `cachedViewModel`, `weaponModel`, `cachedGun`, `cachedPouch`).
4. **OverlayLayer обязателен:** ViewModel-рендереры и навесные модули обязаны рендериться с `RenderOptions.Game = false; RenderOptions.Overlay = true;` (обеспечивается автоматически в `ArsenalWeapon` и `ArsenalMount`), иначе оружие будет проваливаться в стены и ломать совместимость с аддонами вроде `wall_ready`.
5. **Ограничения интерпретатора Breen (`.csx` — критично!):**
   - **Никаких `struct` и `abstract class` в `.csx`:** Breen поддерживает в общих `.csx`-модулях только `class` (обычные/sealed с `virtual`-методами) и `enum`.
   - **Никаких `protected` / `private` хелперов, вызываемых через иерархию наследования `.csx`:** все собственные методы и виртуальные свойства базовых классов (`ArsenalWeapon`, `ArsenalRifle`, `ArsenalPistol`, `ArsenalShotgun`) должны быть **`public`** (иначе Breen выбросит `Call '...' is unavailable on <Subclass> for these arguments` или `Function '...' is unavailable`). Модификатор `protected override` оставляй только у методов хостового `IronSightsWeapon` (`OnControl`, `OnPreRender`, `OnReloadStarted`, `OnHolstered`, `OnDisabled`, `WantsPrimaryAttack`, `UpdateBodyAnimations`).
   - **Никаких одноимённых локальных переменных** в разных вложенных блоках одного метода (`Local 'x' conflicts with a declaration`).
   - **Холодная проверка после правки базовых `.csx`:** если базовый `.csx` не скомпилировался с первого раза, дочерние скрипты могут остаться на старом байткоде. После правок базовых модулей проверяй `sbox-dev.log`, перезапускай Play Mode (`play_stop` → `play_start`) и прогоняй все пушки с проверкой `read_console` (уровень `Error`).

---

## 3. Стандарты 3D-моделирования (Blender, эталон АК-47)

### Пропорции и реальные габариты
- **1 м в Blender = 1 м реального мира.** Перед моделированием зафиксируй справочные ТТХ прототипа (длина, ширина ствольной коробки/затвора, диаметр ствола, наклон рукояти) и точную модификацию/поколение.
- **Запрет на «голые примитивы» и «LEGO-пропорции»:**
  - На всех жёстких гранях обязательны фаски (`Bevel`, 2–3 сегмента, 0.4–1.5 мм).
  - Цилиндры: 32–48 сегментов для крупных узлов (ствол, глушитель, оптика, барабан), 16–24 для мелких; `Shade Auto Smooth` + `Weighted Normal` (`Keep Sharp`).
  - Реальные вырезы вместо «приклеенных» кубов (окно выброса, шахта магазина, фаска дульного среза, вентиляция цевья, пазы насечек).
  - Чёткие физические зазоры (0.2–0.5 мм) между подвижными и неподвижными деталями.
- **Обязательная проверка геометрии до экспорта:**
  - Пройдись `bmesh`-скриптом по связным островкам (islands) каждой коллекции — убедись, что нет плавающих в воздухе деталей, дублей сетки, вывернутых нормалей или Z-fighting.
  - 70% детализации — на узлах, видимых в руках, в ADS и при осмотре (задник коробки/затвора, целик и мушка с контрастными точками, переводчик огня, штифты, окно выброса, маркировки).
  - Отрендери через коллекцию `Studio` минимум 4 ракурса: профиль слева, профиль справа, 3/4 сзади и крупный план прицельной линии (ADS). Камеры и свет держи в `Studio` (вне нумерованных экспортных коллекций), временные рендеры — вне `Assets`.

### UV, PBR-материалы и текстуры
- Никакой плоской однотонной заливки — для каждой модели своя чистая UV-развёртка и запечённый комплект PBR-карт в `Assets/materials/forced_finish/<оружие>/` (`2048×2048` для корпуса/затвора, `1024×1024` для мелких частей):
  - `*_c.tga` (Color): базовый тон + запечённый `AO` + деликатные потёртости на острых гранях + направленные волокна для дерева.
  - `*_r.tga` (Roughness): живая неоднородность (воронёная/фосфатированная сталь `0.25–0.45`, полимер `0.55–0.75`, дерево `0.35–0.55`, резина `0.75–0.90`).
  - `*_n.tga` (Normal): сглаженные фаски + микрофактура (стипплинг полимера, зерно металла, поры дерева).
- Упаковывай все текстуры внутрь `.blend` (`pack_all`). Проверяй, что **каждый** `.vmat` в проекте ссылается только на существующие `.tga`/`.png` (0 `compile failed` в консоли s&box).

### Экспорт FBX (DRY через `Source/export_common.py`)
- Не копируй цикл экспорта в новые папки — импортируй `collect_numbered_groups`, `export_group_fbx`, `metre_to_engine_matrix`, `strip_image_nodes` из [Source/export_common.py](file:///c:/Users/Pavel/IdeaProjects/forced_arsenal/forced_arsenal_sandbox/Source/export_common.py) (примеры: `Source/Rifles/export.py`, `Source/Sidearms/export.py`).
- Нумерованные верхнеуровневые коллекции (`01 ...` — `09 ...`), последнее слово имени коллекции задаёт суффикс `<оружие>_<часть>.fbx`.
- Пробный экспорт одного оружия в PowerShell из каталога аддона:

```powershell
$blender = 'C:\Program Files (x86)\Steam\steamapps\common\Blender\blender.exe'
$out = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString())
& $blender -b --factory-startup --python-exit-code 1 -P .\Source\Rifles\export.py -- $out ak47
if ($LASTEXITCODE -ne 0) { throw 'Ошибка экспорта Blender' }
Get-ChildItem -LiteralPath $out -Filter 'ak47_*.fbx' | Select-Object Name, Length
```

- Сохраняй существующие GUID объектов, компонентов и `.meta`, обновляй позиции `Muzzle`, `Eject` и креплений модулей под новую геометрию.

---

## 4. Руки, 2-костная IK и кинематика (эталон АК-47)

- **Никаких прямых «рук-палок»:** для всех новых и переделываемых винтовок/ПП/дробовиков включай **`public override bool UseElbowIk => true;`**.
  - Базовые параметры плеч и полюсов сгиба (`ArmIkConfig.StockLeft` / `StockRight`) сняты со штатной M4A1 (`L1 = 10.95"`, `L2 = 10.36"`, скрутка `twist0/1/2 = 20% / 65% / 100%`).
  - `ForearmIk` автоматически переводит плечи с камеры на фрейм оружия по `AimBlend` — это исключает неестественный боковой залом запястья при входе в ADS.
- **Масштаб руки и посадка (Viewmodel):**
  - В hip-fire держи `hand_L` на дистанции `~17.5–18.0"` от камеры (как у штатной M4A1, `HipPosition.x ≈ 13.0–13.5` для длинноствольного оружия), чтобы левая рука не казалась мелкой и тонкой.
  - Настраивай `SupportWrist`, `SupportPalm` (ориентир для винтовок: `Turn(-4.7f, -31.6f, 6.5f)`), `LeftThumbDirection` и `LeftFingerDirection` так, чтобы пальцы плотно обхватывали цевьё сбоку без зазоров и клиппинга, а в FPS-кадре кончики лишь слегка и естественно выглядывали у кромки цевья.
  - Обязательно проверяй посадку рук с **четырёх** точек: от первого лица (hip), в прицеле (ADS), и сбоку 3/4 слева и справа (проверка сгиба обоих локтей и контакта пальцев).
- **Кинематика и ракурс перезарядки:**
  - Запрещена линейная интерполяция: быстрые импульсы через `Impulse(...)`, возврат и гашение через `Settle(...)` или затухающую пружину (`Exp * Cos`), фазы с микропаузами через `Pulse(...)`.
  - **Ракурс перезарядки (`ReloadOffset`, `ReloadAngles`):** не поднимай оружие в центр неба, оголяя руки — держи перезарядку ближе к нижней правой границе экрана (ориентир АК-47: `ReloadOffset = (1.1f, -1.15f, -0.55f)`, `ReloadAngles = (4f, 7f, 14f)`), чтобы движение читалось тактильно, но не акцентировало внимание на стыках процедурных кистей.
  - **Точки вращения:** отдача вращается вокруг плеча (винтовки) или правого запястья (пистолеты), затвор ходит строго по оси ствола, барабан — вокруг оси экстрактора.
  - **Осмотр на `C`:** единый для всего пака (как у Glock-17 и АК-47) — плавный поворот к камере на `35–50°`, удержание ракурса с лёгким дыханием пока зажата `C`, плавный возврат из любой точки при отпускании.

---

## 5. Иконка инвентаря (HUD) и превью в меню Q

Каждое оружие обязано иметь **обе** иконки:
1. **HUD-иконка в верхней панели инвентаря (`DisplayIcon` в `<оружие>.prefab`):**
   - Файл `Assets/ui/weapons/<оружие>_icon.png`, размер **`512×256` RGBA**, чистый белый (`RGB = 255,255,255`) с маской в альфа-канале: чёткий белый внешний контур + контрастные механические рёбра и блики на прозрачном фоне, ствол смотрит **влево** (в точном стиле штатной `ui/weapons/ar_4_icon.png`, эталон — `Assets/ui/weapons/ak47_icon.png`).
   - Прописывается в `DisplayIcon` компонента оружия в `Assets/weapons/forced/<оружие>.prefab` (`"$compiler": "texture"`, `"$source": "imagefile"`, `"FormatOverride": "RGBA8888"`).
2. **Миниатюра в меню Q (`thumb:weapons/forced/<оружие>.sent`):**
   - После компиляции `.vmdl`/`.vmat`/`.prefab` обязательно проверь превью в `testing_scene` или через `sbox-cli`. Если в кэше осталась чёрно-красная/фиолетовая шахматка — пересобери кэш через `ResourceLibrary.RebuildThumbnailAsync("weapons/forced/<оружие>.sent")`.

---

## 6. Чек-лист проверки результата (s&box + `sbox-cli`)

1. **Blender:** проверь реальные ТТХ, отсутствие лишних островков сетки, 4 контрольных рендера и HUD-иконку `512×256`.
2. **Подключение к s&box Editor (`sbox-cli`):**
   - Используй навык `sbox`: `& "$env:FACEPUNCH_ENGINE\bin\managed\sbox-cli.exe" --list`. Если редактор открыт — подключайся через `--connect <pid>`.
   - Пересобери изменённые `.vmdl`, `.vmat`, `.prefab`, `.sent` через `asset_compile` (`full: true`) и проверь `asset_files` (`UnresolvedReferences: []`).
   - Проверь `editor_status` (`LastCompileSucceeded: true`, `LastCompileErrors: 0`) и `read_console` (`minimumLevel: "Warn"` — 0 ошибок компиляции материалов и 0 исключений Breen).
3. **Проверка в игре (`Assets/scenes/testing_scene.scene`, Q → Оружие → Все):**
   - Экипируй оружие и проверь через `camera_screenshot` (или лично):
     - вид от бедра (масштаб рук, скрутка запястья, аккуратное выглядывание кончиков пальцев);
     - вид в ADS (ровная прицельная линия, нет залома левого запястья);
     - вид сбоку 3/4 слева и справа (естественный сгиб обоих локтей, плотный контакт пальцев с цевьём и рукоятью);
     - стрельба, пустая и тактическая перезарядка (закрытый ракурс у края кадра), осмотр на `C` ≥ 10 с, модули (если поддерживаются);
     - проверка вплотную к стене (оружие и руки в `OverlayLayer`, не клипаются в стену с `wall_ready`);
     - иконка в меню Q (без error-шахматки) и HUD-иконка в верхней панели слотов.
4. В отчёте дай ссылки на `.blend`, изменённые скрипты/ресурсы, приложи контрольные скриншоты и честно укажи, что проверено в Blender и в живом s&box Editor.
