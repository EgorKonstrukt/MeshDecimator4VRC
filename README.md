# VRChat Mesh Decimator

Уменьшает число треугольников аватара **прямо в Unity**, без Blender.
FBX-файлы не трогаются: упрощаются **копии** мешей (`*_Decimated.asset`),
поэтому сглаживание, скиннинг, блендшейпы, материалы и UV остаются целыми.
Внутри — quadric-упрощатель UnityMeshSimplifier (MIT, уже включён в пакет).

In-Editor quadric mesh decimation for VRChat avatars. No Blender needed.
FBX files stay untouched: only mesh **copies** (`*_Decimated.asset`) are
simplified, so shading, skinning, blendshapes, materials and UVs survive.
Powered by UnityMeshSimplifier (MIT, bundled).

## Установка / Installation

### Через VRC Creator Companion / Via VCC (для чайников / for beginners)

1. Открой **VRChat Creator Companion → Settings → Packages**.
   Open **VRChat Creator Companion → Settings → Packages**.
2. Нажми **Add Repository** и вставь URL листинга / press **Add Repository**
   and paste the listing URL:
   `https://raw.githubusercontent.com/YOUR_GITHUB_USER/MeshDecimator4VRC/main/Docs/listing.json`
   (после первой публикации замени `YOUR_GITHUB_USER` на свой ник —
   см. `Docs/RELEASE-CHECKLIST.md` /
   after first publish replace `YOUR_GITHUB_USER` with your name —
   see `Docs/RELEASE-CHECKLIST.md`)
3. Открой проект → **Manage Project** → **VRChat Mesh Decimator** → **Install**.
   Open your project → **Manage Project** → **VRChat Mesh Decimator** → **Install**.
4. В Unity: меню **Tools → VRChat Mesh Decimator**. Переключатель **RU/EN**
   справа вверху окна. / In Unity: **Tools → VRChat Mesh Decimator** menu.
   **RU/EN** switch at the top-right of the window.

### Вручную / Manual

Скопируй папки `Runtime` и `Editor` из репозитория в `Assets` своего проекта.
Нужен Unity 2022.3+. / Copy the `Runtime` and `Editor` folders into your
project's `Assets`. Requires Unity 2022.3+.

## Как пользоваться / How to use

1. В сцене выбери **корень аватара**, в окне нажми **«Сканировать»** —
   увидишь все меши: треугольники, шейпы, слайдер качества.
   Select the **avatar root** in the scene, press **Scan** — you'll see
   every mesh: triangles, blendshapes, quality slider.
2. Выставь качество (пресеты: Легко 0.95 / Средне 0.90 / Сильно 0.80)
   или введи цель в треугольниках и жми **«Авто-подбор под цель»**.
   Set quality (presets: Light 0.95 / Balanced 0.90 / Aggressive 0.80)
   or enter a triangle target and press **Auto-fit to target**.
3. Жми **«Оптимизировать»** (редактор подвиснет на пару минут —
   это нормально, особенно с сотнями блендшейпов).
   Press **Optimize** (the Editor will freeze for a couple of minutes —
   normal, especially with hundreds of blendshapes).
4. Проверь аватара в сцене и цифры в **VRChat SDK**.
   Check the avatar in the scene and the numbers in the **VRChat SDK**.
5. Не понравилось — **«Откатить»** вернёт оригинальные меши.
   Don't like it — **Revert** brings the original meshes back.

## FAQ

- **Это испортит FBX? / Will it break my FBX?**
  Нет. Оригиналы не меняются вообще. / No. Originals are never modified.
- **Блендшейпы/кости/материалы сохранятся? / Are blendshapes/bones/materials kept?**
  Да, упрощатель переносит их на новую топологию; отчёт о числе шейпов
  виден в консоли. / Yes, the simplifier carries them over to the new
  topology; shape counts are logged to the Console.
- **Сколько резать? / How much to cut?**
  Ориентир для PC: ≤ 70000 треугольников суммарно по включённым рендерам.
  Окно само считает прогноз до/после. / PC rule of thumb: ≤ 70000 triangles
  total across enabled renderers. The window forecasts before/after itself.
- **Всё равно не влезает? / Still over budget?**
  Отключи мелкие меши из списка или убавь качество самым «толстым» мешам
  (обычно тело). / Exclude small meshes from the list or lower quality on
  the biggest ones (usually the body).

## Проверено на / Tested on

Druffle-аватар (77014 → 68262 tris): Body 55670→49546,
Sweats 7192→5968, Hoodie 12752→11348. Шейпы 352/16/10 и субмеши целы.

Druffle avatar (77014 → 68262 tris): Body 55670→49546,
Sweats 7192→5968, Hoodie 12752→11348. Blendshapes 352/16/10 and submeshes intact.
