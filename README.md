# Crimson Veil

2.5D akční plošinovka v Unity 6.3 (URP). Pohyb a boj ve stylu *Prince of Persia: The Lost Crown*, atmosféra a vyprávění beze slov ve stylu *Limbo*.

![Crimson Veil – hrdina se šálou v ruinách](Docs/hero.jpg)

**Video:** [CrimsonVeil_showreel.mp4](Docs/video/CrimsonVeil_showreel.mp4) (asi 5 minut, 960 × 540) ukazuje hrdinu a jeho pohyby, proměny šály ve všechny zbraně a zpět, všech osm druhů nepřátel a všech šest bossů. Všechno je natočené přímo ve hře.

## Vize
- **Vizuál:** černobílý svět v odstínech šedi, vrstvy v mlze, siluety v popředí. Postavy jsou tmavé, skoro černé siluety z tuše, jejichž modely jen jemně prokreslují záhyby, švy a kůru. Jedinou barvou je **ruda**: šála hrdiny, listí, prapory, oči nepřátel a všechno, na co šála dosáhne. Šála i zbraně z ní jsou kreslené jako průsvitná karmínová tuš s vlákny a spirálami.
- **Šála (Veil):** kouzelná látka, která víří jako Kármánova vírová stezka. Na stisk klávesy „ztvrdne“ do zbraně, ale pořád je to tatáž látka napojená na krk a ruku hrdiny. Formy: **bič, meč, kopí, štít, luk**. Je zároveň ukazatelem zdraví: při zranění se ztenčuje, tmavne a třepí.
- **Hratelnost:** extrémně plynulý pohyb, kombo napříč zbraněmi, hádanky a příběh vyprávěný beze slov.
- **Vlastní tvorba:** postavy, prostředí i nepřátelé jsou modelovaní a animovaní v projektu (Blender skripty v `ArtSource/`), bez hotových asset packů. Pohyb hrdiny je procedurální póza, přes kterou se prolíná motion capture převedený na jeho vlastní kostru.

## Svět
| | |
|---|---|
| ![Ruiny u startu](Docs/world/1.jpg) | ![Havrani nad plošinou](Docs/world/2.jpg) |
| ![Plošina v mlze](Docs/world/3.jpg) | ![Konec úrovně](Docs/world/4.jpg) |

## Pohyb a boj
Natočeno přímo ve hře (15 snímků za sekundu, v místnosti řezníka bez řezníka). Stav k verzi 0.193.

| | |
|---|---|
| **Chůze a běh**: došlap přes patu, krok v tempu klipu<br>![Chůze a běh](Docs/moves/beh.gif) | **Otočka v běhu**: smyk a otočka, dobrzdění v předklonu<br>![Otočka](Docs/moves/otocka.gif) |
| **Skok a salto**: dvojskok se saltem, šála se obtočí kolem těla<br>![Skok a salto](Docs/moves/skok.gif) | **Tvrdý dopad** z 10 m do podřepu<br>![Tvrdý dopad](Docs/moves/dopad.gif) |
| **Kotoul**: po seskoku za běhu ho kotoul nese dál<br>![Kotoul](Docs/moves/kotoul.gif) | **Hrana**: chycení prsty přes hranu, visení a vylezení<br>![Hrana](Docs/moves/hrana.gif) |
| **Plížení** tunelem vysokým 1,35 m<br>![Plížení](Docs/moves/krceni.gif) | **Skluz** z běhu rovnou pod strop<br>![Skluz](Docs/moves/skluz.gif) |
| **Dash**: krátký výpad rychlostí 19 m/s<br>![Dash](Docs/moves/dash.gif) | **Kombo**: dva seky mečem a dokončení kopím<br>![Kombo](Docs/moves/kombo.gif) |
| **Bič**: dvě šlehnutí, druhé nízko po zemi<br>![Bič](Docs/moves/bic.gif) | **Luk**: výstřel na stisk a míření nad hlavu<br>![Luk](Docs/moves/luk.gif) |
| **Štít**: šála se rozvine do vířící koule kolem těla<br>![Štít](Docs/moves/stit.gif) | **Míření**: sek nahoru, úder pod nohy, bodnutí vzhůru<br>![Míření](Docs/moves/mireni.gif) |
| **Houpání na biči**: rozhoupání šipkami, seskok s hybností<br>![Houpání](Docs/moves/houpani.gif) | **Přízrak útočí**: ohlásí útok zábleskem, hrdina se pod ranou zapotácí<br>![Přízrak útočí](Docs/moves/zjev.gif) |
| **Šála v klidu**: esovitá vlna z vrstev tuše, spirály na konci<br>![Šála v klidu](Docs/moves/sala.gif) | **Tělo ze tří čtvrtin**: chůze a sek z mocapu<br>![Tělo ze tří čtvrtin](Docs/moves/telo.gif) |

## Nepřátelé a bytosti
Všichni mají nové modely na úrovni detailu hrdiny a každý útok ohlásí stejným karmínovým zábleskem. Jak se pohybují a útočí, ukazuje [showreel](Docs/video/CrimsonVeil_showreel.mp4).
| | | |
|---|---|---|
| ![Přízrak](Docs/enemies/Wraith.jpg)<br>**Přízrak**: hlídkuje, pronásleduje, napřáhne drápy a udeří. | ![Mnich se štítem](Docs/enemies/ShieldMonk.jpg)<br>**Mnich se štítem**: zepředu nezranitelný, úder se od štítu odrazí. Útočí nárazem štítu a řemdihem. Obejdi ho, nebo mu bičem vytrhni štít. | ![Kořenolez](Docs/enemies/RootCrawler.jpg)<br>**Kořenolez**: visí ze stropu, zachvěje se a seskočí na hrdinu. Kopí ho přišpendlí. |
| ![Oběšenec](Docs/enemies/HangedMan.jpg)<br>**Oběšenec**: houpe se na laně. Přestřel lano a tělo zůstane jako závaží. | ![Stínový dvojník](Docs/enemies/ShadowDouble.jpg)<br>**Stínový dvojník**: opakuje hrdinovy pohyby se zpožděním, ale neskáče. Vlákej ho do propasti. | ![Havraní roj](Docs/enemies/CrowSwarm.jpg)<br>**Havraní roj**: krouží nad hrdinou a střemhlav jím prolétá. Bič jich srazí víc najednou, od štítu odletí. |
| ![Popelavá můra](Docs/enemies/AshMoth.jpg)<br>**Popelavá můra**: létá vysoko (na luk) a sype popel, který ztlumí šálu. Držený štít ho zadrží. | ![Bludička](Docs/enemies/LanternWisp.jpg)<br>**Bludička**: neškodná, ale láká k propastem. Zásah ji chytí a zůstane svítit na místě. | ![Papírový drak](Docs/enemies/PaperKite.jpg)<br>**Papírový drak**: létá na niti. Přestřel ji a z jeho látky se dá plachtit (drž skok). |

### Boss: Řezník
![Řezník](Docs/enemies/Butcher.jpg)

Přes tři metry masa v kožené zástěře, hlava v pytli se zašitými ústy, v jedné ruce sekáček, ve druhé hák na řetězu. Unese 30 zásahů a od běžných ran se nezapotácí. Otáčí se pomalu (1,1 s) a jen když jde. Dostat se mu za záda je hlavní cesta k vítězství. Během souboje je nahoře uprostřed obrazovky jeho jméno a pod ním tenký karmínový tah, který ukazuje jeho život. Dva háčky na něm označují, kde začíná zuřivost a kde běsnění.

**Útoky** (každý ohlásí karmínový záblesk):
- **Sek shora:** dlouhý nápřah nad hlavu, pak rána na 3,3 m. **Štít ani odražení ho nezastaví**, je potřeba z dosahu ustoupit. Sekáček se pak na 1,3 s zasekne do podlahy a to je nejlepší chvíle k útoku.
- **Mávnutí v pase:** rychlejší rána. Štít ji vykryje a každé vykrytí mu ubere stabilitu.
- **Úchop:** kdo stojí těsně před ním, toho chytí na hák a zvedne. **Štít nepomůže**, vyhnout se dá kotoulem nebo úskokem.
  - Chycený hrdina se vymaní šesti stisky skoku nebo úskoku, nebo třemi ranami do řezníka.
  - Jinak ho řezník za 2,6 s udeří o zem.
- **Hák na řetězu:** když je hrdina 4–8,5 m daleko. Trefa ho přitáhne k řezníkovi a hned následuje rychlý sek.
  - **Zdvižený štít hák odrazí.**
  - Minutý hák se zasekne do kamene a 3 s slouží jako kruh pro bič. Přes něj se dá dostat nad řezníka nebo za něj.
- **Hod masem:** na hrdinu, který se drží mimo dosah háku nebo stojí vysoko nad ním. Kus masa letí obloukem. Kde dopadne, zůstane na 7 s kluzká louže, na které se hrdina těžko rozbíhá, brzdí i otáčí.
- **Náraz břichem:** když je hrdina blíž než 1,45 m, zepředu i zezadu, řezník ho břichem odhodí. Stejně zareaguje na 4 rychlé zásahy během 2,2 s, takže se nedá ubít jednou dlouhou sérií.

**Obrana:**
- **Zástěra:** zepředu bere jen polovinu poškození, záda 1,25×. Hlava v pytli dostane dvojnásobek.
- **Stabilita:** rány ji plní (kopí nejvíc, bič nejméně, vykrytí štítem taky). Když se naplní, padne na 2,2 s na koleno a bere víc poškození.
- **Kryt sekáčkem:** proti šípům a výpadům kopím zepředu zvedne sekáček před obličej a jde proti nim. Co přiletí zepředu, odrazí. Do zad se dá zasáhnout dál.
- **Krmení:** pod 60 % života dojde k visícímu kusu masa v aréně a krmí se, čímž se léčí.
  - **Rána do hlavy** ho od masa odtrhne a zapotácí se.
  - Maso jde předem useknout třemi ranami do visícího kusu. Pak se z něj nenakrmí.

**Fáze:**
- **Pod polovinou života zařve a zuří:**
  - strhne z opasku řetěz s hákem a mrští ho po hrdinovi;
  - všechny nápřahy jsou rychlejší a hák se vrací dřív;
  - z trámu nad arénou padají háky přesně tam, kde hrdina stojí. Karmínová značka na podlaze ukáže místo s předstihem.
- **Pod pětinou zařve znovu a běsní:**
  - háky padají častěji;
  - roztočí se se sekáčkem v napřažených rukou a jde za hrdinou;
  - po otočkách se 1,6 s motá, což je poslední velká příležitost.

Aréna se postaví přes menu **Crimson Veil → Build Butcher Arena (Test Room)**. V testovací místnosti už je: doprava, pod zdí.

### Boss: Morový doktor
![Morový doktor](Docs/enemies/PlagueDoctor.jpg)

Vysoký hubený stín ve voskovaném plášti, se zobákovou maskou, širokým kloboukem, holí s lebkou havrana a kadidelnicí na řetízku. Je opakem řezníka: drží si hrdinu na délku hole, plní halu morovou mlhou a nikdy nestojí tam, kam hrdina udeřil. Má vlastní zkušební místnost, v menu je to karta **Morový doktor**.

**Útoky** (každý ohlásí karmínový záblesk):
- **Výpad holí:** rychlé píchnutí na 2,6 m. **Zdvižený štít hůl odrazí** a doktor se zapotácí. Na chvíli je otevřený a bere víc poškození.
- **Morová mlha:** rozhoupe kadidelnici a vypustí karmínový oblak. V mlze ubývá síla šály a hrdina se brodí poloviční rychlostí. **Mávnutí štítem nebo bičem mlhu rozežene**, šípy ani čepel s ní nic neudělají.
- **Hod lahvičkou:** na hrdinu, který se drží dál. Kde se lahvička rozbije, zůstane na 3 s jedovatá louže a **jedu se štít neubrání**. **Šíp lahvičku sestřelí ve vzduchu**, a když se rozbije u doktora, polije jeho.
- **Zmizení:** kdo se k němu přitiskne nebo se dostane za něj, tomu se propadne do obláčku mlhy. Pak se vynoří **za hrdinou** s holí už napřaženou. Kde se objeví, napřed zablýsknou jeho oči.
- **Havrani:** rozevře plášť a vypustí na vzdálenějšího hrdinu hejno havranů. Dokud hejno žije, další nepošle.

**Obrana:**
- **Lehké tělo:** vydrží méně než řezník, ale po dvou rychlých ranách odskočí z dosahu.
- **Maska se zobákem** bere skoro dvojnásobek, záda o čtvrtinu víc.
- **Kadidelnice** se rozbije třemi ranami a pak už mlhu nevypouští.

**Fáze:**
- **Pod polovinou života mu praskne maska:** rozkašle se, z prasklin kape karmín, všechny nápřahy jsou rychlejší a kudy jde, tam za sebou nechává obláčky mlhy.
- **Pod pětinou se rozkašle znovu a celá hala se utopí v husté mlze.** Tu nic nerozežene: šála v ní pomalu slábne a hrdina se brodí. Zvedne se, až doktor padne.

Hala se postaví přes menu **Crimson Veil → Build Plague Room**.

### Boss: Šašek
![Šašek](Docs/enemies/Jester.jpg)

Vytáhlý akrobat v harlekýnské tunice s rolničkami, s hladkou černou maskou s karmínovým šklebem, marotou v jedné ruce a nožem v druhé. Je rychlý a lstivý: nikdy nestojí, nikdy není tam, kde se zdá. Před každým útokem mu zacinkají rolničky. Má vlastní zkušební místnost, v menu je to karta **Šašek**.

**Útoky** (každý ohlásí karmínový záblesk a rolničky):
- **Vějíř nožů:** vyskočí a hodí tři nože do vějíře. **Zdvižený štít je odrazí zpátky na něj.**
- **Salto a bodnutí:** kdo se k němu přitiskne, přes toho přeskočí saltem, dopadne mu za záda a bodne.
- **Kruh smíchu:** hlavička na marotě se rozchechtá a po podlaze se rozběhne vlna smíchu na obě strany. Kdo stojí na zemi, toho zasáhne a omráčí. **Musí se přeskočit**, nebo stát výš.
- **Dvojníci:** vystoupí z něj dva stíny. Bojují jako on, ale jejich rány a nože nic nedělají a jedna rána je rozptýlí. Poznají se tak, že občas probliknou a necinkají.
- **Krabička s pérem:** hodí hrdinovi k nohám krabičku, která chvíli chrastí, a pak z ní vyskočí hlava na péru a vyhodí ho do vzduchu. **Jedna rána ji rozbije**, nebo se dá utéct.

**Obrana:**
- **Přemet:** první ránu po chvíli klidu přemetem odvrátí, druhá už dopadne.
- **Maska** bere 1,5× víc, záda o čtvrtinu víc.
- **Posměch:** když hrdina blízko něj mávne naprázdno, vysměje se mu a pak je chvíli rychlejší a útočí častěji.

**Fáze:**
- **Pod polovinou života** vystoupí stíny hned a pak častěji, a útočí spolu s ním: hodí nože, rozesmějí se i skočí salto zároveň s ním (jejich kruh smíchu je jen klam).
- **Pod pětinou zhasne světlo.** Vidět je jen kruh kolem hrdiny a rudé oči šašků ve tmě. Světlo se vrátí, až šašek padne.

Místnost se postaví přes menu **Crimson Veil → Build Jester Room**.

### Boss: Popravčí
![Popravčí](Docs/enemies/Executioner.jpg)

Obrovský svalnatý muž v karmínové kápi se dvěma štěrbinami, ve kterých září oči, s pelerínou přes ramena a s popravčí sekerou. Je pomalý a rozvážný, má obrovský dosah a trestá zbrklost: každá rána, kterou dostane, živí jeho hněv. Má vlastní zkušební místnost, v menu je to karta **Popravčí**.

**Útoky** (každý ohlásí karmínový záblesk):
- **Sek shora:** zvedne sekeru oběma rukama nad hlavu a sekne před sebe. **Štít ho neudrží**, je potřeba uhnout. Sekera pak uvízne v podlaze a to je příležitost.
- **Mávnutí:** nízko v plném dosahu sekery. **Přeskočit**, štít ho udrží.
- **Rozsudek:** zdálky namíří sekerou a pod hrdinou se objeví karmínová značka, která ho sleduje. Když se zamkne, **je potřeba z ní uhnout**, protože za chvíli na ni shora spadne přízračná čepel.
- **Výpad:** zdálky se s vlečenou sekerou rozběhne. **Když narazí do zdi**, je chvíli omráčený a otevřený.

**Hněv:**
- Každá rána ho plní. Když je plný, popravčí zuří: všechno dělá rychleji a sek shora zopakuje.
- Každá další rána zuřivost prodlužuje. Když ho hrdina nechá být a jen uhýbá, zuřivost vyhoří, popravčí **poklekne vyčerpaný a bere dvojnásobek**.

**Obrana:** hlava v kápi bere 1,5×, záda o čtvrtinu víc. Otáčí se pomalu.

**Fáze:**
- **Pod polovinou života zařve** a na hrdinu začnou občas padat čepele.
- **Pod pětinou** jeho hněv nevychladne pod polovinu a každý rozsudek padne dvakrát.

Místnost se postaví přes menu **Crimson Veil → Build Executioner Room**.

### Boss: Ent
![Ent](Docs/enemies/Ent.jpg)

Chodící strom z lesa sebevrahů, asi pět metrů vysoký, s tváří v kůře a rudě žhnoucíma očima. Z jeho dlouhých větví visí oběšenci. Má vlastní zkušební místnost, v menu je to karta **Ent**.

**Útoky:**
- **Kořeny:** země pod hrdinou praskne a za chvíli z ní vyrazí kořen. **Uhnout.**
- **Mávnutí větví:** nízko v dosahu větve. **Přeskočit.**
- **Hod oběšencem:** utrhne oběšence z větve a hodí ho po hrdinovi.
- **Oprátka:** spustí nad hrdinu oprátku. Kdo pod ní zůstane, toho vytáhne do vzduchu.

**Oběšenci:** houpou se na jeho větvích a narážejí do hrdiny. Dokud visí, ent se hojí. **Přestřel nebo přesekni jim provazy.**

**Obrana:** kůra zepředu bere jen 60 %. Kde ho hrdina rozsekne, ent chvíli krvácí a ta rána bere víc.

**Fáze:**
- **Pod polovinou** setřese všechny oběšence a kořeny útočí častěji.
- **Pod pětinou** se vytrhne ze země a jde za hrdinou.

Místnost se postaví přes menu **Crimson Veil → Build Ent Room**.

### Boss: Smrtka
![Smrtka](Docs/enemies/Reaper.jpg)

Vznášející se shrbená postava v kutně, která se dole třepí do roztrhaných cárů. V hluboké kápi je lebka s karmínovými uhlíky v očích, z rukávů vychází kostlivé ruce s velkou kosou a na boku visí přesýpací hodiny s karmínovým pískem. Má vlastní zkušební místnost, v menu je to karta **Smrtka**.

**Útoky** (každý ohlásí karmínový záblesk):
- **Sek kosou:** nízko a široko, **musí se přeskočit**. Štít ho udrží, ale kosa za něj zahákne a hrdinu přitáhne.
- **Hák:** zdálky hrdinu kosou přitáhne. Úder do háku ho srazí a smrtka zůstane otevřená.
- **Přesýpací hodiny:** otočí je a hrdina je 3 s poloviční rychlostí. **Šíp do hodin**, zatímco je otáčí, ji omráčí.
- **Průchod tmou:** na vzdáleného hrdinu zmizí a vynoří se na jeho druhé straně. Napřed se tam rozsvítí její oči.
- **Duše:** u hrdiny vyvolá dva přízraky. Za každého zabitého se vrátí čtvrtina života.

**Obrana:** je nehmotná a rány jí projdou. Pevná je jen při svých útocích a chvíli po nich. Lebka v kápi bere víc.

**Fáze:**
- **Pod polovinou** prasknou hodiny, sype se z nich karmínový písek, smrtka zrychlí a hází kosou, která se jí vrací.
- **Pod pětinou** se spustí odpočet 30 s (je vidět u jejího jména). Když doběhne, poslední sek vezme 3 životy, ať hrdina stojí kdekoli. Neudrží ho štít ani šála.

## Ovládání
Hra startuje do hlavního menu (Hrát, Nastavení, Konec). **Hrát** ukáže kapitoly jako galerii karet s náhledem (vybraná uprostřed, A D posouvají řadu): **Zkušební místnost** (všechny zbraně, hrany, tunel, kruhy pro bič a řezník), zkušebny bossů **Morový doktor**, **Šašek**, **Popravčí**, **Ent** a **Smrtka** a **Kapitola 1: Ruiny pod rudým stromem**. V menu potvrzuje mezerník, Enter nebo A na ovladači, Esc vrací zpět. V **Nastavení** (záložky Ovládání, Zvuk, Obraz) jde každou klávesu i tlačítko ovladače přemapovat a nastavit hlasitost, rozlišení, režim okna, VSync a kvalitu; ve hře otevře **Esc** (Start) pauzu s nastavením. Výchozí rozložení je pro dvě ruce: levá se pohybuje, pravá bojuje.

| Akce | Klávesnice | Gamepad |
|---|---|---|
| Pohyb | A / D | levá páčka |
| Skok (držet = výš, ve vzduchu druhý skok; při pádu znovu a držet = plachtění šálou) | Mezerník | A / South |
| Úskok (ve vzduchu 1× za skok) | Levý Shift | B / East |
| Přikrčení a plížení | S | páčka dolů |
| Skluz | v běhu S + Shift | v běhu páčka dolů + B |
| Mířit nahoru / dolů (sek nahoru, úder pod nohy) | držet W / S při útoku | páčka nahoru / dolů |
| Nízký úder z podřepu (hrdina zůstane dole) | držet S a útok | páčka dolů a útok |
| Výskok s úderem z podřepu (meč, kopí, bič) | z podřepu pustit S, držet W a útok | z podřepu páčka nahoru a útok |
| Stát na místě (míření bez pohybu) | Levý Ctrl | stisk levé páčky |
| Rozhlédnout se nahoru / dolů | E / Q | pravá páčka |
| Obvázat ránu (držet, když je karmínový uzel plný) | R | RB |
| Oltář u checkpointu (vylepšení za karmín) | F | křížový ovladač nahoru |
| Mapa úrovně | Tab | Select / View |
| **Meč** | **U** | X / West |
| **Kopí** | **I** | Y / North |
| **Bič** (u kruhu se chytí a houpe) | **O** | RT |
| **Luk** (stisk = výstřel) | **P** | LB |
| **Štít** (držet) | **J** | LT |
| Pauza / menu | Esc | Start |

Zbraň se seslá a za 0,05 s udeří, ať už ji hrdina drží, nebo se teprve tvoří. Úder ho na chvilku přibije: do konce seku se neotočí ani neodejde. Stisk v posledních 0,3 s úderu naváže další, dřívější stisk naváže, když tlačítko držíš. Údery navazují do komba a mezi údery jde zbraň vyměnit: dokončující úder je tím silnější, čím víc zbraní kombo spojilo. Zbraně se hrdina učí od relikvií na podstavcích (v testovací místnosti vlevo od startu zná všechny). **Ukládání:** hra se sama uloží u každého checkpointu a po nákupu u oltáře (v HUD se ukáže „uloženo“). V menu je pak „Pokračovat“. Zabití nepřátelé a sebrané úlomky zůstanou pryč, co se stalo po posledním checkpointu, se neuloží. **HUD:** vlevo nahoře jsou životy jako karmínové listy na větvičce tuší. Prázdné místo zůstane jako obrys a žilky dělí list na čtvrtiny. Každý zásah ulomí přesně tolik, kolik vzal, a utržený kus zešedne a opadne. U kořene větvičky je obvaz: každý zásah ho ovine o čtvrtinu, a když je celý a chybí život, slabý karmín na listech ukáže, kolik obvázání (drž R) doplní. Pupen na konci větvičky roste s úlomky a ze čtvrtého se rozvine nový list. Dole uprostřed je síla jako bojová šála: průsvitné pruhy v obloucích s ostrými cípy a vlákny stočenými do spirál. Délka je síla, malé značky nad ní ukazují ceny zbraní. Vpravo dole je počet karmínových kapek.

**Odezva boje:** zasažený nepřítel odskočí a chvíli se vzpamatovává, minutí nechá ve vzduchu stopu inkoustu (bez trestu), úder do štítu se odrazí a hrdina odskočí. Štít blokuje útoky všech nepřátel ze všech stran, a když ho zvedneš přesně ve chvíli úderu (do 0,2 s), útok odrazí a nepřítel zakolísá.

**Zdraví a karmín:** život sám nedorůstá. Údery, které zasáhnou, uvážou karmínový uzel (ukazatel pod zdravím). Když je plný, podržením R hrdina obváže ránu a vrátí si život. Checkpoint doplní život i šálu. Z poražených nepřátel padají karmínové kapky a u oltáře na checkpointu (F) se za ně kupuje delší šála, pevnější obvaz a ostřejší závoj. Čtyři úlomky schované v tajných místech dají život navíc. Po smrti zůstanou kapky ležet na místě a dají se sebrat zpátky. V pauze jde **začít kapitolu znovu**: vrátí se všichni nepřátelé a hrdina je takový, jaký do kapitoly přišel, takže co v ní nasbíral, ztratí. Restartem se tedy nedá grindovat. Vylepšení mají strop podle kapitoly (v první kapitole úroveň 1).

**Kvalita obrazu** (Nastavení → Obraz): Nízká, Střední a Vysoká. Při prvním spuštění se vybere podle grafické karty a v menu je označená „(doporučeno)“. Ve **Vlastní** se dá zvlášť nastavit okolní stínění, vyhlazování hran, rozlišení vykreslování (75–100 %) a stíny.

## Technika
- **Pohyb (`MotorLogic`):** coyote time, jump buffer, variabilní výška skoku, „apex hang“, rychlejší pád, dash i dash-jump se zachováním hybnosti, chycení hrany, plížení, skluz, kotoul po pádu z výšky, houpání na biči, nízký úder z podřepu a výskok s úderem. Logika je oddělená od Unity, takže se dá testovat v EditMode.
- **Šála (`VeilSimulation`):** řetěz Verletových bodů. Tělo hrdiny odtrhává střídavé Lamb-Oseenovy víry s frekvencí podle Strouhalova čísla `f = St·U/D`, takže čím rychleji běží, tím divočeji šála víří. Formy zbraní nastaví cílový tvar a „tvrdost“, ale víry působí dál a zbraň pořád žije.
- **Animace hrdiny:** základem je procedurální póza (`HeroPoseSolver`, `HeroAnimator`). `HeroMocap` přes ni prolíná klipy z motion capture upečené na kostru hrdiny (`HeroMocapBaker`, menu *Crimson Veil > Mocap*). Kontakt se zemí drží chodidla, ruce i tělo na podlaze a kontakt se zdí drží celé tělo mimo zdi, i když se při pohybu vyklání z kolizní kapsle. Obličej má čelist, víčka a obočí pro cutscény (`HeroFace`).
- **Výkon:** v okně 1920 × 1080 asi 350 fps na RTX 2060. Na integrované grafice Intel UHD je to 82 fps na Vysoké, 96 na Střední a 130 na Nízké. Sestavená hra se dá změřit přepínačem `-cvbench` (`Tools/bench.ps1`). Každá část postavy má profilovací značku `CV.*` (`Core/Perf.cs`, okno Profiler ukáže čas i alokace) a test hlídá, že postava za snímek nealokuje žádnou paměť, takže sběrač odpadu nedělá pauzy.
- **Nepřátelé (`Combat/Creatures`):** každá bytost má vlastní chování a procedurální animaci nad modelem z Blenderu. Společný základ (`CreatureBase`) obstará odskok a vzpamatování po zásahu i zakolísání po vykrytí. `CombatFx` obstará ohlášení útoku, minutí a odraz od štítu.
- **Kvalita obrazu (`QualityPresets`, `GameSettings`):** každá úroveň má vlastní URP asset, Vlastní mění svůj asset za běhu.
- **Vizuální styl:** vrstvy hloubky se se vzdáleností noří do mlhy. Finální průchod `InkGrade` hlídá paletu a cokoli, co není výrazně rudé, převede na šeď.

## Struktura
```
Assets/_CrimsonVeil/
  Scripts/Runtime/
    Core/      MovementMath, RigJoint, SpringChainSolver, GameSettings, QualityPresets, Benchmark, Perf
    Player/    MotorLogic, PlayerController, HeroPoseSolver + HeroAnimator, HeroMocap, HeroFace, HeroHands, ClipRecorder
    Veil/      VeilSimulation, VeilController, formy zbraní, VeilCombo, VeilCasting, VeilRelic, renderer, šíp
    Combat/    VeilCombat, PlayerHealth, Enemy (přízrak), Creatures/ (ostatní bytosti), CombatFx
    Camera/    CameraFollow25D, CameraZone, CameraFocus
    World/     TerrainBlock, rekvizity (oblouky, sloupy, tráva, stromy…), GrapplePoint, CuttableRope, HingedBridge,
               Checkpoint, TestRoom, AtmosphereController
    UI/        ScarfHud (LifeLeaves, EnergyScarf), MainMenu, SettingsPanel, PauseMenu, Minimap, PlaytestLog
  Scripts/Editor/  PrototypeSceneBuilder (Crimson Veil > Build Prototype Scene), Level Editor (Ctrl+Shift+L),
                   Level Kit, HeroMocapBaker
  Animations/Hero/ klipy pohybu upečené na kostru hrdiny
  Art/         Hero, Enemy, Ruins (FBX exporty z ArtSource/*.blend)
  LevelKit/    prefaby pro stavbu úrovní
  Tests/EditMode, Tests/PlayMode
ArtSource/     zdrojové .blend soubory a Blender skripty (mimo Assets)
Docs/          obrázky, GIFy a showreel (video/) pro toto README, poznámky pro vývoj (claude/), předávka a backlog
Tools/         benchmark, hooky předávky mezi počítači, keep-awake
.githooks/     hlídání verzí a CHANGELOGu
```

## Testy
Unity → Window → General → Test Runner: **753 EditMode** a **253 PlayMode** testů. PlayMode testy ověřují každý pohyb a kombo na skutečném prefabu hrdiny (`HeroMoveSetPlayTests`).

## Verze a CHANGELOG
Každý commit má vlastní verzi podle [SemVer](https://semver.org/lang/cs/): sekci `## [X.Y.Z] – RRRR-MM-DD` v [CHANGELOG.md](CHANGELOG.md) a tag `vX.Y.Z`. Hlídají to git hooky v `.githooks/`:
- `pre-commit` nepustí commit bez nové, vyšší verze v CHANGELOGu, s prázdnou sekcí nebo s textem pod `[Unreleased]`;
- `post-commit` označí commit tagem jeho verze;
- `pre-push` nepustí na GitHub commit bez tagu verze nebo bez změny CHANGELOGu.

Po naklonování je jednou zapni:
```
git config core.hooksPath .githooks
git config push.followTags true
```
