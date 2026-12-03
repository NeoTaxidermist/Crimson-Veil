# Šála jako tuš podle konceptu (větev `newVeil`, v0.172.2–v0.179.0)

Cílový vzhled: `ArtSource/ref/veil/veil_forms_v1.png` (koncept z ChatGPT, panel 1 = šála v klidu; další panely = zbraně).
Uživatel chce šálu „prostě jako na obrázku“. Každou změnu porovnávej **ve stejném měřítku** a vyjmenuj, co ještě nesedí.

## Jak je šála postavená
- **Kostra (`Veil/VeilSpine.cs`):** volná šála se kreslí na pomalu se vlnící esovité ose (profil změřený na konceptu).
  Kořen je u límce (`CollarLift`), látka k němu stoupá plynule (`CollarRise`). Na hrdinu reaguje jen jemně (zpoždění
  konce při skoku, zploštění v běhu). Fyzika (`VeilSimulation`) šálu jen kotví u krku a převezme ji v saltu, otočce,
  pádu (`FallFade` podle rychlosti hrdiny), u zdi a při proměně ve zbraň (`spineWeight` ve `VeilRenderer`).
- **Prameny:** na kostře se nepoužívá jejich fyzika. Kolem osy se pomalu ovíjejí (`WrapAngle`, jen v obraze,
  hloubka 0) a svazek se svisle rozevírá (`InkFan`, horní vrstvy do oblouku kolem 60 % délky). Od pásu se odlupují
  postupně (`PeelOff`). Široké vrstvy končí špičkou (`WashTipLength`), do spirál se stáčí pás a tenké tahy.
- **Jen ke kreslení (`Strand.drawnOnly`):** světlé průsvitné vrstvy nemají látku v simulaci. Jako látka se třely o
  ostatní a přehýbaly je. Musí být na konci `VeilRenderer.Strands`.
- **Útržky** (pramen kratší než `VeilStrands.TornBit`) plují rovnou ve své výšce. V simulaci jsou celým pramenem.
- **Šířka:** `InkScarfWidth` (široká hned za límcem, zúžená před spirálami). Starý `ScarfWidth` platí jen pro fyziku.

## Shader `Veil` – tuš
- `_InkWash` = volná šála plochá, bez lesku. **Pozor:** po přejmenování vlastnosti měl materiál hodnotu 0 a vzhled
  se vůbec nekreslil. Nové vlastnosti vždy nastav v `Veil.mat` i v `LevelKitMaterials.VeilMat`.
- **Hodnoty materiálu přes `execute_code` ukládej `AssetDatabase.SaveAssetIfDirty` + `ForceReserializeAssets` a ověř je
  v souboru.** `SetFloat` + `SaveAssets` je jednou nechal jen v paměti a refresh je vrátil.
- `_StrokeTex` = `Art/Veil/VeilStroke.png` (tahy štětce z ChatGPT, `ArtSource/ref/veil/veil_stroke_v1.png`, bílé
  pozadí převedené na průhlednost). Řádek podle šířky pramene (`StrokeRow`): 0 široký, 1 užší, 2 vlasové tahy.
- **Závěrečný filtr `InkGrade` převádí do šedi všechno, co není výrazně rudé.** Řídká tmavá tuš přes šedý papír
  proto zešedne. Pravidlo zní: řídká tuš je světlá a růžová, tmavé víno jen tam, kde je tuš hustá. `_RedRamp` je 0,3.
- Při míchání starého a nového vzhledu se do výsledku dostala NaN, proto se při plné tuši starý výpočet nemíchá vůbec.
- Průsvitné vrstvy se kreslí odzadu dopředu po kouscích. Každá změna hloubky nebo pořadí dělá rovný šev, proto má
  tuš na kostře stálou hloubku.

## Zbraně (v0.184.0+): podle změřených panelů, ale bez šály
- **Pravidlo uživatele:** se zbraní v ruce hrdina šálu nemá. Má jen límec, vlákna tuše lehce ovinutá kolem paže
  (`VeilWeaponInk`, tenké) a zbraň. Šála je jen tehdy, když nedrží zbraň. **Šála vedle zbraní na konceptu (panely
  2–6) je chyba konceptu, nekopírovat ji.** Hlídá to `WithAWeaponInHand_HeHasNoScarf_OnlyFibresRoundHisArm`.
- Tvary jsou změřené z panelů v metrech od pěsti (1 px panelu ≈ 5,8 mm):
  - meč: 19° dolů a dopředu, 1,6 m od pěsti, čepel se od záštity zužuje do dlouhé špičky;
  - kopí: z pěsti dopředu, jeden hrot přes čtvrtinu kopí, háčky 0,19 m (4,2 šířky ratiště) a dlouhé zúžení do špičky;
  - bič: v klidu `WhipFlourish`;
  - štít: koule 2 m (`VeilShieldOrb`: průsvitné tělo, karmínový okraj, vířící závoje), spodek na zemi, vrch těsně nad hlavou;
  - luk: srpek z bodů změřených na konceptu (`BowLimb`, `BowLowerLimb`), držený v horní třetině, tenká tětiva
    stažená do V k hrudi (`BowNock`), z jejíhož hrotu vychází šíp. **Pravidlo uživatele:** tvar luku má být celý
    jako na konceptu (`BowDepth` 1), jen paže je na konceptu nereálně dlouhá. Dlouhou paži nekopírovat, tětiva vede
    k hrudi hrdiny ve hře, takže V je mělčí.
- **Styl zbraní (v0.188.0):**
  - Tělo kreslí shader jako pevný tah (`_WeaponSolid`, jen v `Veil.mat`): vlastní sytá karmínová, ne barva průsvitné
    tuše, hřbet, okraj, linky vrstev. Platí pro všechno s tvrdostí (`uv2.x`) nad 0,3. Tahy užší než asi 14 px
    (plamínky) jsou jednolitá čára.
  - Plamínky jsou `VeilWeaponInk.Flame` a **kreslí se stejným kódem jako šála** (uživatel: „jde o stejný design“):
    oblouk natáčením směru (`FlameBend`), konec vírem šály `VeilRenderer.BuildCurl`, kapky shaderem `InkDrop` jako
    `VeilDrops`, šířka nejméně pixel přes `VeilRenderer.VisibleHalf`, tah štětce z řádku 2. Tvrdost `FlameSet` 0,5:
    textura šály, ale hustá karmínová barva zbraně. Šířka, dosah a podíl hořících jsou v `Profile` a `Burning`.
    Staré jazyky pramenů jsou na zbraních vypnuté, kromě štítu. **Nový prvek zbraní nejdřív hledat v kódu šály.**
    Ruce: `Hero.fbx` má vadnou kostru rukou, opravuje ji při importu `HeroHandRigFix`. Kosti ruky jdou zpět na zápěstí.
    Prsty a palec se najdou přímo v síti (řez přes ruku, dvě skořepiny prstu sloučené), klouby se posadí na osu prstu
    a kůže se na ně naváže (v0.194.2). Předtím se prsty ohýbaly jen v kořeni jako tyčky, takže každé sevření
    vypadalo jako pařát a měnit hodnotu sevření nemělo smysl. **Když prsty vypadají špatně, nejdřív ověřit vazbu
    kůže** (počty bodů na článcích, `BakeMesh` při sevření 0/0,6/1), až pak ladit sevření.
    Třísky v pěsti (v0.194.3): měřit protažení hran kůže při sevření 0,6 a 1 a vypsat váhy obou konců nejhorších
    hran. Na snímcích rukou kreslit jen trojúhelníky rukou, jinak se do záběru pletou střepy kabátu a stehna. Pozor
    na odstraňování trojúhelníků podle kostí: obecné pravidlo „koncový článek se nedotýká dlaně“ vyřízlo skutečnou
    kůži malíčku a palce (díry už v klidu), užší pravidlo pro špičku palce zase udělalo cíp. Hlavní příčina třísek
    byla přílišná pěst: konečky v dlani. Pěst drží rukojeť, `FistCurl` 70/75/30; hák na tětivě `DrawGrip` 0,7.
    Sevření kontrolovat přes `BakeMesh`, snímek SkinnedMeshRendereru kamerou v editoru změnu neukáže.
    Luk: napnutá paže s lukem, druhá ruka IK k hrudi (`HeroAnimator.DrawTheString`), tětiva do V (`BowDepth`).
    Směr: u meče, biče a luku tečou od rukojeti ke špičce, u kopí zpět k hrdinovi (`FlowsToTip`, uživatel).
    Štít (`VeilShieldOrb`): jedna slabá výplň, okraj ze soustředných tahů, uvnitř krouživé plameny od okraje dovnitř,
    žádné vnitřní kruhy (uživatel). **Pozor:** `Mathf.SmoothStep(a, b, t)` interpoluje mezi a a b, není to shaderový
    `smoothstep(a, b, x)`; pro náběh použít `Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x))`.
  - Víry štítu mají tvrdost 0,5 (`SwirlSet`), takže mají ostrý okraj a zároveň zůstávají průsvitné.
- Srovnání celku: `Tools/veil/cmp6.ps1 -Tag <tag>` dá koncept a hru vedle sebe a hrdinu zarovná v každém panelu zvlášť.
- Srovnání tvaru zbraní: `Tools/veil/cmpweapon.ps1 -Tag <tag>` dá detail každé zbraně vedle panelu konceptu, oba
  zarovnané na pěst, ve stejném měřítku a s mřížkou po 0,5 m. Pozice pěsti a px/m bere z `<Tag>_marks.txt`, který
  zapisuje dočasný test snímků.
- Ve hře vychází zbraň asi 1,13× větší než kanonický tvar v `VeilFormLibrary`, protože hrdina je ve hře stejně
  zvětšený. **Metry z konceptu (hrdina 1,8 m) se proto do `VeilFormLibrary` zapisují přímo, bez dělení 1,13**
  (dělením vyšel luk o 12 % menší).

## Plynulost (v0.179.3): co dělalo zlomy
Hledání: zmrazit čas (`Time.timeScale = 0`), pak fotit každý pramen zvlášť. Ostatní prameny se schovají šířkou
0,0001, protože `alpha` se na volné látce nepoužívá (`OpaqueLoose` = 1). Pak vypsat body podezřelého pramene
(`vertices`, `centreBase`, `perStrand` přes reflexi) a hledat skok. Pozor: `MainStrand` je 1, pramen 0 je tmavá spodní
vrstva a **není to odbočka** (`branch = start > 0`).
- Všechno, co omezuje odsazení nebo vlnění podle ohybu pásu (`InnerOffset`, `WithinBend`), dělá na kostře v ohybech
  esa hrboly. Na kostře to proto neplatí (`spineWeight`). Platí to i pro prameny, které začínají u krku.
- `ClampFolds` musí měřit ohyb přes víc vzorků a se znaménkem, jinak drobný zlom zúží pás do zubu.
- Přetáčení pásu na hranu (`twistAt`) na kostře nepatří.
- Textura `VeilStroke.png` se neopakuje bez švu. V shaderu se proto prolínají dvě kopie posunuté o půl opakování.
  Zrcadlení nefunguje, dělá zuby ve tvaru V.

## Pravidlo uživatele: žádný pramen se nesmí ostře zalomit (v0.180.0)
- Pojistka je `VeilRenderer.SmoothLine` na konci kreslení každého pramene, až za `ClampFolds`. Nové efekty můžou
  být libovolné, ostrý zlom ale z kreslení nevyjde.
- Hlídá to `VeilSmoothnessPlayTests`: limit je 12 mm na kostře a 50 mm ve fyzice, měřeno přes `SharpestKink`. Když
  test spadne, vypíše pramen a vzorek. Zlom pak hledej postupem výše.
- Vyhlazení stojí v editoru asi 1,3 ms. Kdyby se zpomalilo, test vlasů
  (`TheHair_KeepsItsStyle...`) začne padat, protože vlasy dostanou delší krok. Nepočítat ho po vzorcích s vektory a
  goniometrickými funkcemi.

## Měření a snímky (`Tools/veil/`)
- `TempVeilShots.cs.txt`: dočasný PlayMode test. Zkopíruj ho jako `Assets/_CrimsonVeil/Tests/PlayMode/TempVeilShots.cs`,
  nastav `Tag` a spusť. Vyfotí šálu ve stoje a v chůzi a zbraně z boku na šedém pozadí do `Tools/veil/work/shots`.
  **Necommitovat.**
- `measure.ps1`: změří šálu v násobcích výšky hrdiny: délku, svislý rozsah, střed a tloušťku v desetinách délky,
  barvy (tmavá/střední/světlá). Koncept: `-X0 0 -Y0 0 -X1 715 -Y1 340 -HeroX0 420 -HeroX1 560 -FloorY 322`.
  Hra: `-X1 1200 -Y1 430 -HeroX0 650 -HeroX1 760 -FloorY 458`.
- `cmpscaled.ps1`: koncept a hra vedle sebe se stejně vysokým hrdinou. `neck.ps1` je detail krku.
- Koncept (v0.179.0): délka 1,91, svislý rozsah 0,80, horní okraj 1,07, spodní 0,27, odstíny 29/34/37 %.

## Ještě nesedí (v0.179.0)
- Konec má méně spirál než koncept (tam jsou dvě velké a háčky). Kapky tuše chybí: jako krátké pásy vypadaly jako
  šmouhy, potřebovaly by vlastní kreslení.
- Zbraně: tvar podle konceptu (v0.187.0). Proti konceptu ještě nesedí: bič je menší (pás 3,4 m, na konceptu asi
  4,5 m), ramena luku nejsou štětcová a nemají háčky na koncích, šíp je tenký, vlákna kolem meče se málo kroutí.
