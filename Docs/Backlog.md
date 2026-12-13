# Backlog – co se musí, co by se mohlo a nápady

Všechno, o čem jsme mluvili a co se nedělá hned. Sdílí ho oba počítače a hook na začátku každé session ho předá Claudovi spolu s `Docs/Rozpracovano.md`.

**Pravidla (pro Claude):**
- Jakmile s uživatelem probereme něco, co se nebude dělat hned (nápad, „to uděláme později“, otevřená otázka, chyba nalezená mimo úkol), **zapiš to sem ještě v téže odpovědi** a commitni s pushem. Nic takového nesmí zůstat jen v konverzaci.
- Každá položka má: **co**, **proč / kdo to chtěl** (citace uživatele, pokud je), **dopady** (na co to má vliv: kód, výkon, testy, grafika, ostatní položky), **stav** a **odkazy** (poznámky v `Docs/claude/`, soubory, verze).
- Pořadí v sekci = priorita. Když se položka začne dělat, napiš do jejího stavu „rozpracováno na <počítač>“ a podrobnosti dej do `Docs/Rozpracovano.md`. Hotové položky přesuň dolů do „Hotovo“ s verzí; po čase je můžeš smazat, protože historii drží CHANGELOG.
- Neplánuj sám bez uživatele: nové položky zařazuj, ale o pořadí v „Musí se“ rozhoduje uživatel.

Značky: **[rozhodnuto]** uživatel výslovně chce · **[návrh]** můj návrh, uživatel ještě nepotvrdil · odhad: S = do hodiny, M = půl dne, L = víc dní.

---

## Musí se (rozhodnuto, čeká na práci)

### Přechody mezi kameny a cihlami na terénu: krok A hotový, krok B vrácen · M  [krok A ve v0.258.0, krok B ve v0.259.0 a zpět ve v0.260.0, čeká na slovo uživatele ke vzhledu]
- **Co:** na stěnách bloků se potkávají dva vzory, které o sobě nevědí. Oprava má dva kroky.
  - **Krok A, každá stěna jen jeden vzor:** zdivo bez kamenů ze shaderu (kameny jsou cihly samy), skála bez pravoúhlých desek (nepravidelné vystouplé kameny, nebo žádné).
  - **Krok B, propracované spoje:** kde zdivo navazuje na skálu, končí cihly střídavě delší a kratší, některé chybí a u paty leží suť. V ruinách je takových spojů 17 (10 vedle sebe, 7 na sobě). Postaveno ve v0.259.0, uživatel to zamítl a ve v0.260.0 je to pryč.
  - **Jeden materiál na level** se nedělá jako oprava. Je to pravidlo pro další levely: každý má jeden hlavní materiál.
- **Proč:** uživatel 2026-12-12: „Ale nejak mi nesedi ty prechody mez kameny a cihlamy. Jak bys to resil? Pouzivat oboje q neprovazovat? Vylepsit provazani? Nebo treba v kazdem levelu jine?“ Na doporučení (A, potom B) odpověděl: „Udelame to co doporucujes, ale az zitra. Ted si to jenom zapis“.
- **Dopady:** `Silhouette.shader` (část `_GROUND_ON`), `ProceduralMeshes.Terrain` a `TerrainRelief`, `TerrainBlock`, testy `GroundLookPlayTests` a testy terénu v EditMode. Břečťan a kořeny leží přes vystouplé kameny (`ReliefProud`), po změně reliéfu je potřeba je zkontrolovat.
- **Stav:** krok A je hotový ve v0.258.0 a uživatel ho schválil (2026-12-13, „ano“). Krok B byl postavený ve v0.259.0. Uživatel k jeho snímkům: „Tyvlo to je jak pest na oko ty prechody“, a zvolil „Vrátit rovné spoje“. Ve v0.260.0 jsou spoje zase rovné: zuby, kameny u švu, kamenný základ i spadlé cihly jsou pryč. Zůstává asi 6 % chybějících cihel (nikdy dvě vedle sebe), zavřený šev mezi bloky vedle sebe a skála bez vlastních kamenů pod zapuštěnou zdí. Snímky kroku A, kroku B a nynějšího stavu (pravé barvy i tuš) má uživatel. Čeká se na jeho slovo ke vzhledu, potom poběží celý PlayMode.
  - **Možnosti, které uživatel nezvolil:** jen ztišit kameny u spoje; zakrýt švy břečťanem.
  - **Neověřeno:** výkon na telefonu (trojúhelníků terénu v ruinách je 131 814, před krokem A 89 760), cena hledání sousedů při načtení levelu ve hře (v editoru asi 20 ms na 66 bloků) a jestli telefon udrží pásy švu 0,8 a 1,5 mm nad čelem bez problikávání.
  - **Nesedí nebo nezkontrolováno:** hluboko na vysokých zdech jsou stěny skoro černé. Jedné zdi může chybět víc cihel blízko sebe v sousedních řadách (vyloučené je jen vedle sebe v jedné řadě). Uříznutý spodní roh bloku u souseda dál ukazuje pozadí. Šev bloku ležícího na bloku zavřený není. Zeď zapuštěná do skály u x −14 má obě čela v jedné rovině, na snímcích bez vady, v pohybu nezkontrolováno.
- **Odkazy:** `Docs/claude/ground-look.md` (oddíl „Stones and bricks“, i s postupem), snímek stavu před prací `C:\_ClaudeAI\unity\shots\kameny_a_cihly_ted.png`, snímky před a po kroku A `C:\_ClaudeAI\unity\shots\kameny_krokA_*.png`, kroku B `C:\_ClaudeAI\unity\shots\kameny_krokB_*.png`, návratu k rovným spojům `C:\_ClaudeAI\unity\shots\kameny_rovne_*.png`.

### Smrt a znovuzrození hrdiny v kokonu ze šály · L  [hotovo ve v0.251.0, pád do propasti ve v0.254.0]
- **Co:** lepší animace smrti hrdiny. Po smrti se hrdina znovu zrodí v pokleku, obalený kokonem ze šály; kokon se rozvine a hrdina vstane.
- **Proč:** uživatel 2026-12-11: „Chci abys vylepsil animace smrti hrace. A bude se znovuzrozovat v pokleku jakoby obaleny v kokonu z saly a postavi se.“
- **Dopady:** animace hrdiny (`Hero*`, mocap), šála (`Veil*`), oživení u oltáře a po pádu, kamera, testy `Hero`, `Veil`, `Combat`.
- **Stav:** hotovo ve v0.251.0 (pád na záda nebo na obličej, rubáš, potemnění, kokon, poklek, vstání). Uživatel 2026-12-12 rozhodl, že i pád do propasti je smrt (hotovo ve v0.254.0), a délku smrti zatím nechal. PlayMode celý (353 testů, 49 tříd bez místních klipů): první běh 322 z 353, všech 31 selhání způsobilo zbylé zpomalení od Smrťáka (viz Opraveno). Po opravě znovu těch 9 tříd a obě třídy Smrťáka: 146 ze 147. Padá jen známý `HeroMoveSetPlayTests.InTheLowTunnel_TheShieldsRingDrawsIn_AndABlowUpStaysLow` (kruh štítu v nízkém tunelu 1,52 m proti limitu 1,5 m), který padá od v0.178.0 a s touto změnou nesouvisí. Poznámky: `Docs/claude/hero-death-rebirth.md`.
- **Otevřená otázka** je níže v sekci „Čeká na rozhodnutí uživatele“: délka smrti (uživatel: zatím nechat).

### Plastičtější tráva a terén, i ve zkušební místnosti · L  [hotovo ve v0.252.0, tráva opravená ve v0.253.0 a schválená uživatelem 2026-12-12]
- **Co:** lepší textury trávy a terénu, aby nepůsobily ploše. Týká se úrovní i zkušební místnosti a hal bossů (šedé kvádry).
- **Proč:** uživatel 2026-12-11: „A taky chci aby vylepsi textury travy a obecne terenu. Prijde mi to takove ploche. Tim myslim i v te testovaci mistnosti.“
- **Dopady:** `Shaders/Silhouette.shader`, materiály stavebnice (`LevelKitMaterials`), `TerrainBlock`, `ProceduralMeshes`, výkon na telefonu, testy `World`. Souvisí s položkou „Tráva v místnostech bossů“ níže.
- **Stav:** hotovo ve v0.252.0. Skála, kvádry zkušební místnosti a podlahy hal jsou z lícovaných kamenů s měsíčním světlem pod horní hranou, zeď za postavami má velké slabé kameny, tráva má tóny a hladká stébla. Uživatel 2026-12-12 k trávě: „Ta trava vyrusta divne z boku prostredi. A je si necridka a jen ve trech pruzich.“ Opraveno ve v0.253.0: tráva je jedno hustší pole na vršku a nic neroste z líce (`Docs/claude/grass-field.md`). Uživatel 2026-12-12 k nové trávě: „Ano sedi“. Ke kamennému vzhledu se zvlášť nevyjádřil. PlayMode celý (353 testů, 49 tříd bez místních klipů): první běh 322 z 353, všech 31 selhání způsobilo zbylé zpomalení od Smrťáka (viz Opraveno). Po opravě znovu těch 9 tříd a obě třídy Smrťáka: 146 ze 147. Padá jen známý `HeroMoveSetPlayTests.InTheLowTunnel_TheShieldsRingDrawsIn_AndABlowUpStaysLow` (kruh štítu v nízkém tunelu 1,52 m proti limitu 1,5 m), který padá od v0.178.0 a s touto změnou nesouvisí.
- **Odloženo:** „Nová země a tráva: změřit cenu na telefonu“ v sekci „Mělo by se“ a „Kamenný vzhled i pro rekvizity a vzdálené vrstvy“ v sekci „Mohlo by se“.
- **Odkazy:** `Docs/claude/ground-look.md`, `Shaders/Silhouette.shader` (`_GROUND_ON`), `LevelKitMaterials.GroundLook`, `GroundLookTests`, `GroundLookPlayTests`.

### 1. Přestavba nepřátel na úroveň hrdiny – hotovo, čeká na posouzení  [rozhodnuto] · L (každý nepřítel M)
- **Co:** postavit každého nepřítele znovu od nuly s anatomií a detailem jako hrdina. Jeden nepřítel na verzi, každého vyrenderovat a ukázat uživateli. Pořadí: ShieldMonk (`monk_build.py`), HangedMan (`hanged_build.py`), pak tvorové z `creature_kit` (RootCrawler, AshMoth, LanternWisp, PaperKite, Crow). ShadowDouble používá síť hrdiny.
- **Proč:** uživatel 2026-11-26 zvolil přestavbu od nuly, ne rychlé vyhlazení.
- **Dopady:** výkon (kapitola může mít stovky nepřátel; Dormancy a FixBounds z v0.97 to drží, při mnoha nepřátelích na obrazovce budou potřeba LOD), animace (zachovat jména kostí kvůli EnemyAnimator, HeroHands a SpringBones), testy nepřátel, cutscény (detail ze všech stran).
- **ShieldMonk – zadání uživatele (2026-11-27):** „potřebuje adekvátnější zbraň, ne tu hůlku“. Uživatel vybral **řemdih** (hlavice s hroty na řetězu) a **nový útok zbraní** vedle nárazu štítem. Řemdih nahradí růženec v pravé ruce.
- **Stav:**
  - **Hotovo:** přízrak (Wraith, v0.96) a ShieldMonk s řemdihem (v0.101.0, uživatel schválil: „Je to dobré, další“).
  - **HangedMan (v0.102.0):** uživatel ho přijal pokynem „Předělej všechny ostatní modely“.
  - **RootCrawler, AshMoth, LanternWisp, PaperKite, Crow (v0.103.0):** čekají na posouzení uživatelem.
  - Zbývá ShadowDouble, který používá síť hrdiny, takže je hotový s ním.
- **Výkon nových modelů (změřeno ve v0.104.0, DELL, 1080p):** nepřátelé v záběru stojí 0,45–1,0 ms. U skupin nepřátel je to 50–54 fps, na startu 58 fps; rozdíl dělá hlavně pozadí. LOD zatím není potřeba.
- **Odkazy:** `Docs/claude/crimson-veil-enemy-rebuild.md`, `crimson-veil-no-stock-art.md`, `crimson-veil-cutscenes.md`.

---

### 2. Bossové nutí do pohybu: vlny z podlahy a ze stropu  [rozhodnuto 2026-12-09, větev `newBosses`] · L (každý boss M)
- **Zadání uživatele (2026-12-09):** „Potřebuju, aby bossové měli lepší nezávislé mechaniky. Nebo jako má Ent ty kořeny. To maso u řezníka je k čemu? A musí to mít hezky vygenerované modely.“ Pak: „Jde o to, že ty mechaniky musí vynucovat pohyb po aréně. Skrčování, uskakování, skrčený dash. Dash atd. Teď víceméně můžu útočit na nepřátele lukem nebo bičem a nic moc se mi nestane.“ A: „Chápeš, že můžou vyrážet i věci z podlahy nebo naopak padat ve vlnách ze stropu.“ Pak: „založ novou branch a v ní se pusť do těchhle úprav“.
- **Proč teď jde stát a střílet:** skoro všechny útoky jdou nízko (přeskočit) nebo shora na místo (ustoupit), nic ve výšce hlavy, takže skrčení a podklouznutí nejsou potřeba. Dash nemá nezranitelnost (rychlý krok asi 3 m). Z dálky má každý boss nejvýš jeden pomalý útok s dlouhým čekáním.
- **Hala:** všichni bossové bojují ve stejné hale 40 m (zdi na koncích, trám ve 8,8 m, u Enta otevřená nahoru). Plošiny v ní nejsou (uživatel je nechal odstranit, bossové se o ně zasekávali).
- **Společný systém vln:**
  - **Varování 1,0 s předem, u hřebene s mezerou 1,3 s** (do v0.247.0 asi 0,7 s): podlaha praskne a rozsvítí se karmínově; před pádem ze stropu se sype prach a na zemi je stín. Je to i slyšet.
  - **Vzory:** běžící vlna rychlejší než běh (přeskočit nebo projet dashem); hřeben s mezerou (celá řada kromě jedné či dvou mezer); střídání dvou sad v rytmu; kombinace (shora visí věc ve výšce hlavy, pod ní podklouznout, zespodu vyrazí podlaha, přeskočit).
  - Vlny přicházejí mezi útoky bosse, ve 2. a 3. fázi častěji a v kombinacích. Dojdou až ke zdem.
  - Během velké vlny je boss otevřený: kdo se vyhne, může ho trefit.
- **Společná pravidla:** každý útok má jednu odpověď z pohybů hrdiny (nízký: skok; ve výšce hlavy: skrčení nebo podklouznutí; rychlý přes celou šíři: dash, s krátkou nezranitelností asi 0,1 s; chycení: kotoul). Žádná bezpečná vzdálenost. Šípy zepředu boss kryje nebo na ně odpoví.
- **Hratelnost (v0.247.0, uživatel: „boss fight taky musí být hratelný … někdy dokonce oboje pošle přímo proti sobě“):** vždy jen jedna věc najednou (druhá vlna povelu až 0,8 s po konci první, podlaha a strop nikdy zároveň); čas do další vlny běží až od konce předchozí (6 / 4,5 / 3,5 s podle fáze); boss nezačne vlastní úder, dokud vlna ohrožuje místo hrdiny; co běží po zemi, zraňuje jen ve chvíli, kdy vyráží, a na skok je okno nejméně 0,3 s. Platí i pro vlny Smrtky (v0.248.0).
- **Kontrola testem u každého bosse:** hrdina, který stojí na 8 m a jen střílí, do minuty padne; každá vlna má bezpečnou odpověď pohybem. Od v0.247.0 navíc `WaveFairnessTests` (časy měřené pohybem hrdiny) a u každého bosse test s hlídačem `WaveWatch`.
- **Bossové (modely z Meshy, cenu hlásit):**
  - **Řezník:** ze stropu padají háky s půlkami masa v řadě s mezerou a zůstanou viset ve výšce hlavy (podklouznout); z odtokových mříží v podlaze stříká vařící krev v běžící vlně.
  - **Morový doktor:** z děr v podlaze vyběhnou krysy ve vlně; miasma zaplaví podlahu; ze stropu se v řadě snášejí vrány.
  - **Šašek:** z propadel v jevišti vyskakují krabičky s pérem a nožem (střídání); ze stropu sjíždějí pytle s pískem a loutky na provázcích.
  - **Kat:** ze stropu padají ostří gilotin v hřebenu s mezerou; z podlahy vyrážejí kůly ve vlně od místa úderu sekerou.
  - **Ent:** kořeny jako běžící vlna a hřeben místo jednotlivých bodců; z koruny padají větve.
  - **Smrtka:** z podlahy vyrážejí kostlivé ruce a chytí stojícího hrdinu (vyprostit kotoulem); ze stropu padá v pruzích písek z prasklých hodin (zpomalí); padají náhrobky.
- **Pořadí:** společný systém vln a Řezník, pak ostatní.
- **Stav:**
  - Společný systém vln a Řezník jsou hotové ve v0.238.0 (maso ze stropu, krev z podlahy, nezranitelný začátek dashe).
  - Morový doktor je hotový ve v0.239.0: krysy po zemi, vrány ve výšce hlavy, ve 3. fázi příboj miasmatu ve střídavých pruzích. Odchylka od návrhu: vrány letí napříč halou, místo aby se snášely ze stropu.
  - Krysa má model z TRELLIS a kostru od Meshy (v0.240.0). Běh dělá kód (`RatGait`), protože Meshy na kostru krysy pohyby z katalogu nedá.
  - Maso Řezníka jsou žebra z TRELLIS (v0.241.0). Mříž v podlaze uživatel zatím nechce (koncept je v `ArtSource/ref/weapons/butcher_props_hams.png`).
  - Šašek je hotový ve v0.242.0: diriguje a pouští popořadě propadla s panáky na péře (dvě sady střídavě), řadu pytlů s mezerou a loutky ve výšce hlavy. Modely jsou zatím tvary z kódu; skutečné modely přes koncept a TRELLIS až na pokyn uživatele.
  - Kat je hotový ve v0.243.0: vyhlásí dekret, zasekne sekeru do podlahy a pouští popořadě tři řady ostří gilotin (každá s mezerou o kus blíž k němu) a kůly z podlahy ve vlně od místa úderu. Ve v0.244.0 dostal skutečné modely z TRELLIS: pět různých ostří a tři druhy kůlů, vedle sebe nikdy stejné.
  - Ent je hotový ve v0.245.0: po tazích běžící kořeny (pod polovinou i zpět od zdí), hřeben vysokých trnitých houštin s mezerou (pod polovinou dvě řady) a větve z koruny ve dvou sadách střídavě. Pod pětinou vždy dvě vlny za sebou. Odchylky od návrhu: větve Ent vymrští z koruny nad celou halu (nepadají jen pod korunou), všechno jsou tvary z kódu a model velkého kořene zůstal jen na místě, kam Ent zaboří paže. Ve v0.247.0 jsou kořeny sukovité a listy na větvích zmačkané jako v koruně.
    - **Co se od Entovy koruny a kmene ještě liší** (srovnání poslané uživateli 2026-12-11, čeká na jeho posouzení): listy na větvích jsou z rovných plošek s ostrými přehyby, v koruně jsou hladce modelované a skvrnité; v tuši je karmínový záhyb listů jasnější než karmín v koruně; kůra kořenů jsou tahy stínovače, ne textura kmene; kořeny vln jsou štíhlejší a podobnější jeden druhému. Odstranit to půjde jen skutečnými modely (koncept, TRELLIS nebo Meshy), a ty až na pokyn uživatele. Podrobnosti: `Docs/claude/ent-boss.md`.
  - Hratelnost vln všech pěti bossů je upravená ve v0.247.0 (viz „Hratelnost“ výše). **Čeká na posouzení uživatelem na telefonu** (APK `CrimsonVeil-0.247.0.apk`): ověřená je jen testy, ne hraním. Když budou výstrahy pořád krátké, ladí se čísla na jednom místě (`ArenaWaves`). Celá sada testů se pustí, až uživatel hratelnost a vzhled schválí.
  - Smrtka je hotová ve v0.248.0: střídá kostlivé ruce v běžící vlně (chytí stojícího, vytrhne ho dash nebo skluz, pod polovinou se vracejí od zdí), řady náhrobků s mezerou (pod polovinou dvě) a písek z hodin ve střídavých pruzích (zpomalí). Pod pětinou vždy dvě vlny za sebou, druhé jsou náhrobky. Všech šest bossů má vlny.
    - **Odchylky od návrhu:** ze sevření vytrhne dash nebo skluz (v návrhu „kotoul“); písek se sype z celé šířky pruhu, ne z viditelných prasklých hodin u stropu; ruce a náhrobky jsou od v0.249.0 skutečné modely, písek zůstává efektem z kódu.
    - **Skutečné modely rukou a náhrobků** (uživatel 2026-12-11: „Jasne ze chci skutecne modely aby to bylo jako u ostatnich“) · M, **hotovo ve v0.249.0** (uživatel koncepty schválil: „Schvaluju“): tři ruce a pět náhrobků z TRELLIS jsou ve hře. Příkazy a postup jsou v `Docs/Rozpracovano.md` (v0.249.0) a `Docs/claude/reaper-boss.md`. Písek zůstává efektem z kódu; viditelné prasklé hodiny u stropu uživatel nezadal.
    - **Co se od konceptů ještě liší** (v0.249.0, srovnání vedle sebe poslané uživateli 2026-12-11, čeká na jeho posouzení): Modely jsou hranaté (ruce 4000, náhrobky asi 2600–2850 trojúhelníků): zblízka jsou vidět plošky a obrysy jsou zubatější než hladké tvary konceptu. Drobnosti konceptu jsou zjednodušené: lišejník je jen světlá skvrna v textuře, jemná kružba a sloupky gotického oblouku splývají, hluboká prasklina přes náhrobek s lebkou je mělká a krátká, jednotlivé cáry rubáše u třetí ruky a kůstky zápěstí nejsou rozlišené. Karmín je plochá slupka na povrchu, ne zářez s hloubkou. Oči lebky jsou malé a v tuši svítí slabě. Kosočtverec v kamenném kříži je menší než na konceptu. Kořeny a hlína pod náhrobky jsou kratší a hrubší. Ve hře je po dopadu kryje podlaha (od v0.249.1 zaražení po patu kamene, 22–26 % výšky), vidět jsou jen při výstraze a při pádu. Hromádka hlíny pod rukama je menší a nižší než na konceptu. V dočasných vlastních barvách jsou po dorovnání tónu osvětlené plochy kamene světlejší než na konceptu, nejvíc u kamenného a kruhového kříže (hra svítí jedním pevným světlem). V tuši jsou těla černá a z textury zbývá jen náznak světla a stínu. Zadní strany si TRELLIS domyslel. Kamera hry je nevidí. Ve vlně jsou ruce záměrně zrcadlené, pootočené o ±28°, nakloněné o ±7° a velké 0,88–1,06 násobku, takže žádná nestojí přesně jako na listu. Písek je dál průsvitný karmínový závoj se zrnky, ne proud zrn. Podrobnosti: `Docs/claude/reaper-boss.md`.
    - **Výkon vln s modely na telefonu není změřený** · S: řada náhrobků je 29–31 modelů po asi 2700 trojúhelnících (kolem 80 tisíc, dvě řady pod polovinou života 160 tisíc). Ruka má 4000 trojúhelníků a kreslí se jen ty nad zemí, v jedné chvíli nejvýš asi 17 (68 tisíc); Katovy kůly mají 1500. Kdyby telefon při vlnách zpomaloval: ruce přepočítat na 2500 a náhrobky na 1800 trojúhelníků (`ai_hazards.py`, druhé číslo za výškou), případně jednu sdílenou síť místo kopií.
    - **Odloženo, k posouzení při hraní:** držený hrdina nemá vlastní pohyb (stojí, ruka ho drží); těsně u Smrtky je při náhrobcích bezpečno (na sebe je neshazuje, stejně jako ostatní bossové svoje řady); výkon písku na telefonu není změřený (až 7 pruhů po 7 proudech a zrnka).
  - **Čeká na posouzení uživatelem na telefonu** (APK `CrimsonVeil-0.248.0.apk`): hratelnost vln všech šesti bossů je ověřená jen testy, ne hraním.

---

### Řezník – souboj s bossem · S  [rozhodnuto: hotový, ve zkušební místnosti a ve vlastní hale; čeká hraní]
- **2026-11-29:** uživatel chce, aby zůstal jen ve zkušební místnosti („líbí se mi, že má jen testovací místnost“). Ve v0.145.0 dostal i vlastní halu a kartu „Řezník“ (uživatel: „kde je testovací místnost pro řezníka“). Ve v0.146.0 se do hry vrátilo maso na hácích, které tam kvůli chybě nebylo. Zbývá jen vyvážení po hraní.
- **Co:** model je z v0.116.0, ve v0.118.0 je vylepšený a větší (3,31 m). První verze souboje je z v0.117.0. **Ve v0.118.0 je hotový celý návrh:**
  - úchop na hák, hod masem s louží, kryt sekáčkem a krmení u visícího masa, které jde useknout;
  - fáze pod 50 % (zuřivost a padající háky) a pod 20 % (roztočení a závrať);
  - ukazatel zdraví bosse a vlastní zvuky.

  Popis je v `Docs/claude/butcher-boss.md` a v README.

  **Zbývá:**
  - umístění v kapitole nebo kruhu (zatím je jen aréna v testovací místnosti). Mohl by být bossem ruin, nebo podle zásobníku příběhu bossem vlastního kruhu;
  - vyvážení podle hraní;
  - ~~nápad z návrhu „strhne řetěz z opasku“~~ hotovo ve v0.134.0: v prvním řevu zuřivosti sáhne k boku, strhne vnější řetěz s hákem a mrští ho po hrdinovi (0,5 zásahu), řetěz pak chvíli leží na zemi.
- **Proč:** uživatel: „Teď jdeme vyrábět modely bossů. Udělej řezníka. Bude velký.“
- **Dopady:** nový `Creature` script podle ShieldMonka (zbraně vkládané do pěstí), pohyb nohou (má kosti nohou jako hrdina), testy souboje, výkon (72k vrcholů, ale jeden).
- **Stav:** model uživatel přijal („Pro začátek dobrý“). Na návrh mechanik (níže) řekl „Udělej to a hlavně to popiš“. Hotová je minimální verze (v0.117.0), uživatel ji ještě nehrál. Odchylka od návrhu: hák neodrazí úder, ale zdvižený štít. Pak řekl „Udělej to všechno. A taky vylepši ten model, je trochu odfláknutý. A myslím, že by měl být ještě o něco větší“ (v0.118.0, hotovo). Uživatel souboj ještě nehrál.
- **Návrh útoků a obrany (2026-11-28, můj, poslaný uživateli):**
  - *Útoky:*
    1. **Sek shora:** dlouhý nápřah, nedá se vykrýt štítem. Sekáček se zasekne do podlahy asi na 1,2 s a to je hlavní okno pro útok.
    2. **Mávnutí v pase:** rychlejší. Přeskočit nebo podklouznout, štít ho vykryje, ale odhodí hrdinu a vezme šálu.
    3. **Hod hákem na řetězu:** trefí a přitáhne hrdinu k seku. Úder ve správnou chvíli hák odrazí. Minutý hák se zasekne do zdi a řetěz jde použít jako kruh pro bič, přes něj se hrdina dostane za řezníka.
    4. **Úchop zblízka:** proti stání před ním. Krátké varování, nedá se vykrýt, zavěsí hrdinu na hák, kde se musí vymlátit.
    5. **Náraz břichem:** odhodí hrdinu, který stojí těsně u něj nebo za ním. Proti zatlačení do kouta.
    6. **Hod masem na dálku:** proti střílení lukem z bezpečí. Na zemi zůstane kluzká louže.
  - *Obrana:*
    1. **Odolnost těla:** běžné údery ho nezastaví. Ukazatel odolnosti se plní hlavně dokončujícími údery kombo a kopím, plný = dlouhé zapotácení.
    2. **Zástěra zepředu:** polovina poškození. Záda nekrytá, hlava v pytli je slabé místo (úder shora a šíp do hlavy dvojnásob).
    3. **Kryt sekáčkem:** zvedne ho proti šípům a výpadům kopím zepředu, střelba tedy není bezpečná.
    4. **Hojení masem:** u visícího kusu masa se krmí a léčí. Maso jde předem usekat, krmení přeruší úder do hlavy (obžerství, Dantův 3. kruh).
    5. **Setřesení:** po 4 rychlých zásazích odhodí hrdinu břichem, aby se nedal ubít v kuse.
  - *Fáze:* pod 50 % strhne řetěz z opasku a útočí rychleji, z kolejnice nad arénou padají háky. Pod 20 % se v zuřivosti točí se sekáčkem.
  - *Minimální první verze:* sek shora se zaseknutím, mávnutí, hod hákem, odolnost těla a slabá záda, náraz břichem. Zbytek až po hraní.

### Morový doktor – druhý boss · M  [rozhodnuto: souboj hotový včetně havranů, fází a zvuků; zbývá vyvážení]
- **v0.134.0:** vlastní zvuky: ťuknutí hole, švih kadidelnice, tříštění lahvičky, kašel, krákání havranů, zasyčení při zmizení a vynoření.
- **v0.122.0:** uživatel řekl „dodělej havrany a další fáze“.
  - **Havrani:** rozevře plášť a vypustí hejno (stávající Havraní roj) na hrdinu ve 3–10 m. Další až když hejno zmizí.
  - **Pod 50 %:** rozkašle se, praskne mu maska (kape z ní karmín), nápřahy ×1,25 rychlejší a za sebou nechává obláčky mlhy.
  - **Pod 20 %:** celou halu zaplní hustá mlha, kterou nic nerozežene (šála pomalu slábne, hrdina se brodí). Zvedne se, až padne.
- **v0.120.0:** uživatel řekl „Ano, postav ho ve vlastní testovací místnosti“.
  - **Hotová první verze:** výpad holí (štít ho odrazí a doktor zůstane otevřený), morová mlha (bere sílu šály a zpomaluje, štít nebo bič ji rozežene), hod lahvičkou s jedovatou louží (šíp ji sestřelí), zmizení a vynoření za hrdinou, odskok po dvou ranách, rozbitná kadidelnice.
  - **Vlastní místnost:** scéna `PlagueRoom`, třetí karta v menu.
  - **Ukazatel zdraví:** je teď obecný pro každého bosse (`IBoss`).
  - **Popis:** `Docs/claude/plague-doctor-boss.md`.
  - **Zbývá z návrhu:** vyvážení podle hraní (havrani a fáze v0.122.0, zvuky v0.134.0).
- **Co:** model je hotový ve v0.119.0 (`ArtSource/plague_build.py`, `Art/Enemy/PlagueDoctor.fbx`), 2,85 m i s kloboukem.
  - Vysoký, hubený a shrbený, ve voskovaném plášti po kotníky s roztrženým lemem a peleríně s vysokým límcem.
  - Kožená maska s dlouhým zahnutým prošitým zobákem, kulatá karmínová skla v mosazných obroučkách a řemínky.
  - Široký klobouk s karmínovou páskou, dlouhé prsty v rukavicích, opasek s lahvičkami a brašnami, vysoké přezkované boty.
  - Samostatné díly: hůl s lebkou havrana (`Cane`) a kadidelnice na řetízku se žhavým uhlíkem (`Censer`).
- **Proč:** uživatel: „Udělej morového doktora“ (2026-11-29). Je to další z jeho seznamu nepřátel.
- **Návrh útoků a obrany (2026-11-29, můj, poslaný uživateli):** schválně jiný než řezník. Bojuje na dálku a prostorem, ne hrubou silou.
  - *Útoky:*
    1. **Morová mlha:** rozhoupe kadidelnici a vypustí karmínový oblak (asi 3 m, 5 s). V mlze hrdinovi ubývá síla šály (ne život) a zpomalí. Mávnutí štítem nebo bičem mlhu rozežene.
    2. **Výpad holí:** rychlé píchnutí na 2,5 m s krátkým varováním. Štít ho vykryje a hůl se mu odrazí, to je okno k útoku.
    3. **Hod lahvičkou:** letí obloukem a na zemi zůstane na 3 s jedovatá louže. Šíp ji sestřelí ve vzduchu a pak se rozbije nad ním.
    4. **Havrani:** z pláště vypustí hejno (stávající Havraní roj). Bič jich srazí víc najednou.
    5. **Zmizení v mlze:** rozplyne se v oblaku a objeví se za hrdinou. Napřed se v mlze rozsvítí jeho karmínová skla.
  - *Obrana:*
    1. **Lehké tělo:** vydrží méně než řezník, ale po dvou rychlých zásazích odskočí dozadu, takže se za ním musí jít.
    2. **Kadidelnice:** jde rozbít (3 zásahy) a bez ní už nevypouští mlhu.
    3. **Maska:** zobák je slabé místo. Pod 50 % života maska praskne.
  - *Fáze:* pod 50 % praskne maska, dýchá vlastní mor, je rychlejší a mlha se šíří sama. Pod 20 % se mlha rozleze po celé aréně a vidět je jen kolem kadidelnice a jeho očí.
  - *Minimální první verze:* mlha, výpad holí, hod lahvičkou, zmizení v mlze, lehké tělo a rozbitná kadidelnice. Havrani a fáze přijdou potom.
- **Dopady:**
  - nový skript podle řezníka (zbraně v pěstech, pózy, testy);
  - mlha je nový efekt: měřit výkon na DELLu, je to průhledná vrstva;
  - odvod šály v mlze sahá do `VeilController.Charge`;
  - aréna ve zkušebně? (řezník tam je, uživatel to chce tak).
- **Stav:** souboj je hotový (v0.120.0, havrani a fáze v0.122.0) a uživatel ho ještě nehrál.

### Smrtka s kosou – šestý boss · L  [rozhodnuto: uživatel řekl „co třeba reaper s kosou?“; model hotový (v0.147.0), souboj čeká na jeho souhlas]
- **v0.147.0:** model (`ArtSource/reaper_build.py`, asi 3,1 m): vznáší se, kutna s cáry, kápě s karmínovou podšívkou, lebka s uhlíky v očích, kostlivé ruce, přesýpací hodiny s karmínovým pískem a kosa.
- **Návrh souboje (můj):** sek kosou, přitažení hákem kosy, otočené přesýpací hodiny (zpomalí hrdinu), průchod tmou, vyvolání duší. Je nehmotný, pevný je jen během svých útoků a chvíli po nich. Fáze: pod 50 % prasknou hodiny, pod 20 % se spustí odpočet. Podrobně v `Docs/claude/reaper-boss.md`.
- **v0.148.0:** souboj hotový podle návrhu (uživatel: „Ano“), místnost `ReaperRoom`, karta v menu, testy.
- **v0.150.0:** vlastní zvuky (kosa, hák, přesýpací hodiny, šepot, kvílení duší, hrobový zvon, tikání odpočtu).
- **Zbývá:** vyvážení podle hraní.

### Ent – pátý boss · L  [rozhodnuto: uživatel řekl „udělej pak i toho enta“; hotový ve v0.141.0, zbývá vyvážení a kontrola zblízka]
- **v0.141.0:** model, souboj s oběšenci na větvích (nápad uživatele), místnost `EntRoom`, karta v menu, zvuky, testy. Podrobně v `Docs/claude/ent-boss.md`.
- **v0.142.0:** model přestavěný od základu (uživatel: „to je snad vtip“), ověřený zblízka.
- **v0.143.0:** 1,6× větší (asi 10 m).
- **v0.144.0:** děsivější tvář, paže vyrůstající z kmene, detaily (trny, suky, choroše, smyčky), oběšenci se houpají těžce a jen trochu.
- **v0.145.0:** kamera u něj ustoupí, chodí od začátku, útok z dálky ho upozorní a kořeny dosáhnou daleko.
- **Zbývá:** vyvážení podle hraní.

### Popravčí – čtvrtý boss · L  [rozhodnuto: uživatel řekl „hned začni vytvářet ty další“; model i souboj hotové (v0.138.0); zbývají zvuky a vyvážení]
- **v0.137.0:** model (`ArtSource/executioner_build.py`, 2,9 m): karmínová kápě se štěrbinami, popruhy, sukně z pruhů, oprátka, sekera.
- **Návrh souboje (můj):** hněv. Rozsudek (značka na hrdinovi, pak padá přízračná čepel), sek shora (nedá se vykrýt, sekera uvízne), mávnutí (přeskočit), výpad (o zeď se omráčí). Zuřivost se plní ranami; když hrdina přestane útočit a uhýbá, vyčerpá se a popravčí poklekne. Fáze: pod 50 % padají čepele, pod 20 % dva rozsudky naráz. Podrobně v `Docs/claude/executioner-boss.md`.
- **v0.138.0:** souboj hotový podle návrhu, vlastní místnost `ExecutionerRoom`, pátá karta v menu.
- **v0.140.0:** vlastní zvuky.
- **Zbývá:** vyvážení podle hraní.

### Šašek – třetí boss · L  [rozhodnuto: celý návrh hotový (v0.134.0); zbývá vyvážení]
- **v0.134.0:** uživatel: „dodělej ty rozpracované věci u bossů“.
  - **Krabička s pérem:** hodí ji hrdinovi k nohám, krabička chrastí a natahuje se (0,7 s), pak z ní vyskočí hlava na péru a vyhodí hrdinu do vzduchu. Jedna rána ji rozbije dřív. Nejvýš dvě naráz.
  - **Posměch:** minutá rána blízko něj (do 4 m), která nic nezasáhne, ho rozesměje; pak je 3 s rychlejší a nabíjí útoky ×1,5.
  - **Fáze:** pod 50 % jeho stíny útočí s ním (napodobí nože, kruh smíchu i salto, kruh stínů je jen klam). Pod 20 % zhasne světlo, vidět je jen kruh kolem hrdiny a červené oči šašků. Světlo se vrátí, až padne.
  - **Vlastní smích** místo tichého řevu.
- **v0.122.0:** uživatel řekl „šaška chci taky, tak prostě udělej obojí“. Hotová minimální první verze z návrhu:
  - vějíř nožů (štít je odrazí zpátky na něj), salto přes hrdinu a bodnutí zezadu, kruh smíchu po zemi (přeskočit), dva dvojníci (jedna rána je rozptýlí, necinkají a problikávají), přemet od první rány;
  - vlastní místnost `JesterRoom`, čtvrtá karta v menu;
  - popis: `Docs/claude/jester-boss.md`.
  - **Zbývá z návrhu:** vyvážení podle hraní (krabička, posměch, fáze a smích jsou hotové ve v0.134.0).
- **Co:** model je hotový ve v0.121.0 (`ArtSource/jester_build.py`, `Art/Enemy/Jester.fbx`), asi 2,5 m i se špičkami čepice.
  - Vytáhlý, dlouhonohý akrobat v podřepu, připravený ke skoku.
  - Přiléhavá tunika s harlekýnskými kosočtverci (inkoust a karmín) a cípatým lemem, na každém cípu rolnička. Vzadu visí cíp, který se houpe.
  - Velký skládaný okruží ve dvou barvách.
  - Dvoubarevné punčochy a rukávy (každý rukáv v barvě opačné nohy).
  - Dlouhé špičaté boty stočené do rolničky.
  - Čepice se třemi plandavými cípy s rolničkami, které se houpou na kostech Tatter.
  - Hladká černá maska s vyřezaným karmínovým šklebem plným zubů, šikmými štěrbinami očí s karmínovým leskem a karmínovými kosočtverečnými slzami.
  - Samostatné díly: marota (hůlka se šklebící se hlavičkou ve vlastní čepičce, `Marotte`) a vrhací nůž s karmínovým ostřím (`Knife`).
- **Proč:** uživatel: „Další boss“ (2026-11-29). Ze seznamu (řezník, morový doktor, šašek, popravčí, ent) jsem vybral šaška jako nejodlišnějšího od prvních dvou. Řezník je hrubá síla, doktor prostor a mlha, šašek hbitost a klam.
- **Návrh útoků a obrany (2026-11-29, můj, poslaný uživateli):**
  - *Útoky:*
    1. **Vějíř nožů:** ze skoku hodí tři nože do vějíře. Zdvižený štít je **odrazí zpátky**, a když letí na něj, zasáhnou ho.
    2. **Salto přes hrdinu:** přeskočí ho a bodne zezadu. Napřed zacinkají rolničky, to je varování.
    3. **Smích maroty:** hlavička na marotě se rozchechtá a vyšle kruh zvuku po zemi, který omráčí. Musí se přeskočit.
    4. **Dvojníci:** rozdělí se na tři. Jen pravý cinká rolničkami a vrhá stín. Zásah do falešného ho rozplyne a šašek se zasměje (ztracený čas).
    5. **Krabička s pérem:** položí na zem past, která vyskočí, když přes ni hrdina přejde. Jde rozbít ranou.
  - *Obrana:*
    1. **Hbitost:** první ránu z komba často odvrátí přemetem stranou. Trefit se dá v doskoku a po vlastních útocích.
    2. **Posměch:** když hrdina mine, šašek se směje a na chvíli zrychlí. Trestá zbytečné máchání.
    3. **Maska:** zásah do masky ji nalomí. Pod 50 % praskne a šklebem z ní kape karmín.
  - *Fáze:* pod 50 % útočí ve dvojicích s dvojníkem. Pod 20 % zhasne světlo, je slyšet jen cinkání rolniček a vidět jen jeho karmínový škleb.
  - *Minimální první verze:* vějíř nožů (štít je odrazí), salto přes hrdinu, kruh smíchu, dvojníci, hbitost. Krabička, posměch a fáze přijdou potom.
- **Dopady:** nový skript podle doktora (akrobacie: skoky a salto mění výšku, potřeba pózy ve vzduchu), odrážení projektilů štítem (dosud se nic neodráží), iluze (kopie modelu s vlastním pohybem), vlastní zkušební místnost a karta v menu jako u doktora.
- **Stav:** první verze souboje je hotová (v0.122.0) a uživatel ji ještě nehrál.

## Čeká na rozhodnutí uživatele

### Smrt hrdiny trvá 3,5 s: zkrátit? · S  [uživatel 2026-12-12: „cas zatim nech“, konečné rozhodnutí později]
- **Co:** od smrtelné rány do chvíle, kdy hráč zase ovládá hrdinu, uplyne asi 3,5 s (pád 1,2 s, rubáš a potemnění 0,6 s, kokon 0,5 s, rozvinutí a vstání 1 s, zastavení při ráně 0,2 s). Před v0.251.0 to bylo 1,4 s.
- **Proč:** při opakovaných pokusech o bosse může delší čekání vadit. Animace ale potřebuje čas, aby byla čitelná.
- **Možnosti:** nechat; zkrátit ležení a kokon (asi na 2,5 s); nebo dovolit stiskem přeskočit rovnou do kokonu.
- **Dopady:** konstanty v `PlayerHealth`, test `HeroRebirthTests.ADeath_IsNotALongWait`.
- **Stav:** uživatel 2026-12-12: „cas zatim nech“. Zůstává 3,5 s, dokud neřekne jinak. Smrt pádem do propasti trvá asi 1,8 s (v0.254.0).

### Kokon i po pádu do propasti? · S  [rozhodnuto 2026-12-12, hotovo ve v0.254.0]
- **Co:** po pádu pod úroveň (`PlayerController.Fell`) se hrdina dál vrací okamžitě, bez kokonu. Kokon je jen po smrti zásahem.
- **Proč:** pod úrovní není tělo, které by šála ovinula, a pád do propasti je častá drobná chyba při skákání; delší návrat by tam zdržoval.
- **Možnosti:** nechat okamžitý návrat; nebo krátký kokon bez rubáše (asi 1,5 s).
- **Dopady:** `PlayerController` (`Fell`, `Respawn`), `PlayerHealth`, testy `Motor` a `Hero`.
- **Stav:** rozhodnuto a hotovo. Uživatel 2026-12-12: „Ano samozrejme ze i pad je smrt.“ Od v0.254.0 pád pod úroveň hrdinu zabije: obraz potemní, hrdina se zrodí v kokonu u místa odpočinku (asi 1,8 s) a karmín zůstane tam, kde naposled stál.

### Tráva v místnostech bossů: nechat, nebo zrušit? · S  [uživatel 2026-12-11: „Zatim nechat“, konečné rozhodnutí později]
- **Co:** od v0.250.0 jde v pauze v místnosti bosse zapnout trávu na podlaze (tlačítko „Tráva: vypnutá / zapnutá“, i na telefonu). Je to přepínač na zkoušku vzhledu. Po rozhodnutí uživatele se buď tráva v halách nechá natrvalo (bez přepínače, nebo s přepínačem v Nastavení → Obraz), nebo se s přepínačem odstraní.
- **Proč:** uživatel 2026-12-11: „dej mi volitelnou moznost zapnout travu v mistostech bosu. Potrebuju mit moznost to ted pro testovani designu zapnout a vypnout i ma telefonu.“
- **Dopady, pokud tráva zůstane:**
  - **Čitelnost v tuši:** Smrtčiny ruce jsou v trávě černé na černé a vidět jsou hlavně jejich karmínové nehty. Totéž je potřeba projít u výstrah ostatních bossů, které leží na podlaze, a u karmínových kapek.
  - **Přední hrana:** od v0.253.0 tráva začíná 15 cm za hranou podlahy a přes hranu nic nepřesahuje (dřív přední řada přesahovala, kořeny až 12 cm pod vrškem).
  - **Výkon:** asi 1 480 stébel a 15 tisíc trojúhelníků navíc. Na telefonu neměřeno.
  - **Od v0.252.0:** stéblo má 8 dílů místo 5, tedy asi 24 tisíc trojúhelníků. Tráva už není černá silueta, špičky jsou šedé. Čitelnost výstrah bossů v trávě je proto potřeba projít znovu.
  - **Od v0.253.0:** tráva je jedno pole přes celou podlahu místo tří řad: 3 444 stébel, 30 tisíc trojúhelníků, pět kusů. V dráze postav je snížená na 60 %. Na telefonu neměřeno.
- **Stav:** přepínač hotový a otestovaný, výchozí stav vypnuto (APK v0.250.0). Uživatel 2026-12-11 na otázku, jestli má tráva zůstat: „Zatim nechat“. Přepínač tedy zůstává, jak je. Natrvalo se tráva nedělá a neodstraňuje se, dokud uživatel neřekne konečné slovo. Čitelnost výstrah v tuši se bude řešit, až když tráva zůstane natrvalo.
- **Odkazy:** `Docs/claude/boss-hall-grass.md`, `World/HallGrass.cs`, `PauseMenu.Grass`, `GameSettings.BossGrass`.

### Nižší kvalita pro slabší telefony · M  [návrh, čeká na rozhodnutí]
- **Co:** hra pozná slabší telefon podle čipu a sama sníží náročnost. Úroveň půjde přepnout i v Nastavení. Na silných telefonech (jako ten uživatelův) zůstane všechno beze změny. Možnosti snížení:
  - nižší rozlišení vykreslování (dnes 0,80);
  - méně pramenů v šále;
  - jednodušší stíny a efekty.
- **Proč:** uživatel se 2026-12-04 ptal: „pobezi to i na horsich telefonech nez mam ja?“. Odpověď: spustí se, ale 60 fps asi neudrží.
  - **Telefon uživatele:** Xiaomi 2506BPN68G s Mali-G925 patří ke špičce. Hra na něm stojí GPU 8–12 ms a hlavní vlákno 6,6–7,5 ms z rozpočtu 16,7 ms.
  - **Střední třída (odhad):** grafika je 3–5× slabší, takže spíš 30 fps nebo méně. Procesor je asi 2–3× pomalejší, tedy hlavní vlákno 15–20 ms.
  - **Neměřeno:** na jiném telefonu se hra zatím nezkoušela.
- **Požadavky hry:** Android 7.1+ (minSdk 25), jen ARM64, Vulkan se záložním OpenGL ES 3.
- **Dopady:**
  - **Vzhled:** kvalita šály a zbraní na slabých telefonech klesne. Uživatel trvá na zachování kvality, proto rozhoduje on.
  - **Kód a nastavení:** detekce zařízení, URP asset nebo úrovně kvality, počet pramenů ve `VeilRenderer`.
  - **Ověření:** testy vykreslování a zkouška na slabším telefonu nebo aspoň se sníženým nastavením.
- **Stav:** návrh. Uživatel zatím jen řekl, ať se to zapíše. Rozhodnutí, jestli to dělat, nepadlo.
- **Odkazy:** měření z telefonu v `Docs/Rozpracovano.md` (v0.205.x, optimalizace).

### Modely, animace a souboj na úrovni AAA  [rozhodnuto, rozpracováno na DELL] · L (týdny)
- **Rozhodnutí uživatele (2026-11-30):**
  - **AI základ modelů:** ano („Ano, AI základ“). Pravidlo „všechno skriptem“ tím padá pro základ postav, dopracování do tušového stylu dělám já.
  - **Pohyby:** „Animuj ručně. Ale pokud by to bylo nutné, natočím video.“ Klíčové pózy v Blenderu podle referencí; mocap jen když ruční nestačí.
  - **Rozpočet:** jen zdarma (žádný Cascadeur ani placené kredity).
  - **Začátek:** vzorový kus, hrdina a smrtka.
- **Zdarma dostupné AI 3D:**
  - Hunyuan3D licence vylučuje EU, takže nejde použít.
  - Microsoft TRELLIS.2 má licenci MIT. Běží přes Hugging Face Space v prohlížeči, uživatel se musí přihlásit.
  - Meshy zdarma dává 100 kreditů měsíčně pod CC BY, takže stačí uvést Meshy v titulcích.
  - Tripo zdarma raději ne.
  - Podrobnosti v `aaa-quality-plan.md`.
- **Doporučený postup bez placení a s čistou licencí** (uživatel 2026-11-30: „licenčně to musí být správně a zároveň za to nechci platit“):
  - **Nástroj:** TRELLIS.2 (MIT) přes Hugging Face Space s bezplatným účtem, generuje se na grafice zdarma s denním limitem.
  - **Vstupní obrázky:** jen naše vlastní, tedy rendery našich modelů z Blenderu nebo kresby uživatele. Nic cizího ani z obrázkových AI s nejasnými podmínkami.
  - **Steam:** při vydání vyplnit povinné ohlášení obsahu vytvořeného s AI. Je zdarma.
  - **Záloha:** Meshy zdarma, pod CC BY se uvede v titulcích.
- **Úroveň kvality „Ultra“** (uživatel 2026-11-30: „počítej s tím, že hráči můžou mít silnější stroje než já, takže tam budou i nastavení na ultra kvality“):
  - Modely stavět v plném detailu (Ultra) a pro nižší úrovně dělat stupně detailu (LOD).
  - V `QualitySettings` přibude úroveň „Ultra“ nad „Vysoká“ (vyšší rozlišení stínů, plné SSAO, jemnější šála apod.).
  - Dopady: `QualityPresets`, testy kvality, výkon měřit i na Lenovu.
- **TRELLIS.2 funguje přes API** (`Tools/trellis_gen.py`, venv s `gradio_client` v `C:\Dev\CrimsonVeil-tools\trellis`):
  - Token je v proměnné `HF_TOKEN` v uživatelském prostředí DELLu (uložil ho uživatel přes `setx`). Celá čísla v parametrech jsou nutná, jinak export spadne na AssertionError.
  - Bezplatný limit je asi 3 modely denně (každý ~40–80 s GPU).
  - **Hrdina v1:** `ArtSource/ai/hero_v1.glb`, 294 tisíc trojúhelníků, náhled `hero_v1_sheet.png`.
  - **Smrtka:** čeká na obnovení limitu (vstup `C:\Dev\CrimsonVeil-tools\trellis\reaper_front.png` = levá třetina `reaper_turnaround.png`).
- **Posouzení nového hrdiny uživatelem (2026-11-30):** „super práce, ale“:
  - **Vis na římse:** „nemá ty ruce nějak daleko nad hlavou? a neměl by se u toho opírat třeba nohou a kolenem? takhle přece nikdo normální na zdi nevisí“.
  - **Odraz ode zdi:** „je divný“.
  - **Klouzání po zdi dolů:** „příšerné … je tam dokonce i noha obráceně a jsou tam prostě mezery“.
  - Uživatel: „to má taky někdo na netu určitě zpracované dobře“.
  - Rozpracováno na DELLu.
  - **Zjištěno (snímky ze hry):**
    - Vis je „free hang“ (Mixamo `HangIdle` = mrtvý vis, ruce natažené nad hlavou, nohy volně).
    - Klouzání je čelem ke zdi ~30 cm od ní, koleno nahoře a chodidlo míří dozadu.
    - Odraz se otočí ke kameře a skrčí nohy, nohama se od zdi neodrazí.
  - **Praxe:** „braced hang“ = nohy opřené o zeď, „free hang“ = volně (https://forums.unrealengine.com/t/advanced-climbing-system/51566/60, https://mocaponline.com/blogs/mocap-news/climbing-animation-games-guide). Klouzání: ruce na zdi, nohy tlačí do zdi, pomalý sjezd jako tření, při odrazu ruce pustí (https://mocaponline.com/blogs/mocap-news/platformer-animation-guide).
  - **Mixamo má (ověřeno 2026-11-30):**
    - pro vis: „Braced Hang“, „Jumping To Hanging“, „Braced Hang To Crouch“ (vylezení), „Braced Hang Drop“, „Free Hang To Braced“, shimmy a hop;
    - pro zeď: „Jump From Wall“ (z přikrčení na zdi odraz), „Wall Run To Jump Pose“;
    - klouzání po zdi samotné v Mixamo není, poslouží první snímek „Jump From Wall“ s IK rukou a chodidla na zdi.
  - **Postup:** uživatel se přihlásí do Mixamo v Chromu → stáhnout X Bot (reference T-pózy pro `HeroMocapBaker`) a uvedené pohyby → upéct jako `HangIdle`, `HangCatch`, `Mantle`, `WallJump` a nově klouzání.
  - **Pozor:** zdrojové FBX Mixamo jsou mimo git a jsou jen na Lenovu (`ArtSource/mocap`). Na DELLu se upečou jen nové pohyby.
  - **v0.154.0 hotovo:**
    - Vis = Mixamo „Hanging Idle (Hanging By Hands Against Wall)“, tedy opřený vis, váha 0,9.
    - Klouzání = začátek „Jump From Wall“ (přikrčení na zdi), váha 0,9.
    - Odraz bez natočení boků z pohybu a s okamžitou otočkou od zdi.
    - Pekárna ponechá klipy, jejichž zdroj na počítači není.
    - Na DELLu jsou v `ArtSource/mocap` (mimo git): `X Bot.fbx` (mixamo/), `Braced Hanging Idle.fbx`, `Braced Hang To Crouch.fbx`, `Jump From Wall.fbx`.
  - **Uživatel po v0.154.0 (testovací místnost):** „reálně i to, co jsi udělal, prostě nefunguje, vidět klouzám před zdí… když zůstanu jen viset, tak tam nějak divně složí nohy. To si ze mě děláš legraci… udělej to pořádně“. Má se řešit i vylezení („ano obojí“).
    - **v0.155.0:** příčiny změřené v testovací místnosti. Ve visu kód jen odtlačoval chodidla od kamene a házel kolena do strany, takže kolena skončila ve výšce boků. Při klouzání koleno nebo špička v kameni odsunula celé tělo od zdi. Nově: ve visu chodidla na zdi (vzdálenější noha pokrčená, bližší níž), bez zdi pod hranou nohy volně dolů. Při klouzání se tělo přitáhne ke zdi (boky 0,3 m), dlaně leží na kameni (vzdálenější výš) a obě chodidla jsou na zdi. Čeká na posouzení uživatelem.
    - **v0.156.0:** vylezení z opřeného visu je z Mixamo „Braced Hang To Crouch“, chodidla při něm šlapou po zdi.
    - **Uživatel po v0.156.0:** „jako kdyby to někdy bylo dobré a někdy ne. Nedělá to lehké natáčení kamery? A ty pak žiješ ve fikci, že je všechno v pohodě?“ Oprávněná výtka: do té doby jsem ověřoval jen pár statických snímků z vlastních kamer na jednom místě.
      - **Změřeno (v0.156.1):** po snímcích přes herní kameru v `TestRoom` (vis i klouzání): mezera mezi kůží hrdiny a hranou zdi na obrazovce je v klidu ±5 cm.
      - **Kamera** (`CameraFollow25D`) se neotáčí, jen se posouvá: předstih 2,2 m v pohybu, zpoždění, perspektiva (FOV 32°, 15 m). Zdi v testovací místnosti jsou 4 m hluboké a hrdina je v jejich půlce. Kamera posunutá o 1 m do strany posune přední hranu zdi proti hrdinovi o ~0,15 m. Kamera za zdí ho tak částečně zakryje, kamera před zdí ukáže boční stěnu bloku. Vypadá to jako natočení.
      - Skok ke hraně se chytí pokaždé, když se skok drží. Krátký stisk na hranu ve 4,2 m nedosáhne a hrdina sklouzne po zdi (to je správně).
      - **Video uživatele (šachta v testovací místnosti) a v0.157.0:** při rychlých odrazech hrdina prvních 5 snímků po dotyku visel 0,3–0,4 m před zdí, protože tělo šlo ke zdi 0,2 s. Teď jde ke zdi hned, dlaně a chodidla za 0,1 s. Kamera příčinou nebyla. Čeká na vyzkoušení uživatelem.
      - **Uživatel:** „vyřeš to koncepčně, hledej na netu. Jak to, že s tím máme problém jen my?“ Rešerše: v praxi rozhoduje o poloze těla u zdi animace a ne kapsle. Používá se zarovnání kořene podle cíle (Unreal Motion Warping, Unity `Animator.MatchTarget`): kořen postavy se posune tak, aby ruka nebo chodidlo z klipu dopadly na hranu či zeď. IK pak jen dolaďuje. Kolize, které tělo vytlačují, se během zavěšení vypínají (menší kapsle).
        - My to máme obráceně: polohu určí kapsle (poloměr) a animace visí volně. Pak se o ni přetahují čtyři vrstvy oprav (`KeepOffWalls`, `WallTouchUp`, IK dlaní a chodidel, nové přitažení s pojistkou trupu). Každá oprava rozbije něco jiného: mezera, vlasy ve zdi, nohy do žáby.
        - **Nová koncepce (uživatel: „Ano, přestavěj“, hotovo ve v0.157.0; čeká na vyzkoušení uživatelem). Původní návrh:**
          1. Při pečení klipů z Mixamo (HangIdle, HangCatch, WallSlide, Mantle) změřit, kde v klipu je zeď vůči bokům (kontakty dlaní a chodidel).
          2. Při zavěšení (vis, klouzání, výlez) postavit kreslené tělo k reálné zdi podle tohoto měření, zarovnáním kořene (warping), ne podle kapsle.
          3. `KeepOffWalls` a `WallTouchUp` při zavěšení vypnout.
          4. IK jen jako doladění v řádu centimetrů.
          5. Přechod do zavěšení: krátké okno zarovnání (asi 0,1 s) jako ve Motion Warping.
        - Zdroje:
          - https://dev.epicgames.com/documentation/unreal-engine/motion-warping-in-unreal-engine
          - https://docs.unity3d.com/Manual/TargetMatching.html
          - https://coda.io/@aurora-devs/documentation-replicated-traversal-system/traversal-5
          - https://forums.unrealengine.com/t/my-character-moves-back-when-i-am-playing-root-motion/677424
      - **Uživatel k póze klouzání:** „nemá někdo takové animace, co jsou free? Přece Mixamo není jediné.“ Rešerše 2026-11-30 (zatím nic staženo):
        - **uisco „Wall Slide Animation UE4 Mannequin“** (itch.io, cena dle volby, tedy i 0): právě klouzání po zdi, jeden FBX pro kostru UE4 Mannequin. Na stránce **chybí licence**, použít jde jen s písemným svolením autora. https://uisco.itch.io/wallslideanimationue4mannequin
        - **Rokoko Motion Library:** asi 150 pohybů zdarma, licence povoluje komerční použití. Je potřeba účet Rokoko (zdarma) a v knihovně ověřit, jestli tam je klouzání nebo držení na zdi. https://rokoko.com/pricing/
        - **ActorCore (Reallusion), pohyby zdarma:** komerčně ano, ale pro hry je nutné zažádat o bezplatnou licenci pro hromadnou distribuci („Mass Distribution License“). Klouzání nepotvrzeno.
        - **Quaternius Universal Animation Library 1 a 2** (CC0, bez uvedení autora): mají šplh nahoru (`CLIMB_UP_1M`) a skluz po zemi, klouzání po zdi nepotvrzeno. Plný seznam je až ve zdrojové verzi (14,99 USD).
        - **KayKit** (CC0): šplhání zatím nemá.
        - Zbývající cesty: video uživatele a zdarma převod videa na pohyb (uživatel to dřív nabídl), nebo ruční póza v Blenderu na naší kostře.
        - **Stav:** čeká na volbu uživatele.
        - **Rokoko (uživatel přihlášený v Chromu na DELLu, 2026-11-30):** knihovna Motion Library se prochází jen v desktopové aplikaci Rokoko Studio (zdarma, nutná instalace). Na webu jsou i balíky zdarma (https://www.rokoko.com/free-resources), každý za formulářem s e-mailem:
          - „10 free motion assets from Eric Jacobus“: kaskadér a herec pohybů Kratose z God of War, zaměřený na souboj;
          - „10 free fight and weapon animations“;
          - „263 Rokoko motion capture assets“;
          - „13 free fight animations“ a „6 free martial arts animations“.

          Seznam klipů stránky neukazují.
        - **Rokoko Studio prošlé na DELLu (2026-11-30, nic nestaženo, nic v košíku):** knihovna je ve Studiu pod „Motion Library“. Filtry (cena, vydavatel) a řazení v aplikaci nereagují, hledá se jen podle názvu klipu (ne podle vydavatele „Eric Jacobus“). Klipy zdarma mají místo ceny „Free“.
          - **Zdarma: 50 klipů od SuperAlloy Interactive** (studio Erica Jacobuse; že jde o jeho balík, je jen odhad podle vydavatele). Najdou se hledáním „SuperAlloy“, jsou to položky 273–322 z 322 (dřívější jsou za 3 USD). Všechno muž, 120 fps.
            - Útoky šavlí/mečem (12): Attack Saber Jump (2×), Saber Combo 1, Spinning saber attack, Horizontal attack Forward / Reverse, Vertical attack Downward / Upward 2, Diagonal Attack Forward / Forward 2 / Reverse / Reverse 2.
            - Obrana (2): Block an incoming attack, Block stance. Kopy (2): Spinning kick attack forward, Spinning leg sweep attack. Úhyby (4): Dodge with a back flip / forward roll / right roll / left roll.
            - Zásahy a pády (8): Hit reactions, Hit reactions with translation (delší), Hit reaction backflip, React to kick, React Fly back 2, React to sword attack, Fall reaction to a low attack, Death All 4 Directions.
            - „Síla“ (6): Force Push, Force Push 2, Force Throw, Force Throw 2, Force stance, React Force Throw. Postoje (5): Idle Combat Relaxed, Idle Combat Ready, Taunting opponent / 2 / 3.
            - Pohyb se zbraní (11): Run with weapon, Run with weapon 2, Jog with weapon, Slow walk with weapon, Walk slow with weapon, Run medium, Normal run 2, Normal Run, Normal walk slow, Looking right side walk, Jog 2.
          - **Klouzání po zdi:** není. Nejblíž placené SuperAlloy po 3 USD: Climb down Wall Casual Loop, Climb down Wall Injured Loop, Climb Wall Injured Loop, Climb Idle Wall Casual Loop.
          - **Bič:** není. **Kosa:** není (náhradou by byly útoky holí od The Mocap Crew po 20 USD: Female Staff Strong / Casual / Weak Attack). **Kopí:** 5 klipů, vše placené (Cinemotion po 6 USD: Spear 1, Spear kick, Hit by spear #2). **Meč:** kromě 12 zdarma výše 43 klipů za 3–8 USD.
          - **Licence:** detail klipu ve Studiu licenci neuvádí. Ceník Rokoko: použití v jakémkoli projektu včetně komerčního (https://www.rokoko.com/pricing). Podmínky Rokoko Vision (2022) navíc říkají: licence platí jen po dobu existence účtu, klipy jiných vydavatelů (SuperAlloy je jeden z nich) mohou mít vlastní podmínky, samotné klipy se nesmí šířit (https://support.rokoko.com/hc/en-us/articles/29449288418065-Rokoko-Vision-Terms-of-Use). Samostatný licenční text Motion Library jsem nenašel. Před vydáním hry se zeptat Rokoko, jestli licence platí i po zrušení účtu.
          - **Stav:** čeká na uživatele, zda něco ze seznamu zdarma stáhnout (přes „Add to cart“ ve Studiu) a pro co (údery šálou-mečem, bloky, úhyby, zásahy).
          - **Uživatel: „to mi přijde jako licenční problém“** (licence vázaná na účet, cizí vydavatel s vlastními podmínkami). **Rozhodnutí: Rokoko zatím nepoužívat.** Použít jen po písemném potvrzení od Rokoko a SuperAlloy, že licence je trvalá a platí pro prodávanou hru.
            - Zdroje s čistou licencí: Mixamo (Adobe, bez poplatků, používáme) a Quaternius UAL (CC0, bez účtu a bez podmínek). Na meč tedy dál Mixamo, případně Quaternius (komba SWORD_REGULAR, DASH).
            - **v0.159.0:** meč je z Quaternius UAL2 Standard (Sword_Regular_A, B, C). V balíku je dál: Sword_Dash, Sword_Heavy_Combo, Sword_Block, Shield_Dash, Shield_OneShot, OverhandThrow, Melee_Hook, ClimbUp_1m, Slide, NinjaJump a Hit_Knockback. Zdroj je na DELLu v `ArtSource/mocap/quaternius`. Čeká na posouzení uživatelem.
      - Poučení pro měření: korutina testu běží po `Update` a před `LateUpdate`, kdy animátor teprve staví pózu. Snímek nebo měření po `yield return null` tak ukazuje pózu z předchozího snímku. Pro přesnost použít `WaitForEndOfFrame`.
  - **Animace všech zbraní** (uživatel 2026-11-30: „budeme potřebovat vylepšit animace všech zbraní… a to taky nevím, kde to seženeme“). [návrh, čeká na volbu]
    - **Teď (z Mixamo):**
      - Meč: Stable Sword Inward/Outward Slash a sword and shield slash.
      - Kopí: Bayonet Stab a Stabbing.
      - Bič: Standing Torch Melee Attack, tedy útoky pochodní, ne bičem.
      - Štít: sword and shield bash a block.
      - Luk: Longbow pack.
      - Kosa smrtky: zatím nic.
    - **Rešerše zdrojů zdarma s čistou licencí:**
      - **Quaternius Universal Animation Library 2** (CC0): mečová komba (SWORD_REGULAR_A, COMBO, DASH a další), štít, univerzální kostra kompatibilní s Mixamo. Zdarma je „Standard“ se 42 pohyby, plná verze stojí 14,99 USD (ze stránky nejasné, jestli i Standard). https://quaternius.itch.io/universal-animation-library-2
      - **Mixamo:** další balíky, které ještě nepoužíváme (Great Sword Pack, celé Sword And Shield, Pro Melee Axe). Bič a kosa tam nejsou.
      - **Nejisté licence:**
        - Kevin Iglesias Human Melee FREE: 5 útoků včetně kopí a obouruční zbraně, licence na stránce není.
        - GameDev Hero Spear (170 klipů kopí): 14,99 USD, licence neověřena.
        - MoCap Online T.C. Sword: zdarma, „malé komerční projekty“.
        - ActorCore: pro hry nutná licence pro hromadnou distribuci.
      - **Bič a kosa nejsou zdarma nikde.** Velká studia je animují sama, to je běžná praxe.
      - **Bič zvlášť** (uživatel: „takže bič jako neseženeme?“): jediný nalezený balík je placený („Frank Whip“, Unity Asset Store, 114 animací, https://marketplace.unity.com/packages/3d/animations/frank-whip-female-222508). Zdarma žádný.
        - Náhrada: tělo při švihu bičem dělá totéž co hod nebo nadhoz (nápřah přes rameno, prudký švih, švihnutí zápěstím). Mixamo má hody (třeba „Throw“, nadhoz, nahození prutu) s čistou licencí. Bič samotný už simulujeme (šála), takže stačí pohyb těla z hodu a práskání zápěstím v našem časování.
        - Případně uživatel natočí švih (s provazem nebo ručníkem) a převede se z videa.
        - **Uživatel po v0.159.0:** „je to dobré, já mám ale problém s pohybem samotného biče, ten se chová divně. To někdo určitě musí mít free.“
          - Rešerše 2026-11-30: hotové řešení biče zdarma jsem nenašel. Existují jen obecná lana (Verlet):
            - https://github.com/alirezaft/UnityVerletRope
            - https://github.com/mattatz/unity-verlet-simulator (MIT)
            - https://github.com/NoxWings/Cable-Component

            Na fóru Unity se řeší, že takové lano se o všechno zamotá a zasekne (https://discussions.unity.com/t/best-way-to-make-a-whip/671726). Hry proto bič při úderu animují (řetěz kostí s klíčovými pózami, vlna jde od rukojeti ke špičce se zpožděním) a fyziku nechávají jen na dohru.
          - Náš bič (`VeilController`/`VeilWeaponPose`: `WhipChain` se zpožděním po délce, `WhipSlack` pád volného biče, `WhipCoil` stočení) je v principu to samé, ale vrstev je víc.
          - **Čeká na uživatele:** co přesně vypadá divně. Možnosti: po úderu leží bič na zemi do pravého úhlu, ve nápřahu dělá smyčky, je moc tuhý nebo gumový. Případně pošle video.
          - **Uživatel: „útok bičem je nepředvídatelný a pokaždé úplně jiný“ → v0.160.0:** dráha biče při úderu je pevná podle průběhu úderu a míření (`WhipBlowTurn`), nezávislá na ruce z hodu. Zásahy se dál počítají ze simulovaných článků, ty teď ale letí pořád stejně. Případný další krok: zásahová zóna z dat útoku (pevná výseč v okně prásknutí) místo článků.
        - **v0.158.0:** zkusil jsem to (uživatel: „ano, zkus“). Bič je z hodů Mixamo: Goalkeeper Overhand Throw, Frisbee Throw a Baseball Pitching. Zdroje jsou na DELLu v `ArtSource/mocap`, upečené klipy v gitu. Po úderu bič chvíli leží na zemi, protože paže po hodu klesá. Čeká na posouzení uživatelem.
      - **Natáčení:**
        - Rokoko Vision zdarma: 30 s zpracování za měsíc, export FBX, ale komerční použití výstupu není v podmínkách výslovně povolené (zeptat se Rokoko).
        - Cascadeur zdarma je jen nekomerční a bez exportu FBX. Indie (příjem do 100 000 USD/rok) je placený.
    - **Návrh postupu:** podklad těla z mocapu s čistou licencí (Mixamo, Quaternius). Údery, které jsou jen naše (bič, kosa, proměny šály), postavit ručně v Blenderu na naší kostře podle zásad herní animace (nápřah, zásah, dokončení; časování podle návrhu souboje: varování, aktivní fáze, zotavení). Ověřovat stejně jako zdi: po snímcích přes herní kameru. Začít jednou zbraní jako vzorkem.
    - Zdroje:
      - https://cascadeur.com/plans
      - https://rokoko.com/pricing/
      - https://kevdev.itch.io/human-melee-animatons-free
      - https://gamedev-hero.itch.io/spear-combat-animation-v1-unreal-enginefbx
      - https://mocaponline.com/blogs/mocap-news/tc-sword-animations
  - **Zbývá:**
    - Tenká světlá čára přes sukni při pokrčených kolenou (natažený cípek sukně).
    - Posouzení uživatelem ve hře.
- **v0.153.0 – hrdina hotový ve hře:** AI model na stávající kostře (`ArtSource/hero_ai_fit.py`, 147 tisíc trojúhelníků jako Ultra) s texturou pod tuší (Silhouette `_ALBEDO_ON`). Všechny testy prošly. Zbývá: smrtka stejným postupem, stupně detailu (LOD) pro Střední a Nízkou, posouzení uživatelem ve hře.
- **Hugging Face:** uživatel je přihlášený v Chromu na DELLu (Claude in Chrome, „Browser 1“, 2026-11-30).
- **ChatGPT Plus:** uživatel ho platí (asi 500 Kč měsíčně) a nabídl ho. Použití je na koncepty postav (pohled zepředu, z boku a zezadu v A-póze, čisté pozadí) jako vstup pro TRELLIS.2 a na referenční obrázky póz. Podle podmínek OpenAI výstup patří uživateli a smí se použít komerčně: https://openai.com/policies/terms-of-use/ . Původní „jen naše obrázky“ tím rozšířeno. Mezitím se dá začít se soubojem, úchopem kosy a testovacími nástroji, které nic stahovat nepotřebují.
- **Co:** uživatel (2026-11-30) je „hluboce nespokojený“ s kvalitou modelů z Blenderu, s pohyby a útoky (držení zbraní, „kosa prochází skrz rukáv“) a se soubojem na obou stranách. Souboj podle něj není zábavný, zásahy nemají skvělý pocit a útoky nejsou předvídatelné ani spravedlivé: „jako když to vyrábělo student“. Chce úroveň AAA včetně hrdiny. Výtka: málo se inspiruju na internetu, všechno vymýšlím sám a řeším drobnosti.
- **Diagnóza:**
  - Pohyb nepřátel a bossů je počítaný z funkcí, ne animovaný.
  - Zbraně jsou v pěstech na pevném odsazení, bez úchopů a kontroly průniku.
  - Modely jsou slepené skriptem z trubek a koulí.
  - Souboj nemá společná data útoků ani omezení, kolik nepřátel útočí naráz.
  - Lepší model AI to nevyřeší, problém je ve způsobu výroby.
- **Navržený postup:**
  1. Nejdřív jeden vzorový kus na úrovni AAA, tedy hrdina a smrtka.
  2. Modely: koncept → AI image-to-3D základ → úprava v Blenderu → pořádná kostra a úchopy zbraní.
  3. Pohyby: uživatel natočí pohyb na mobil → mocap (Rokoko Vision / Move.ai) → čištění → IK obou rukou na zbrani.
  4. Souboj: data útoků (nápřah, aktivní fáze, zotavení), jednotný jazyk varování, žetony útoků, zásahy podle skutečné zbraně, hitstop na obou stranách, reakce podle směru.
  5. Testovací nástroje: pásy snímků každého útoku, automatická kontrola průniku zbraně tělem, ladicí zobrazení zásahových oblastí, záznam z hraní.
- **Čeká na uživatele:**
  - AI generované základy modelů (pravidlo „žádné hotové postavy“),
  - jestli bude hrát pohyby na video,
  - rozpočet na placené nástroje,
  - schválení stahování.
- **Dopady:** všechny modely a pohyby postav, `CreatureAnimation`, `BossRig`, `HeldProp`, testy pohybové sady a bossů, výkon (nové sítě, animace), cutscény.
- **Odkazy:** `Docs/claude/aaa-quality-plan.md` (průzkum se zdroji), `combat-feel.md`, `crimson-veil-no-stock-art.md`.

### Výkon na slabé grafice (Intel UHD: 58 fps v 1080p) – vyřešeno ve v0.106.0, čeká na vyzkoušení uživatelem  [rozhodnuto] · M
- **Co:** změřeno na DELLu ve v0.100.20. Hra je tam omezená pixely: 1080p 17,1 ms (58 fps), 720p 9,0 ms (111), 540p 6,4 ms (156). Na Lenovu (RTX 2060) je to ~350 fps.
- **v0.106.0 – vyřešeno:** uživatel řekl „vyhledej si na netu, jak se tyhle nastavení kvality obecně řeší, a vyřeš to“. Hra má tři úrovně (Nízká, Střední, Vysoká) a při prvním spuštění se vybere podle grafické karty: DELL dostane Střední, 96 fps na startu, 81 mezi nepřáteli. Praskliny v kamenech jsou předpečené pro všechny úrovně. **v0.107.0:** přidaná kvalita „Vlastní“ s jednotlivými položkami (SSAO, vyhlazování, rozlišení vykreslování, stíny). Uživatel o ni požádal 2026-11-28. Na DELLu se zatím neměřila.
- **Volba kvality v menu už existuje** (uživatel 2026-11-27: „vždyť to už je v menu, jen tam máš zatím jen jednu“): `SettingsPanel` → „Kvalita obrazu“, nabízí `QualitySettings.names` a ukládá je přes `GameSettings`. Pro Windows je teď jen „PC“ (v menu „Vysoká“). „Mobile“ (v menu „Nízká“) má ve `ProjectSettings/QualitySettings.asset` vyřazenou platformu Standalone. Nová úroveň pro slabou grafiku = nová úroveň kvality s vlastním URP assetem (např. bez SSAO). Menu ji nabídne samo.
- **v0.105.0:** uživatel řekl „optimalizuj, ale elegantně, ať to nevypadá hnusně“. Zrychleno beze změny vzhledu na 62–72 fps ve Full HD (mlha a papír z předpečených textur, SSAO v polovičním rozlišení, bez zbytečné kopie obrazu). Další páky by už sahaly do vzhledu nebo do shaderu vrstev pozadí (vzdálené vrstvy 2,9 ms, střední 1,4 ms).
- **v0.104.0:** ve Full HD mezi nepřáteli 50–54 fps. Grafika potřebuje 17,5–20 ms na snímek, procesor ~5 ms, takže brzdí jen GPU. Uživatel: „hlavně na DELLu změř i Full HD, 540p je brutální nouzovka“, tedy cílem je Full HD, ne nižší rozlišení.
- **Kde je čas (1080p):**
  - ~7 ms pevné celoobrazovkové průchody rendereru, z toho **SSAO 2,8 ms** (bez něj 14,3 ms = 70 fps). Zbytek, tedy InkGrade, kopie obrazu a hloubky a HDR 32bit, se zatím nerozdělil.
  - ~6 ms vrstvy pozadí v `Dekorace` (prostřední a vzdálené vrstvy, mlha, paprsky, vodopády), které se kreslí přes sebe (overdraw).
  - Hrdina ~1,6 ms.
- **Možnosti:**
  - úroveň kvality „Nízká“ pro integrovanou grafiku (bez SSAO, nižší render scale nebo dynamické rozlišení, méně vrstev mlhy),
  - volba v nastavení hry,
  - nebo nechat, pokud cíl 250 fps platí jen pro výkonnou grafiku.
- **Rozhodnout:** jaký cíl platí pro slabé počítače (např. stabilních 60 fps v 1080p?) a jestli smí být na nich méně efektů.
- **Stav:** uživatel 2026-11-27: „Zatím nech být.“ Nic nedělat, dokud to sám neotevře.
- **Dopady:** vzhled (SSAO a mlha jsou součást nálady), nastavení hry a menu, testy kvality, CHANGELOG. Na Lenovu se nic nezhorší.
- **Odkazy:** `Docs/claude/crimson-veil-performance.md` (sekce DELL).

### Galerie animací ukazuje v0.77  · M
- **Co:** galerie (artifact) ukazuje v0.77; od té doby se změnila hlava a trup, bič, zbraně a šplhání.
- **Pravidlo:** přetočit a publikovat **jen když o to uživatel požádá**.
- **Odkazy:** `Docs/claude/crimson-veil-anim-artifact.md`.

---

## Mělo by se (otevřené chyby a dluhy)

### Štít v nízkém tunelu sahá do stropu: známý padající test · S  [od v0.178.0, zapsáno 2026-12-12]
- **Co:** `HeroMoveSetPlayTests.InTheLowTunnel_TheShieldsRingDrawsIn_AndABlowUpStaysLow` padá: kruh štítu v nízkém tunelu sahá 1,50–1,60 m vysoko, limit je 1,5 m (strop tunelu 1,35 m + 0,15 m).
- **Proč:** je to jediný test, který v celém PlayMode padá (v0.254.0: 1,51 a 1,52 m). Padá od v0.178.0, když běží sám nebo v jiném pořadí; výsledek závisí na tom, co běželo před ním. Kruh štítu je fyzikální látka.
- **Dopady:** buď kruh štítu v podřepu pod stropem stáhnout víc (`VeilController`, `ShieldLow`), nebo zjistit, který stav látky z předchozího testu se přenáší, a vynulovat ho. Pouhé zvednutí limitu by chybu jen schovalo.
- **Stav:** neopraveno, dosud bylo jen v předávce.
- **Odkazy:** `Assets/_CrimsonVeil/Tests/PlayMode/HeroMoveSetPlayTests.cs` (`RingIntoStone`, `TunnelBottom`), `Docs/Rozpracovano.md`.

### Zvuky hazardů bossů mohou v editoru mlčet po další spuštění hry · S  [nalezeno 2026-12-12]
- **Co:** brzdy zvuků hazardů (`static float lastBurst`, `lastChain`, `lastPour` a podobné v `EntHazards`, `ExecutionerHazards`, `ReaperHazards`) si pamatují čas posledního zvuku i mezi spuštěními hry v editoru.
- **Proč:** editor mezi spuštěními nemaže statický stav. Když předchozí hra skončila s pozdějším časem, zvuk se v další hře neozve, dokud její čas ten starý nedoběhne. Stejná příčina zpomalila hrdinu (`ReaperTime`, opraveno ve v0.254.0).
- **Dopady:** jen editor, v sestavené hře se neprojeví. Oprava: vynulovat při startu hry (`RuntimeInitializeOnLoadMethod`) jako u `ReaperTime`, nebo porovnávat s `Mathf.Abs`.
- **Stav:** neopraveno, nízká priorita.
- **Odkazy:** `Docs/claude/crimson-veil-test-scope.md`.

### Nová země a tráva: změřit cenu na telefonu · S  [návrh od v0.252.0]
- **Co:** změřit na telefonu, co stojí kamenný vzhled země a hustší síť trávy z v0.252.0, a podle výsledku ubrat.
- **Proč:** vzhled jsem ladil jen na počítači. Země čte tři textury navíc (jednou zrno, dvakrát praskliny) a v halách bossů je čte i celá zeď za postavami. Stéblo má 8 dílů místo 5: v ruinách 294 tisíc trojúhelníků trávy místo 183 tisíc v celé úrovni. Od v0.253.0 je tráva pole přes celý vršek (asi 85 stébel na metr šířky místo 37): tráva a rostliny v ruinách mají 374 tisíc trojúhelníků. Od v0.255.0 přibyl břečťan na stěnách bloků. Od v0.257.0 má 59 tisíc trojúhelníků (ve v0.256.0 jich měl 79 tisíc), dohromady 433 tisíc. Jeho listy jsou ale od v0.257.0 vykrojené kartičky (materiál s `clip`), které jsou pro grafiku telefonu dražší než plné trojúhelníky.
- **Dopady:** kdyby to telefon nestíhal, jde ubrat bez změny vzhledu zblízka:
  - zeď za postavami bez kamenů (`TestWall`);
  - řidší pole trávy (`TerrainBlock.GrassTuftsPerDensity`) nebo stébla z méně dílů;
  - méně břečťanu (`TerrainBlock.DefaultIvy`), listy bez žilek (o jedno čtení textury méně) nebo žádný břečťan v nižší kvalitě;
  - vzhled země vypnutý v nižší kvalitě (souvisí s položkou „Nižší kvalita pro slabší telefony“).
- **Stav:** neměřeno. APK v0.257.0 je k vyzkoušení.
- **Odkazy:** `Docs/claude/ground-look.md`, `Docs/claude/grass-field.md`, `Docs/claude/ivy.md`, `ProceduralMeshes.GrassSegments`, `TerrainBlock.GrassTuftsPerDensity`, `LevelKitMaterials.TestWall`.

### Zadrhnutí při prvním objevení hrdiny · S  [návrh]
- **Co:** první vytvoření nového hrdiny v editoru trvá ~4,8 s (načtení sítě 176 tisíc vrcholů, kompilace shaderu), každé další ~0,16 s (`Awake`: dvakrát `BakeMesh` celé sítě v `HeroAnimator.SetupContacts` a `SetupBodyPoints`).
- **Návrh:** jeden společný bake, stupně detailu (LOD) pro nižší úrovně, předehřátí shaderu při načítání. Ve v0.153 už `SetupContacts` bere jen vzorek 30 tisíc vrcholů.
- **Dopady:** načítání úrovní, respawn, testy (bossové ujeli kus cesty během dlouhého prvního snímku, testy arén mají proto `Time.maximumDeltaTime` 1/30 s).

### Bič po v0.214.0 – poznámky, kdyby se pokračovalo · S  [uživatel 2026-12-04: „zatím to beru za dobré, ale ulož si k tomu poznámky, třeba budeme pokračovat“]
- **Stav:** šleh (v0.211–v0.213: `WhipRod`, tabulka paže `VeilWhipGrip.Up`, `WhipCock`, `WhipRiseAt`) a v0.214 (zub za držadlem ve `WhipChain`, vtažení při přeměně přes `ReelIn`, podlaha jen `whipGround`) uživatel bere za dobré.
- **Co ještě nesedí a mohlo by se dodělat:**
  - **Přeměna v šálu:** šála je kratší než bič. Vzdálená část šňůry se proto přestane kreslit hned po začátku přeměny a na pár snímků se rozletí vlákna šály (`melt5.png` ve scratchpadu Lenova, snímky 72–76 klipu M46). Možné řešení: kreslit šňůru jako bič, dokud se nevtáhne přes ruku, a teprve potom vzhled šály.
  - **Stoupavý úder bičem:** hrdina vyskočí až v `WhipRiseAt` 0,45, tedy asi 0,2 s po stisku. Uživatel to na pocit ještě nehodnotil.
  - **Podlaha biče:** chybí nahrávka i test s překážkou nad hrdinou. Ověřeno jen tím, že nespadly stávající testy.
  - **Nápřah nahoru:** v nápřahu (t 0,18–0,25) má šňůra u kořene ohyb až 50°, protože leží stočená za zády. Uživatel si ho nevšiml.
- **Kde co je:** sonda `PROBE46` v `TempReadmeMedia.M46_CloseUps` (pěst, střed a špička po snímcích). Úhly kusů vůči rukojeti se měřily dočasným `ProbeKink` ve `VeilController`, který je po v0.214 zase odstraněný.

### Úder bičem nahoru po v0.160.0 · S  [hotovo ve v0.161.0, uživatel schválil: „je to dobré“]
- **Co:** uživatel 2026-11-30 večer: „vypadá to dobře, ale teď není dobrý útok bičem nahoru“.
- **Pravděpodobná příčina:** pevná dráha biče (`VeilWeaponPose.WhipBlowTurn`) bere nápřah jako `aim + WhipBack` (150°). Při míření nahoru (aim ~90°) leží bič při nápřahu dole za bokem a letí pod rukou nahoru, takže chybí přirozený švih. Do v0.159 to řešil `WhipLashTurn` z předloktí (pro strmé míření je tělo herní, `Mask.LegsOnly`).
- **Návrh:** pro strmé míření (|aim| ≥ `HeroMocap.SteepAim`) nápřah z druhé strany, nebo nechat vést předloktí jako u úderu z dřepu. Ověřit po snímcích a testem `StrikingUp_HeLooksAlongTheBlow…`.

### Placené generování modelů na měsíc (nepřátelé a asi 10 bossů) · M  [běží: uživatel zaplatil HF PRO 2026-12-01]
- **Co:** uživatel 2026-12-01: limit TRELLIS zdarma (asi 3 modely denně) nestačí na nepřátele a asi deset bossů. Je ochotný dočasně platit předplatné, ale bojí se, že mu to „vycucne kreditku“.
- **Doporučení: Hugging Face PRO** (asi 9 USD měsíčně).
  - Pevná měsíční cena, ZeroGPU kvóta asi 25–40 min denně (zdroje se liší) místo pár minut zdarma, přednost ve frontě.
  - Nad kvótu se platí jen z předem dobitých kreditů (1 USD za 10 min). Automaticky se z karty nic nestrhává.
  - Náš postup (`Tools/trellis_gen.py`, TRELLIS.2 s licencí MIT, výstup náš) zůstává beze změny.
  - Zdroje: https://huggingface.co/docs/hub/spaces-zerogpu, https://api-inference.huggingface.co/changelog/zerogpu-overquota, https://huggingface.co/pricing
- **Alternativy:**
  - Meshy Pro (20 USD měsíčně, 1000 kreditů, placené plány s komerčním použitím).
  - Tripo Pro: podle srovnávacích webů se platí ročně předem (240 USD), nevhodné.
- **Ochrana karty:**
  - Platit virtuální kartou s limitem (třeba 15 USD), pokud ji banka nabízí.
  - Předplatné zrušit hned po zaplacení: platí do konce měsíce a dál se neobnoví.
  - Nekupovat předplacené kredity a nezapínat automatické dobíjení.
  - Platbu zadává jen uživatel sám, Claude karty nezadává.
- **Po zaplacení:** vygenerovat smrtku a pak modely podle seznamu nepřátel a bossů. Kolik modelů se za den vejde, se ukáže při prvních generováních.
- **Změřeno 2026-12-01 (PRO):** smrtka `ArtSource/ai/reaper_v1.glb` (296 tisíc trojúhelníků, náhled `reaper_v1_sheet.png`) trvala 65 s celkem, z toho asi minutu na GPU. S kvótou 25–40 min denně je to asi 25–40 modelů za den.
- **Koncepty:** dělá je Claude v ChatGPT uživatele přes Claude in Chrome (pohled zepředu, z boku a zezadu, ruce od těla, čisté pozadí). Tak vznikly i `ArtSource/ref/hero_turnaround.png` a `reaper_turnaround.png`.
- **Fronta generování (2026-12-01, uživatel: „teď musíme primárně vytvářet nové modely, ať nezahálí předplatné“):**
  - **Bossové:**
    - řezník (koncept je hotový, čeká na schválení);
    - morový doktor (dtto);
    - popravčí (dtto);
    - šašek a ent (v ChatGPT hotoví, nestažení);
    - smrtka (hotová).
  - **Nepřátelé:** přízrak, mnich se štítem, oběšenec, kořenolez, havran, popelavá můra, bludička. Stínový dvojník je kopie hrdiny, papírový drak je předmět.
  - **Nové bosse (do počtu asi 10)** musí navrhnout uživatel: kdo a do kterého kruhu (Dante).
  - **Stav v0.163.3:** koncepty všech 12 postav jsou hotové a čekají na schválení. Vícenásobné stahování uživatel povolil.
  - **Stažení z ChatGPT:** Chrome po třech souborech zablokoval automatické stahování. Uživatel ho musí povolit (ikona v adresním řádku → „Vždy povolit“).
- **Zbraně a předměty nepřátel** (uživatel 2026-12-01: „ještě nám budou chybět modely zbraní pro nepřátele, třeba štít pro mnicha, sekera pro kata a sekáček pro řezníka… to se vyřeší jak?“):
  - **Postup:** stejně jako postavy. V ChatGPT vznikne list předmětů (každý zvlášť, zepředu, s mezerami), každý předmět se vyřízne a pošle do TRELLIS. V Blenderu se zmenší na velikost dnešního předmětu a otočí se, aby úchop a osa seděly. Exportuje se pod stejným jménem objektu (`Cleaver`, `Axe`, `Shield` …), aby ho hra dál vkládala do pěsti a hýbala s ním.
  - **Listy (v0.163.4, `ArtSource/ref/weapons/`), čekají na schválení:**
    - `butcher.png`: sekáček `Cleaver`, hák `MeatHook`;
    - `axe_scythe.png`: sekera popravčího `Axe`, kosa smrtky `Scythe`;
    - `monk.png`: štít `Shield`, násada cepu `Flail`, hlavice `FlailHead` (články řetězu `FlailLink.n` zůstanou z kódu);
    - `plague.png`: hůl `Cane`, kadidelnice `Censer`, lahvička s jedem;
    - `jester.png`: `Marotte`, nůž `Knife`, krabička s čertíkem.
  - **Dopady:** zkontrolovat úchopy (ruce svírají násadu) a zásahové zóny (F3) proti novým tvarům. Ostří a karmín dostanou materiál podle textury jako smrtka.
- **Poznámky k modelům z TRELLIS (v0.163.5):**
  - **Havran:** křídla jsou tenká plocha bez objemu (koncept ukazoval jen roztažená křídla). Při mávání to projde, zboku je ale téměř neviditelný. Případně vygenerovat znovu z konceptu s pohledem zboku nebo s mírně složenými křídly.
  - **Můra:** stejné riziko, zkontrolovat zboku.
  - **Bludička:** v náhledu nesvítí plamen v lucerně, protože jde o materiál. Ve hře dostane karmínový materiál podle textury.
  - **Oběšenec:** koncept je mírnější (ChatGPT odmítl doslovné znaky smrti oběšením). Jazyk a oprátku případně doplnit v Blenderu.
- **Sázení modelů do hry (v0.164.0, `ArtSource/ai_fit.py`):**
  - Hotové: smrtka, řezník.
  - Na řadě: popravčí, morový doktor, šašek, ent, pak nepřátelé. Postup pro každého:
    1. `<jméno>_ai_fit.py -- measure`;
    2. změřit klouby na renderech;
    3. fit a export;
    4. prefab, snímky z jeho místnosti a testy.
  - **Řezník, zbývá:**
    - nemá svítící oči (v textuře je slot nenašel);
    - kůže je ve hře světle šedá, světlejší než dřív (posoudí uživatel);
    - sekáček a hák jsou zatím staré;
    - prsty jsou pevně na ruce.
  - **Ent, havran, kořenolez a můra** nejsou lidské postavy, `ai_fit.py` pro ně bude potřebovat vlastní řetězy kostí (větve, křídla, nohy).
- **Sázení modelů, stav v0.165.0:**
  - Ve hře: smrtka, řezník, popravčí, morový doktor, šašek, ent, přízrak, mnich a oběšenec.
  - Zbývají zvířata: kořenolez, havran, můra a bludička. Mají jiné kostry (nohy, křídla), `ai_fit.py` pro ně potřebuje řetězy kostí.
  - **Ent:** opraveno ve v0.167.1 (otočený čelem k obrazu, oběšenci visí z jeho oprátek). Paže míří do hloubky jako u starého enta. Zblízka jsou kolem nich vidět drobné úlomky.
  - **Mnich:** ve hře zatím nikdo nezkontroloval ze všech stran, jak drží štít a cep.
  - **Bossové:** žádný nemá svítící oči, slot „Eyes“ se z textury nenašel. Kůže je ve hře světlejší (textura).
- **Zvířata z TRELLIS (v0.166.0), zbývá:**
  - Havran je hodně zjednodušený (3 800 trojúhelníků), po zavedení LOD ho vrátit na plný detail.
  - Kořenolez má nohy rozdělené nerovnoměrně (6 nohou na 9 kořenů, tři se opakují) a je zúžený do stran.
  - Plamen bludičky je jednoduchá koule.
- **Zbraně z TRELLIS (v0.167.0), zbývá:**
  - Lahvička s jedem a krabička s čertíkem nejsou ve hře, protože je staví kód (`PlagueProps`, `JesterProps`).
  - Úchop: prsty jsou pevně na ruce, takže násadu nesvírají. Zkontrolovat obouruční kosu.
- **Připomínky uživatele k novým modelům ve hře (2026-12-01, „vypadá to dobře, ale…“)** · L, rozpracováno na DELLu:
  1. **Ent a oběšenci:** „na entovi nebudou viset ti oběšenci, to je moc komplikované, on je prostě bude vyvolávat“.
     - Mechanika se mění: oběšenci nevisí z větví (a neléčí ho, dokud visí), ent je vyvolává jako smrtka duše.
     - Dopady: `Ent.cs` (kotvy `Hang.n`, léčení, setřesení pod polovinou), `EntPlayTests`, popis v katalogu. **Hotovo ve v0.168.0.**
  2. **Natočení enta:** „nelíbí se mi natočení enta, spíš by to chtělo vylepšit model, aby ty větve měl nejen do stran, ale i dopředu a dozadu“.
     - Otočení z v0.167.1 vrátit.
     - **Připomínka 2026-12-01 po v0.170.0:** „u enta jsou špatně ty oprátky na větvích, jsou prapodivné a přerušené. A taky by to chtělo nechat vygenerovat modely pro jeho útoky pomocí kořenů.“
       - **Oprátky:** TRELLIS tenká lana láme a decimace je ještě zhorší. Řešení: ent bez oprátek z konceptu `ent2_turnaround.png` (stejný strom) a oprátky v Blenderu jako čistá lana se smyčkou a uzlem pod větvemi koruny.
       - **Kořeny:** model kořenů, které vyrazí ze země (`RootSpike`), z ChatGPT a TRELLIS. Koncept nejdřív ke schválení. Dosadit jako ostatní předměty (`ai_weapons.py`).
       - **v0.171.1 (video uživatele):** přerušená ruka a vznášející se kousky opraveny (hloubka paží z boku, `shoulder_blend`, `stick_pieces`). **Poučení:** u každé postavy měřit klouby zepředu i z boku a kontrolovat v Blenderu s pohnutými pažemi. U ostatních bossů zkontrolovat, jestli se jim nic nevznáší, a případně zapnout `stick_pieces`.
       - **Hotovo ve v0.171.0:** oprátky se houpou na SpringBones a kořeny z TRELLIS jsou ve hře.
       - **Stav v0.170.1:** oprátky jsou hotové (čisté, z Blenderu). Jsou ale tuhé a při kývání koruny se naklánějí s ní, chtělo by to houpání na SpringBones (nápad). Koncept kořenů čeká na schválení.
     - **Hotovo ve v0.170.0:** nový ent s korunou do všech stran (koruna z TRELLIS dokopírovaná otočená o 90°) a oprátkami jen na větvích („ne na rukou“).
     - **Rozhodnutí 2026-12-01:** „ale i tak tam chci oprátky, s nimi vypadá moc dobře“. Nový ent má prázdné oprátky na větvích (jen ozdoba, oběšence dál vyvolává). Koncept s oprátkami jde ke schválení.
     - Nový koncept v ChatGPT s korunou do všech stran, nejdřív ke schválení uživateli, pak TRELLIS.
  3. **Zbraně v rukou:** „špatně drží zbraně v rukou, buď levitují, nebo kosou a sekerou máchají nelogicky místo ostřím dopředu“.
     - Úchop: dlaň na násadě, prsty kolem ní.
     - Ostří ve směru úderu: natočit předmět podle pohybu, ne podle hlavní osy staré zbraně.
     - **Hotovo ve v0.169.0:** ostří podle tvaru, prsty se svírají. Smrtka (vlastní skript `reaper_ai_fit.py`) prsty zatím nemá a kosu drží rukou bez prstů.
  4. **Útoky nepřátel prochází až do podlahy:** zbraně se při úderu zaboří do země. Omezit oblouk úderu nad podlahou, nebo ho zastavit o ni. **Hotovo ve v0.169.0** (`HeldProp.KeepAbove`). Ruce samotné (např. ent při útoku kořeny) do země jít smějí.
  5. **Chůze nepřátel:** „mají prapodivnou chůzi, kdy to vypadá jako nedobrá animace s ohledem na to, že se pohybují po zemi“. Kroky neodpovídají rychlosti a chodidla kloužou.
     - Řešení: chůze s chodidly pevně na zemi (délka kroku podle rychlosti, IK chodidel na podlahu), případně pohyby z Mixamo (backlog „Animace z AI pro bosse“).
     - **Hotovo ve v0.169.0** pro řezníka, popravčího, šaška a morového doktora (`CreatureGait`). Uživatel to ještě neviděl, posoudí ve hře.
  6. **Plošiny v místnostech bossů:** „v testovacích místnostech odstraň ty plošiny, bossové se o ně zasekávají“. **Hotovo ve v0.168.0.**
- **Stupně detailu (LOD), další krok po modelech** (uživatel 2026-12-01: „myslel jsem, že počet trojúhelníků mají všechny objekty na Ultra a pak se snižující kvalitou se bude snižovat“):
  - **Co:** všechny modely v plném detailu (~100 tisíc), nižší úrovně kvality lehčí.
  - **Jak:** Unity 6 umí stupně detailu vygenerovat při importu modelu (Mesh LOD) a podle úrovně kvality je přepínat (`QualitySettings`).
  - **Dopady:** testy rozpočtu (přízrak do 60 tisíc vrcholů, oběšenec do 66 tisíc) se přepíšou na nejnižší stupeň. Nepřátelé se pak přefitnou na plný detail. Změřit v sestavené hře.
- **Zbraně z TRELLIS (v0.164.0):** všech 13 je vygenerovaných.
  - Lahvička ztratila karmínovou tekutinu (sklo vyšlo šedé) a má navíc tenkou plochu.
  - Sekáček leží naplocho.
  - Při sázení do hry se natočí a zmenší na dnešní předměty.
- **Animace z AI pro bosse** (uživatel 2026-12-01: „a nějaká jiná AI to neumí? včetně animace pohybu?“):
  - **Co nástroje umí:** Mixamo (zdarma) automaticky vyrobí kostru i animace, ale jen pro lidské postavy a jen obecné pohyby. Meshy a Tripo to umí za kredity. AccuRIG je zdarma, ale také jen pro lidské postavy. UniRig dělá jen kostru.
  - **Proč ne naplno:** útoky bossů jsou naše kódem psané pózy na našich kostrách, na ně jsou navázané zásahové zóny a testy.
  - **Možnost:** lidští bossové (řezník, popravčí, morový doktor, šašek) by mohli dostat chůzi, stání a zásah z Mixamo, stejně jako hrdina.
  - **Stav:** nápad, rozhodne uživatel.
- **Pravidlo uživatele (2026-12-01):** „příště ho ještě pošleš pro zkontrolování.“ Každý koncept z ChatGPT nejdřív poslat uživateli ke schválení, teprve potom TRELLIS. Koncept smrtky uživatel dodatečně schválil.
- **v0.163.0 – smrtka z TRELLIS ve hře:** `ArtSource/reaper_ai_fit.py`, 99 tisíc trojúhelníků, textura pod tuší, stará kostra i kosa. Uživatel ji zatím ve hře neviděl.
  - **Zbývá:**
    - **Úchopy kosy:** kosa visí u ruky podle staré pozice a dlaň ji nesvírá. Obouruční držení zbývá.
    - **Oči:** model nemá svítící oči (dřív slot „Eyes“). Doplnit dvě uhlíkové tečky v důlcích lebky, nebo to nechat na uživateli.
    - **Kostěné paže** jsou na kostech natvrdo (bez plynulých přechodů v lokti), drápy se neohýbají. Pro kosti to stačí, při detailu v cutscéně se to může ukázat.
    - **Stupně detailu (LOD)** pro nižší úrovně kvality.
    - **Výkon:** v Unity má smrtka 119 tisíc vrcholů (rozdělených švy UV) a 65 kostí. Změřit v sestavené hře, jestli boss nesráží ~250 fps; případně nižší LOD i pro Vysokou.
    - **Rozříznuté spoje ruka–plášť** (284 trojúhelníků): u boku můžou zůstat malé díry, kudy je vidět dovnitř pláště. Zkontrolovat zblízka, případně je zalepit plátem pláště.
    - **Karmínová podšívka** je skoro celá v tuši (karmínový slot má jen ~500 ploch). Z konceptu je patrná tmavě červená podšívka kápě; ve hře je vidět jen přes texturu, tedy matně. Rozhodnout, jestli ji zvýraznit jako u ostatních bossů.
    - **Obličej v kápi** je tmavý, lebka je skoro nečitelná. V cutscénách bude potřeba ji nasvítit nebo zesvětlit texturu.
    - **Klouby paží (rameno, loket, zápěstí)** jsou odhadnuté z bledých bodů. Loket levé a pravé paže vyšel v jiné výšce (1,90 a 2,04 m). Při velkém pohybu se může paže lámat jinde, než má kost v textuře. Zkontrolovat ze všech stran.
    - **Holé kosti mají pevné váhy:** v kloubech se ostře lámou, ale u kostí to tak má být. Ověřit v cutscéně.
    - **Uživatel ji ve hře ještě neviděl** (2026-12-01 řekl: „všechny nedokonalosti zapiš do backlogu, teď musíme primárně vytvářet nové modely, ať nezahálí předplatné“). Dolaďování proto čeká, přednost má generování.

### Dočasné vykreslení zásahových zón všech útoků · M  [hotovo ve v0.161.0 (F3), uživatel schválil: „je to dobré“]
- **Co:** uživatel 2026-11-30: „u všech útoků budu chtít dočasně vykreslovat obrys toho, co je v zásahové zóně“.
- **Kde:**
  - Hrdina: `Combat/VeilCombat.cs` dělá zásahy ze simulovaných článků šály (`OverlapCapsuleNonAlloc` po segmentech, poloměr podle zbraně) v aktivní části úderu.
  - Nepřátelé a bossové mají vlastní zásahy (např. `*Props.cs` s `HitRadius`, `HitHalfWidth`).
- **Návrh:**
  - Ladicí vrstva přepínaná klávesou: obrysy kapslí a kruhů, které daný snímek skutečně testují. Barevně: zásah / nezásah / mimo aktivní okno.
  - Kreslit ve hře (LineRenderer nebo GL) i v sestavené hře, nejen Gizmos v editoru.
  - Krátce nechat dosvítit, ať je vidět i rychlé prásknutí.
- **Dopady:** předvídatelnost souboje (zásahové zóny z dat útoku jsou další krok, viz bič v položce AAA).

### Po běhu testů zůstane v editoru dočasná scéna · S  [návrh]
- **Co:** po spuštění PlayMode testů přes MCP zůstane v editoru otevřená prázdná `Assets/InitTestScene*.unity` a Play pak nic nespustí (uživatel 2026-11-30: „teď mi nejde v editoru hra spustit“).
- **Teď:** po testech ručně otevřít zpátky `TestRoom.unity` a dočasnou scénu smazat (nikdy necommitovat).
- **Návrh:** po každém běhu testů automaticky vrátit předchozí scénu, třeba editorovým skriptem na `TestRunnerApi` callback `RunFinished`.
- **Dopady:** uživatel hraje v editoru mezi mými testy.

### Nestabilní test šplhání šachtou · S  [vyřešeno ve v0.251.0]
- **Vyřešeno:** příčinou nebyla délka snímků, ale scéna hry, kterou po sobě nechal předchozí test (`TestStage`, `Docs/claude/tests-leave-the-stage-clear.md`). Stejnou příčinu mělo dalších devět pádů v celém běhu po milníku `alpha_14`. Ověřeno cíleným během 158 testů; celý PlayMode se pustí po schválení vzhledu smrti hrdiny.
- **Co:** `TraversalPlayTests.Shaft_CanBeClimbedByAlternatingWallJumps` padl v celém PlayMode na DELLu (v0.156.0): vystoupal 6,42 m, test chce víc než 7 m. Samostatně prochází a změny ve v0.156.0 jsou jen vizuální.
- **Pravděpodobná příčina:** délka snímků v dlouhém běhu (stejně jako u arén bossů, viz zadrhnutí výše).
- **Návrh:** omezit v testu `Time.maximumDeltaTime`, nebo měřit s `Time.captureFramerate`.
- **Dopady:** falešné pády celého PlayMode.

## Mohlo by se (nápady a možnosti)

### Kamenný vzhled i pro rekvizity a vzdálené vrstvy · M  [návrh od v0.252.0]
- **Co:** tři věci, které po v0.252.0 zůstaly ploché:
  - rekvizity na zemi (oltář, urny, podstavce, sloupky, prkna) jsou pořád téměř černé siluety;
  - vzdálené vrstvy ruin jsou beze změny;
  - kámen má uvnitř jednu hodnotu, každý kámen by mohl mít vlastní tón.
- **Proč:** uživatel 2026-12-11 chtěl méně plochý terén a trávu. Rekvizity a pozadí v zadání nebyly, ale vedle nové země jsou teď nápadněji ploché.
- **Dopady:** rekvizity nosí materiál skály (`InkPlay`) a vzhled země je u nich vypnutý značkou ve vrcholech. Světlejší rekvizity by ubraly čitelnost postav v tuši, je potřeba to zkusit na snímcích. Vlastní tón kamene chce číslo kamene v upečené textuře prasklin (`NoiseTextureBaker`).
- **Stav:** návrh, čeká na posouzení v0.252.0 uživatelem.
- **Odkazy:** `Docs/claude/ground-look.md`.

### Příběh a svět – nápady uživatele (2026-11-28) · L  [nápad uživatele, nerozhodnuto]
- **Co (slovy uživatele, zkráceně):**
  - **Hlavní zvrat:** hrdina je jeden z nepřátel, který nečekaně procitl, a snaží se dostat z pekla. Celou dobu ale ovládáme šálu, symbiotické zlo, které se chce dostat ven. Na konci se ukáže, že jsme nehráli za hrdinu, ale za šálu, která posedla mrtvé nebo umírající tělo.
  - **Sestup:** možná odkaz na Danteho kruhy pekla. Celou hru si myslíme, že lezeme vzhůru, ale ve skutečnosti klesáme hlouběji.
  - **Krvavý měsíc**, který postupem hry rudne. Červené růže.
  - **Obří hodiny** s ciferníkem a ozubenými koly, které odbíjejí. Během odbíjení se zpřístupní cesta, která normálně nejde. **Přesýpací hodiny.**
  - **Bílý králík**, který nás povede do nory.
  - **Rudý sníh, rudý sněhulák**, možná jako nepřítel. **Viktoriánské lampy.**
  - **Nepřátelé:** řezník, morový doktor, šašek, popravčí se sekerou, ent (chodící strom).
- **Můj názor (poslaný uživateli):** zvrat sedí na mechaniky, které už hra má, protože šála dělá zbraně, cítí tajemství i nepřátele a plete uzel z úderů. Nese ale riziko, že je známý a že bez stop bude působit podvodně. Navrhl jsem stopy během hry a volbu na konci.
  - Sestup podle Danteho kruhů dává osu, na kterou lze navěsit ostatní motivy. Ent v Dantově lese sebevrahů je přímý odkaz (stromy, které krvácejí).
  - Bez sjednocujícího pravidla hrozí, že vznikne slepenec odkazů (Dante, Alenka, viktoriánský Londýn, zima). Navrhl jsem, že peklo je složené ze vzpomínek mrtvých a každý kruh je vzpomínka jednoho.
  - Mechanika odbíjení je silná, ale cyklus musí být krátký, aby se nečekalo.
  - Měsíc jako ukazatel postupu je levný a čitelný.
  - Viktoriánské lampy se hodí jako checkpointy.
- **Dopady:**
  - kapitoly a scény (kruhy),
  - nebe a měsíc (`Atmosphere`, barva podle kapitoly),
  - nová mechanika odbíjení (časovaný přístup: plošiny, dveře),
  - noví nepřátelé, každý humanoid zhruba M podle dosavadní přestavby, ent spíš L a jako boss,
  - checkpoint jako lampa,
  - závěrečná scéna se zvratem.
- **Stav:** zásobník nápadů, ne plán. Uživatel (2026-11-28): „Zanes tyhle poznámky. Tím ale nemyslím, že je nakonec uděláme všechny.“ Nic z toho nestavět ani nepředpokládat v jiné práci, dokud uživatel konkrétní věc nevybere.
- **Moje doporučené pořadí, kdyby se do toho šlo:**
  1. sjednocující pravidlo světa,
  2. rozpis kapitol podle kruhů,
  3. prototyp odbíjejících hodin ve zkušební místnosti,
  4. měsíc, lampy a králík,
  5. nepřátelé jeden po druhém.

### Šála do Burst jobů · L  [návrh]
- **Co:** přepsat simulaci a vykreslování šály (VeilRenderer 2,4 ms, simulace 1,0 ms ve v0.98) na Burst jobs.
- **Proč:** největší zbývající páka na výkon CPU; dnes je strop CPU ~2,3 ms.
- **Dopady:** velký zásah do kódu šály, riziko zlomů a jiného chování. Je potřeba měřit podle postupu v `crimson-veil-3d-veil-plan.md` a mít kompletní testy šály.
- **Odkazy:** `Docs/claude/crimson-veil-performance.md`.

### LOD pro nepřátele · M  [návrh]
- **Co:** úrovně detailu pro přestavěné nepřátele, až jich bude hodně na obrazovce najednou. Ve v0.104.0 stojí skupina 4–6 nepřátel v záběru na DELLu jen 0,45–1,0 ms, takže to zatím nespěchá.
- **Dopady:** souvisí s položkou 1 (přestavba nepřátel), Blender skripty v `ArtSource/`.


### Starší nápady (2026-11-13, ověřit, jestli ještě platí) · ?
- Ladění obtížnosti při skutečném hraní.
- Tmavší vínové odstíny v šále.

---

## Hotovo (posledních pár, pak smazat)
- v0.257.0 – břečťan na stěnách bloků: tmavý v tuši, oblé listy s žilkami. Uživatel ho 2026-12-12 schválil („Jo brectan v pohode“). Karmínové listy se nedělaly.
- v0.247.2 – restart Unity na Lenovu kvůli pomalému načítání skriptů (uživatel: „Zrestartuj si ho“): 4 s místo 4,3 minuty. Příčina růstu nalezená není, vrátí se po dnech běhu; viz `Docs/claude/unity-slow-reloads.md`.
- v0.244.1 – přestavba prefabu bosse už nemění jeho pohyby z Meshy: surové pohyby bossů zůstávají v obecném importu (kromě Řezníkova seku, švihu a chůze), šest bossů hraje zase pohyby jako před 2026-12-09 (uživatel: „2“).
- v0.116.0 – model řezníka (první boss), 2,99 m, se sekáčkem a hákem.
- v0.115.1 – body šály a zbraní z playtestů: při vylézání na hranu se hrdina ničeho nedrží nejvýš 1–2 snímky (dřív 0,06 s), prstenec štítu bez zubů. Šála po saltu se už nemuchlá a zbraně jsou ve stylu šály, ověřeno na snímcích.
- v0.115.0 – ukládání hry u checkpointů, „Pokračovat“ v menu, zabití nepřátelé a sebrané úlomky zůstávají pryč.
- v0.114.9 – šála se silou dole ve stylu bojové šály: široké průsvitné pruhy v obloucích, ostré cípy, vlákna stočená do spirál.
- v0.114.7 – HUD: uzel obvazu jen u větvičky, listy větší, šála vyhlazená; ceny vylepšení 40/90/150 podle karmínu v kapitole (147); úrovně kvality nafocené.
- v0.114.2 – obvaz u kořene větvičky s náhledem toho, kolik doplní; tlumenější karmín bez neonového lesku.
- v0.114.1 – listy jako nádoby: obrys prázdného místa, žilky po čtvrtinách, každý zásah ulomí přesně svůj kus.
- v0.114.0 – životy jako karmínové listy na větvičce, pupen na konci roste s úlomky a ze čtvrtého se rozvine nový list.
- v0.113.0 – nový HUD: životy jako kruhy tuše vlevo nahoře, síla šály jako malovaná šála se zářezy cen zbraní a uzlem dole uprostřed, karmín vpravo dole.
- v0.112.0 – nové menu (pozadí z ruin, štětcové tahy, karty kapitol s náhledem), zkušební místnost jako samostatná kapitola, potvrzování mezerníkem. Trest za smrt: uživatel odsouhlasil přísnou variantu („Asi dobrý“).
- v0.111.0 – restart kapitoly v pauze (vrátí nepřátele i postup na stav při vstupu do kapitoly), strop vylepšení podle kapitoly (1. kapitola úroveň 1), nová hra z menu začíná bez postupu.
- v0.110.0 – bez samoléčení. Rány se obvazují uzlem z úspěšných zásahů (R). Z nepřátel padají karmínové kapky, za které se u oltáře na checkpointu kupují 3 vylepšení (delší šála, pevnější obvaz, ostřejší závoj). Checkpoint pokaždé doplní život i šálu. 4 úlomky v tajných místech dají život navíc. Po smrti kapky zůstanou na místě. Návrh zbylý k posouzení: vyvážení cen a množství kapek po hraní.
- v0.109.1 – milník `alpha_10`, `newFeatures` sloučená do `main` (fast-forward) na pokyn uživatele 2026-11-28; práce pokračuje na `newFeatures`.
- v0.109.0 – plynulejší a předvídatelnější boj (balíky A–E): stejný rozběh každého úderu, delší okno pro navázání a podržený stisk, který navazuje, krátké přibití během švihu, zásahy nezávislé na fps, odskok a zakolísání všech nepřátel, viditelné minutí, odraz od štítu, zakolísání nepřítele po vykrytí jeho útoku a jednotné ohlášení útoku u všech nepřátel (RootCrawler nově varuje 0,45 s).
- v0.108.0 – úchop na hraně: prsty přehnuté přes hranu místo otevřené dlaně na horní ploše. Stisk zbraně na hraně se už neztratí: při šplhání se zapamatuje a zbraň se vyvolá nahoře, ve visu ho odmítne obláček inkoustu u ruky.
- v0.107.0 – kvalita „Vlastní“: v menu Obraz se dá zvlášť nastavit SSAO, vyhlazování hran, rozlišení vykreslování (75–100 %) a stíny. Změna kterékoli položky přepne kvalitu na Vlastní.
- v0.106.2 – ShieldMonk: prsty už nevyčnívají ze štítu při pohledu ze tří čtvrtin (štít odsazený od pěsti po své kolmici). Položka „UI plátna se přestavují každý snímek“ byla už hotová ve v0.100.0 (vlastní plátno šály, třepotání 30 Hz), dnes UI ~0,24 ms. Smazána.
- v0.106.0 – tři úrovně kvality s automatickým výběrem podle grafiky, praskliny předpečené.
- v0.105.0 – optimalizace pro slabou grafiku beze změny vzhledu (DELL Full HD 58 → 72 fps).
- v0.104.0 – výkon nového bestiáře na DELLu ve Full HD (`-cvat`), rozpad CPU a GPU.
- v0.103.0 – zbylí tvorové bestiáře přestavění (RootCrawler, AshMoth, LanternWisp, PaperKite, Crow), řetěz řemdihu jako tlumené kyvadlo.
- v0.102.0 – HangedMan přestavěný.
- v0.101.0 – ShieldMonk přestavěný, s řemdihem.
- v0.100.20 – benchmark na DELLu (Intel UHD): 58 fps v 1080p, rozpad nákladů, `bench.ps1 -Res`.
- v0.100.9 – předávka mezi sessions a počítači (`Docs/Rozpracovano.md`, hooky).
- v0.100.4 – DELL připravený k vývoji.
