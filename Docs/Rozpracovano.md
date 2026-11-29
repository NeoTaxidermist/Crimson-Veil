# Rozpracováno – předávka mezi počítači

Vývoj běží na dvou počítačích (**Lenovo** = hlavní, RTX 2060; **DELL** = Latitude 5421, Intel UHD). Na každém je stálá session „Crimson Veil – Lenovo“ / „Crimson Veil – DELL“. Uživatel z telefonu vybírá, kde se pracuje, a **musí jít kdykoli pokračovat na druhém počítači**. Druhá session nevidí naši konverzaci, zná jen tento soubor a git.

**Pravidla předávky (pro Claude):**
- **Na začátku session** hook `Tools/session-start.ps1` sám stáhne změny a předá ti tento soubor (bez těchto pravidel) a přehled backlogu. **Při každé zprávě uživatele** udělá totéž, ale jen když druhý počítač mezitím něco pushnul (`-OnPrompt`). Přečti i poznámky v `Docs/claude/`, které se týkají úkolu. Zapiš do „Teď pracuje“, že pracuješ na tomto počítači.
- **Průběžně, po každém dokončeném kroku** (ne až na konci dne): aktualizuj svou sekci v „Poslední session“, commitni s verzí a pushni. Uživatel může přejít na druhý počítač kdykoli, i bez ohlášení.
- Do „Poslední session“ piš konkrétně, aby druhá session mohla rovnou navázat: o čem jsme mluvili, co uživatel chtěl, co je hotové, co ne a proč, co je rozdělané (soubory, stav), rozhodnutí uživatele a přesný další krok. Starší body, které už neplatí, mazej. Trvalé poznatky patří do `Docs/claude/`.
- Necommitnutou práci na konci odpovědi nenechávej. Pokud to opravdu nejde (testy neprošly, čeká se na uživatele), napiš do své sekce, co je rozdělané a v jakém stavu.
- Nepracuj, pokud tu stojí, že druhý počítač má rozdělanou necommitnutou práci. Zeptej se uživatele.

## Teď pracuje
**Lenovo** (session „Crimson Veil – Lenovo“) od 2026-11-29. Uživatel po předávce napsal „pokračujem“. DELL je volný.

- **2026-11-29:**
  - Uživateli se líbí, že řezník je jen ve zkušební místnosti, takže zůstane tam (otázka umístění je uzavřená).
  - Hlásil, že si v menu nemůže vybrat místnost. Příčina: Play v editoru začínal v otevřené scéně (zkušebna, kterou jsem nechal otevřenou), takže menu se vůbec neukázalo.
  - Opraveno ve v0.118.4 (`PlayFromTitle.cs`): Play začíná vždy menu. Přepínač je v menu Crimson Veil → Play From Title Menu.
  - **Morový doktor (v0.119.0):** uživatel řekl „Udělej morového doktora“. Hotový je jen model (`ArtSource/plague_build.py`), 2,85 m, plášť, pelerína, zobák, klobouk, hůl s lebkou havrana a kadidelnice.
    - Ověřený je na otáčce z Blenderu a na snímku ve hře vedle hrdiny a řezníka. Obojí uživatel dostal.
  - **Morový doktor, souboj (v0.120.0):** uživatel řekl „Ano, postav ho ve vlastní testovací místnosti“.
    - **Hotové:**
      - `PlagueDoctor.cs`: hůl, kterou štít odrazí; mlha, která bere sílu šály a zpomaluje a štít nebo bič ji rozežene; lahvička s jedovatou louží, kterou šíp sestřelí; zmizení za hrdinu; odskok; rozbitná kadidelnice.
      - Scéna `PlagueRoom` (menu Build Plague Room) a třetí karta v menu s obrázkem.
      - Obecný ukazatel zdraví bosse přes `IBoss`.
      - Testy: 8 PlayMode a 6 EditMode.
    - **Opraveno při ladění:**
      - Test menu nechával načtenou doktorovu halu a další testy cílily na jejího hrdinu. Test se teď vrací do menu.
      - Omráčený hrdina se chytal hran, takže občas uvízl při přitažení řezníkovým hákem. Teď se v letu hran nechytá.
    - Snímky ve Full HD s HUD uživatel dostal. Podrobnosti jsou v `Docs/claude/plague-doctor-boss.md`.
  - **Šašek (v0.121.0):** uživatel řekl „Další boss“. Ze seznamu jsem vybral šaška jako nejodlišnějšího. Model (`ArtSource/jester_build.py`), asi 2,5 m.
    - **Úskalí v Blenderu:**
      - Kosočtverce poskládané z plošek sítě měly schodovité okraje, proto jsou to samostatné hladké plošky položené na tunice.
      - Oboustranné plošky (plocha a její obrácená kopie) `mesh.validate()` vyhodí a materiály za nimi se posunou o jednu. Proto nikdy oboustranně, tloušťku dodá zesílení.
      - Body se nezjednodušuje, zubatilo by to hrany kosočtverců.
      - Kapuce kryje jen zadní polovinu hlavy, aby byla maska z profilu vidět.
  - **Havrani a fáze doktora + souboj šaška (v0.122.0):** uživatel řekl „dodělej havrany a další fáze, ale šaška chci taky, tak prostě udělej obojí“.
    - **Doktor:** havrani z pláště; pod 50 % praskne maska (rychlejší, nechává za sebou mlhu); pod 20 % hustá mlha po celé hale, kterou nic nerozežene.
    - **Šašek** (`Jester.cs`, `JesterProps.cs`): vějíř nožů (štít je odrazí na něj), salto přes hrdinu a bodnutí, kruh smíchu po zemi (přeskočit), dva dvojníci, přemet od první rány. Místnost `JesterRoom`, čtvrtá karta v menu.
    - **Opraveno podle snímků:** salto a přemet se točily kolem chodidel (tělo zajíždělo pod podlahu), teď kolem středu těla. Odražený nůž letěl zpět po své dráze a přeletěl ho, teď míří na hruď. Kruh smíchu byl z plných elips, teď jsou to jiskry.
    - Testy: 7 + 5 šaška, 3 + 2 doktora, karta v menu. Celé sady prošly (731 EditMode, 213 PlayMode). Snímky ve Full HD uživatel dostal. Podrobnosti: `Docs/claude/jester-boss.md`, `plague-doctor-boss.md`.
    - **v0.122.1:** uživatel se zeptal, jestli by v místnostech bossů neměl mít všechny zbraně. Měl, jenže při stavbě se smazal objekt s komponentou `TestRoom`, která je odemyká. Hala ji teď má, obě místnosti jsou přestavěné a test menu to ověřuje.
    - **v0.123.0 – uživatel: „Teď u bossů brutálně vylepšíš jejich modely a animace. A kolize s prostředím. Aby odpovídali kvalitativně naší herní postavě. A taky ta červená nebude tak jednolitě zářivá, ale bude mít podobné odstíny jako má šála.“**
      - Hotovo: materiál `BossCrimson` (tahy jako hrdinův límec) na všech třech prefabech, továrna prefabů (`RiggedCreature(..., boss: true)`) ho dává slotům „Crimson“ a záři jen slotům „Eyes“. Kolize celým tělem (`CreatureMotion.BodyStep/Headroom/Fits`) a dva testy.
      - **Šašek hotový (v0.124.0):** anatomie, látka, okruží, maska, oči v `JesterEyes`, souměrné paže v klidu, rekvizity v pěsti. Postup v `Docs/claude/jester-boss.md` („Model rebuild“).
      - **Doktor hotový (v0.125.0):** kápě, klobouk, švy masky, záhyby kabátu, `PlagueEyes`, souměrné paže, hůl a kadidelnice v pěsti.
      - **Doktor podle připomínek (v0.126.0):** uživatel poslal obrázek: „během pohybu má tu sukni nějak nepřirozeně, krk a hlavu moc vepředu, oči víc na boku“. Opraveno (plynulé váhy lemu, kratší krok, vzpřímený, skla po stranách).
      - **Řezník hotový (v0.127.0):** svalnaté paže, trapézy, plynulý trup, lem náprsenky, `ButcherEyes`, zbraně v pěsti. Tím je přestavba všech tří bossů hotová; uživatel ji ještě neviděl ve hře.
      - **Řezníkova zástěra (v0.128.0):** uživatel: „zástěra jak visí přes to velké břicho, vypadá jak další nohy“. Teď je pod břichem stažená opaskem a splývá přes stehna.
      - **v0.129.0:** na můj návrh uživatel řekl „rozhodně to oprav“: šaškův puf je nabraná hlavice rukávu, řezníkova záda bez okraje (kořeny paží, klenba ramen, zádový sval, pryč boule u krku).
      - **v0.130.0:** uživatel: „proč má to břicho takové špičaté“ a „šašek vůbec nemá krk, jen mu levituje hlava“. Břicho i náprsenka jsou oblé, šašek má krk.
      - **v0.131.0:** uživatel: „proč má šašek přerušené ty cancoury na klobouku“: cípy plynulé (rámce kroužků, prolnuté váhy). Zeptal se taky, jestli by bossové neměli mít vlasy.
      - **v0.132.0:** uživatel: „zkus to oběma“. Šašek má prameny zpod kápě, řezník chomáč z roztrženého pytle a prameny pod jeho okrajem, doktor bez vlasů (kápě). Čeká se, jak se mu líbí.
      - **v0.133.0:** uživatel: „ty šaškovi vylepši“. Šašek má hustou hřívu: masa vlasů pod kápí, dvě vrstvy zvlněných pramenů se stočenými konci. Do té doby mu oči nesvítí (jsou v BossCrimson).
  - **v0.134.0 – uživatel: „dodělej ty rozpracované věci u bossů“.** Hotovo:
    - Šašek: krabička s pérem, posměch po minuté ráně, fáze (pod 50 % stíny útočí s ním, pod 20 % zhasne světlo), vlastní smích.
    - Doktor: vlastní zvuky (hůl, kadidelnice, lahvička, kašel, havrani, zmizení).
    - Řezník: v prvním řevu zuřivosti strhne řetěz z opasku a mrští ho po hrdinovi.
    - Testy: celé sady prošly (733 EditMode, 221 PlayMode). Snímky ve Full HD uživatel dostal. Postup a úskalí jsou v `Docs/claude/jester-boss.md`, `plague-doctor-boss.md` a `butcher-boss.md`.
    - **Další krok:** uživatel si všechny tři souboje zahraje. Zbývá už jen vyvážení podle hraní.
  - **v0.135.0 – uživatel: „nějak bojuješ s vlasama, nerostou tomu šaškovi z divného místa. Ty modely potřebuju dobré i proto, že tam budou cut scény.“** Vlasy teď rostou zpod okraje kápě (u spánků, za čelistí a na zátylku) místo z chomáčů na tvářích. Ověřeno zblízka v Blenderu ze čtyř stran a ve hře, snímky uživatel dostal. **Pozor do budoucna:** modely bossů se objeví v cut scénách, tak je kontrolovat i zblízka.
  - **v0.136.0 – uživatel: „nejdřív zkontroluj ty ostatní bosse a pak hned začni vytvářet ty další“.** Řezník a doktor prošli kontrolou zblízka a jsou opravení (šle, krev, stehy, vlasy; kápě, otvor, popruhy, rozparek, rukavice, lokty). Snímky uživatel dostal. **Další krok:** popravčí (5. kruh, hněv), pak ent. Rozpis kruhů (9 + finále) je jen můj návrh, uživatel ho nepotvrdil.
  - **v0.137.0 – popravčí, model:** `ArtSource/executioner_build.py`, 2,9 m, karmínová kápě, sekera. Návrh souboje (hněv: rozsudek, sek, zuřivost, která se vyčerpá) je v `Docs/claude/executioner-boss.md`. **v0.138.0:** souboj hotový (sek shora, mávnutí, rozsudek, výpad, hněv a vyčerpání, fáze), místnost `ExecutionerRoom`, pátá karta v menu, 8 + 5 testů. Snímky uživatel dostal. **Další krok:** ent (další boss ze seznamu), zvuky popravčího.
  - **v0.140.0 – uživatel: „dodělej zvuky“:** popravčí má vlastní zvuky. WAV soubory uživatel dostal.
  - **v0.141.0 – ent:** uživatel: „co kdyby z jeho větví viseli oběšenci?“ a „udělej pak i toho enta“. Hotový celý: model, souboj, místnost, karta, zvuky a testy. Snímky uživatel dostal. **Zbývá:** kontrola enta zblízka a vyvážení všech bossů podle hraní. Ze seznamu nepřátel uživatele už nezbývá žádný boss.
  - **v0.142.0 – uživatel: „no ten model, to je snad vtip“.** Ent přestavěný od základu: spletený kmen, větvená koruna, hluboká kůra, tvář vyrůstající z kmene, sukovité paže s drápy. Ověřený zblízka v Blenderu i ve hře, snímky uživatel dostal. Čeká se, jestli se mu líbí.
  - **v0.143.0 – uživatel: „měl by být daleko větší než postava“.** Ent je 1,6× větší (asi 10 m), souboj a provazy oběšenců jsou přizpůsobené, jeho hala je nahoře otevřená. Herní kamera se kvůli němu neoddálí (nápad do backlogu).
  - **v0.144.0 – uživatel: „ten model je furt nedostatečně propracovaný… chci propracovanější a děsivější obličej, ramena vypadají divně, a co ty lana? a oběšenci? to tam jen tak vlají?“**
    - **Tvář:** nová, vyřezaná do kmene: zlostné obočí, hluboké důlky s uhlíky, propadlé tváře, zahnutý nos, rozšklebená ústa se zuby z třísek, praskliny a karmínová míza.
    - **Paže:** vyrůstají z kmene.
    - **Detaily:** trny, suky s mízou, choroše, prázdné smyčky.
    - **Oběšenci:** těžké, malé houpání se škubnutím, tenký provaz. Nově neusínají zvlášť, dřív jeden „usnul“ mimo větev.
    - **Ověření:** zblízka v Blenderu i ve hře, snímky uživatel dostal. Čeká se na jeho názor.
    - **Otevřená otázka:** má se herní kamera kvůli entovi oddálit? Uživatel zatím neodpověděl.
  - **v0.145.0 – uživatel: „ano, tu kameru oprav. Taky bych čekal, že i ent bude schopný chůze. A když jsem daleko, můžu útočit z dálky a on mě nezraní… kat se nějak neobrací a útočí otočený na blbou stranu… kde je testovací místnost pro řezníka“**
    - **Kamera:** u velkého bosse ustoupí, aby byl v záběru celý i s hrdinou (`CameraFraming`).
    - **Ent:** chodí od začátku. Zásah z dálky ho upozorní a kořeny pak dosáhnou na hrdinu i daleko.
    - **Kat (a ent):** neotáčeli se kvůli poli `readonly` typu struct. Opraveno.
    - **Řezník:** má vlastní kartu a halu.
    - **Oběšenci:** už neusínají a neklečí na zemi.
  - **v0.146.0 – uživatel: „ty kořeny enta, co útočí ze země, jsou trapné, vypadají jako trojúhelník“.** Kořen je nový model: svazek pokroucených kořenů, nahoře tři zahnuté drápy, menší kořeny kolem, trny, míza a kry podlahy. Ověřený v Blenderu ze čtyř stran a ve hře, snímky uživatel dostal. Opraveno i maso na hácích u řezníka, které ve hře chybělo: jeho třída byla v souboru jiného jména a scéna neuložila odkaz na skript.
  - **v0.147.0 – uživatel: „další boss“.** Navrhl jsem rudého sněhuláka, uživatel odmítl („Ne“) a řekl „co třeba reaper s kosou?“.
    - **Hotové:** model smrtky (`ArtSource/reaper_build.py`): kápě s karmínovou podšívkou, lebka, kostlivé ruce, přesýpací hodiny, kosa. Ověřený zblízka v Blenderu a ve hře vedle hrdiny, snímky uživatel dostal.
    - **Návrh souboje** je v `Docs/claude/reaper-boss.md`.
    - **Další krok:** souboj po souhlasu uživatele.
  - **v0.148.0 – uživatel: „Ano“ (postav souboj smrtky).**
    - **Útoky:** sek kosou, který hrdinu přitáhne; hák; přesýpací hodiny, které hrdinu zpomalí (šíp je zastaví); průchod tmou; duše, které po zabití vrátí život.
    - **Obrana a fáze:** je nehmotná mimo své útoky. Pod polovinou hází kosou, pod pětinou běží odpočet 30 s do posledního seku.
    - **Hotové je i:** místnost, karta, testy. Snímky uživatel dostal.
    - **Zbývá:** vlastní zvuky a vyvážení podle hraní.
    - **Ověření:** testy a snímky ze hry.
  - **v0.139.0 – uživatel: „mezi kapitolami se to bude trochu přetáčet jako v galerii, normálně pohyb doleva doprava, dá se počítat, že jich bude víc, než se vejde na obrazovku“.** Výběr kapitol je galerie (`ChapterGallery` v `MainMenu.cs`): vybraná uprostřed, plynulý posun, boční menší/ztmavené/natočené, tečky a šipky. Test menu ověřuje, že řada dojede na vybranou kartu. Snímky uživatel dostal.

## Poslední session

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

### Lenovo – 2026-11-28 (session „Crimson Veil – Lenovo“)
- **O čem jsme mluvili:** 2026-11-27 výkon (v0.100.0: zrno tuše zapečené do textury, ~350 fps), příprava DELLu a předávka mezi počítači (v0.100.1–v0.100.18). 2026-11-28 uživatel řekl „Teď budeš pracovat ty“, Lenovo převzalo práci od DELLu.
- **Hotovo:**
  - Převzetí: hook při každé zprávě (`-OnPrompt`) na Lenovu **funguje**. Při zprávě „Teď budeš pracovat ty“ sám stáhl 18 commitů z DELLu (v0.100.19–v0.106.3) a předal předávku.
  - Unity na Lenovu načetlo změny bez chyb kompilace. Úrovně kvality jsou Mobile, Nízká, Střední, Vysoká.
  - **Keep-awake z hooku (v0.106.5):** na Lenovu po restartu neběžel a uživatel se musel zeptat. `Tools/session-start.ps1` ho teď na obou počítačích spouští sám, na začátku session i při každé zprávě. Když ho musí spustit, napíše to do kontextu. Otestováno na Lenovu: hook trvá ~2 s, nezasekne se a keep-awake běží dál i po skončení hooku.
- **Hooky na Lenovu:** stálá session běží ve složce `C:\_ClaudeAI\unity` (je tam `.mcp.json` pro Unity a buildy). Hooky jsou proto zkopírované do `C:\_ClaudeAI\unity\.claude\settings.json` s pevnými cestami `C:\Dev\CrimsonVeil\Tools\session-start.ps1` / `session-stop.ps1`. `C:\_ClaudeAI\unity\CLAUDE.md` načítá repozitářový `CLAUDE.md`. **Když se změní `.claude/settings.json` v repozitáři, je potřeba změnu přenést i sem.**
- **Unity po restartu aplikace Claude:** může neběžet editor (proces `resources\unity.exe serve` je jen pomocník Unity Hubu) ani server MCP for Unity na 8080. Postup je v `Docs/claude/unity-mcp-restart.md`.
- **Neověřeno:** Stop hook se ještě sám nespustil, ručně funguje.
  - **Kvalita „Vlastní“ (v0.107.0):** uživatel řekl „Vlastní nastavení kvality“. V menu Obraz jsou pod volbou Kvalita obrazu čtyři položky: Okolní stínění (SSAO), Vyhlazování hran (Vypnuto / FXAA / SMAA), Rozlišení vykreslování (75–100 %) a Stíny (Nízké / Střední / Vysoké). Předvolba ukáže svoje hodnoty, změna kterékoli položky přepne kvalitu na Vlastní (pátá úroveň s vlastním URP assetem a rendererem). Testy: EditMode 692/692, MenuPlayTests 3/3. V sestaveném buildu ověřeno přes `-cvdetail` (výpis ukazuje skutečný stav assetu). Snímek menu dostal uživatel.
  - **Úchop a stisk na hraně (v0.108.0):** uživatel vybral body 3 a 4 z backlogu. Ve visu se hrdina drží hranu prsty přehnutými přes roh, zápěstí má dole na stěně. Když se přetahuje nahoru, ruka se srovná naplocho. Stisk zbraně při šplhání se zapamatuje a zbraň se vyvolá nahoře, ve visu stisk odmítne obláček inkoustu. Testy: EditMode 692/692, PlayMode 155/155. Uživatel dostal snímky úchopu z boku a ze tří čtvrtin. Nejtěsnější místo je palec: 4,5 cm v kameni, tolerance je 5 cm.
  - **Plachtění bez čerpání šály (2026-11-28):** uživateli se zdálo, že plachtění někdy nečerpá šálu. Příčina je záměr: látka ze sestřeleného PaperKite dává 8 s plachtění zdarma (`KiteCloth`, `MotorLogic.GlideTime`) a ve hře to není vidět. Uživatel rozhodl nechat to, jak to je (v0.108.1).
  - **Boj, balíky A–E (v0.109.0):** uživatel řekl „Na chvilku přibít a je. Odezva bez trestu. A udělej všechno a b c d e“. Hotovo a popsané v `Docs/claude/combat-feel.md`. Testy: EditMode 692/692, PlayMode 163/163 (8 nových v `CombatFeelPlayTests`). Uživatel to ve hře ještě nezkoušel a nové efekty (ohlášení útoku, minutí, odraz od štítu) jsem neviděl na obrazovce, jen v testech.
  - **Štít proti všem (v0.109.1):** uživatel se ptal, jestli má štít fungovat proti všem nepřátelům. Blokoval všechny zásahy, jen vrány se nezapotácely a proti popelu z AshMoth štít nepomáhal. Teď vrána odletí od štítu a hejno 1 s neútočí. Držený štít nepustí popel na šálu, šálu přitom dál spotřebovává. Testy: EditMode 692/692; CombatFeel, Creature a Casting 42/42.
  - **Milník a sloučení (2026-11-28):** uživatel řekl „Otaguj to a zamerguj do mainu. Pak budeme ale pokračovat nad branchí“. Značka `alpha_10` je na v0.109.1 a `main` je na ni posunutá (fast-forward). Práce pokračuje na `newFeatures`.
  - **README, obrázky a galerie (v0.109.3):** uživatel řekl „Teď je ještě potřeba aktualizovat artefakty a popisy a obrázky v mainu atd“. Obnoveno: 9 portrétů nepřátel, hlavní obrázek, 4 snímky světa, 18 GIFů pohybu, texty README (boj, kvalita obrazu, výkon, nepřátelé, struktura) a galerie animací (https://claude.ai/artifact/HL292geRFfkEMM69R2QhfY, verze 39). Popisek luku v nastavení je jen „Luk“, střílí na stisk. Položka o klávesách zbraní je z backlogu pryč, klávesy už jsou U I O P a štít J. `main` posunutý na tuto verzi.
  - **Návrh: zdraví, léčení a drop z nepřátel (2026-11-28):** uživatel přemýšlí, jak má hra fungovat, aby byla zábavná. Samoléčení mu přijde divné a chce, aby z nepřátel něco padalo. Návrh je v `Docs/Backlog.md` (Musí se, bod 2). Čeká se na jeho rozhodnutí, v kódu nic.
  - **Zdraví a karmín (v0.110.0):** uživatel řekl „Udělej to všechno do branche. Btw těch checkpointů tolik v budoucnu nebude“. Hotovo podle návrhu, popis je v `Docs/claude/health-and-crimson.md`. Dvě odchylky od návrhu jsem uživateli řekl: léčení neplní šála (sama dorůstá, takže by to bylo zase samoléčení), ale uzel z úspěšných zásahů. Ze dvou variant trestu za smrt jsem dal přísnou, kapky zůstanou na místě smrti, a dá se přepnout. Uživatel to ve hře ještě nezkoušel. Ceny a množství kapek jsou první odhad.
  - **Návrh: restart kapitoly bez grindu (2026-11-28):** uživatel se ptal, jak dát hráči restart kapitoly i s nepřáteli, aby se nedalo grindovat. Návrh je v `Docs/Backlog.md` (Musí se, bod 2). Čeká se na rozhodnutí, v kódu nic.
  - **Restart kapitoly (v0.111.0):** uživatel řekl „Ano udělej to“ (návrh i se stropem). V pauze je „Začít kapitolu znovu“, které vrátí nepřátele i postup. Vylepšení mají strop podle kapitoly a nová hra z menu začíná bez postupu. Trest za smrt (přísná varianta) uživatel pořád nepotvrdil, je v backlogu.
  - **Menu a kapitoly (v0.112.0):** uživatel chtěl „brutálně vylepšit design menu“, karty kapitol s náhledem, rozdělit zkušební místnost a kapitolu a potvrzování mezerníkem. Hotovo: `TestRoom.unity` (editorový skript `ChapterScenes.Split`, volá ho i stavitel scény), v ruinách je průchod zazděný. Menu má pozadí z ruin s padajícími lístky a štětcové tahy, které platí pro všechna menu. Mezerník potvrzuje (`MenuSubmit`) a stisk, který zavře menu, hrdinu neovlivní. Testy: EditMode 701/701, PlayMode 173/173. Snímky menu dostal uživatel.
  - **HUD (v0.113.0):** uživatel odsouhlasil návrh („Udělej to“). Životy jsou kruhy tuše (`LifeRings`) vlevo nahoře, síla šály je malovaná šála se zářezy cen zbraní a uzlem (`EnergyScarf`) dole uprostřed a karmín je vpravo dole (`ProgressHud`). Stará šála jako ukazatel zdraví (`ScarfHealthBar`) je pryč. Snímek ze hry dostal uživatel.
  - **Šála v HUD jako šála (v0.113.1):** uživateli se nelíbil ohnivý pruh („myslel jsem, že to bude víc vypadat jako šála“). Teď ji tvoří 7 průsvitných pramenů od tmavého karmínu po jasný, které se kroutí přes sebe, mají lesk, ke konci se rozvolní a stočí a za nimi se táhnou kouřové nitky. Zářezy cen zbraní jsou malé značky nad šálou. 
  - **Životy jako smyčky šály (v0.113.2):** uživatel chtěl předělat i kruhy („Taky předělat“). Každý život je teď smyčka uvázaná ze 4 průsvitných pramenů šály se dvěma visícími konci. Zranění smyčku po čtvrtinách rozvazuje (prameny se na konci roztřepí), po ztraceném životě zůstane popelavá nit. Úlomky ukazuje malá smyčka.
  - **Životy jako listy (v0.114.0):** uživatel se ptal, proč jsou životy kruhy. Ze dvou návrhů (uzly na šále, listy rudého stromu) vybral listy: „Ty listy se mi líbí, ale musí se to udělat nějak logicky, až bude hráč získávat upgradem víc životů.“ Třída `LifeLeaves` (místo `LifeRings`): větvička tuší, na ní list za každý život, střídavě dolů a nahoru. Zásah list natrhne po čtvrtinách (zubatý okraj), ztracený list zešedne a opadne, zůstane holá stopka. Na konci větvičky je pupen, který roste s úlomky. Čtvrtý úlomek z něj udělá nový list a větvička se prodlouží o 36 px. Snímek pěti stavů dostal uživatel.
  - **Listy čitelně a pro různé zranění (v0.114.1):** uživatel řekl „musí to být intuitivní a taky to počítat s tím, že každý zásah může dát různé zranění“ (klovnutí vrány ¼, většina nepřátel ½, PaperKite ¾, mnich a dvojník 1, obvaz +1 až +2). Každý list teď drží své místo jako slabý obrys tuše (jako nádoby na srdce) a karmín vyplňuje, co z něj zbývá. Tři boční žilky dělí list na čtvrtiny. Každý zásah ulomí přesně to, co vzal: kus chvíli žhne, pak zešedne a padá (klovnutí jen špičku, těžká rána celý list a kus dalšího). Obvázání nechá karmín dorůst se září. Život ubývá od konce větvičky k jejímu začátku. Snímek šesti stavů dostal uživatel.
  - **Obvaz u listů a tlumenější barvy (v0.114.2):** uživatel se ptal, jak funguje obvazování, a řekl „Jo, tohle nějak vylepši. A proč některé listy mají divně zářivý odstín?“ Zářivý odstín měl tři příčiny: zář po obvázání přebarvila celý list plochou neonovou červenou, lesk byl posunutý a vytékal přes okraj listu a záblesk po zásahu i pulz posledního života ubíraly zelenou a modrou, takže karmín byl ještě sytější. Teď je karmín tlumenější (jako šála), lesk zůstává uvnitř jedné poloviny listu a zásah karmín zesvětlí, ne přesytí. Obvaz je u kořene větvičky jako čtyři karmínová ovinutí, jedno za každý zásah. Celý obvaz má dva visící konce a dýchá, když chybí život. V tu chvíli slabý karmín na prázdných listech ukazuje, kolik R doplní, a při držení R tam karmín dorůstá. Uzel u šály dole zůstal i nadále. Snímek dostal uživatel.
  - **Světlá mlha za větvičkou (v0.114.3):** uživatel chtěl snímek ze hry. Ten ukázal, že v ruinách je levý horní roh na černé skále a černá větvička, obrysy prázdných listů i náhled obvazu tam zmizí. Za větvičkou je teď jemná světlá mlha (papír, nejhustší podél větvičky, do stran a na koncích mizí). Uživatel ji odmítl („ten mlhový obdélník je vyloženě hnus, musíš to vyřešit elegantně“). **v0.114.4:** mlha je pryč. Větvička má jen tenké světlo na horní hraně, jako by na ni svítilo shora, a prázdná místa listů mají jemný světlý obrys. Zkoušel jsem i světlý lem kolem celé větvičky, ale vypadal jako svítící trubka. Snímek ze hry dostal uživatel.
  - **Vyhlazené listy (v0.114.5):** uživatel: „Je to odporný. A zubatý. Děláš si legraci, že?“ Příčina: všechno bylo kreslené jako holé trojúhelníky v UI bez vyhlazení a snímky byly zvětšené z malého okna Game. Teď kreslí `LeafAtlas` jednu texturu 256×256 s mipmapami, vytvořenou v kódu: karmínový list (tmavý okraj, světlá polovina, žilka a tři boční žilky), prázdné místo listu (slabá výplň a světlý okraj), světlý list k obarvení (popel, žár, záře obvazu) a měkký tah pro všechny čáry. Každý list je jeden obdélník přes tuto texturu, natržený list má rovný tmavý řez. Světlo na horní hraně větvičky je pryč. Kontrolováno ve skutečném Full HD: `PlayModeWindow.SetCustomRenderingResolution(1920, 1080, …)` a `ScreenCapture` bez zvětšení (okno Game na Lenovu teď zůstalo na 1920×1080). Snímek dostal uživatel.
  - **Větvička jako suchá větev (v0.114.6):** uživatel: „Na tmavém ale není vidět ta větvička.“ Větvička, stopky a pupen jsou teď v barvě suché větve osvětlené shora: dole uhlová, nahoře popelavě šedá (buňka `BarkCell` v `LeafAtlas`). Ve Full HD vyfoceno na černé skále i na světlém pozadí, na obou je vidět. Snímky dostal uživatel.
  - **HUD dodělaný, ceny, kvalita (v0.114.7):** uživatel vybral body „1 2 3 4 a 7, běž do toho“.
    - (1) Uzel obvazu u šály je pryč, obvaz je jen u kořene větvičky.
    - (2) Listy jsou o čtvrtinu větší (`ScarfHud.LifeScale` 1,25).
    - (3) Šála dole se kreslí přes měkký tah z `LeafAtlas`, takže má hladké okraje. Na začátku plynule vyrůstá a třpyt při plné síle je malá světlá čočka.
    - (4) Ruiny dají při vybití všeho asi 147 karmínu, ale v 1. kapitole šlo utratit jen 60. Ceny jsou teď 40 / 90 / 150, takže tři vylepšení 1. úrovně stojí 120, asi 80 % kapitoly. Podrobnosti jsou v `Docs/claude/health-and-crimson.md`. Je to můj návrh, ověří se hraním.
    - **Šála se silou jako bojová šála (v0.114.9):** uživatel napsal „Ta šála s energií vypadá nějak amatérsky, je prostě jen jak křivá čára.“ Dostal tři návrhy (látka, štětec, stuha) a odpověděl „No já chci, aby to mělo eleganci naší bojové šály.“ Prohlédl jsem bojovou šálu zblízka:
      - u krku široká z průsvitných vrstev přes sebe,
      - dál se dělí do ostrých cípů v obloucích,
      - na konci tenká vlákna stočená do spirál.
      `EnergyScarf` to teď kreslí stejně: 6 pruhů (`Ribbons`, každý s tmavým okrajem a vlastní délkou, rozkmitem a odstínem) a 4 vlákna se spirálou (`Tendril`). Délka šály je síla. Widget má 640 × 120 px, aby se oblouky vešly. Snímky (plná síla, 55 % a 18 %) dostal uživatel.
    - **25 fps v editoru a hrdina po spuštění neposlouchá (v0.114.10):** uživatel napsal „Teď v editoru ta hra jede na 25 fps… a při prvním načtení vůbec nejde pohybovat postavou ani útočit.“ Obě chyby mají stejný kořen: editor spouští Play bez znovunačtení kódu (`EnterPlayModeOptions` = vypnutý Domain Reload).
      - (1) `InputBindings.unblockedFrame` zůstal z minulého běhu (290, 929…), kdežto `Time.frameCount` začíná znovu od 1. `JustUnblocked` tak platil prvních N snímků a hrdina ignoroval klávesy. Oprava: `InputBindings.ResetForPlay` (SubsystemRegistration). `GameClock` navíc vrací `Time.timeScale` na 1.
      - (2) Šála neměla strop dílčích kroků (1/120 s). Pomalý snímek si vyžádal víc kroků a další snímek byl ještě pomalejší, šála rostla z 1 ms na 12,6 ms. Oprava: nejvíc 5 kroků (`VeilSimulation.MaxSubsteps`) a nejvíc 50 ms na snímek. Po opravě je hlavní vlákno 9,8 ms (asi 100 fps) a šála 1,7 ms.
      - Pozor při měření přes MCP: každé `execute_code` se kompiluje asi 1 s na hlavním vlákně, a když okno Unity nemá fokus, editor zpomaluje. Fps počítané z `frameCount` je proto zkreslené. Spolehlivé je `ProfilerRecorder` (Main Thread, CV.Veil) s mediánem.
    - **Výkon buildu na Lenovu (v0.114.11):** uživatel se ptal, jestli fps nebývaly vyšší, a chtěl nový build. Release IL2CPP ve Full HD (Vysoká): start 332 fps, u nepřátel (x72, x112) 367 a 375 fps. Proti v0.107 je to o 0,2 ms horší. Build je v `C:\_ClaudeAI\unity\build_rel`, podrobnosti jsou v `Docs/claude/crimson-veil-performance.md`.
    - **Špičky a úklid paměti (v0.114.12):** uživatel napsal „Ty špičky mě děsí“. Špičky samy byly malé (nejhorší snímek 6–9 ms), ale úklid paměti běžel 9–16× za 8 s. Příčina: `HeroMocap` přehrával klipy přes `SampleAnimation`, což v buildu bez komponenty Animator nefunguje. **Motion capture se tak v žádném buildu nikdy nepřehrával** a chyba se každý snímek zapisovala do logu. Oprava: Animator bez controlleru na modelu. Po opravě: 0–1 úklid za 8 s, 230 B smetí za snímek, 356–386 fps. Uživatele jsem upozornil, že pohyby hrdiny v buildu teď vypadají jako v editoru. Uživatel mi vytkl, že jsem slíbil build za 8–10 minut a 26 minut neběželo nic (ztracený `delayCall`). Mám to v paměti: dlouhé úlohy do minuty ověřit.
    - **Ukládání hry (v0.115.0):** uživatel řekl „3 a 7, běž na to“, tedy ukládání a body šály a zbraní z playtestů. Hra se ukládá u checkpointu a po nákupu u oltáře. V menu přibylo „Pokračovat“, a když existuje uložení, nová hra se musí potvrdit dvakrát. Zabití nepřátelé zůstávají pryč, aby se nedalo farmit. Podrobnosti jsou v `Docs/claude/save-game.md`.
    - **Bod 7, šála a zbraně (v0.115.1):**
      - Mezera při vylézání: ruce pouštěly hranu dřív, než noha přešla přes roh (0,06 s ve fázi 0,71–0,77 vylézání). Teď pouštějí od 0,76 do 0,82 a zbývá 1–2 snímky.
      - Prstenec štítu byl hranatý, protože se vedlejší pruhy kreslily jen v každém druhém bodě. Opraveno.
      - Šála po saltu a vzhled zbraní byly v pořádku, ověřeno na snímcích.
      - Snímky před a po dostal uživatel.
    - **Řezník, první boss (v0.116.0):** uživatel napsal „Teď jdeme vyrábět modely bossů. Udělej řezníka. Bude velký.“ Hotový je model, 2,99 m: nahý trup s břichem, hlava v pytli se zašitými ústy a karmínovýma očima, kožená zástěra s karmínovými skvrnami, opasek s noži a řetězy s háky, obří ruce, boty. Zbraně jsou samostatné díly (sekáček, hák). Snímky dostal uživatel.
    - **Řezník, souboj (v0.117.0):** uživatel řekl „Udělej to a hlavně to popiš“, tedy minimální verzi z návrhu mechanik (v0.116.1). Hotové: `Butcher.cs` (sek shora typu Crush, který projde štítem, se zaseknutím 1,3 s; mávnutí; hák na řetězu, který přitáhne a hned následuje sek, štít ho odrazí a minutý se zasekne do kamene jako kruh pro bič; náraz břichem; stabilita 7 a zapotácení; zástěra 0,5 / záda 1,25 / hlava ×2; setřesení po 4 zásazích). V jádru přibylo `DamageKind.Crush`, virtuální `Stagger` a `HitReel`. Dále prefab, aréna v testovací místnosti (menu Build Butcher Arena) a 7 PlayMode testů. Pózy jsem ověřil na snímcích ze hry, uživatel je dostal i s popisem. Podrobnosti jsou v `Docs/claude/butcher-boss.md`, zbytek návrhu v backlogu.
    - **Řezník, všechno (v0.118.0):** uživatel řekl „Udělej to všechno. A taky vylepši ten model, je trochu odfláknutý. A myslím, že by měl být ještě o něco větší.“
      - **Model:** 3,31 m (SCALE 1,5). Shrbená silueta, hrb a šíjové svaly, svalnaté paže, zmačkaný pytel se stehy a záplatou, popruhy přes záda, kůže zástěry. Nově i visící maso a kus masa na házení.
      - **Mechaniky:** úchop na hák s vymaněním (6 stisků nebo 3 rány) nebo úderem o zem, hod masem s kluzkou louží, kryt sekáčkem proti šípům a kopí zepředu, krmení u visícího masa (rána do hlavy ho přeruší, maso jde useknout), fáze pod 50 % (řev, rychlejší, padající háky) a pod 20 % (roztočení a závrať).
      - **Ukazatel a zvuky:** ukazatel zdraví bosse nahoře (`BossBar`), 5 vlastních zvuků.
      - **Jádro:** `MotorLogic.Grip`, `PlayerController.Holder` a `Struggles`.
      - **Testy:** 15 PlayMode a 9 EditMode.
      - Všechno jsem ověřil na snímcích ve Full HD s HUD a uživatel je dostal. Řev na snímku vypadal jako předklon, ale měření ukázalo, že je prohnutý dozadu.
      - **Zbývá:** umístění v kapitole a vyvážení podle hraní (backlog).
    - **Přepsaná historie (v0.118.1):** commity v0.117.0 a v0.118.0 neměly verzi na začátku zprávy. Uživatel řekl „Přepsat. A tohle se nikdy nemělo stát“.
      - Zprávy jsou přepsané se stejným obsahem, tagy jsou přesunuté, `newFeatures` je pushnutý vynuceně.
      - Novou pojistkou je hook `commit-msg` a kontrola v `pre-push`.
      - **Na DELLu:** pokud tam jsou staré commity 4a39468 / 267f566 (hook při pullu nahlásí „pull --ff-only FAILED“) a nic vlastního necommitovaného, stačí `git fetch --tags --force` a `git reset --hard origin/newFeatures`.
    - (7) Úrovně kvality jsem prošel ve Full HD a uživatel dostal srovnání. Fps v editoru (72–90) nic neříká, editor je omezený sám sebou. Platí měření z buildů na DELLu ve v0.106.0.
 Pozor: v okně Game o šířce 1399 px je HUD malý, protože se škáluje podle 1920×1080.
- **Rozdělané:** nic, práce je předaná (v0.118.2). Necommitnuté jsou jen soubory, které vytvořilo Unity (`Assets/Settings/Mobile_RPAsset.asset`, `Assets/Resources.meta`, `Assets/_Recovery`), a ty se necommitují. Na Lenovu zůstal otevřený editor s testovací místností.
- **Další krok:**
  - Řezník zůstává jen ve zkušební místnosti, uživatel to tak chce (2026-11-29). Do arény se jde doprava a pod zdí.
  - Uživatel souboj s řezníkem ještě nehrál a vyvážení je odhad.
  - **Pozor na zprávy commitů:** od v0.118.1 je musí začínat `vX.Y.Z:`, jinak commit odmítne hook `commit-msg`. Uživatel na tom trvá („tohle se nikdy nemělo stát“).
  - Na DELLu by stálo za to změřit Vlastní kvalitu (`bench.ps1 -Extra "-cvdetail","1,1,1,1"` apod.). Dál čeká posouzení nových tvorů (v0.103.0) a vyzkoušení úrovní kvality.

## Stav
- Větev `newFeatures`, do `main` se slučuje jen na pokyn uživatele. Naposledy sloučeno 2026-11-28: `alpha_10` je na v0.109.1, `main` posunutý na v0.109.3 (obnovené README a obrázky).
- Výkon: ~350 fps v okně 1080p na Lenovu (v0.100.0). Na DELLu (Intel UHD) 58 fps v 1080p, 111 v 720p (v0.100.20); ve Full HD na Střední (automaticky) 96 fps na startu a 81 mezi nepřáteli, na Vysoké 82/70 (v0.106.0).
- **DELL je připravený k vývoji (2026-11-27):** Git 2.56.1, Unity 6000.3.28f1 + IL2CPP (navíc je tam 6000.6.11f1, projekt ho nepoužívá), Visual Studio 2026 s C++ a Windows SDK 10.0.26100, Blender 5.3 s doplňkem MCP od Blender Lab, uv 0.13.10 a Python 3.12.16, Smart App Control vypnuté. MCP for Unity a Blender MCP fungují, keep-awake běží, Remote Control pro nové sessions zapnutý. Úskalí jsou v `Docs/claude/dell-setup-pitfalls.md`.

## Další na řadě
Všechno, co se má, může nebo čeká na rozhodnutí, je v **`Docs/Backlog.md`** (s dopady a odkazy). V sekci „Musí se“ zbývá jen posouzení přestavěných tvorů uživatelem.

## Rozhodnutí uživatele, která ještě nejsou v CHANGELOGu
- (zatím nic)
