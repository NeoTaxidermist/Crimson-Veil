# Převázání kůže přes rig Meshy: postup pro ostatní bosse a nepřátele

Sepsáno 2026-12-08 po Katovi (v0.227.0 až v0.227.3). Uživatel: „zatím si sem jenom sepiš instrukce, co všechno bude
potřeba udělat u ostatních bossů a nepřátel, to budeme dělat zítra“. Cena 5 kreditů Meshy na postavu (zůstatek 548).
U každé postavy nahlásit cenu a zůstatek.

## Proč
Váhy kůže přenesené ze starého těla nesedí na nový model z TRELLIS: ruce jsou průhledné (kůže z trupu se táhne
za paží) a ohýbají se gumově vedle kloubů. Meshy udělá automatický rig humanoida, z něj vezmeme váhy i polohy kloubů.
Naše kostra, IK, SpringBones a testy zůstávají (Docs/claude/ai-models.md, bod 4).

## Pořadí (návrh)
1. **Řezník** (`butcher_ai_fit.py`, sekáček, hák, maso). Nejpodobnější Katovi, má i zástěru jako sukni.
2. **Morový doktor** (`plague_ai_fit.py`, hůl, kadidelnice). Dlouhý plášť = nastavení `skirt`.
3. **Šašek** (`jester_ai_fit.py`, nůž, žezlo).
4. **Smrtka** (`reaper_ai_fit.py`, vlastní skript, ne `ai_fit.py`; kosa). Kutna bez nohou, viz rizika.
5. **Mnich se štítem** (`monk_ai_fit.py`, `leg: ()`, štít, cep s článkami).
6. Nepřátelé **Oběšenec** (`hanged_ai_fit.py`, `leg: ()`) a **Přízrak** (`wraith_ai_fit.py`, `leg: ()`).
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

## Odhad ceny
7 postav × 5 kreditů = 35 kreditů (bez Enta 30). Zbývá 548.
