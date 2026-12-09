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
7. **Ent** (`ent_ai_fit.py`, strom): automatický rig humanoida na něm nejspíš selže. Zkusit až nakonec, nebo vynechat.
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
Hotovo: Řezník, Doktor, Šašek, Mnich, Přízrak a nevydařená Smrtka, 6 × 5 = 30 kreditů. Zůstatek 518. Zbývá jen Ent
(5 kreditů, nejdřív se zeptat).
