# Modely z AI: ChatGPT → TRELLIS.2 → kostra ve hře

Postup, kterým od 2026-12-01 vznikají postavy a předměty (smrtka, řezník … bludička, zbraně, kořeny enta). Platí na obou
počítačích stejně. Uživatel chce, aby **obrázky i modely držely stejný soudržný styl** („u žádosti jak pro obrázky, tak
pro modely udržet stejný koherentní styl“), proto se zadání píšou podle šablon níže a nevymýšlí se znovu.

## 0. Pravidla uživatele
- **Každý koncept z ChatGPT nejdřív poslat uživateli ke schválení** (SendUserFile), teprve pak TRELLIS. Více konceptů
  posílat najednou („pošli mi všechny koncepty naráz“).
- Hugging Face PRO je placený na měsíc od 2026-12-01: **na konci měsíce uživateli připomenout zrušení**. Nikdy nekupovat
  kredity, nezapínat placený hardware ani endpointy.
- Hesla a tokeny zadává jen uživatel.

## 1. Jednou na počítači
1. `powershell -ExecutionPolicy Bypass -File Tools\trellis\setup.ps1`: prostředí `Tools\trellis\.venv` s `gradio_client`
   (mimo git) a kontrola tokenu.
2. **Token:** uživatel si na https://huggingface.co/settings/tokens vytvoří token (Read) na účtu s PRO a uloží ho sám:
   `setx HF_TOKEN <token>`, pak restartuje aplikaci Claude. Do chatu se token nepíše.
3. **Chrome:** rozšíření Claude in Chrome. Uživatel je v něm přihlášený do ChatGPT (Plus) a do Hugging Face. Na chatgpt.com
   povolí vícenásobné stahování (`chrome://settings/content/automaticDownloads` → Přidat → `https://chatgpt.com`).
4. Blender 5.3 (`C:\Program Files\Blender Foundation\Blender 5.3\blender.exe`) a uv: viz `Docs/NovyPocitac.md`.

## 2. Koncept v ChatGPT (soudržný styl)
- Pracuje se v konverzaci „Create Character Model Sheet“. V nové konverzaci se **vždy nejdřív přiloží stylové reference**
  (přes `file_upload` do skrytého inputu „Přiložit fotky“): `ArtSource/ref/key_art.png` a `ArtSource/ref/reaper_turnaround.png`.
  K tomu podle typu jeden schválený list stejného druhu (postava: `butcher_turnaround.png`, předmět:
  `ArtSource/ref/weapons/axe_scythe.png`).
- **Stylový blok** se vkládá doslova do každého zadání postavy (mění se jen popis postavy):

  > Create an image: a professional AAA game character turnaround model sheet for building a 3D model, in exactly the same
  > sheet format and style as the attached Grim Reaper sheet and the ink look of the attached key art. Three full-body
  > views side by side at the same scale: front, side (profile) and back. Plain flat light grey background, even soft
  > studio lighting, no shadows on the floor, no scenery, no text or labels, no weapons in hands. Character: **[JMÉNO a
  > výška]**, standing in a relaxed A-pose (arms about 30 degrees away from the body, hands open with fingers visible,
  > legs slightly apart). **[POPIS]**. Dark greyscale palette with readable forms and folds (not a pure black silhouette),
  > crimson only on **[KARMÍNOVÉ DETAILY]**. **[NÁLADA, 2–3 slova]**. High detail, clean edges, game-ready concept art.

- **Předměty** (zbraně, rekvizity), list s více předměty vedle sebe:

  > Same ink style and palette, plain flat light grey background, even soft studio lighting, no hands, no characters, no
  > text. Show each item alone, whole, lying flat facing the viewer (front view, blade or face fully visible), side by side
  > in a row with wide empty space between the items so they do not overlap. **[POPIS PŘEDMĚTŮ s rozměry]**. Dark greyscale
  > metal and wood with readable wear, crimson only on **[…]**. High detail, clean edges, game-ready concept art.

- **Poučení:**
  - TRELLIS vidí jen pohled zepředu. Co má mít objem do hloubky (koruna enta), musí být v zadání výslovně („spread in ALL
    directions … the side view must show …“), jinak vyjde placaté.
  - Tenká lana a řetězy TRELLIS láme. Oprátky se proto dělají v Blenderu (`ai_fit.py`, volba `nooses`), ne v obrázku.
  - Doslovné znaky smrti (oběšenec) ChatGPT odmítne, mírnější verze projde.
- **Stažení obrázku:** v konzoli stránky (`javascript_tool`) najít `img` v posledním obrázku (`document.elementsFromPoint`
  na jeho místě) a stáhnout ho přes `fetch(img.src)` → blob → `<a download>`. Soubor přistane v `Downloads`, přesunout ho
  do `ArtSource/ref/<jméno>_turnaround.png`, předměty do `ArtSource/ref/weapons/<list>.png`.

## 3. TRELLIS.2 (pevné nastavení = stejný styl modelů)
1. Pohled zepředu: `blender -b --python Tools/trellis/crop_front.py -- <jméno>`. Předměty: `crop_items.py` (tabulka
   `SHEETS`: list → předměty zleva doprava). Výsledek je v `Tools/trellis/work/` (mimo git).
2. `powershell -File Tools\trellis\batch.ps1 -Names <jméno>,<jméno>` → `ArtSource/ai/<jméno>_v1.glb`. Nastavení je pro
   všechny stejné: rozlišení 1024, decimace 300 000, seed 0. Neměnit, jinak se modely budou lišit stylem detailu.
   Jeden model zabere asi minutu GPU, s PRO se denně vejde asi 25–40 modelů.
3. Náhled: `blender -b --python Tools/trellis/sheet.py -- <jméno>` → `ArtSource/ai/<jméno>_v1_sheet.png`.

## 4. Posazení do hry (pevný postup = stejný vzhled ve hře)
- **Lidské postavy:** `ArtSource/<jméno>_ai_fit.py` (nastavení) + `ArtSource/ai_fit.py`.
  1. `blender -b --python ArtSource/<jméno>_ai_fit.py -- measure` vyrenderuje mřížku zepředu i z boku
     (`ArtSource/ai/<jméno>_measure_*.png`).
  2. Klouby (rameno, loket, zápěstí, konečky, koleno, kotník) se měří **zepředu i z boku**. Bez boku ent ztratil předloktí.
  3. Fit a export. Pak **kontrola v Blenderu s pohnutými pažemi** (nic se nesmí trhat ani vznášet), volby `stick_pieces`,
     `shoulder_blend`, `limb_whole`, `arm_r` podle potřeby.
- **Zvířata z pevných dílů:** `ArtSource/ai_parts.py -- crow|moth|crawler|wisp`.
- **Předměty do pěstí:** `ArtSource/ai_weapons.py -- <Jméno> Objekt=předmět`. `!` za předmětem obrátí jeho hlavu (kořeny enta).
- **Vzhled ve hře:** textura modelu jde pod tuš (`LevelKitMaterials.CreatureAlbedo`, materiály `<Jméno>Body` a
  `<Jméno>BodyCrimson`, textury `Art/Enemy/<Jméno>[<Předmět>]Albedo.png`). Karmín je jen na souvislých červených místech,
  oči svítí (`WraithEyes`). Z textury se bere jen světlo a stín (`_AlbedoInk` 1, `LevelKitMaterials.AlbedoInk`),
  karmínové sloty (`BodyCrimson`) mají 0. Barvy textury (hnědá pleť, šedý kámen) rozbíjely temný, skoro siluetový
  vzhled (uživatel, v0.192.0).
- **V Unity:**
  1. Ověřit, že neběží hra.
  2. `refresh_unity`, přestavět prefab přes `LevelKitCatalog.Find(id).build()` + `PrefabUtility.SaveAsPrefabAsset`.
  3. Snímky z místnosti bosse (dočasný test `TempBossShots`, necommitovat).
  4. Testy (EditMode celý, PlayMode dotčené třídy).
