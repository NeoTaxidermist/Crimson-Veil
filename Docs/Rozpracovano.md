# Rozpracováno – předávka mezi počítači

Vývoj běží na dvou počítačích (**Lenovo** = hlavní, RTX 2060; **DELL** = Latitude 5421, Intel UHD). Na každém je stálá session „Crimson Veil – Lenovo“ / „Crimson Veil – DELL“. Uživatel z telefonu vybírá, kde se pracuje, a **musí jít kdykoli pokračovat na druhém počítači**. Druhá session nevidí naši konverzaci, zná jen tento soubor a git.

**Pravidla předávky (pro Claude):**
- **Na začátku session** hook `Tools/session-start.ps1` sám stáhne změny a předá ti tento soubor (bez těchto pravidel) a přehled backlogu. **Při každé zprávě uživatele** udělá totéž, ale jen když druhý počítač mezitím něco pushnul (`-OnPrompt`). Přečti i poznámky v `Docs/claude/`, které se týkají úkolu. Zapiš do „Teď pracuje“, že pracuješ na tomto počítači.
- **Průběžně, po každém dokončeném kroku** (ne až na konci dne): aktualizuj svou sekci v „Poslední session“, commitni s verzí a pushni. Uživatel může přejít na druhý počítač kdykoli, i bez ohlášení.
- Do „Poslední session“ piš konkrétně, aby druhá session mohla rovnou navázat: o čem jsme mluvili, co uživatel chtěl, co je hotové, co ne a proč, co je rozdělané (soubory, stav), rozhodnutí uživatele a přesný další krok. Starší body, které už neplatí, mazej. Trvalé poznatky patří do `Docs/claude/`.
- Necommitnutou práci na konci odpovědi nenechávej. Pokud to opravdu nejde (testy neprošly, čeká se na uživatele), napiš do své sekce, co je rozdělané a v jakém stavu.
- Nepracuj, pokud tu stojí, že druhý počítač má rozdělanou necommitnutou práci. Zeptej se uživatele.

## Teď pracuje
**Lenovo** (session „Crimson Veil – Lenovo“) od 2026-12-01, převzalo po v0.172.0 (uživatel: „převezmi práci“). DELL je volný. **Pracuje se na větvi `newCombat`** (uživatel: „teď potřebujeme novou branch newCombat“), založené z `main` na v0.194.4 a pushnuté na GitHub. 2026-12-03 uživatel: „jdeme všechno zamergovat do mainu, obě branche, a pak už je nebudeme potřebovat“. `main` je posunutý na v0.194.3 (fast-forward, `newVeil` obsahovala i celou `newFeatures`). Větve `newVeil` a `newFeatures` uživatel smaže sám později (mně smazání zamítla kontrola oprávnění).

## Poslední session

### Lenovo – 2026-12-03 (session „Crimson Veil – Lenovo“), větev `newCombat`: nový boj
- **Zadání uživatele** (poslal video z Lost Crown): „vidíš, jak je ten kombat hezky aliňovaný, jeho pohyb je predikovatelný, je rychlý a nechává za sebou stopu útoku. A teprve když se opakovaně mačká stejný útok, tak trochu kombí. Každý útok má jasně ukázaný zásah a to pole toho zásahu. Tohle přesně musíme dosáhnout. Pohyb mi přijde dobrý, ale combat je takový nemastný neslaný.“
- **Rozbor ukázky:** nápřah asi 0,1 s. Hned v dalším okamžiku je vidět celý oblouk zásahu jako velký srpek (šířka 1,2–1,5 výšky hrdiny, od hlavy po zem před ním). Srpek do 0,2 s zúží, do 0,3 s zmizí. Při útoku hrdina silně vyrazí dopředu a pak drží hluboký dokončovací postoj 0,3–0,6 s. Každý útok má jiný oblouk: shora dopředu, zespodu nahoru, otočka 360°, výpad ve vzduchu, dopad. Kombo jsou jen 2–3 seky při opakování stejného tlačítka.
- **Náš meč dnes** (srovnání `boj_reference_vs_hra.png` poslané uživateli):
  - stopa zásahu chybí úplně, při zásahu je jen čárka 0,14 s;
  - po seku zůstane čepel natažená k nepříteli asi 0,5 s, jako klacek (`Linger` 0,25 + zotavení);
  - nápřah jde dolů za tělo;
  - chybí hluboký dokončovací postoj;
  - zásah se počítá ze simulované stuhy, takže pole zásahu není vidět ani dané předem.
- **Uživatel plán schválil („udělej to“). Kombo jen opakováním a silnější zásah ale „zatím ne, sílu a kombo vyřešíme později“.**
- **v0.195.0 (meč):**
  - **Tempo:** rychlý nápřah, sek za 0,1 s, držený dokončovací postoj. Řídí ho `VeilWeaponPose.PoseTime`, který čas přemapuje na staré pózy.
  - **Oblouk:** pevný oblouk čepele `SwordArc` (120° → −30°).
  - **Srpek:** srpek tuše `SlashTrail` a stínovač `SlashInk` ze stejných poloh čepele jako zásah.
  - **Nahrávky:** `sek60b.png` a `sek_vzduch.png` ve scratchpadu, klip `TempReadmeMedia.M30_SwordCut` v 60 fps.
  - **Co ještě nesedí s ukázkou:**
    - Srpek je bledší a méně výrazný než bílý oblouk v ukázce.
    - Z volné šály se meč nejdřív musí utvořit (asi 0,1 s navíc).
    - Po návratu stráž drží čepel vodorovně k nepříteli.
    - Ostatní zbraně (kopí, bič, štít) ještě srpek ani pevný oblouk nemají.
- **v0.196.0:** uživatel chtěl tenčí srpek a víc srpků z různých míst čepele („ať to dělá hezký oblouk“) a všechny útoky rychlejší jako v Lost Crown.
  - **Srpky:** teď jsou to čtyři tenké soustředné tahy (`SlashTrail.Strokes`).
  - **Tempo:** kopí a štít mají tempo jako meč (`VeilWeaponPose.Paced`) a zotavení je kratší.
  - **Bič:** tempo nechané, protože prásknutí je časované v sekundách.
  - **Nahrávka:** `sek60c.png`.
  - **Ještě nesedí:** kopí ani bič nemají vlastní stopu. Mezi seky drží stráž čepel vodorovně k nepříteli.
- **v0.196.1 (uživatel: „Doladit sek mečem“):** stráž meče je šikmo dolů a dopředu (`VeilWeaponPose.SwordGuard` −40°, `swordGuard` ve `VeilController`), už ne vodorovný klacek. Test ukazuje −38°. Nahrávky jsou `sek60d.png`, `sek60d_po.png`, `kombo_straz.png` a `sek_straz.mp4` (poslané uživateli). Cílené testy prošly: EditMode 77 ze 77, PlayMode 77 ze 78 plus nový test zvlášť. Ten jeden pád byl první verze nového testu v CombatFeel, kde testovací tělo nemá ruku, a proto je test přesunutý do HeroMoveSet.
  - **Ještě nesedí:**
    - Meč se ze šály tvoří asi o 0,1 s déle.
    - Výpad v dokončení je mělčí než v ukázce.
    - Kopí a bič nemají stopu.
- **v0.197.0 (uživatel: „ano, udělej to oboje“):**
  - **Hluboký výpad:** sek mečem končí hlubokým drženým výpadem (`HeroAttackChoreography.SwordStance`). Hlava klesne o 23 cm a dole zůstane 0,3 s.
  - **Mocap:** v drženém postoji mocap ustoupí (`HeroMocap.SwordStanceYield` 0,65). Bez toho výšku boků přebil mocap a srovnání chodidel s podlahou.
  - **Výpad dopředu:** 8 m/s.
  - **Tvoření meče:** meč se tvoří za 0,08 s (`VeilTransform.SwordFormTime`).
  - **Nahrávky:** `sek60f.png`, `postoj_pred_ted.png`, `sek_vypad.mp4` (poslané uživateli).
  - **Test bodnutí z přikrčení:** limit je 0,4 m, měří se jen hotová čepel.
  - **Ještě nesedí:**
    - Kopí a bič nemají stopu.
    - Kombo opakováním a silnější zásah jsou odložené uživatelem.
- **v0.198.0 (uživatel: „Stopa kopí a biče“):**
  - **Co přibylo:** kopí a bič nechávají tahy tuše po dráze špičky (`SlashTrail.Mode.Path`).
  - **Nahrávky:** nový klip `TempReadmeMedia.M31_SpearAndWhip` (kopi, bic60, 60 fps). Výstupy `kopi60.png`, `bic60.png`, `stopy_zoom.png`, `kopi_stopa.mp4`, `bic_stopa.mp4` dostal uživatel.
  - **Testy:** PlayMode CombatFeel, Casting, HitFeel a Combat prošly 45 ze 45.
  - **Ještě nesedí:**
    - Spodní tah kopí začíná u boku hrdiny, protože dráha začíná ještě u staženého kopí.
    - Štít stopu nemá.
    - Kombo opakováním a silnější zásah jsou odložené uživatelem.
- **v0.199.0 (uživatel: „Pokračuj“ = kombo opakováním a silnější zásah podle jeho dřívějšího zadání):**
  - **Kombo:** pokračuje jen se stejnou zbraní (`VeilCombo`), jiná zbraň začne nové.
  - **Meč:** má tři oblouky (`VeilWeaponPose.SwordArcs`): shora dolů, zespodu nahoru a otočku 360°.
  - **Silnější zásah:** nepřítel odletí ve směru čepele. Závěrečný úder ho vyhodí a srazí k zemi (`DamageInfo.floors`, `Enemy.Floored`, `EnemyBrain.OnFloored`, `EnemyAnimator.FallOver`).
  - **Kopí:** boční tahy kopí začínají dál od těla.
  - **Nahrávky:** klip `TempReadmeMedia.M32_SwordChain` (kombo_mec) → `kombo_mec_3.png` a `kombo_mec.mp4`, uživatel je dostal.
  - **Testy:** EditMode cílené prošly a PlayMode CombatFeel, Casting, HitFeel, Combat a HeroMoveSet prošly 80 z 80.
  - **Ještě nesedí:**
    - Sražený přízrak leží kousek nad zemí, protože se vznáší.
    - Pád umí jen `Enemy`. Ostatní nepřátelé a bossové dostanou jen odhoz.
    - Stopa kopí po opravě není zkontrolovaná nahrávkou.
    - Základní přízrak (3 životy) třetí sek zabije, takže místo pádu se rozpadá v letu.
- **v0.200.0 (uživatel: „Pokračuj“):**
  - **Přízrak:** leží 1 s až od dopadu. Dřív vstával zrovna ve chvíli, kdy dopadl, proto „ležel nad zemí“.
  - **Ostatní tvoři:** pád mají v `CreatureBase`. Poletí, spadnou na zem a leží, mezitím nedělají nic. Bossové (`IBoss`) nepadají.
  - **Nahrávky:** `kombo_mec2.mp4`, `pad_mury.mp4` a `kopi60b.png` uživatel dostal.
  - **Stopa kopí:** je ověřená, boční tahy už nezačínají u boku hrdiny.
  - **Testy:** PlayMode CombatFeel, HitFeel, Combat, HeroMoveSet a Creature prošly 65 z 65.
  - **Ještě nesedí:**
    - Můra po zásahu uletí z dosahu, takže kombo mečem na ni nedopadne celé. Pád můry je proto v nahrávce vyvolaný přímo skriptem.
    - Létající tvor po pádu vzlétne zpátky na místo za 0,3 s, což působí rychle.
    - Pád tvora je jen kresba, jeho tělo pro zásahy zůstává na místě.
- **v0.201.0 (uživatel: „Pokračuj“ = kombo pro kopí a bič):**
  - **Kopí:** rovně, zdola nahoru, shora dolů s dosahem 1,35×.
  - **Bič:** přes hlavu, spodem, velký oblouk přes hlavu dolů.
  - **Kód:** `VeilWeaponPose.SpearTurn`, `SpearReach`, `WhipLashes`, `VeilController.ChainStep` a `ChainWritten`.
  - **Nahrávky:** klip `TempReadmeMedia.M33_SpearAndWhipChains` → `kombo_kopi.mp4`, `kombo_bic.mp4` (uživatel je dostal). Kopí i bič udělají tři kroky a třetí přízraka srazí.
  - **Testy:**
    - EditMode: VeilWeaponMotion, VeilCombo a HeroPoseSolver prošly 54 z 54.
    - PlayMode: CombatFeel, Casting, HitFeel, Combat a HeroMoveSet prošly 81 z 81. GrappleSwing, LedgeHold a VeilSmoothness prošly 20 z 20.
  - **Ještě nesedí:**
    - Při závěrečném úderu kopím se ratiště u ruky na okamžik mírně ohne a hrot po bodnutí míří trochu dolů, protože látka kopí nestíhá rychlý pohyb shora.
    - Otočka kopím kolem středu nefungovala: ratiště se zlomilo do „V“. Šla by jen s kopím vedeným přímo, bez pružin, jako bič.
- **v0.202.0 (uživatel: „to se musí protáhnout víc před postavu“, „nejsou všechny útoky stejné, například bič“, „nenatáčí se šíp“):**
  - **Meč, závěrečný sek:** jde od nohou dozadu, přes hlavu a dolů před postavu, výpad je 1,4×.
  - **Meč, druhý sek:** končí vysoko vpředu.
  - **Bič:** šleh trvá 0,46 s, zasáhne asi 0,17 s po stisku (dřív 0,22 s). Má výpad.
  - **Bič a kopí:** končí drženým postojem jako meč.
  - **Luk:** šíp na tětivě míří s lukem.
  - **Nahrávky:** `kombo_mec_v2`, `kombo_bic_v2`, `kombo_kopi_v2` a `luk_mireni_v2` (mp4) uživatel dostal. Nový klip `TempReadmeMedia.M34_BowAim`.
  - **Testy:**
    - EditMode VeilWeaponMotion, VeilCombo, HeroPoseSolver a HeroMocap prošly 83 z 83.
    - PlayMode boj, kombo, hák, římsa, šála a tvorové prošly 108 ze 109. Pád byl v testu komba na přízraku (měření času dopadu), test je opravený a samostatně prošel.
  - **Ještě nesedí:**
    - Kruh stopy závěrečného seku mečem pořád opisuje celé kolo kolem hrdiny, takže jeho část je za ním.
    - Bič zasáhne pořád o něco později než meč (0,17 s proti 0,10 s), protože jeho tempo není přemapované přes `PoseTime` jako u meče.
    - Natočení šípu nehlídá žádný test, ověřené je jen nahrávkou.
- **v0.202.1 (uživatel: „a ty seky opravdu odpovídají hitové zóně?“):**
  - **Nalezená chyba:** zásah se počítal ze zbraně o snímek starší. `VeilCombat.Update` běžel před `VeilController.LateUpdate`, kde se šála posouvá. U biče zasahovala špička 1,2–1,5 m za tou viditelnou (měřeno klipem `TempReadmeMedia.M36_WhipProbe`).
  - **Oprava:** zásah se teď počítá v `VeilCombat.LateUpdate` a `SlashTrail` má pořadí 58.
  - **Ověření:** nový klip `TempReadmeMedia.M35_TrailVsHitZones` se zapnutými `HitZones` (zona_mec, zona_kopi, zona_bic). Výřezy `zona_*_zoom(_po).png` jsou ve scratchpadu. Kreslený bič i čepel teď leží v nejnovější zóně.
  - **Testy:** PlayMode CombatFeel, HitFeel, Combat, HeroMoveSet a Casting prošly 79 z 81. Test odrazu kopím přepsaný na výšku odrazu a garbage test (rušil ho import skriptu během běhu) pak prošly zvlášť 2 ze 2.
  - **Ještě nesedí (otázka pro uživatele):**
    - Bič zasahuje už od `WhipWoundAt`, kdy je ještě za hrdinou a nad ním.
    - Meč dojede čepelí níž, než sahá zásah.
    - Vnitřní část u těla zasahuje bez stopy.
- **v0.203.0 (uživatel: „opravit všechny tři“):**
  - **Bič:** zasahuje jen před hrdinou. Úseky se ořezávají v `VeilCombat.ClipBefore` (`VeilCombatProfile.WhipBehind` 0,25). Stopa se kreslí jen tam, kde je špička před hrdinou. Měřením (`M36_WhipProbe`) zóny končí nejvýš 0,2 m za středem, dřív to bylo 0,96 m.
  - **Meč:** zásahu do 0,62 (`SwordStrikesUntil`), takže pokryje i dojezd výpadem. `ActiveWindow` dál řídí tempo seku. Měřením (`M37_SwordProbe`) je čepel vůči ruce na konci okna −28°, ale hrdina pak ještě klouže vpřed.
  - **Stopa:** srpek meče má 5 tahů. Bič má 2 vnitřní tahy (0,66 a 0,42 délky).
  - **Nahrávky:**
    - S `HitZones`: `zona_mec_v3`, `zona_bic_v3`, `zona_bic_wide`.
    - Bez zón: `bic_stopa_v3`, `mec_stopa_v3`.
  - **Testy:** EditMode cílené prošly 29 z 29. PlayMode CombatFeel, HitFeel, Combat, HeroMoveSet a Casting prošly 80 z 81. Pád byl v testu délky seku, protože zásah je teď schválně delší. Test je přepsaný a samostatně prošel.
  - **Ještě nesedí:**
    - Vnitřní tahy biče jsou tenké a slabé, plochu mezi rukou a špičkou naznačují jen čárami.
    - Omezení biče na prostor před hrdinou nehlídá žádný test, je ověřené jen měřením a nahrávkou.
- **v0.204.0 (uživatel: „Ano, zvýraznit“, „proč zalamuješ při útoku kopí“, „první sek meče vletí do podlahy“, „nějak problikávají šípy“):**
  - **Bič:** vnitřní tahy jsou širší a sytější (`SlashTrail.WhipStreaks`).
  - **Kopí:** při kombu se už nikdy neotáčí uprostřed bodnutí (`SpearTurn` = 0). Druhý krok je rovné bodnutí šikmo nahoru o 24° (`VeilWeaponPose.SpearChainAim`, přičtené k `AttackAim`), třetí rovné a nejdál (1,35×).
  - **Meč:** čepel se zvedne kolem ruky, aby špička zůstala 0,18 m nad podlahou (`VeilController.LiftOffTheFloor`, `SwordOverFloor`).
  - **Šípy:** šířka šípu je kolmo na jeho směr, takže svislý šíp už nezmizí do čárky. Nasazený šíp se při stisku během dobíjení neschová (`VeilRenderer.bowStood`, `BowStoodFor` 0,2 s). Po výstřelu se šíp pořád na 0,5–0,7 s ztratí a nasadí znovu, to je záměr.
  - **Nahrávky:** `v204_kombo_kopi`, `v204_kombo_mec`, `v204_mec_spicka`, `v204_kombo_bic`, `v204_sipy` (png ve scratchpadu). Nový klip `M38_ArrowsFlying` a sondy `M39_ArrowProbe`.
  - **Testy:** EditMode VeilWeaponMotion prošly 25 z 25 (test kombo kopí přepsaný). PlayMode CombatFeel, HitFeel, Combat, HeroMoveSet, Casting a VeilSmoothness prošly 85 z 85.
  - **Ještě nesedí:**
    - Špička meče končí asi 10 cm nad čárou podlahy, těsně, ale už ne v ní.
    - Hrdina při druhém bodnutí kopím nemá vlastní hluboký postoj.
    - Omezení biče a oprava šípů nemají vlastní test.
- **v0.204.1 (uživatel: „Udělej, co zbývá“):**
  - **Testy:**
    - `HeroMoveSetPlayTests.TheWhip_StrikesBeforeHim_NotWhatIsBehindHim` hlídá bič.
    - `VeilSmoothnessPlayTests.ShotAfterShot_TheNockedArrow_StaysOnTheStringAsHeDraws` a EditMode `VeilArrowInkTests` hlídají šípy.
    - Oba testy ve hře selžou při dočasném vrácení chyby (`WhipBehind` 5, starý stav šípu). V `CombatFeelPlayTests` test biče chybu nechytil, protože tamní tělo nemá ruku a bič se za záda nenapřahuje.
    - Kvůli testům přibyly `VeilRenderer.ArrowShown`, `VeilWeaponInk.Mesh`, `ArrowFirstVertex` a `ArrowSamples`.
  - **Kopí:** sonda `M40_SpearProbe` ukázala, že „vodorovné“ bodnutí míří na střed nepřítele (`VeilAim.Assist`, u přízraka −12°). Bez nepřítele je bodnutí vodorovné a druhé bodnutí je o 24° výš. Postoj kopí jsem neměnil: hluboký výpad (`Stance`) platí pro všechna mířená bodnutí pod 35°, takže i pro druhé.
- **v0.205.0 (uživatel: „vyřešil LOD, … Android, … dotykové ovládání a build pro telefon“, „Na šálu zatím nesahej“):**
  - **Dotykové ovládání** (`UI/TouchControls.cs`):
    - Vlevo je plovoucí páčka: kde palec dosedne, tam je střed.
    - Vpravo jsou tlačítka Skok, Meč, Kopí, Bič, Luk, Štít, Úskok, Obvaz a Oltář, nahoře Mapa a pauza.
    - Ovládání mačká virtuální gamepad (Input System `OnScreenControl`). Hrdina ho slyší přes stávající pad bindingy, takže `PlayerInputReader` se neměnil.
    - Na telefonu se zapne samo (`Application.isMobilePlatform`). Pod menu (`InputBindings.GameplayBlocked`) se schová a pustí držená tlačítka.
    - V editoru se zapíná přes menu „Crimson Veil/Dotykové ovládání v editoru“.
    - Náhled ve Full HD: `dotyk_fullhd.png` (uživatel ho dostal).
  - **Mesh LOD** (`Editor/MeshLodImport.cs`):
    - Modely v `Art/Enemy` a `Art/Ruins` dostanou při importu 3 zjednodušené úrovně uvnitř meshe (Unity Mesh LOD). Změna modelu je tedy nezávislá: po reimportu se úrovně udělají znovu samy.
    - Kvalita Mobile kreslí hrubší úrovně (`meshLodThreshold` 2).
    - Hrdina je vynechaný kvůli `HeroHandRigFix`. Má 147 508 trojúhelníků, a to je pro telefon riziko.
  - **Build pro Android** (`Editor/AndroidBuild.cs`, menu „Crimson Veil/Build/Android (telefon)“ a „… vývojový“):
    - Nastavení se dělá v kódu při buildu: IL2CPP, ARM64, jen na šířku, APK `Builds/Android/CrimsonVeil.apk`. Proto se nemusí commitovat `ProjectSettings.asset`.
    - Po buildu se editor přepne zpět na Windows.
  - **MCP** (`Editor/McpAutoReconnect.cs`): když běží server na 127.0.0.1:8080 a editor k němu není připojený, editor se připojí sám (dřív bylo potřeba klikat na Connect).
  - **Testy:** nový `TouchControlsPlayTests` (páčka hýbe hrdinou, skok skáče, menu schová ovládání a pustí tlačítko). PlayMode TouchControls, CombatFeel a HeroMoveSet prošly 52 z 52.
  - **Rizika pro výkon na telefonu:** hrdina má 147k trojúhelníků a šála asi 8 ms na snímek. Šálu jsem podle pokynu neměnil.
- **Původní další krok (splněno pro meč):** předložit uživateli plán (data útoků s pevným obloukem, srpek tuše = přesně pole zásahu, rychlý nápřah, výpad, držený dokončovací postoj, kombo jen opakováním stejné zbraně, silnější odezva zásahu) a začít mečem. Kombo napříč zbraněmi hlídají testy `VeilComboTests`, `CastingPlayTests.SwordSwordWhip…` a `HeroMoveSetPlayTests.SwordSwordSpear…`. Rychlejší sek naráží na limit 1300°/s v `HeroPoseSolverTests`. Mapa kódu boje je v `Docs/claude/combat-feel.md`.

### Lenovo – 2026-12-01 večer (session „Crimson Veil – Lenovo“), větev `newVeil`
- **Zadání uživatele:** „s přístupem do nových nástrojů předělal šálu a zbraně tak, aby odpovídaly stylu z původního stylového obrázku“ (= `ArtSource/ref/key_art.png`, uživatel ho poslal znovu).
- **Ověřeno na Lenovu:** token HF je uložený, `Tools/trellis/.venv` má `gradio_client` 2.7.2, uživatel je v Chromu („Browser 1“) přihlášený do ChatGPT i Hugging Face (PRO, dnes 27,6 ze 40 min GPU).
- **Hotovo:** koncept v1 v ChatGPT (nová konverzace „Create Scarf Concept Art“, reference `key_art.png`, `scarf_anim_sheet.png`, `hero_concept.jpg`) → `ArtSource/ref/veil/veil_forms_v1.png`: klid, meč, bič, kopí, štít, luk. Poslaný uživateli ke schválení.
- **Rozdíl proti hře:** ve hře jsou šála i zbraně plné neprůhledné pásy. Koncept má průsvitnou vrstvenou tuš, tmavší jádro a světlejší okraje, tenká odlétající vlákna a spirály. Zbraně jsou hustá tuš, ze které se trhají vlákna. Štít je vířící průsvitná koule, luk má tětivu a šíp.
- **Uživatel koncept schválil:** „udělej to jak chceš, jen ať to prostě vypadá takhle“. TRELLIS se pro šálu nehodí (pevný předmět), styl jde z obrázků ChatGPT.
- **Uživatel byl naštvaný** („to nemá stejný tvar, ani styl, ani barvu, ani eleganci“), když jsem po úpravě barev tvrdil, že šála odpovídá. **Poučení: nikdy netvrdit shodu s konceptem bez porovnání vedle sebe, vyjmenovat, co ještě nesedí.**
- **v0.173.0 (rozpracované):** textura tahů štětce z ChatGPT (`ArtSource/ref/veil/veil_stroke_v1.png` → `Art/Veil/VeilStroke.png`), shader `Veil` v režimu tuše (`_InkWash`, `_StrokeTex`), širší a delší šála, `InkGrade._RedRamp` 0,3. Styl a barva jsou blíž, **tvar ne**.
- **Co ještě nesedí se šálou v klidu:** koncept má jednu velkou elegantní vlnu S a vrstvy se ke konci rozevírají nahoru a dolů do širokého svazku. Ve hře letí šála skoro rovně a úzce. Zvětšení `VeilRestShape.SDepth` (2,4), `restShapeStiffness` (300) a `VeilStrands.Reach` (0,6) viditelně nepomohlo a rozbilo 9 testů tvaru, proto je vrácené. **Další krok:** rozložit vrstvy podle předlohy (rozevření svazku podle délky, ne jen fyzikou) a teprve pak zbraně.
- **v0.174.0 (uživatel: „rozhodně pokračuj“):** tvar šály ve vykreslování: vlna S (`InkS`), rozevřený svazek (`InkFan`), rozšiřující se vrstvy, větší spirály. Šála za chůze má teď tvar konceptu. **Co ještě nesedí:** ve stoje je konec neklidnější a spirály se stáčejí ven, ne dovnitř jako na konceptu. Porovnání (`sala_porovnani_3.png`) uživatel dostal, odpověď zatím nepřišla.
- **v0.175.0 (návrh uživatele):** šála na kostře (`VeilSpine`): pomalu se vlnící esovitá osa z konceptu, prameny obalené kolem ní, útržky pramenů. Výsledek je mnohem blíž konceptu (`sala_porovnani_4.png` poslané uživateli). **Co ještě nesedí:** spodní spirála za chůze sahá skoro k zemi, útržky jsou jemnější než kapky a cákance na konceptu a S je trochu nižší než na konceptu.
- **v0.175.1 (uživatel: „pokračuj ve zdokonalování“):** šála ve stoje bez zlomů a praporků, těsné spirály v pase (`sala_porovnani_5.png` poslané uživateli). **Co ještě nesedí:** koncept má víc průsvitné vrstvy s tmavším karmínem v překryvech (ve hře je barva jednotnější), elegantní vlasové oblouky kolem svazku a kapky tuše (ve hře jsou vlasové tahy spíš rovné čárky, některé visí dolů).
- **v0.175.2:** uživatel: „lepší, ale ve hře mi přijde moc tlustá, pořád je tam co zlepšovat, ale už je to na správné cestě“. Šála je o třetinu štíhlejší (`sala_porovnani_6.png` poslané).
- **v0.176.0:** horní pramen drží u svazku, lepší odstíny (víno, karmín, světlejší horní vrstvy, tmavší střed). Porovnání `sala_porovnani_7.png` poslané. **Co ještě nesedí:** na konceptu jsou kolem světlé průsvitné růžové vrstvy, přes které je vidět pozadí. Ve hře jsou vrstvy neprůhlednější a užší a na spodních okrajích mají lehce šedý lem. Vlasové oblouky a kapky tuše chybí.
- **v0.177.0 (uživatel: „pokračuj“):** světlé průsvitné vrstvy kolem svazku (jen ke kreslení), šedý lem pryč, vlasové tahy v obloucích. Porovnání `sala_porovnani_8.png` poslané. Zbývá: kapky tuše, případně další ladění podle uživatele.
- **v0.177.1:** kapky tuše zkoušené jako krátké pásy, vypadaly jako šmouhy, proto jsou vynechané. Na kapky by bylo potřeba vlastní kreslení (tečky). Jinak je šála jako ve v0.177.0.
- **v0.178.0:** šála je výš a vychází přímo z límce (`sala_krk.png`, `sala_porovnani_9.png` poslané). Zbývá: za límcem má ještě úzké hrdlo, na konceptu je tam hned široká. Kapky tuše by chtěly vlastní kreslení.
- **v0.178.1:** uživatel byl naštvaný, že šála ve v0.178.0 měla za límcem zlom a úzké hrdlo („udělej to pořádně“). Opraveno: plynulý náběh z obtočení ke kořeni, široká hned za límcem (`sala_krk_2.png` poslané). **Poučení: změnu u krku kontrolovat na detailu krku, ne jen na celku.**
- **Padající test:** `HeroMoveSetPlayTests.InTheLowTunnel_TheShieldsRingDrawsIn_AndABlowUpStaysLow`. Štít v nízkém tunelu sahá do stropu (1,50–1,60 m, limit 1,5 m). Padá i na v0.178.0, když běží sám, v celé kategorii Veil dřív prošel. Ve v0.179.0 je šála zase 3,5 m a v celé kategorii Veil test projde, sám padá dál (1,56 m). Výsledek tedy závisí na tom, co běželo před ním. Zatím neopravené.
- **v0.179.0:** šála proměřená proti konceptu v násobcích výšky hrdiny (skripty jsou v `Tools/veil/`, postup je v `Docs/claude/veil-ink.md`). Poslané `sala_meritko.png`. **Poučení: porovnávat jen obrázky ve stejném měřítku.** Dřívější srovnání měla koncept zvětšený, takže šála ve hře vypadala menší, než byla.
- **v0.179.1–v0.179.2:** barvy z v0.179.0 uložené v materiálech a jejich generátoru.
- **v0.179.3:** uživatel ukázal „divná přerušení“ v plynulosti šály (schody, zuby, bledé useknuté kusy). Hledal jsem je fotkami každého pramene zvlášť ve zmrazeném čase a výpisem bodů (postup je v `Docs/claude/veil-ink.md`). Příčiny a opravy jsou v CHANGELOGu: omezení odsazení a vlnění podle ohybu, příliš přísná pojistka proti přehybu, přetáčení pásu, ostrý vrchol esa, tupé začátky světlých vrstev, šev textury a pořadí kreslení. Všechny záběry (chůze a tři okamžiky ve stoje) jsou zblízka hladké a krk se nezměnil. **Zbývá:** některé vlasové tahy se na snímcích kreslí jako tečkovaná čára (vidět vlevo u konce šály). Kapky tuše chybí. Tmavého vína je méně než na konceptu.
- **v0.180.0:** uživatel: „žádný pramen se nesmí zalomit ostře, vždycky musí zůstat plynulost“. Každý pramen se na konci kreslení vyhladí (osa, natočení šířky, šířka, nejmenší poloměr ohybu). Nový test `VeilSmoothnessPlayTests` měří zlomy ve všech pohybech: ve stoje a za chůze nejvýš 6 mm, ve fyzice (pád, otočka, dopad) nejvýš asi 31 mm. Šála ve stoje vypadá stejně jako předtím, jen bez zlomů. Postup a pravidlo jsou v `Docs/claude/veil-ink.md`.
- **v0.181.0 (uživatel: „dodělej to všechno, nejdřív co chybí u šály, pak hned zbraně“):** kapky tuše, souvislé vlasové tahy, světlé vrstvy pod tmavou tuší (už žádné bledé rovné pruhy), vlasové tahy blíž u svazku. Porovnání `sala_porovnani_10.png`. **Proti konceptu ještě nesedí:** svazek je ve vrcholu esa méně mohutný (na konceptu je tam široká vrstvená vlna), světlé průsvitné závoje jsou slabší a vlasových tahů je víc. Pozor: snímky šály musí fotit hlavní kamera, jinak neodpovídají hře.
- **v0.182.0, zbraně krok 1:** šála u krku i se zbraní (`VeilNeckScarf`), zbraně z průsvitné tuše, vlákna podél čepele místo hřebínku, žádné srpky kouře v prázdnu. Snímek `zbrane_1.png`.
- **v0.183.0:** luk ve tvaru D s tenkou tětivou, závoje uvnitř štítu. **Uživatel: „nic z toho nevypadá tvarem ani zpracováním jako koncept art, tohle jako nemyslíš vážně.“** Má pravdu, viz srovnání všech šesti panelů `koncept_vs_hra.png` (skript `cmp6.ps1` ve scratchpadu, patří do `Tools/veil/`).
  - **Šála:** koncept má široké průsvitné světlejší závoje s velkým objemem a spirálami na konci. Ve hře je užší, hustší, tmavší, z vodorovných pruhů a s rovnými vlasovými tahy.
  - **Meč:** na konceptu je čepel široká a dlouhá, míří šikmo dolů a dopředu, vlákna se kolem ní vinou a tuš se točí po paži od ramene k ruce. Ve hře je tenká, krátká a míří nahoru.
  - **Bič:** na konceptu je to silný vlnící se pás, který se na konci stáčí do velké spirály ve vzduchu. Ve hře je to tenká čára spadlá na zem.
  - **Kopí:** na konceptu má velký hrot s háčky a vlákna podél ratiště, za rukou nic. Ve hře je to tenká čára s malým hrotem, která pokračuje za hrdinu.
  - **Štít:** na konceptu je to koule kolem celého hrdiny se silným karmínovým okrajem a hrdina je vidět skrz. Ve hře je prstenec moc velký, mimo střed, vjíždí do země a závoje jsou bledé.
  - **Luk:** na konceptu drží hrdina obě ruce ve výšce ramen, šíp je nasazený a míří dopředu, tětiva je natažená k hrudi do V a ramena luku jsou silná a štětcová. Ve hře je luk tenký, šíp chybí a druhá ruka visí dolů.
  - **Ve všech zbraních:** šála u krku je na konceptu velká, průsvitná a světlá, ve hře je to úzký tmavý pruh.
  - **Plán:** stejný postup, jaký u šály pomohl nejvíc (kostra změřená z konceptu). Každou zbraň změřit z jejího panelu v násobcích výšky hrdiny: úhel, délku, šířku po délce a držení paže. Pak ji nakreslit jako sadu tahů tuše: jádro, vlákna a tuš ovinutou kolem paže. Fyziku nechat jen na přechod mezi šálou a zbraní.
- **v0.184.0 (uživatel: „přestav všechny zbraně“):** zbraně jsou přestavěné podle změřených panelů. Meč míří dolů a dopředu, kopí má velký háčkovitý hrot, bič drží ve vzduchu smyčku se spirálou, štít je kruh kolem hrdiny se silným okrajem, luk má šíp. Přibyla vlákna tuše kolem zbraní (`VeilWeaponInk`) a tuš ovinutá kolem paže. Srovnání `zbrane_koncept_2.png` (skript `Tools/veil/cmp6.ps1`, hrdina zarovnaný v každém panelu zvlášť).
  - **Pořád nesedí:**
    - bič: smyčka je menší (0,45 m proti 0,6 m), protože pás má 3,4 m a dráha z konceptu 4,5 m; pás za smyčkou je tenký;
    - meč: vlákna stojí spíš jako krátké hroty, na konceptu se stáčí přes čepel;
    - luk: šíp je tenký, ramena jsou bez štětcových tahů a zahnutých konců a druhá ruka nenatahuje tětivu k hrudi;
    - štít: v okraji je mezera dole a závoje uvnitř jsou menší než velké spirály konceptu;
    - šála u krku i volná šála: rozmazanější a méně průsvitné vrstvy než na konceptu.
- **v0.185.0 (uživatel: „pokračuj opravami, co nesedí s konceptem“):** bič má široký pás až ke smyčce, štít má uzavřený okraj, vlákna meče splývají podél čepele, luk má zahnuté konce a silnější šíp, šála je průsvitnější a víc rozevřená, šála u krku už není šmouha. Srovnání `zbrane_koncept_4.png`.
  - **Pořád nesedí:**
    - volná šála je stále hustší a tmavší pás s mnoha vlasovými tahy; koncept má světlé průsvitné závoje s velkým objemem;
    - v šále u krku se u zbraní kreslí rovné tmavé čárky (nejspíš zbytky pramenů volné šály, nezjištěno);
    - vlákna meče jsou slabá;
    - šíp je tenký;
    - luk nemá štětcová ramena a druhá ruka nenatahuje tětivu;
    - smyčka biče je menší než na konceptu.
- **v0.186.0:** uživatel opravil koncept: **se zbraní v ruce hrdina šálu nemá**, jen límec, vlákna lehce ovinutá kolem paže a zbraň. Šála u krku je pryč, zmizely i rovné tmavé čárky. Snímek `zbrane_bez_saly.png`.
  - **Co ještě nesedí:**
    - pod kopím u ruky je malý tmavý zbytek (nejspíš jazyk pramene, nezjištěno);
    - volná šála je hustá a tmavá proti světlým průsvitným závojům konceptu;
    - luk nemá štětcová ramena a druhá ruka nenatahuje tětivu;
    - smyčka biče je menší.
- **v0.187.0:** uživatel: „pořádně zanalyzuj tvary zbraní a udělej je jako na koncept artu: kopí má ostřejší špičku, luk úplně jiný tvar a prohnutí, štít je spíš koule než kruh“. Každá zbraň je proměřená proti panelu konceptu ve stejném měřítku, zarovnaná na pěst (`Tools/veil/cmpweapon.ps1`). Kopí má úzký hrot s jehlou. Luk je srpek z bodů změřených na konceptu, s tenkou tětivou staženou do V k hrudi. Štít je koule z tuše. Meč má změřený úhel a délku a zužující se čepel. Snímek `zbrane_detail_final.png`.
  - **Co ještě nesedí:**
    - bič je menší (pás 3,4 m, na konceptu asi 4,5 m; prodloužení by zvětšilo dosah);
    - ramena luku nejsou štětcová a nemají háčky na koncích;
    - šíp je tenký s malým hrotem;
    - vlákna kolem meče se málo kroutí;
    - štít má hrdinu zbarveného víc do červena a víry jsou pravidelnější;
    - na snímcích se občas objeví malý červený klínek tuše ve vzduchu (např. u hlavy u luku), nezjištěno odkud.
  - **v0.187.1:** uživatel: „u luku chci stejný tvar, ale v konceptu je nereálně dlouhá ruka.“ Luk má plnou hloubku konceptu (`BowDepth` 1), tětiva vede k hrudi hrdiny ve hře. Zbývá: háčky na koncích ramen, štětcová ramena, silnější šíp.
  - **v0.188.0:** uživatel: „styl zbraní absolutně neodpovídá konceptu, chci stejnou eleganci jako má šála, jiné tvary a ty plamínky. Testy jen drobné a průběžně, celé až na konci.“ Plamínky jsou tenké karmínové tahy s otevřeným obloukem, háčkem a kapkou. Zbraně jsou pevný tah tuše (`_WeaponSolid`). Kopí má jeden velký hrot, luk ramena zužující se ke koncům, bič spirálu do vlasové linky a štít štíhlé víry. Porovnání `zbrane_styl_g6.png` poslané uživateli. **Proti konceptu ještě nesedí:**
    - meč: plamínků je víc a jsou rovnoměrněji rozložené, na konceptu jich je méně a víc se drží u čepele. Čepel je užší a světlejší než tmavá široká čepel konceptu;
    - bič: je menší než na konceptu (asi 0,78×), protože délka biče je daná hratelností. Pás je jednolitější, na konceptu je z mnoha tahů. Vnitřek spirály je pořád silnější kapka;
    - kopí: plamínky jsou hustší a rovnější než vlnité tahy konceptu;
    - štít: uvnitř je bělavý mrak místo průsvitné růžové a hlavu hrdiny zakrývá červený tah. Okraj je jeden těžký pás, na konceptu je to několik soustředných tahů;
    - luk: ramena jsou plná, na konceptu jsou štětcová s vlákny. Dolní rameno je oblejší a háčky na koncích jsou malé.
  - **v0.189.0:** uživatel: „plamínky počítáš znova? Vždyť se dá použít kód ze šály, jde o stejný design… a řeš ty detaily.“ Plamínky se kreslí kódem šály (vír `BuildCurl`, kapky `InkDrop`, tah štětce, `VisibleHalf`), stoupají a jsou přerušované. Staré jazyky pramenů jsou na zbraních vypnuté, výplň štítu je za hrdinou. Porovnání `zbrane_styl_h7.png` poslané. **Pravidlo uživatele:** celé běhy testů až ve chvíli, kdy uživatel řekne, že je s designem spokojený, ne po každém kole. **Proti konceptu ještě nesedí:**
    - meč: plamínky stoupají strměji a jsou pravidelnější, na konceptu jsou zvlněnější, víc se kloní dozadu přes ruku a mají víc kapek. Záštita je ostnatá, na konceptu je jílec omotaný tuší;
    - bič: menší než na konceptu (délka daná hratelností), pás je jednolitější, ve spirále je ještě malé zesílení;
    - štít: okraj je jeden těžký pás, na konceptu několik soustředných tahů. Výplň je pořád místy světlá;
    - luk: ramena nejsou štětcová a háčky na koncích jsou malé.
  - **v0.190.0:** uživatel: plamínky mají u meče, biče a luku téct od rukojeti ke špičce (u kopí zpět k hrdinovi), u meče jemnější. Šíp nesmí zůstat na tětivě po výstřelu. Štít nemá mít uvnitř druhý kruh, ale krouživé plameny. Hotovo (`FlowsToTip`, `ArrowNocked`, víry od okraje dovnitř). Porovnání `zbrane_i7.png` poslané. **Pozor:** `Mathf.SmoothStep(a, b, t)` není shaderový `smoothstep`. **Proti konceptu ještě nesedí:**
    - meč: na konceptu začínají plamínky hned u jílce a víc se vlní, ve hře hlavně od půlky čepele;
    - štít: víry jsou pravidelnější a měkčí než na konceptu (tam mají ostřejší tmavší hrany), okraj je pořád jeden těžký pás;
    - bič a luk jako u v0.189.0.
  - **v0.191.0:** uživatel: „zbraně nesedí do rukou, luk se drží v napnuté ruce a druhá ruka natahuje tětivu“. Kostra rukou se opravuje při importu (`HeroHandRigFix`: kosti ruky o 5,5 cm zpět na zápěstí, kůže prstů navázaná na prsty), pěsti se svírají. Luk drží napnutá paže, druhá ruka natahuje tětivu k hrudi do V, ramena luku jsou vrstvená a mají háčky. Porovnání `zbrane_j10.png` poslané. **Uživatel nechce výčty rozdílů, chce, abych se konceptu přibližoval.** Dál: bič (větší pás a spirála, víc tahů), meč (tuš kolem jílce, plamínky od jílce), štít (uvolněné paže jako na konceptu).
  - **v0.192.0 (odbočka):** uživatel: nové AI modely rozbily temný, skoro siluetový vzhled (hnědá pleť hrdiny, šedý řezník a ent). Textura teď jde do tuše jen světlem a stínem (`_AlbedoInk`), karmínové části nepřátel si nechávají svou barvu. Snímky (`postavy_tma.png`) poslané, odpověď uživatele zatím nepřišla.
  - **v0.193.0 (uživatel: „aktualizuj dokumentaci v gitu, natoč všechno znovu, abych to mohl někomu ukázat“):**
    - nový showreel `Docs/video/CrimsonVeil_showreel.mp4`: hrdina, proměny šály, 8 nepřátel, 6 bossů;
    - 18 nových GIFů, portréty všech bytostí a bossů, nové snímky světa, sekce o smrtce v README;
    - nástroje jsou v `Tools/media/`, postup v `Docs/claude/readme-media.md`;
    - showreel (velká verze i 540p) je poslaný uživateli. Velká 720p verze (65 MB) je jen ve scratchpadu.
  - **v0.193.1:** Meshy je nastavené na Lenovu a rešerše je v `Docs/claude/ai-models.md`, oddíl 5. Návrh pilotu (zatím neschválený): řezník nebo popravčí s pohyby z Meshy přes retarget na jeho kostru.
  - **v0.194.0 (uživatel: „zkus to“ na hrdinovi, pak „vylepšuj dál“, commit schválený „jo, nacommituj“):** pilot Meshy na hrdinovi: klouzání po zdi, skok od zdi, natažení luku (37 kreditů). Tětiva drží v ruce, výstřel je pomalejší (1,0 s), ruka po výstřelu uvolněná u brady, trup při klouzání podél zdi, dopad bez natažených rukou, rytmická střelba neztrácí šípy. Úskalí v `Docs/claude/ai-models.md`, oddíl 5. **Ještě nesedí:** boky při klouzání 30 cm od zdi (blíž nejde kvůli kolenu), prsty po výstřelu v jednom snímku trochu hákovité. Při cílených bězích jednou spadl `TraversalPlayTests.Shaft_CanBeClimbedByAlternatingWallJumps` (6,62 m místo 7), sám prošel. Je to fyzika pohybu, kterou v0.194 nemění.
  - **v0.194.1 (uživatel: „vyřeš ještě ty prsty a to, co je potřeba“):** ruka po výstřelu pokračuje podél předloktí i do hloubky (dřív zlom 68°), prsty narovnané. Opravená garbage z v0.194.0. **Celé sady:** EditMode 760/760, PlayMode 255/257 (garbage opravená, „Sword: nic z šály za ním“ je známý test závislý na pořadí, sám prochází). Natáčecí `Temp*.cs` se před plným PlayMode přesouvají mimo projekt.
  - **v0.194.2 (uživatel: „oprav ty prsty a zápěstí, jak si vůbec dovoluješ mi to vracet rozbité“):**
    - **Skutečná příčina:** kostra prstů v `Hero.fbx` ležela vedle prstů modelu. Levé prsty se ohýbaly jen v kořeni jako tyčky, palec pravé ruky ležel v ukazováku. Proto žádná změna sevření ve v0.194.0 a v0.194.1 nepomohla.
    - **Oprava:** `HeroHandRigFix` najde prsty a palec v síti, posadí na ně klouby a naváže kůži.
    - **Luk:** tětivu drží hák (0,6), po výstřelu je ruka volně pokrčená (0,3). Trup se natočí bokem (60°), ruka jde k bradě se zápěstím rovně v ose šípu.
    - Detaily ze tří úhlů jsou poslané uživateli.
    - **Zbývá:** v plné pěsti pár drobných třísek kůže dole na pěsti. Pravá ruka má tenké třísky mezi prsty už v síti modelu.
  - **v0.194.3 (uživatel: „ano, dočisti je“):** třísky v plné pěsti dělaly konečky prstů zanořené do dlaně. Pěst teď obemyká rukojeť (`FistCurl` 70/75/30, dřív 80/95/60), hák na tětivě má sevření 0,7 a sevření na hraně 0,85 (`LipHook`, při 0,7 a 0,8 zajel konček prstu do kamene, při 0,9 palec). Kořen palce a kůže mezi prsty jdou plynule. Trn pod pěstí na snímcích zezadu byl kabát za rukou, ne ruka. Srovnání `ruce_pred_po_v0.194.3.png` je poslané. **Zbývá:** u pravé pěsti tenká světlá linka u konečků a malý cíp u palce (byly už ve v0.194.2), u levé drobný sklad u konečků.
  - **V celém PlayMode** (258 testů) padly dva testy, které samostatně i v kategorii Veil procházejí: zlom šály ve skoku z běhu (70 mm) a „Sword: nic z šály za ním“. Závisí na tom, co běželo před nimi. Neopravené.
- **Zbraně, co ještě nesedí proti konceptu (stav před v0.184.0):**
  - luk: ramena se na koncích stáčí do smyček, tětiva je tlustá tmavá tyč, šíp při natažení není vidět;
  - štít: prstenec, ne průsvitná vířící koule;
  - bič: v klidu leží na zemi, na konceptu se ve vzduchu stáčí do spirály;
  - meč a kopí: čepel je užší, na konceptu je meč širší s vlákny kolem;
  - tuš se nevine po paži jako na konceptu.
- **Zbraně ještě nezačaté.** Rozdíly proti konceptu (snímky z `TempVeilShots`): ve hře zmizí šála od krku, když se z ní stane zbraň (na konceptu dál vlaje), zbraně jsou tenké a tmavé s „hřebínkem“ místo vláken, štít je otevřený prstenec (na konceptu vířící průsvitná koule), luk je malý (na konceptu velký, natažená paže, tětiva a šíp).
- **Snímky:** dočasný PlayMode test `TempVeilShots` (kopie v `C:\Users\vasek\AppData\Local\Temp\claude\...\scratchpad`, do repozitáře nepatří) fotí šálu a všechny zbraně z boku na šedém pozadí.
- **Unity MCP na Lenovu:** po restartu aplikace se server sám nespustil. Postup z `Docs/claude/unity-mcp-restart.md`: spustit `uvx ... mcp-for-unity` a pak Unity zavřít a znovu otevřít, plugin se připojí sám.

### DELL – 2026-12-01 odpoledne, předáno (shrnutí pro navázání)
- **Hlavní téma dne:** modely z TRELLIS (Hugging Face PRO na měsíc od 2026-12-01; **na konci měsíce připomenout uživateli zrušení**). Každý koncept z ChatGPT jde nejdřív ke schválení uživateli.
- **Ve hře je všech 13 postav z TRELLIS:**
  - bossové: smrtka, řezník, popravčí, morový doktor, šašek, ent;
  - nepřátelé: přízrak, mnich, oběšenec;
  - zvířata: havran, můra, kořenolez, bludička.

  Ve hře jsou i zbraně (11 předmětů) a kořeny enta.
- **Skripty** (vše v `ArtSource/`, postup v `CHANGELOG.md` v0.164 až v0.171):
  - `ai_fit.py` + `<jméno>_ai_fit.py`: lidské postavy. `-- measure` vyrenderuje mřížku, klouby se měří **zepředu i z boku**, pak kontrola v Blenderu s pohnutými pažemi.
  - `ai_parts.py`: zvířata z pevných dílů.
  - `ai_weapons.py`: předměty do pěstí, `Objekt=předmět!` obrátí hlavu předmětu.
  - **Nástroje TRELLIS jsou v repozitáři (`Tools/trellis/`, v0.172.0).** Na novém počítači stačí spustit `Tools/trellis/setup.ps1` a mít token, který uloží uživatel. Postup a pravidla stylu (stylový blok, šablony zadání, reference, pevné nastavení TRELLIS) jsou v `Docs/claude/ai-models.md`, aby obrázky i modely držely stejný styl na obou počítačích.
- **Hotové připomínky uživatele:**
  - ent oběšence vyvolává;
  - ent má korunu do všech stran, čisté houpající se oprátky jen na větvích a kořeny z TRELLIS;
  - ostří zbraní míří správně a prsty se kolem nich svírají;
  - zbraně nezajíždějí do podlahy;
  - bossové chodí s chodidly na zemi (`CreatureGait`);
  - místnosti bossů jsou bez plošin;
  - ent už nemá přerušené ruce ani vznášející se kousky.
- **Čeká na uživatele:** vyzkoušet ve hře chůzi, zbraně a enta.
  - Rozhodnout, zda zkontrolovat ostatní bosse na vznášející se kousky (otázka zůstala otevřená).
  - Navrhnout asi 4 nové bosse do počtu deseti.
  - Rozhodnout o animacích z Mixamo pro lidské bosse.
- **Další kroky podle backlogu:**
  1. Ostatní bossy zkontrolovat na vznášející se kousky (`stick_pieces`) a změřit jim klouby i z boku.
  2. Stupně detailu (LOD) a nepřátelé zpět na plný detail.
  3. Smrtce dát prsty a oči.
  4. Lahvičku s jedem a krabičku s čertíkem dosadit do hry.
- **Testy na konci:** EditMode 753/753. Celý PlayMode naposledy ve v0.169.0 (252/253, jediný padající test opraven). Od té doby jsem pouštěl jen testy enta a menu (21/21).

### DELL – 2026-11-30 (session „Crimson Veil – DELL“), převzato po v0.150.2
- **O čem jsme mluvili:** uživatel je hluboce nespokojený s modely, animacemi a soubojem a chce úroveň AAA (viz backlog „Modely, animace a souboj na úrovni AAA“ a `Docs/claude/aaa-quality-plan.md`). Udělal jsem průzkum (AI 3D, mocap z videa, předvídatelnost útoků, pocit ze zásahu) a navrhl postup.
- **Rozhodnuto:** AI základ modelů ano, pohyby ručně (video jen v nouzi), jen nástroje zdarma, začít hrdinou a smrtkou. Uživatel je v Chromu na DELLu (rozšíření Claude in Chrome, „Browser 1“) přihlášený na Hugging Face a v ChatGPT, který si platí.
- **Hotovo:** koncepty v ChatGPT (pohled zepředu, z boku a zezadu, A-póza): `ArtSource/ref/hero_turnaround.png` a `ArtSource/ref/reaper_turnaround.png`.
- **TRELLIS.2 přes API funguje:** `Tools/trellis_gen.py` (kopie v `C:\Dev\CrimsonVeil-tools\trellis\gen.py` s venv). Token je v `HF_TOKEN` (HKCU\Environment na DELLu); na Lenovu by si ho uživatel musel uložit taky.
  - **Hrdina v1 hotový:** `ArtSource/ai/hero_v1.glb` (294 tisíc trojúhelníků), náhled poslaný uživateli.
  - **Smrtka:** čeká na denní limit GPU.
- **Uživatel chce i úroveň Ultra** (backlog).
- **Hotovo ve v0.153.0 (uživatel: „pokračuj hned“):** nový hrdina je ve hře (`Assets/_CrimsonVeil/Art/Hero/Hero.fbx`, textura `HeroAlbedo.png`). Postup a úskalí jsou v `Docs/claude/aaa-quality-plan.md`, níže je stav před dokončením.
  - Úpravy hry kvůli silnější ruce a objemnějšímu tělu: úchop hrany (`HeroPoseSolver.LipHandOffset`), ramena jako kontaktní kosti s podlahou (`HeroAnimator.ContactBones`) a vzorek 30 tisíc vrcholů při startu.
  - Testy bossů omezují délku prvního snímku. Na DELLu kvůli tomu padali řezník, popravčí a šašek.
- **Původní stav (pro kontext):** nový hrdina na stávající kostře `HeroRig`, skript `ArtSource/hero_ai_fit.py`, výsledek `ArtSource/HeroAI.blend` (síť „Hero“, stará síť je skrytá jako „HeroOld“).
  - **Postup ve skriptu:**
    1. Model se zmenší na 1,88 m a postaví na zem.
    2. Kostra se nastaví do A-pózy modelu podle změřených kloubů `JOINTS` (pravá ruka je měřená zvlášť).
    3. Váhy se přenesou ze starého těla.
    4. Opravy vah: ruka smí mít váhy jen ve „válci“ kolem paže; uvnitř rukávu patří vrcholy paži; dlaň a prsty se váží znovu podle vzdálenosti a souvislé síti; trojúhelníky srostlé mezi prstem a sukní se mažou.
    5. Inverzní skinning zpět do klidové pózy kostry.
  - **Stav:**
    - Klidová póza i testovací póza (zvednuté ruce, pokrčená noha, otočená hlava) vypadají dobře.
    - Zbývá jedna drobná zbloudilá část sítě, kterou je potřeba uklidit (smazat malé ostrůvky).
  - **Zbývá:**
    1. Materiály: tři sloty jako dřív (Ink, Crimson, Pale podle barvy textury: karmín, kůže, zbytek) a Silhouette shader s volitelnou texturou, aby byl vidět detail.
    2. Export FBX místo `Assets/_CrimsonVeil/Art/Hero/Hero.fbx`.
    3. Opravit materiály v prefabu, upravit testy (`HeroModelTests`, `HeroFaceTests` počítají se 3 submeshi) a stupně detailu.
- **Uživatel nového hrdinu posoudil:** „super práce“, ale vis na hraně, odraz a klouzání po zdi jsou špatně (podrobně v backlogu).
  - **v0.154.0:** opřený vis a klouzání z Mixamo, odraz bez otočky přes kameru. Uživatel je v Chromu na DELLu přihlášený do Mixamo (účet Adobe), postava v Mixamo je nastavená na X Bot.
  - Dočasný test na snímky `TempMoveShots.cs` je smazaný. Kopie pro další použití je v historii verze v0.154.0 (CHANGELOG ho popisuje).
- **Uživatel po v0.154.0 v testovací místnosti:** „vidět klouzám před zdí… když zůstanu jen viset, divně složí nohy… udělej to pořádně“, a k tomu vylezení z opřeného visu („ano obojí“).
  - **Hotovo ve v0.155.0:** změřeno v `TestRoom.unity`. Ve visu měl hrdina kolena ve výšce boků (žabí nohy), při klouzání byl 0,5 m před zdí. Teď jsou ve visu chodidla na zdi pod boky (vzdálenější noha pokrčená), při klouzání je tělo u zdi a dlaně i chodidla jsou na kameni (`HeroAnimator.FeetOnWall`, `BraceOnWall`, `LegsDown`). V `HeroBodyWallPlayTests` jsou nové kontroly.
  - **Hotovo ve v0.156.0:** vylezení z opřeného visu (`Mantle` = Mixamo „Braced Hang To Crouch“, chodidla šlapou po zdi do 30–65 % výlezu). Zdroj je jen na DELLu v `ArtSource/mocap` (mimo git), upečený klip je v gitu.
  - **v0.160.0:** bič má při úderu pevnou dráhu, je předvídatelný.
  - **v0.159.0:** meč je z Quaternius UAL2 (CC0). Rokoko uživatel odmítl kvůli licenci.
  - **v0.158.0:** bič je z hodů Mixamo (švih celým tělem). Uživatel se taky přihlásil do Rokoko v Chromu: projít jejich knihovnu zdarma (klouzání po zdi, bič), viz backlog u položky AAA.
  - **v0.158.2:** Rokoko Studio (nainstalované na DELLu) prošlé přes ovládání počítače, nic nestaženo. Zdarma je 50 bojových klipů SuperAlloy (Eric Jacobus): šavle, bloky, úhyby, zásahy. Klouzání po zdi, bič a kosa nejsou, kopí jen placené. Seznam a licence jsou v backlogu u AAA. **Další krok:** uživatel rozhodne, co z toho stáhnout.
  - **Uživatel po v0.156.0:** „někdy dobré, někdy ne… nedělá to natáčení kamery?“ Poslal video ze šachty. Příčina: při rychlých odrazech hrdina prvních 5 snímků po dotyku visel 0,3–0,4 m před zdí. Uživatel chtěl řešení koncepčně a podle praxe a schválil přestavbu. **Hotovo ve v0.157.0:** tělo se staví podle kontaktů pózy (vis podle rukou na hraně, klouzání ve vlastním rámci zdi), ne podle kapsle. Odtlačování od zdi je při zavěšení vypnuté, dlaně a chodidla se dorovnávají podle kůže. Podrobnosti jsou v CHANGELOGu a v `Docs/claude/aaa-quality-plan.md`. **Další krok:** uživatel vyzkouší šachtu a hranu v testovací místnosti.
  - **Předáno 2026-11-30 večer (v0.160.0).**
    - Hotovo: zeď a hrana podle nové koncepce (v0.157), výlez (v0.156), bič z hodů a s pevnou dráhou (v0.158 a v0.160), meč z Quaternius CC0 (v0.159).
    - Rokoko uživatel odmítl kvůli licenci.
    - Uživatel: bič a meč „vypadá to dobře“.
    - **2026-12-01:** uživatel zaplatil Hugging Face PRO (na měsíc, má ho zrušit, nad kvótu jen předplacené kredity). Smrtka v1 vygenerovaná (`ArtSource/ai/reaper_v1.glb`, 65 s). Další krok po schválení modelu: posadit ji na kostru (BossRig, podobně jako `hero_ai_fit.py`), kosa a úchopy. Pak koncepty dalších bossů a nepřátel v ChatGPT a TRELLIS.
    - **2026-12-01, v0.171.1:** ent už nemá přerušené ruce ani vznášející se kousky. U ostatních bossů je to ještě potřeba zkontrolovat (backlog).
    - **2026-12-01, v0.171.0:** oprátky enta se houpou (řetězy `Tatter` na SpringBones) a kořeny z TRELLIS jsou ve hře (`ai_weapons.py -- Ent "RootSpike=rootspike!"`).
    - **2026-12-01, v0.170.1:** ent má čisté oprátky z Blenderu (volba `nooses` v `ai_fit.py`, model `ent2_v1.glb`). Koncept kořenů (`ArtSource/ref/weapons/rootspike.png`) čeká na schválení, pak TRELLIS a `ai_weapons.py -- Ent RootSpike=rootspike`.
    - **2026-12-01, v0.170.0:** nový ent (větve do všech stran, oprátky na větvích, ne na rukou) je ve hře. Připomínky 1 až 6 jsou hotové, uživatel je posoudí ve hře.
    - **2026-12-01, v0.169.0:** zbraně drží ostří správně a prsty se kolem nich svírají, zbraně nezajíždějí do podlahy a bossové chodí s chodidly na zemi (`CreatureGait`).
      - **Čeká se:** uživatel schválí koncept enta s oprátkami (`ArtSource/ref/ent3_turnaround.png`, v0.169.1). Pak TRELLIS (`batch.ps1 -Names ent3` po `crop_front.py -- ent3`), `ent_ai_fit.py` se změřenými klouby a znovu snímky.
      - **Zbývá:** ent a smrtka chůzi nemají (ent má místo nohou kořeny, smrtka se vznáší). Přízrak a mnich jsou bez nohou.
    - **2026-12-01, v0.168.0, připomínky uživatele k modelům ve hře** (body 1 až 6 v backlogu):
      - Hotovo: plošiny v místnostech bossů jsou pryč, ent oběšence vyvolává, jeho otočení je vrácené.
      - Nový koncept enta (`ArtSource/ref/ent2_turnaround.png`) čeká na schválení, pak TRELLIS a `ent_ai_fit.py`.
      - **Další:** držení zbraní (úchop, ostří ve směru úderu), útoky do podlahy, chůze nepřátel.
    - **2026-12-01, v0.167.1:** ent je otočený čelem k obrazu a oběšenci visí z jeho oprátek. **Další krok:** stupně detailu (LOD) podle přání uživatele a nepřátelé zpět na plný detail.
    - **2026-12-01, v0.167.0:** zbraně z TRELLIS jsou v pěstech (`ArtSource/ai_weapons.py`). **Další krok:** oběšenci na entovi (kosti `Hang.n` pod nové větve), pak stupně detailu (LOD) a návrat nepřátel na plný detail.
    - **2026-12-01, v0.166.0:** ve hře je všech 13 postav z TRELLIS (i zvířata přes `ArtSource/ai_parts.py`). **Rozdělané:** zbraně do pěstí (`ArtSource/ai_weapons.py`). Je spuštěné a vyexportované, ale není ověřené ve hře ani commitnuté: změněné `*AI.blend`, FBX bossů a textury `<Jméno><Předmět>Albedo.png`. Chybí výběr textury podle rendereru v `LevelKitFactory.RiggedCreature`.
    - **2026-12-01, v0.165.0:** ve hře je 9 postav z TRELLIS (smrtka, řezník, popravčí, morový doktor, šašek, ent, přízrak, mnich, oběšenec). Celý PlayMode prošel. **Další krok:** zvířata (kořenolez, havran, můra, bludička), zbraně do pěstí, oběšenci na entovi, pak stupně detailu (LOD) podle přání uživatele.
    - **2026-12-01, v0.164.0:** řezník je ve hře přes nový obecný `ArtSource/ai_fit.py` (nastavení v `butcher_ai_fit.py`, klouby změřené na `-- measure` renderech). Všech 13 zbraní je z TRELLIS hotových. **Další krok:** popravčí, morový doktor, šašek a ent stejným postupem (pořadí podle uživatele), pak zbraně do pěstí.
    - **2026-12-01, v0.163.5:** všech 12 postav je z TRELLIS hotových. Uživatel schválil zbraně. Dávka zbraní běží (`batch_weapons.log`, výstup `ArtSource/ai/<předmět>_v1.glb`). **Další krok:** commitnout zbraně a jejich náhledy a poslat uživateli náhledy všeho najednou. Pak začít sázet modely na kostry (pořadí určí uživatel).
    - **2026-12-01, v0.163.4:** uživatel schválil všech 12 konceptů. TRELLIS běží dávkou (`C:\Dev\CrimsonVeil-tools\trellis\batch.ps1`, log `batch.log`, hotové modely přeskočí). Hotové modely jsou v `ArtSource/ai/*_v1.glb`. Listy zbraní v `ArtSource/ref/weapons/` čekají na schválení. **Další krok:** dogenerovat zbytek, poslat náhledy, pak TRELLIS na zbraně (každý předmět zvlášť) a postupně je posadit na kostry (`reaper_ai_fit.py` jako vzor).
    - **2026-12-01, v0.163.3:** všech 12 konceptů (5 bossů a 7 nepřátel) je hotových v `ArtSource/ref/*_turnaround.png` a poslaných uživateli najednou (jeho přání). **Další krok:** po schválení je prohnat TRELLIS (vstupem je pohled zepředu, tedy levá třetina listu; u havrana, můry a bludičky je list širší). Pak je posadit na kostry podle `reaper_ai_fit.py`.
    - **2026-12-01, v0.163.1:** priorita je generovat nové modely, dokud běží HF PRO. Dolaďování smrtky čeká v backlogu.
      - Koncepty v ChatGPT (konverzace „Create Character Model Sheet“) jsou v `ArtSource/ref/*_turnaround.png`: řezník, morový doktor, popravčí. Šašek a ent jsou vygenerované, ale nestažené, protože Chrome blokuje vícenásobné stahování (povolí uživatel).
      - Čeká se na schválení uživatelem, pak TRELLIS (`C:\Dev\CrimsonVeil-tools\trellis\gen.py`, vstup je levá třetina listu, pohled zepředu).
      - Pak nepřátelé: přízrak, mnich se štítem, oběšenec, kořenolez, havran, můra, bludička. Další asi 4 nové bosse musí navrhnout uživatel.
    - **2026-12-01, v0.163.0 (uživatel: „Ano, do hry“):** smrtka z TRELLIS je ve hře.
      - Skript `ArtSource/reaper_ai_fit.py`, výsledek `ArtSource/ReaperAI.blend`, export `Art/Enemy/Reaper.fbx` a textura `ReaperAlbedo.png`.
      - Snímky z `ReaperRoom` jsou čisté: plášť drží, paže se netáhnou.
      - **Další krok:** uživatel ji posoudí ve hře. Pak úchopy kosy, oči a LOD (backlog AAA), potom koncepty dalších bossů v ChatGPT. Každý koncept nejdřív ke schválení uživateli.
    - **2026-12-01, v0.161.0:** obojí z „na zítra“ je hotové: úder bičem nahoru (nápřah zespodu, prásknutí vzhůru) a obrysy zásahových zón (F3, `Combat/HitZones.cs`). Uživatel vyzkoušel: „je to dobré“.
    - **Na zítra podle uživatele:**
      1. Úder bičem nahoru je po v0.160.0 špatný.
      2. U všech útoků dočasně vykreslovat obrys zásahové zóny.

      Obojí je v backlogu s rozborem a návrhem.
    - Dál: tenká čára přes sukni, smrtka v TRELLIS, úchopy kosy.
    - Zdroje mimo git, jen na DELLu: `ArtSource/mocap` (Mixamo hody, Braced Hang…, Jump From Wall) a `ArtSource/mocap/quaternius` (UAL2, CC0). Do Unity se kopírují do `Assets/_CrimsonVeil/Art/Mocap`. Na Lenovu je pekárna ponechá upečené.
    - Po bězích testů přes MCP zkontrolovat, že v editoru je otevřená `TestRoom.unity`, a smazat `Assets/InitTestScene*` (viz backlog).
  - Dočasný test na snímky `Tests/PlayMode/TempRoomShots.cs` (kategorie TempShots, vis a klouzání v testovací místnosti) se před commitem maže a do gitu nešel. Co dělá, popisuje CHANGELOG u v0.155.0.
- **Další krok (původní):** uživatel posoudí nového hrdinu ve hře. Pak smrtka v TRELLIS (až se obnoví denní limit), úchopy kosy a souboj smrtky, stupně detailu (LOD) pro nižší úrovně kvality.

### DELL – 2026-11-27 (session „Crimson Veil – DELL“)
- **O čem jsme mluvili:** příprava DELLu na vývoj podle `Docs/NovyPocitac.md`. Pak proč je hra v editoru rozmazaná a jak zajistit, aby se práce automaticky předávala mezi počítači. Pak převzetí práce od Lenova (hook SessionStart stáhl v0.100.14–18) a měření výkonu na DELLu.
- **Hotovo:**
  - **Benchmark na DELLu (v0.100.20):** build IL2CPP + D3D11 funguje. 1080p **17,1 ms (58 fps)**, 720p 9,0 ms, 540p 6,4 ms. Omezují to pixely na Intel UHD. Asi 7 ms jsou pevné průchody rendereru (z toho SSAO 2,8 ms), asi 6 ms vrstvy pozadí v `Dekorace` (overdraw). Podrobnosti jsou v `Docs/claude/crimson-veil-performance.md`. Volba cíle pro slabé počítače čeká na uživatele (backlog). `bench.ps1` má nově `-Res`. Build zůstal v `C:\Dev\CrimsonVeil-build`, dočasný build bez SSAO v `C:\Dev\CrimsonVeil-build-nossao` (mimo repozitář).
  - Celá instalace: Git, Unity 6000.3.28f1 s IL2CPP, Visual Studio 2026 s C++ a SDK, Blender 5.3, uv a Python. MCP for Unity se automatickým startem, Blender MCP. EditMode 655/655 prošlo. Detaily jsou v sekci Stav.
  - Rozmazaná hra na DELLu: v okně Game bylo zapnuté „Low Resolution Aspect Ratios“ a Windows má zvětšení 150 %. Vypnuto (v0.100.7).
  - Automatická předávka: hook SessionStart (v0.100.8) a tato struktura souboru s pojistkou Stop hook (v0.100.9).
  - `Docs/Backlog.md` (v0.100.10): uživatel chce v gitu seznam nápadů, toho, co se musí a co by se mohlo udělat, včetně dopadů, protože o věcech mluvíme a dělat je jde až za pár dní. Naplněno z otevřených bodů v `Docs/claude/`.
  - Předávka ověřená ve dvou nových sessions. První ukázala, že výstup hooku přes 10 KB se zobrazí jen jako náhled; opraveno ve v0.100.11 (~4,7 KB). Druhá dostala všechno a odpověděla správně.
  - Hook při každé zprávě (v0.100.13): otevřená session si stáhne změny z druhého počítače, jakmile jí uživatel napíše. Pokud se nic nezměnilo, je tichý (~1 s). Ověřeno v dočasném klonu.
  - **ShieldMonk přestavěný (v0.101.0):** uživatel chtěl „adekvátnější zbraň, ne tu hůlku“ a vybral řemdih s novým útokem. Hotové:
    - nový model na úrovni hrdiny (tvář, ruce s prsty, roucha, štít),
    - řemdih (samostatné díly, simulovaný řetěz, vždy ve volné ruce),
    - útok řemdihem na 1,7–2,8 m,
    - štít v pěsti.
    
    Záběry ze hry dostal uživatel. Postup a úskalí jsou v `Docs/claude/crimson-veil-enemy-rebuild.md`.
  - ShieldMonk uživatel schválil („Je to dobré, další“).
  - **HangedMan přestavěný (v0.102.0):**
    - Kostra a herní logika zůstaly.
    - Nový model: vyhublé tělo s žebry, zlomeně padlá hlava s tváří, jazykem a vlasy, roztržená košile, ruce s prsty, bosá chodidla, oprátka s uzlem a okov s řetězem.
    - Společné nástroje pro stavbu jsou v `ArtSource/sculpt_kit.py`.
    - Záběry ze hry dostal uživatel.
  - **Zbylí tvorové (v0.103.0):** uživatel řekl „Předělej všechny ostatní modely“ (tím vzal HangedMana).
    - RootCrawler, AshMoth, LanternWisp, PaperKite a Crow jsou přestavění, se zachovanými jmény dílů.
    - Do kitu přibylo zjemnění a zředění.
    - Řetěz řemdihu je místo volné simulace jedno tlumené kyvadlo: PlayMode test na DELLu ukázal, že se Verletův řetěz roztáčel a skládal.
    - Rendery z Blenderu dostal uživatel.
  - **Výkon nového bestiáře na DELLu (v0.104.0):** uživatel chtěl měřit hlavně Full HD („540p je brutální nouzovka“).
    - Start beze změny: 58 fps.
    - U skupin nepřátel 50–54 fps. Nový `-cvat X,Y` v `Benchmark.cs` postaví hrdinu ke skupině a drží ho nezranitelného.
    - Samotní nepřátelé stojí 0,45–1,0 ms, zbytek dělá pozadí.
    - Vývojový build: GPU 17,5–20 ms na snímek, CPU ~5 ms, takže brzdí jen grafika.
    - Buildy jsou v `C:\Dev\CrimsonVeil-build` (release) a `C:\Dev\CrimsonVeil-build-dev` (vývojový), mimo repozitář.
  - **Optimalizace beze změny vzhledu (v0.105.0):** uživatel řekl „optimalizuj, ale elegantně, ať to nevypadá hnusně“.
    - Full HD na DELLu: start 58 → 72 fps, mezi nepřáteli 50–52 → 62–64 fps.
    - Mlha a papír v InkGrade se čtou z předpečených textur, SSAO běží v polovičním rozlišení a nepoužívaná kopie obrazu je vypnutá.
    - Vzhled jsem kontroloval na snímcích starého a nového buildu.
    - Postup, měření a zamítnuté varianty jsou v `Docs/claude/crimson-veil-performance.md`.
  - **Úrovně kvality (v0.106.0):** uživatel řekl „vyhledej si na netu, jak se tyhle nastavení kvality obecně řeší, a vyřeš to“ (volba v menu existovala, ale jen s jednou úrovní).
    - Úrovně: Nízká, Střední a Vysoká. Každá má vlastní URP asset, vyhlazování nastavuje `QualityPresets.cs`.
    - První spuštění vybere úroveň podle grafiky a v menu je u ní „(doporučeno)“. Volba se ukládá podle jména.
    - Praskliny v kamenech jsou předpečené (−2 ms na všech úrovních).
    - DELL Full HD, start / u nepřátel: Vysoká 82/70 fps, Střední 96/81 fps, Nízká 130/106 fps.
    - **v0.106.2:** u ShieldMonka už prsty nevyčnívají ze štítu, záběr z pěti stran je ověřený. Úkol s HUD byl hotový už ve v0.100.0.
    - **Na Lenovu:** hra si uložila starou kvalitu jako index, takže se načte jako Vysoká. Automatický výběr se projeví jen bez uloženého nastavení.
- **Nehotovo:** rozdělení zbylých ~4 ms pevných průchodů (InkGrade, kopie obrazu a hloubky, HDR). Je potřeba přepínač renderer features v `Benchmark.cs`, nebo dočasné buildy.
- **Rozdělané:** nic, práce je předaná. Odložené („Vlastní“ nastavení kvality, odhad 1,5–2 h) je v backlogu. Necommitnuté jsou jen soubory, které vygenerovalo Unity (`Assets/Settings/Mobile_RPAsset.asset`, `.vsconfig`, `CrimsonVeil.slnx`), ty se necommitují.
- **Rozhodnutí uživatele:** Smart App Control na DELLu je vypnuté. Stačí dvě stálé sessions (DELL, Lenovo), nové se zakládat nemusí.
- **Další krok:**
  - Uživatel posoudí nové tvory.
  - Uživatel vyzkouší úrovně kvality ve hře (menu → Nastavení → Obraz → Kvalita obrazu).
  - Cíl výkonu pro slabou grafiku podle uživatele „zatím nech být“.

### Lenovo – 2026-11-29 a 2026-11-30 (session „Crimson Veil – Lenovo“), předáno po v0.150.2
- **O čem jsme mluvili:** celý den bossové. Modely dělám v Blenderu skripty `ArtSource/<boss>_build.py`, souboje jsou v `Combat/Creatures/<Boss>.cs`. Každý boss má vlastní halu (`ChapterScenes.Build<Boss>Room`) a kartu v menu.
- **Bossové, všichni s modelem, soubojem, halou, kartou a testy:**
  - **Řezník** (v0.116–v0.118): je ve zkušební místnosti i ve vlastní hale (v0.145). Maso na hácích bylo ve hře neviditelné, opraveno ve v0.146: `ButcherCarcass` je ve vlastním souboru.
  - **Morový doktor** (v0.119–v0.122) a **šašek** (v0.121–v0.134): modely přestavěné na úroveň hrdiny (v0.123–v0.136), kontrolované zblízka kvůli cut scénám.
  - **Popravčí** (v0.137–v0.140): ve v0.145 opraveno, že se neotáčel. `CreatureTurn` je struct a v poli `readonly` se `Step` volalo na kopii.
  - **Ent** (v0.141–v0.146), asi 10 m:
    - vyřezaná tvář, oběšenci na větvích (těžké houpání, neusínají);
    - kamera u něj ustoupí (`CameraFraming`);
    - chodí; zásah z dálky ho upozorní;
    - kořeny ze země jsou svazek s drápy.
  - **Smrtka** (v0.147 model, v0.148 souboj): uživatel ji vybral sám („co třeba reaper s kosou?“), sněhuláka odmítl. Popis je v `Docs/claude/reaper-boss.md`.
  - Výběr kapitol v menu je galerie (v0.139).
- **Hotovo a ověřené:** všechny testy prošly (752 EditMode, 254 PlayMode). Občas selže `HeroMoveSetPlayTests.TheHair_KeepsItsStyle…`; samostatně projde, je nestabilní. Snímky každého bosse ze hry uživatel dostal.
- **Nehotovo:**
  - Žádný souboj s bossem uživatel nehrál. Vyvážení všech šesti je odhad.
  - README, obrázky a GIFy v `main` jsou pořád z doby `alpha_10`. Ptal jsem se, jestli je obnovit, a uživatel neodpověděl. Zeptal se, kolik je v `main` commitů (315), a napsal „předej práci“.
- **Rozdělané:** nic. Necommitnuté jsou jen soubory od Unity (`Assets/Settings/Mobile_RPAsset.asset`, `Assets/Resources.meta`, `Assets/_Recovery`, `Assets/InitTestScene*.unity`), které se necommitují.
- **Úskalí z dneška (podrobně v `Docs/claude/*-boss.md`):**
  - Snímky ze hry dělám dočasným PlayMode testem do RenderTexture 1920×1080. Je potřeba `DormancyWatch.Enabled = false`, jinak tvorové mimo záběr hlavní kamery „spí“ ve výchozí póze.
  - Komponenta, kterou editor vloží do scény, musí mít soubor stejného jména jako třída, jinak scéna ztratí odkaz na skript.
  - Rekvizity v ruce se natáčejí podle os vlastní sítě: import nechává v síti osy z Blenderu.
- **2026-11-30 (v0.149.0):** uživatel se ptal na množství kódu: asi 64 400 řádků, z toho testy 18 300. Navrhl jsem sjednotit, co mají bossové zkopírované, a on napsal „pokračuj“.
  - Kostra, úchop a natočení rekvizit v ruce jsou teď společné (`BossRig`, `HeldProp` v `Combat/Creatures/BossRig.cs`).
  - Týká se to řezníka, doktora, šaška, popravčího, enta i smrtky.
  - Chování se nemění.
- **2026-11-30 (v0.150.0):** uživatel řekl „Ano“ na ozvučení smrtky. Má sedm vlastních zvuků (kosa, hák, hodiny, šepot, duše, hrobový zvon, tikání odpočtu). WAV soubory uživatel dostal.
- **2026-11-30 (v0.150.1):** milník `alpha_11` (uživatel: „otaguj to jako alphu a zamerguj do mainu, pak budeme dál pokračovat nad branchí“). `main` je posunutý na v0.150.1 a má 315 commitů. Práce pokračuje na `newFeatures`.
- **Další krok:**
  - Zeptat se, jestli obnovit README a obrázky v `main`.
  - U bossů zbývá jen vyvážení podle hraní.
  - Ostatní je v `Docs/Backlog.md`.
- **Trvá z dřívějška:**
  - Zprávy commitů začínají `vX.Y.Z:` (hook `commit-msg`) a soubor se zprávou musí být bez BOM.
  - Na Lenovu jsou hooky v `C:\_ClaudeAI\unity\.claude\settings.json`. Když se změní `.claude/settings.json` v repozitáři, je potřeba změnu přenést i sem.
  - Restart Unity a MCP: `Docs/claude/unity-mcp-restart.md`.

## Stav
- Větev `newFeatures`, do `main` se slučuje jen na pokyn uživatele. Naposledy sloučeno 2026-11-30 (uživatel: „otaguj to jako alphu a zamerguj do mainu, pak budeme dál pokračovat nad branchí“). `alpha_11` je na v0.150.1 a `main` je na něj posunutý (fast-forward, 71 commitů: bossové, menu jako galerie, kamera u velkých bossů). Předtím `alpha_10` na v0.109.1. 2026-12-03 sloučené `newFeatures` i `newVeil` do `main` (v0.194.3) a práce pokračuje na `main`.
- Výkon: ~350 fps v okně 1080p na Lenovu (v0.100.0). Na DELLu (Intel UHD) 58 fps v 1080p, 111 v 720p (v0.100.20); ve Full HD na Střední (automaticky) 96 fps na startu a 81 mezi nepřáteli, na Vysoké 82/70 (v0.106.0).
- **DELL je připravený k vývoji (2026-11-27):** Git 2.56.1, Unity 6000.3.28f1 + IL2CPP (navíc je tam 6000.6.11f1, projekt ho nepoužívá), Visual Studio 2026 s C++ a Windows SDK 10.0.26100, Blender 5.3 s doplňkem MCP od Blender Lab, uv 0.13.10 a Python 3.12.16, Smart App Control vypnuté. MCP for Unity a Blender MCP fungují, keep-awake běží, Remote Control pro nové sessions zapnutý. Úskalí jsou v `Docs/claude/dell-setup-pitfalls.md`.

## Další na řadě
Všechno, co se má, může nebo čeká na rozhodnutí, je v **`Docs/Backlog.md`** (s dopady a odkazy). V sekci „Musí se“ zbývá jen posouzení přestavěných tvorů uživatelem.

## Rozhodnutí uživatele, která ještě nejsou v CHANGELOGu
- 2026-12-03: kopí při bodnutí dál míří na střed nepřítele (pomoc s mířením), ne vždy vodorovně. Uživatel: „Zatím to necháme tak, jak to je.“
