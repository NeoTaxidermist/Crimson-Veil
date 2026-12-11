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
  - Maso: „půlka prasete na háku“ i „vepřová strana jako zátiší“ ChatGPT odmítl kvůli násilí. Jakmile v konverzaci
    jednou odmítne, odmítá tam i mírnější maso. V novém chatu prošlo zadání jako jídlo („a food prop … a large fresh
    rack of pork spare ribs from a medieval market stall … like in old market still-life paintings“), 2026-12-10.
- **Stažení obrázku:** v konzoli stránky (`javascript_tool`) najít `img` v posledním obrázku (`document.elementsFromPoint`
  na jeho místě) a stáhnout ho přes `fetch(img.src)` → blob → `<a download>`. Soubor přistane v `Downloads`, přesunout ho
  do `ArtSource/ref/<jméno>_turnaround.png`, předměty do `ArtSource/ref/weapons/<list>.png`.

## 3. TRELLIS.2 (pevné nastavení = stejný styl modelů)
1. Pohled zepředu: `blender -b --python Tools/trellis/crop_front.py -- <jméno>`. Předměty: `crop_items.py` (tabulka
   `SHEETS`: list → předměty zleva doprava). Výsledek je v `Tools/trellis/work/` (mimo git).
2. `powershell -File Tools\trellis\batch.ps1 -Names <jméno>,<jméno>` → `ArtSource/ai/<jméno>_v1.glb`. Nastavení je pro
   všechny stejné: rozlišení 1024, decimace 300 000, seed 0. Neměnit, jinak se modely budou lišit stylem detailu.
   Jeden model zabere asi minutu GPU, s PRO se denně vejde asi 25–40 modelů.
   Od 2026-12 má Space jiné rozhraní: místo `/image_to_3d` a `/extract_glb` je jedno volání `/generate_glb` (obrázek,
   seed, rozlišení, decimace, textura). `gen.py` si podle seznamu rozhraní vybere to, které Space má.
3. Náhled: `blender -b --python Tools/trellis/sheet.py -- <jméno>` → `ArtSource/ai/<jméno>_v1_sheet.png`.

## 4. Posazení do hry (pevný postup = stejný vzhled ve hře)
- **Lidské postavy:** `ArtSource/<jméno>_ai_fit.py` (nastavení) + `ArtSource/ai_fit.py`.
  1. `blender -b --python ArtSource/<jméno>_ai_fit.py -- measure` vyrenderuje mřížku zepředu i z boku
     (`ArtSource/ai/<jméno>_measure_*.png`).
  2. Klouby (rameno, loket, zápěstí, konečky, koleno, kotník) se měří **zepředu i z boku**. Bez boku ent ztratil předloktí.
  3. Fit a export. Pak **kontrola v Blenderu s pohnutými pažemi** (nic se nesmí trhat ani vznášet), volby `stick_pieces`,
     `shoulder_blend`, `limb_whole`, `arm_r` podle potřeby.
- **Zvířata z pevných dílů:** `ArtSource/ai_parts.py -- crow|moth|crawler|wisp`.
- **Předměty do pěstí:** `ArtSource/ai_weapons.py -- <Jméno> Objekt=předmět`. `!` za předmětem obrátí jeho hlavu (kořeny enta),
  `~` ho otočí o půl kola kolem jeho délky, druhou stranou ven (Řezníkova žebra, `Carcass=ribs~`: bez toho byla vidět
  zadní strana, kterou si TRELLIS domyslel). Po něm u bossů s prsty znovu `boss_fingers.py -- <Jméno>`.
- **Překážky vln bosse** (v0.244.0, Katova ostří a kůly): `ArtSource/ai_hazards.py -- <Jméno> Objekt=předmět@výška[:trojúhelníky[:voxely]][:přepínače]`
  (`@w0.84` = podle šířky; voxely 250 napříč předmětem). Nic nenahrazuje: každý předmět je nový objekt vedle
  bosse, stojí jako na konceptu (líc k -y), počátek uprostřed spodku. Hra ho v prefabu skryje a vlna z něj dělá kopie.
  - Karmín: plocha výsledné sítě je rudá, když je rudých aspoň 40 % ze sedmi bodů na ní (barva nejbližší plochy modelu
    z TRELLIS). Podle středu plochy (jako `ai_weapons.py`) velké trojúhelníky přes krvavý břit zčernaly a kůly se
    železnými hroty přišly o rudé špičky.
  - **Před voxelovou sítí se model svaří a jeho stěny zesílí o dvě buňky** (`Solidify`). TRELLIS udělal kmeny kůlů
    s kůrou, kruh ostří i plechy jako stěny tenčí než buňka. Voxelová síť je roztrhala na stovky cárů: z kůlů
    zůstaly jen železné hroty ve vzduchu, ostří byla rozbitá na střepy a síť nešla zmenšit pod 7–13 tisíc trojúhelníků.
    Hrubší voxely to nespravily. Se zesílením je každý předmět jeden kus a zmenší se na cíl.
  - Drobné úlomky (uzavřené ostrůvky z volných trojúhelníků TRELLIS) se zahodí, jinak se síť nedá zmenšit.
  - **Zkontrolovat ve hře zblízka ze všech stran**, ne jen počty: rozbitý model měl správný počet trojúhelníků
    i karmínu. Rozpad ukázal až snímek (`TempReadmeMedia.M119_ExecutionerModels`, každý předmět zvlášť ze čtyř stran).
  - Přenos UV (`DATA_TRANSFER`) je pomalý: na síť s 30 tisíci plochami přes 8 minut. Dělá se jen jednou, na výslednou.
  - Kostru ani tělo bosse nemění (ověřeno porovnáním FBX), `boss_fingers.py` znovu netřeba.
  - **Přepínače** (v0.249.0, Smrtčiny ruce a náhrobky; každý za dvojtečkou, v libovolném pořadí, popis i v hlavičce skriptu):
    - `y<stupně>`: otočení kolem svislé osy před vším ostatním. **TRELLIS nedrží natočení konceptu:** z osmi modelů
      postavil jeden bokem a dva zády (zrcadlově). Vždy se podívat na náhled `_v1_sheet.png` (čtyři pohledy: zepředu,
      z +X, zezadu, šikmo). Když koncept odpovídá druhému pohledu, je to `y-90`, když třetímu, `y180`.
    - `r<poměr>:f<práh>`: co je karmín (červená nad prahem a nad poměr × silnější ze zelené a modré). Výchozí 3,0 a 0,16
      platí pro krev na černém železe. Rudá vytesaná do šedého kamene potřebuje `r1.7:f0.1`. Změřit předem:
      `blender -b --python Tools/trellis/red_probe.py -- <předmět>` vypíše podíl karmínu při různých prazích a ostrůvky.
    - `o`: karmín jako vlastní slupka nad povrchem. Bez ní vytesaný znak zmizí ze dvou důvodů: leží pod nafouknutým
      povrchem, takže nejbližší plocha původního modelu je šedý okraj (proto se karmín hledá paprskem po normále),
      a je užší než plocha výsledné sítě. Slupka se bere ze sítě dvacetkrát jemnější a přitáhne se k povrchu.
    - `z<podíl>`: pod tímto podílem výšky se za karmín nepočítá nic. Pojistka proti rudohnědé hlíně a kořenům při
      volnějších prazích (u pěti náhrobků se nakonec nic takového na povrch nedostalo).
    - `t<jas>`: uložená textura se zesvětlí nebo ztmaví tak, aby střední jas povrchu (bez karmínu) byl `<jas>`.
      TRELLIS dělá texturu pokaždé jinak tmavou: z pěti stejně šedých kamenů vyšly povrchy 0,13–0,21
      proti 0,24 na konceptu. Změřit: `blender -b --python Tools/trellis/tone_probe.py -- <Jméno> <předpona objektů>`.
      Tmavá textura vadí i v tuši: stínovač z ní bere světlo a stín, z příliš tmavé zbude plochý černý tvar.
      Co je karmín, se dál posuzuje na textuře tak, jak ji TRELLIS vyrobil.
    - `b<x>,<y>,<z>,<poloměr>`: rudá skvrna v daném místě (v podílech krabice předmětu před otočením) se přemaluje
      barvou okolí. TRELLIS z nenápadné šmouhy v konceptu udělal jasně rudou skvrnu. Místo vypíše `red_probe.py`.
    - `g<podíl>` (v0.249.1): **čára země**. Počátek objektu se dá do tohoto podílu výšky místo do nejnižšího bodu.
      Co je pod ním, patří do podlahy a hra si hloubku přečte z modelu (`ExecutionerShapes.Copy(…, out under)`).
      Potřebuje to každý model, který má pod patou něco navíc (náhrobek vytržený s hlínou a kořeny).
      `Objekt=@g<podíl>` bez předmětu jen posune čáru u objektu, který už v souboru je (vteřiny).
  - **Patu modelu nikdy neodhadovat podílem výšky.** Smrtčiny náhrobky se zarážely o odhadnutých 15 %, hlína
    s kořeny ale tvořila 22–26 %: kámen stál na hroudě a uživatel napsal „Ty nahrobky levituji“. Postup:
    `blender -b --python Tools/trellis/foot_probe.py -- <Jméno> <předpona> <složka> [Objekt=podíl …]` nakreslí každý
    model zepředu s dílky po 5 % a čárou ve zkoušeném podílu. Čáru dát 2–3 % nad spodní hranu soklu a ve hře
    zkontrolovat zvětšený výřez místa, kde model stojí na podlaze, vedle podrážek hrdiny.
  - **Když se změní počet materiálových slotů modelu, musí se přestavět prefab bosse.** Jinak kopie kreslí starým
    seznamem materiálů. Přestavba znovu zapeče `Art/Enemy/Motion/<Boss>/*.asset` se zaokrouhlovacím šumem (řád 1e-6):
    před commitem je vrátit `git checkout --`.
  - Modely vln z více běhů skript na konci řadí v souboru do jedné řady podle jména (dřív stály dva běhy v sobě).
  - Snímky zblízka dělat v barvách i v tuši (`TrueColours.On = false; TrueColours.Apply()`): chybějící karmín je vidět
    až v tuši, v barvách ho nahradí textura.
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

## 5. Meshy (placené od 2026-12-03, rešerše z téhož dne)
Uživatel: „máš zaplacený další nástroj, co umí modelovat a na rozdíl od TRELLIS by měl zvládat některé věci navíc, jako
kostry a animace“. Na Lenovu je `meshy-cli` 0.8.9 (npm, globálně) a skilly `meshy-3d-generation` a `meshy-3d-printing`
v `%USERPROFILE%\.claude\skills`. Přihlášení probíhá kódem zařízení: `meshy auth login --device`, kód potvrdí uživatel
v prohlížeči. Klíč do chatu nepatří. DELL zatím nastavený není, postup je na https://www.meshy.ai/api/mcp/install.

**Účet a licence:**
- 1 100 kreditů měsíčně. Kredity se resetují, nepřevádějí se.
- U placeného plánu patří výstupy uživateli. Komerční použití je dovolené a uvádět Meshy se nemusí. U Free platí CC BY 4.0.
- Hotové animace z katalogu Meshy jsou cizí pohyby jako Mixamo, ne naše tvorba ([[crimson-veil-no-stock-art]]).
  Mixamo uživatel pro hrdinu přijal. Pohyby z textu (text-to-motion) generuje AI stejně jako modely z TRELLIS.

**Ceny v kreditech** (https://docs.meshy.ai/en/api/pricing):

| Operace | Kredity |
|---|---|
| model z obrázku nebo z více pohledů, meshy-7.1, s texturou 2K/4K | 30 |
| model z obrázku nebo z více pohledů, meshy-7.1, bez textury | 20 |
| čistá topologie (smart topology t2.5) | 15 (bez textury 5) |
| levný návrh meshy-6-lite | 5 |
| nová textura (retexture) | 10 |
| remesh, UV unwrap | 5 |
| převod formátu | 1 |
| kostra (rigging) | 5 |
| animace z katalogu | 3 za akci, až 10 akcí v jedné úloze |
| pohyb z textu (prime, FBX, 2–10 s) | 10 |
| pohyb z textu (swift, BVH) | 3 |
| obrázek | 3–12 |

Odhad: boss s kostrou a deseti akcemi stojí asi 30 + 5 + 30 = 65 kreditů. Za měsíc tedy vyjde asi 15 bossů, nebo
asi 100 pohybů z textu.

**Co Meshy umí navíc oproti TRELLIS:**
1. **Model z více pohledů** (`multi-image-to-3d`, až 4 obrázky). Naše turnaroundy mají pohled zepředu, z boku i zezadu.
   TRELLIS vidí jen přední pohled a věci do hloubky dělá placaté (koruna enta).
2. **Čistá topologie pro hru** (meshy-t2.5, 100–30 000 trojúhelníků). TRELLIS dává husté sítě, které decimujeme na
   150–300 tisíc trojúhelníků. Čistá síť se lépe ohýbá v kloubech a je rychlejší, ale má méně detailu na detailní
   záběry v cutscénách.
3. **Kostra a animace:**
   - automatický rig humanoida v A/T póze;
   - knihovna 805 akcí: 154 bojových (sek mečem, údery sekerou a kladivem, „Reaping Swing“, kryty, zásahy, smrt),
     176 chůzí a běhů a další, plus animace zvířat (vlk, kůň, liška…);
   - pohyb z textového popisu (text-to-motion), který se dá dát na kteroukoli dvounohou kostru.
4. Remesh na úrovně detailu (LOD), UV unwrap, nová textura a převod formátu (GLB, FBX, OBJ…).

**Jak to u nás použít, seřazeno podle přínosu:**
1. **Pohyby nepřátel a bossů.** Je to největší mezera kvality: dnes se hýbou procedurálně ze sinusovek, bez nápřahu,
   dotažení a přenosu váhy ([[aaa-quality-plan]]). Postup:
   - pohyb z katalogu nebo z textu stáhnout jako FBX;
   - přenést ho přes Unity Humanoid retarget na naši kostru, jako to `HeroMocapBaker` už dělá s Mixamo a Quaternius;
   - procedurální vrstva (míření, IK zbraní, ohlášení útoku) zůstane nad klipem, jako u hrdiny (`HeroMocap.StyleOver`).

   Všechny naše FBX jsou dnes `Generic` (animationType 2). Pro bossy je potřeba rozšířit baker o jejich kostry
   (avatar z jejich kostí). Pozor: smrtka se vznáší a nemá nohy, proto je jako první pilot vhodnější řezník nebo popravčí.
2. **Chybějící pohyby hrdiny** z textu. Mixamo nemá klouzání po zdi, natažení luku k hrudi ani některé útoky.
   Pohyb z textu dodá FBX přímo pro `HeroMocapBaker`.
3. **Modely, u kterých záleží na hloubce,** dělat z turnaroundu přes multi-image (meshy-7.1). Výsledek porovnat
   s TRELLIS na stejném listu a teprve pak rozhodnout.
4. **Naše kostry se nemění.** Rig od Meshy by nahradil naše kosti, IK, SpringBones a s nimi všechny testy. Rig Meshy
   proto slouží jen jako nosič, na kterém vzniknou klipy pro retarget.
5. **Koncepty dál z ChatGPT** podle šablon výše, kvůli jednotnému stylu. Obrázky Meshy použít jen tehdy, když na tom
   uživatel trvá.

**Pravidla:**
- Před každou placenou úlohou říct, co se vytvoří a kolik to stojí, a počkat na souhlas uživatele.
- Koncept dál nejdřív schvaluje uživatel.
- Každá úloha se odešle jednou (`create --async`) a pak se na ni čeká (`wait`). Neúspěch nebo chybějící výsledek
  neznamená automaticky nový placený pokus.
- Výstupy patří do `ArtSource/meshy/<jméno>/`, i se souborem `_meta.json` vedle modelu (ID úlohy pro navazující kroky).
- CLI na Windows při skončení vypíše `Assertion failed … async.c`. Výsledek je přesto v pořádku.

**Pilot na hrdinovi (v0.194.0, 37 kreditů):**
- Kostra Meshy pro hrdinu, akce z katalogu (`meshy/wall_bow_actions.fbx`, skok od zdi) a dva pohyby z textu
  (`meshy/wallslide/motion.fbx`, `meshy/bowdraw/motion.fbx`, SMPL-H). Všechno v `Assets/_CrimsonVeil/Art/Mocap/meshy/`,
  mimo git jako Mixamo.
- Pohyby z textu se importují jako Humanoid (CreateFromThisModel) a pečou se jako ostatní mocap.
- **Úskalí:**
  - klipy z katalogu mají v Unity jméno bez předpony `Armature|`;
  - pohyb z textu může být otočený jinam, než míří hra. Natažení luku mířilo ke kameře, opravuje to `SourceTurn` v bakeru
    (−90°, lockRootRotation, keepOriginalOrientation);
  - pohyb dává jen hrubou pózu. Kontakty (dlaně a chodidla na zdi, tětiva v prstech) dělá dál IK ve `HeroAnimator`;
  - pečení přepíše všechny klipy plovoucím šumem. Před commitem vrátit všechno kromě opravdu změněných klipů, i
    `HeroMocapLibrary.asset` (impact se při novém pečení posunul u kopí a štítu).

**Pilot na bossovi, řezník (v0.216.0, 40 kreditů):**
- Tři pohyby z textu (prime, FBX, 3–4 s): sek shora do země, sek do strany, těžká chůze. Jeden pokus navíc (`chop2`)
  dopadl hůř než první.
- Kostra bossů má stejné názvy kostí jako hrdina, takže se peče stejně: `BossMocapBaker` volá
  `HeroMocapBaker.Bake(…, modelPath)`. Avatar se staví z modelu bosse narovnaného do T-pózy (`TPose`).
- Za běhu se používá `HeroMocap` hrdiny (bez stylové vrstvy). Stav bosse vybírá úsek klipu podle svého průběhu
  (`ButcherMoves`), takže úder klipu dopadne, když dopadne úder hry.
- Zbraň drží rám pěsti (`BossRig.Fist`), takže se otáčí se zápěstím z klipu.
- **Úskalí:**
  - pohyb z textu přehání. Předklon a dřep při dopadu jsou příliš hluboké a ztlumí se jen váhou klipu (prolnutím
    s procedurální pózou);
  - zadání „bends at the waist“ dalo ještě hlubší předklon a dvojitý nápřah;
  - klíč „Walk“ koliduje s chůzí hrdiny (`HeroMocap.GaitStride` ho tempuje rychlostí hrdiny), proto je klíč `HeavyWalk`.

**Zvíře na čtyřech nohách, krysa Morového doktora (v0.240.0, 10 kreditů):**
- Postup: koncept z ChatGPT → TRELLIS (`rat_v1.glb`) → `ArtSource/rat_prep.py` (nos do +Z glTF, nohy na zem, decimace
  na 24 000) → `meshy rig create … --data '{"animation_type":"quadruped"}'` → `ArtSource/rat_fit.py` (pojmenování kostí,
  10 000 trojúhelníků, oči, export do `Art/Enemy/Rat.fbx`).
- Kostra čtyřnožce od Meshy vyjde (váhy kůže dobré), ale **pohyby z katalogu (Cat/Fox/Dog/Rabbit-Run) Meshy na ni
  odmítne** chybou 400 „skeleton was not recognized“, u sítě 292 000 i 24 000 trojúhelníků. Odmítnutí nic nestojí.
- Kosti od Meshy se jmenují `joint_NN`. `rat_fit.py` je pojmenuje podle polohy (cesta ke špičce čenichu je páteř
  a hlava, řetězy k zemi jsou nohy, nejdelší řetěz dozadu je ocas) a pohyb dělá kód (`RatGait`).
- Decimace na 8 000 trojúhelníků před rigem udělala ze srsti střepy. Proto rig na 24 000 a decimace až po něm.
- Oči: v textuře TRELLIS karmín nebyl, proto `rat_fit.py` přidá dvě kuličky ve slotu `RatCrimson` na místa z konceptu.
