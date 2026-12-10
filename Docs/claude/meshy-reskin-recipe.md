# Převázání kůže přes rig Meshy: postup pro ostatní bosse a nepřátele

Sepsáno 2026-12-08 po Katovi (v0.227.0 až v0.227.3). Uživatel: „zatím si sem jenom sepiš instrukce, co všechno bude
potřeba udělat u ostatních bossů a nepřátel, to budeme dělat zítra“. Cena 5 kreditů Meshy na postavu (zůstatek 548).
U každé postavy nahlásit cenu a zůstatek.

## Proč
Váhy kůže přenesené ze starého těla nesedí na nový model z TRELLIS: ruce jsou průhledné (kůže z trupu se táhne
za paží) a ohýbají se gumově vedle kloubů. Meshy udělá automatický rig humanoida, z něj vezmeme váhy i polohy kloubů.
Naše kostra, IK, SpringBones a testy zůstávají (Docs/claude/ai-models.md, bod 4).

## Pořadí (návrh)
1. **Řezník**: hotovo ve v0.228.0 (zůstatek 543). Poučení z něj je dole v části „Poučení z Řezníka“.
2. **Morový doktor**: hotovo ve v0.229.0 (zůstatek 538). Zbraně `PlagueDoctor Cane=cane Censer=censer`. Pozor,
   `ai_weapons.py` u něj běží asi 20 minut, protože se předělává síť přes voxely. Chodí jen na 7 až 13 m od hrdiny:
   na snímky chůze dát hrdinu asi 11 m daleko.
3. **Šašek**: hotovo ve v0.230.0 (zůstatek 533). Řetěz: `jester_ai_fit.py`, `ai_weapons.py -- Jester Marotte=marotte`,
   `jester_knife.py` (nůž má vlastní skript), `boss_fingers.py -- Jester`.
4. **Smrtka: rig Meshy nevyšel** (5 kreditů, 2026-12-09), zůstává na vlastním `reaper_ai_fit.py`. Meshy dal do
   široké kutny nohy, kosti `Hips` přidělil polovinu sítě až po hruď (125 000 z 250 000 vrcholů), `LeftArm` sahal
   přes střed těla na druhou stranu a `RightHand` až k rameni. Po fitu přes `ai_fit.py` (pokus `reaper_meshy_fit.py`,
   smazaný) visela na levé paži třináctkrát víc vrcholů než dřív. Vráceno, Smrtka zůstala jak byla. Na bledé střepy
   u jejích kostěných paží je potřeba jiná cesta (třeba vlastní váhy paží podle bledé barvy kosti, jako dnes, ale
   s plynulým přechodem do rukávu).
5. **Mnich se štítem**: `monk_ai_fit.py`, `ai_weapons.py -- ShieldMonk Shield=shield Flail=flailhandle
   FlailHead=flailhead` (asi 20 minut), `boss_fingers.py -- ShieldMonk`. Nohy z Meshy na `Hips`.
6. Nepřítel **Přízrak**: `wraith_ai_fit.py`, `boss_fingers.py -- Wraith` (zbraně nemá). Nohy z Meshy na `Hips`.
   **Oběšenec vypadl**: jeho kostra má jen Hips, Spine, Chest a Tatter, žádné kosti paží ani nohou, takže z rigu Meshy
   nemá co převzít.
7. **Ent** (v0.233.0, uživatel: „zkus Enta, když si správně řekneš, bude vědět, jak ho udělat“). Rig Meshy nebere
   popis, jen model a výšku, takže se mu „říká“ modelem. `ent_meshy_input.py` vyřízne z Enta postavu bez koruny
   (nohy, trup, paže s drápy, obličej do 7,36 m; listí a třísky pryč) do `ai/ent_meshy_in.glb`, výška 7,685 m. Rig
   pak vyšel čistě (paže, lokty i zápěstí uvnitř paží). Ve fitu: `meshy_box` (meze výřezu, aby rig seděl na místě),
   `meshy_only` (z Meshy jen `UpperArm`, `LowerArm`, `Hand`: kmenové nohy jsou u nás trup a „nohy“ rigu jsou kořeny
   u země), `meshy_far` (co Meshy neviděl, tedy koruna, má staré váhy), `meshy_tip` (konce drápů, 2,1–2,4 m od
   zápěstí). Kde měl starý model vrchol celý na paži, zůstane celý na paži z Meshy, pokud ho tam Meshy má aspoň
   z poloviny. Zbytek dostane váhy okolního povrchu (rozlitím po hranách sítě). První verze dávala zbytek hrudi,
   takže nohy a kořeny u země visely na hrudi a trhaly se. Řetěz: `ent_ai_fit.py`,
   `ai_weapons.py -- Ent RootSpike=rootspike!` (asi 20 minut). Prsty nemá.
   **Kontrola trhlin:** `ArtSource/weight_stretch.py -- <rig> <síť>` nastaví v Blenderu zkušební pózu (paže,
   hlava a hruď natočené) a spočítá hrany natažené víc než dvakrát, po místech a dvojicích kostí. Před převázáním 930, po něm 538.
   Asi 400 z nich byla stará trhlina `Head`/`Chest` uprostřed koruny nad obličejem: ostrůvky hrudi mezi větvemi
   hlavy, přenesené ze starého těla. Ve v0.234.0 ji opravila volba `height_blend` (podíl hlavy jen podle výšky,
   5,0 → 6,3 m) a zbylo 125 natažených hran.
   **Kořeny (v0.235.0):** nohy kořenů měly váhy ze starého těla jako mozaiku celých vrcholů (noha, nebo boky) a při
   chůzi se lámaly na jejích hranicích. Volba `root_blend` (r 0,9 m, pod 2,2 m, kontrast 15–60 %) dá každému vrcholu
   podíl nohy jako průměr okolí. Měří se `weight_stretch.py -- EntRig Ent walk` (krok přesně jako ve hře, `EntPose`):
   692 → 89 natažených hran. Snímky chůze dělá klip `TempReadmeMedia.M109_EntStride` (útoky odložené, Ent ujde 5,4 m).
   **Ramena a krk (v0.236.0):**
   - **Kloub ramene:** Meshy dal kloub ramene na horní okraj paže. Volba `bone_head` ho posune do středu průřezu paže u trupu a loket nechá.
   - **Šev vah:** `joint_blend` (koule R kolem kloubu, průměr do r, `smooth` kol po síti, `mid` doznění ke středu těla) vyhladí šev mezi vahami paže z Meshy a starým tělem.
   - **Zkušební pózy:** musí mít velikost jako ve hře: `weight_stretch.py pose=UpperArm.L:160,...` (švihy Enta −70° až 170°). Póza 26° šev neodhalila.
   - **Měření ve hře:** `TempReadmeMedia.M111_EntStretch` měří kůži přímo ve hře po stavech útoku. Před ním je třeba zapnout `isReadable` na FBX a potom ho zase vypnout.
   - **Pro další bosse:** zkontrolovat, kde má Meshy kloub ramene vůči průřezu paže.
   **Celé tělo (v0.237.0):**
   - **Měřit všechny stavy:** `TempReadmeMedia.M111_EntStretch` drží každý stav bosse tak, jak ho hra hraje, a pak 8 s boje. Vypíše natržené hrany po stavech a místech v klidové póze. Každý 6. snímek vypíše i pózy kostí (`poses.txt`), takže se dají přepočítat v Blenderu (scratchpad `ent_pose_diag.py`).
   - **Vyhlazení vah:** `smooth_all` (12 kol po síti přes celé tělo) srazil švy Enta z 1 274 na 84 hran.
   - **Víc vyhlazení škodí:** hra kreslí kůži lineárně a široká směs dvou kostí otočených o víc než 90° se zalomí. Při 40 kolech bylo 139 hran.
   - **Snímky ramen zblízka:** klip `M113_EntShoulders`.
   - **Telefon:** úroveň Mobile musí mít `skinWeights: 4`. Se 2 kostmi na bod se každé prolnutí vah ořízne zpátky do švu. `SkinnedMeshRenderer.quality` globální limit nepřebije.
Hrdina se nepřevazuje (má vlastní cestu, `hero_ai_fit.py` + mocap).

## Postup pro jednu postavu (`<jmeno>` = butcher, plague, …)
1. **Rig v Meshy** (5 kreditů), ze složky `ArtSource/ai`:
   `meshy rigging create --model-url <jmeno>_v1.glb --height-meters <výška> --async --format json --no-update-check`,
   pak `meshy rigging wait <id>` a stáhnout do `ArtSource/ai/meshy_<jmeno>/` (`rigged_character.glb`, `meta.json`).
   Výška = výška postavy v rigu (Kat 3,1 m). Surové soubory Meshy **necommitovat**.
2. **CFG v `ArtSource/<jmeno>_ai_fit.py`** podle `executioner_ai_fit.py`:
   - `"weights_glb": r"meshy_<jmeno>\rigged_character.glb"`;
   - `"bone_map"`: kosti Meshy → naše. Zkopírovat Katovu a ověřit názvy kostí v rigu postavy (Řezník/Doktor mají
     jiné kosti trupu? zkontrolovat výpis `MESHY {unmapped, …}` z běhu, nesmí zůstat nic důležitého nenamapované);
   - `"skirt"` jen tam, kde je sukně/plášť/zástěra (`core`, `out`, `top`, `full` v metrech, Kat 0.17/0.30/1.40/1.15).
     Postava musí mít houpající se řetězy `Tatter`, jinak plášť visí jen z boků.
3. **Blender řetěz** (Blender 5.3, `-b --python`), v tomto pořadí:
   1. `ArtSource/<jmeno>_ai_fit.py`
   2. `ArtSource/ai_weapons.py -- <Name> <Obj>=<item> …` (vrátí otexturované zbraně z TRELLIS; bez toho je zbraň
      černá a má starý tvar). Argumenty zbraní jsou v komentářích ve skriptu a v CHANGELOGu u dané postavy.
   3. `ArtSource/boss_fingers.py -- <Name>`
   Ve výpisu zkontrolovat `MESHY_JOINTS` (klouby z Meshy, odchylka od našich) a `stats` (počet vrcholů paže
   vázaných na trup má klesnout; u Kata z 2857 na 38).
4. **Unity:** reimport FBX + přestavba prefabu přes `LevelKitCatalog.Find("<Name>").build()` a `SaveAsPrefabAsset`.
5. **Kontrola vzhledu (povinná, před posláním uživateli):**
   - detailní záběry paží (od ramene po ruku) z boku i z 60°, v klidu a ve 4 stavech (klip `M83_ArmShots`
     v `TempReadmeMedia`, přepsat na danou postavu): ruce nesmí být průhledné ani gumově ohnuté;
   - celá postava ve všech pohybech (`M74_*Moves`), srovnání před/po vedle sebe;
   - sukně/plášť se při kroku nesmí dělit mezi nohy;
   - zbraň: vidět, ostří nikdy nahoru mezi údery (`HeldBlade.NoEdgeUp`), raději plochou ke kameře (`FaceView`),
     ne za nohou; zkontrolovat i první snímky nápřahů (předávání z ruky do ruky).
6. **Testy:** cílené PlayMode testy postavy (`<Name>PlayTests`) + `M82_BossLook`. Plné běhy až po schválení vzhledu.
7. **Commit:** jedna verze na postavu (CHANGELOG, Rozpracovano), poslat snímky před/po.

## Na co si dát pozor (poučení z Kata)
- `src.vertex_groups.clear()` v bloku MESHY už je v `ai_fit.py`: jinak se názvy skupin Meshy míchají do fitu.
- Klouby končetin se berou z rigu Meshy (už v `ai_fit.py`). S našimi klouby byla kůže o 18–23 cm vedle a ohýbala
  se gumově. Kosti, které rig Meshy nemá, zůstávají naše.
- Posun kloubů změní, kde zbraň v pěsti je: po přestavbě zkontrolovat držení zbraně (u Kata `KeepAxeInPlane`,
  `AxeDepth`, páka visící ruky na konci řevu). Řezník už `NoEdgeUp` má.
- **Postavy bez nohou** (Smrtka, Mnich, Oběšenec, Přízrak, `leg: ()`): Meshy rig humanoida předpokládá nohy. Rig
  možná nesedne; pak vzít z Meshy jen váhy trupu a paží (bone_map bez nohou) a kutnu nechat jako teď.
- Smrtka má vlastní `reaper_ai_fit.py`, blok `weights_glb` do něj bude potřeba přenést z `ai_fit.py`.
- Ent: strom, ne humanoid. Nejdřív se zeptat uživatele, jestli ho vůbec převazovat.
- Nikdy netvrdit „opraveno“ bez detailních záběrů paží (uživatel se zlobil u v0.227.0).

## Poučení z Řezníka (v0.228.0)
- **Klouby z Meshy zkontrolovat po stranách.** Rig Meshy nemusí být symetrický. Řezník měl levý loket 15 cm uvnitř
  paže a pravé koleno 37 cm za nohou. Kontrola: vykreslit klouby Meshy přes model (zepředu i z boku) a řezy sítí
  v jejich výšce. Špatný kloub se vezme zrcadlený z dobré strany: `"meshy_mirror": {"elbow": "R", "knee": "L"}`
  (klíč je kloub, hodnota je **dobrá** strana).
- **Váhy paží na trupu spočítat po stranách.** U Řezníka levá paže táhla 2700 vrcholů trupu a pravá 200. Pod
  podpažím pak byla blána kůže a při zvednutí paže střepy. Ve výpisu porovnat počet vrcholů s vahou paže, které jsou
  blíž trupu než paži. Když jedna strana výrazně vyčnívá, zrcadlit váhy paže z dobré strany:
  `"meshy_mirror_weights": "R"` (dobrá strana). Kloub paže zrcadlený z téže strany pak bere i výšku z ní (jinak
  se ohýbá jinde než jeho váhy).
- **Kroucení předloktí** nad 70° teď samo převezme rameno (do 80°) a zápěstí (do 60°) přes `BossRig.BalanceArmTwist`.
  Platí pro všechny bosse, nic se nenastavuje.
- **Zástěra** (visí jen vepředu): `skirt` s klíčem `front` (osa y v rigu, vpředu je −y, Řezník −0.30). Bez něj by se
  od stehen odvázaly i kalhoty.
- **Zapečené mocap klipy.** `MotionBaker.BakeCreature` (ukládá do `Art/Enemy/Motion/<boss>`) se peče při každé
  přestavbě prefabu. Klipy z `BossMocapBaker` ale ne: u Řezníka to jsou sek, švih a chůze. Po novém FBX je
  přepéct: `CrimsonVeil.EditorTools.BossMocapBaker.BakeButcher()`, pak prefab znovu.
  - **Import surových pohybů (v0.244.1):** surové pohyby bossů (`Art/Mocap/meshy/<boss>/<pohyb>/motion.fbx`) se pečou
    z obecného importu (Generic). `MotionBaker.KeepGeneric` ho před pečením sám vrátí a `HeroMocapBaker.ConfigureSources`
    je vynechá. Humanoidní jsou jen zdroje `BossMocapBaker` (Řezníkův sek, švih a chůze), protože se převádějí přes
    avatara. Mezi 2026-12-09 a v0.244.1 byly všechny humanoidní a přestavba prefabu tiše měnila pohyby bossů.
    Po přestavbě se vyplatí podívat na `git status Art/Enemy/Motion/`: změna jen v posledních desetinných místech je
    v pořádku.
- **Delší nebo kratší paže změní dráhu zbraně.** Po převázání pustit test ostří (`TheCleaversEdge_*` u Řezníka,
  obdobné testy u ostatních). Kde ostří nevedlo, pomohlo nastavit, jak zbraň v nápřahu visí (`AimHaft`).
- **Před/po snímky** udělat dřív, než se přepíše FBX. Jinak `git checkout --` FBX, nafotit a teprve pak fit.

## Poučení ze Šaška (v0.230.0)
- **Řetězy `Tatter`, které Meshy nemá** (cípy čepice, ocas, provazy): s vahami z Meshy by visely ztuha z rodičovské kosti.
  V CFG `"old_bones": ["Tatter."]` jim nechá váhy starého těla, ale jen v podílu, jakým Meshy váže vrchol na kost, ze
  které řetěz vyrůstá. Plášť přes nohy dál řeší `skirt` (Doktor).
- **Před commitem projít chůzi** (klip `WalkStills`): bodec ze stehna byl vidět jen při kroku, ne na snímcích paží.
- **Pomalé Unity:** když přenačtení skriptů trvá minuty a `run_tests` se odpojuje, spustit testy přes
  `TestRunnerApi.Execute` v `execute_code` (reflexí, `Filter.groupNames`) a čekat na změnu `TestResults.xml`.

## Poučení ze Smrtky, Mnicha a Přízraka (v0.231.0, v0.232.0)
- **Než se rig Meshy použije, spočítat jeho skupiny vah** (nejsilnější kost u každého vrcholu, rozsah x a z), skript
  `ArtSource/meshy_groups.py`: u Smrtky bylo hned vidět, že kost boků drží půl kutny a paže sahají přes tělo.
- **Postavy bez kostí nohou** (Mnich, Přízrak): v `bone_map` dát nohy z Meshy na `Hips`, plášť a cáry dál houpou
  řetězy `Tatter` přes `old_bones`.
- **Zápěstí Meshy bývá u manžety**, ne u dlaně: konec ruky (`tip` v CFG) změřit na síti (vrcholy s nejsilnější vahou
  na ruce nebo prstech, 99. percentil podél ruky), jinak se prsty ohýbají v půlce dlaně.
- **Nepřítel, ne boss:** snímky přes `Arena("spawn:<prefab>")` v `TempReadmeMedia` (nepřítel 4 m před hrdinou
  ve vyprázdněné Řezníkově místnosti); Přízrak má vlastní `M103_WraithStills` (stavy řídí jeho mozek).

## Odhad ceny
Hotovo: Řezník, Doktor, Šašek, Mnich, Přízrak, Ent a nevydařená Smrtka, 7 × 5 = 35 kreditů. Zůstatek 513.
Zbývá jen Smrtka jinou cestou (bez Meshy).
