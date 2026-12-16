# Förslag: teknisk beskrivning

Ett förslag, inte ett beslut, och inte infört i [spelkonceptet](../spelkoncept.md). Det beskriver hela visionen,
inte en första prototyp. Motorn är Godot. Två saker specificeras: nätverksmodellen och modellen för procedurell
generering. Alla tal är riktvärden och ingenting här är mätt. Sist står riskerna och de val som är öppna.

Tre egenskaper hos konceptet gör tekniken enklare än i de flesta spel av det här slaget, och förslaget lutar sig
mot dem:

- **Striden är målbaserad.** Servern behöver inte avgöra träffar i en fysikmotor med millisekunders noggrannhet.
  En förmåga mot ett mål är en händelse, inte en kula.
- **Signaturen avgör vem som ser vem.** Samma regel kan avgöra vad servern skickar till vilken klient.
- **Det som går utan tillsyn följer enkla regler.** En skördare går tills kassetten är slut eller silon är full.
  Det går att räkna ut i efterhand och behöver inte simuleras sekund för sekund.

---

## Del 1. Nätverksmodellen

### 1.1 Översikt

```
 klienter (Godot)
     │  UDP, pålitliga och opålitliga kanaler
 ┌───▼────────┐
 │  Gateway   │  flera instanser: anslutning, inloggning, vidarekoppling
 └───┬────────┘
     │
 ┌───▼──────────────────────────────── en planet ───────────────────────────────┐
 │  Världsserver            ägarskap, indelning, världens klocka, väder, årstid │
 │     │                                                                         │
 │     ├── Cellserver 1 … N  simulerar allt som finns i sin cell                │
 │     │                                                                         │
 │     └── tjänster som ansluter till världsservern:                             │
 │           NPC-strategi · ekonomi och huvudbok · kontrakt och marknad ·        │
 │           strukturer och produktion · delta-lagret · socialt (gille, post)    │
 └───────────────────────────────────────────────────────────────────────────────┘
     │
 klustertjänster (delas av alla planeter): konton, karaktärer, skytteltrafik, databas
```

Varje ruta är en egen process och kan gå på en egen maskin. En liten värld kan köra alla i en process på en
maskin, och samma kod körs då som bibliotek i stället för som tjänst.

### 1.2 Tjänsterna

| Tjänst | Ansvar | Tillstånd |
|---|---|---|
| **Gateway** | Håller klientens anslutning. Kontrollerar inloggning, begränsar takt, kopplar klienten till rätt cellserver och byter cell utan att klienten märker det. Klienten ser aldrig klustrets inre. | Inget eget |
| **Världsserver** (en per planet) | Äger indelningen i celler, registret över vilken cell som äger vilken entitet, världens klocka, väder och årstid. Startar och stoppar cellservrar. Är den som alla andra tjänster ansluter till. | Litet, i minnet, går att bygga om |
| **Cellserver** (flera per planet) | Simulerar allt i sin cell som finns nära en spelare: rörelse, strid, fältarbete, förkroppsligade NPC:er. Har sista ordet om allt i cellen. | Entiteterna i cellen |
| **NPC-strategi** | Fraktioner, småfraktioner och persistenta NPC-aktörer i stort: kassor, mål, rutter, beslut. Går i minuter, inte i bildrutor. | Aktörernas minne och planer |
| **Ekonomi och huvudbok** | Varje överföring av celler och varor, bokförd med källa och slut. Den enda som får skapa eller förstöra något. | Huvudboken |
| **Kontrakt och marknad** | Kontrakt, order, panter, butikers lager, regionala handelsnät. | Kontrakt och order |
| **Strukturer och produktion** | Skördare, gårdar, fabriker, kraftverk, arrende. Räknar ut vad som hänt sedan sist när någon frågar. | Strukturernas tillstånd |
| **Delta-lagret** | Allt spelare har ändrat i världen, uppdelat rumsligt och versionerat, och det som strömmas till klienter i närheten. | Deltan |
| **Socialt** | Gillen och deras bok, grupper, post, samtal. | Gillen, post |
| **Konton och karaktärer** (kluster) | Inloggning, en karaktär per konto, den neurala registreringen. | Konton |
| **Skytteltrafik** (kluster) | Flyttar en karaktär och containrar mellan två planeters världsservrar. | Resor |

**Huvudboken är konceptets regel om källor och slut i kod.** Ingen annan tjänst kan ändra ett saldo eller ett
lager. De begär en överföring, och huvudboken godkänner eller vägrar. Det gör regeln möjlig att kontrollera: summan
av allt som finns är summan av källorna minus sluten, och ett fel syns som en differens.

### 1.3 Dynamisk indelning med Voronoi

En planet delas i celler, och varje cell har en cellserver. Indelningen följer var spelarna är.

- **En cell är en punkt.** Varje cellserver har en plats på kartan. En entitet tillhör den cellserver vars plats
  är närmast. Hela indelningen är alltså en lista med punkter, och gateway, tjänster och cellservrar behöver bara
  den listan för att veta vem som äger vad.
- **Punkterna flyttar sig mot lasten.** Världsservern mäter lasten i varje cell (spelare, förkroppsligade NPC:er,
  strider) och flyttar varje punkt sakta mot tyngdpunkten i sin cell. Tätt befolkade områden får små celler och
  tom vildmark stora.
- **Celler delas och slås ihop.** En cell över sitt tak får en punkt till och blir två. Två grannar med låg last
  blir en. En megastad kan ha tjugo celler och en hel kontinent vildmark en.
- **Vikter jämnar ut utan att flytta.** Varje punkt har en vikt som krymper eller vidgar cellen. Det ger
  finjustering utan att gränserna vandrar.
- **Tröghet.** Gränser flyttas långsamt, och en entitet byter ägare först när den är en bit in i grannens cell.
  Annars studsar den som står på gränsen fram och tillbaka.

**Över gränsen.**

- **Skuggor.** Varje cellserver får en läskopia av de entiteter som ligger nära gränsen hos grannen. En spelare
  ser och kan markera ett mål i grannens cell.
- **Händelser, inte fysik.** En förmåga mot ett mål i en annan cell skickas som en händelse till den cellserver
  som äger målet, och den avgör utfallet. Det fungerar därför att striden är målbaserad.
- **Sällskap hålls ihop.** En besättning i ett fordon, en grupp i strid och ett jobb med flera händer räknas som
  en enhet och tillhör samma cell. Gränsen dras om kring dem i stället för genom dem.
- **Överlämning.** När en entitet byter cell skickar den gamla ägaren hela tillståndet till den nya, och gateway
  kopplar om klienten. Klienten märker ingenting.

**Stora strider.** En belägring med flera hundra spelare på en liten yta delas i flera celler mitt i striden.
Belägringens tre till fem noder (avsnitt 10.4) sprider spelarna, och reglerna mot klungan (avsnitt 3.7) gör
detsamma. Indelningen behöver alltså inte klara en enda punkt med alla.

| Riktvärde | Tal |
|---|---|
| Spelare per cellserver | 150–300 |
| Simuleringstakt i en cell | 10 gånger i sekunden, 20 för fordon i fart |
| Samtidiga spelare per planet | 500–5 000 |
| Cellservrar per planet | 5–40 |

### 1.4 Vad klienten får veta: signaturen som filter

Servern skickar en entitet till en klient bara om klienten kan uppfatta den: den är nära, eller dess signatur når
klientens sensorer. Det gör tre saker på en gång.

- **Bandbredd.** En klient får det den kan se, inte allt inom en radie.
- **Fusk.** Klienten kan inte visa det den inte har fått. En släckt crawler bakom en ås finns inte i klientens
  minne, så inget fuskprogram kan rita ut den.
- **Regeln blir sann.** Det spelet säger om signatur är bokstavligen vad nätverket gör.

Fjärran, starka signaturer (en fabrik, en konvoj, en strid) skickas som en grov markering i låg takt, och
detaljerna kommer när avståndet krymper.

### 1.5 Servern har sista ordet

- Klienten skickar avsikter: gå hit, markera den, använd förmågan, välj *fort* i det här steget.
- Rörelse till fots förutsägs på klienten och rättas av servern. Fordon följer en enkel rörelsemodell som
  klient och server delar.
- Servern kör ingen fysikmotor. Den räknar rörelse mot markens höjd och mot enkla volymer för strukturer.
- **Klient och server genererar samma mark ur samma seed** (avsnitt 14.2). Servern genererar bara det den
  behöver: höjd, framkomlighet och strukturers fotavtryck. Aldrig det som bara syns.

### 1.6 NPC:er i tre nivåer

| Nivå | Var | Takt | Vad |
|---|---|---|---|
| **Strategi** | NPC-strategitjänsten | Minuter | Fraktionens budget, en åkares nästa uppdrag, ett rånarbands val av led. Aktören finns som en post med kassa, minne och en plats i nätet av leder. |
| **Resa** | NPC-strategitjänsten | Sekunder | Aktörer som är på väg men inte nära någon spelare flyttas längs leden utan att simuleras i detalj. |
| **Kropp** | Cellservern | Simuleringstakten | När en aktör kommer nära en spelare får den en kropp i cellen: sinnen, strid, fältarbete. När spelaren är borta blir den en post igen. |

Samma aktör är samma individ på alla tre nivåerna, med samma kassa och minne (avsnitt 8.5 och 9.3). Besluten
tas med regler och vägning av nytta. En språkmodell kan användas för repliker och nyhetsblad, vid sidan av, och
får aldrig avgöra något.

### 1.7 Det som går utan tillsyn räknas ut i efterhand

Skördare, gårdar, fabriker och kraftverk har inga egna processer. Varje struktur sparar sitt tillstånd och en
tidpunkt. När någon besöker den, plundrar den eller frågar efter den räknar tjänsten ut vad som hänt sedan sist:
hur länge kassetten räckte, när silon blev full, hur många exemplar linjen hann. Tiotusentals strukturer kostar
då ingenting medan ingen tittar. Det enda som behöver en väckarklocka är det som andra ska märka, till exempel att
en strömlös struktur packas ned.

### 1.8 Beständighet och fel

- **Det som har värde går genom huvudboken** och är sparat innan det gäller: byten, kontrakt, panter, tillverkning.
- **Läge och tillstånd sparas löpande** från varje cellserver, med några sekunders mellanrum.
- **En cellserver som faller** ersätts: världsservern ger cellen till en ny process eller delar den mellan
  grannarna, och entiteterna läses in från senaste sparade läge. Spelarna i cellen tappar några sekunder, inget av
  värde.
- **Världsservern går att bygga om** ur cellservrarnas egna register, så den är ingen enda punkt som allt hänger på.

### 1.9 Resan mellan planeter

Skytteln är en egen liten cell som följer med. Under de fem minuterna (avsnitt 6.6) flyttar skytteltjänsten
karaktären från den ena planetens världsserver till den andras, och klienten genererar ankomstplatsen i
bakgrunden. Därför behövs ingen laddskärm.

### 1.10 Teknik

| Del | Förslag |
|---|---|
| Klient | Godot 4 med C# |
| Spelets regler | Ett bibliotek i C# utan motorns typer: rörelse, strid, fältarbete, generering av mark. Klienten och servrarna använder samma kod. |
| Servrar | Fristående .NET-processer som använder biblioteket. Inte Godot utan fönster. |
| Klient till gateway | UDP med pålitliga och opålitliga kanaler, genom ett bibliotek som finns för både Godot och .NET |
| Mellan tjänster | En meddelandebuss för händelser, och direkta strömmar mellan grannceller för skuggor |
| Lagring | En relationsdatabas för huvudbok, kontrakt och karaktärer. Deltan och sparade lägen som filer per område. |

---

## Del 2. Procedurell generering

### 2.1 Principen: allt är ett recept

Ingenting i världen är en färdig modell. Varje sak är ett **recept**: några tiotal tal som en generator gör om
till form och yta.

```
recept = ritning + material + tillverkarens val + frö
                │
           generator (samma på alla klienter)
                │
        form, yta, kollision, detaljnivåer
```

- **Nätverket skickar receptet,** inte modellen: några tiotal byte per föremål.
- **Klienten bygger formen** när den behövs och sparar den, med receptet som nyckel.
- **En serie är en form.** Alla exemplar ur samma mall (avsnitt 7.7) har samma recept och delar samma form i
  minnet. Massproduktion är billig också för grafikkortet.
- **Servern bygger aldrig det som syns.** Den behöver bara mått, vikt och fotavtryck, och de står i receptet.

Receptet är samma sak som konceptets ritning med platser (avsnitt 7.7). Det hantverkaren gör i verkstaden är
bokstavligen att fylla i receptet.

### 2.2 Fyra lager

**1. Delgeneratorer.** I stället för modeller byggs ett litet antal generatorer, var och en för ett slags del:
en pipa, en kolv, en vägg, en axel, en plåt. En generator tar mått och en profil och ger en form genom att
svarva, dra ut, svepa eller spänna en yta mellan spant. Den ger också sina egna detaljnivåer, eftersom samma
profil kan dras med färre segment.

**2. Grammatik.** En ritning säger vilka delar som sitter var, hur de fäster i varandra och inom vilka mått.
En karbin är låda, pipa, kolv, grepp, magasin och sikte, med fästpunkter mellan dem.

**3. Material blir yta.** Materialets egenskaper (avsnitt 8.6) bestämmer hur det ser ut: färgton, glans, korn,
hur det åldras. Ett fåtal delade materialprogram ritar alla ytor utan handmålade bilder. Stål ur en viss ådra
har sin ton, och den som känner tonen känner igen ådran.

**4. Tillverkarens prägel.** Se 2.4.

**Formen följer talen.** Generatorn läser föremålets egenskaper: en pipa byggd för räckvidd är lång, en dräkt
byggd för skydd är tjock, en kylare byggd för hård drift är stor. En spelare ska kunna läsa en främlings
utrustning på håll, på samma sätt som hen läser en signatur. Utseendet kan därför inte ljuga om vad saken är.

### 2.3 Område för område

| Område | Hur det genereras | Vad som måste göras för hand |
|---|---|---|
| **Mark och planet** | Den kausala kedjan i avsnitt 14.2. Marken i rutor med flera detaljnivåer. | Kedjans regler, materialprogram för mark |
| **Växter** | Varje art är ett recept för en växtgrammatik: förgrening, bladform, höjd. Arten följer av biomen. Formerna byggs en gång per art och ritas i mängd. | Grammatiken, ett tjugotal bladformer och barkmönster |
| **Vapen och verktyg** | Delgeneratorer och en grammatik per vapentyp (tretton typer, avsnitt 7.3) | Profiler och fästpunkter per typ, greppens läge för händerna |
| **Dräkt och kläder** | Sjutton platser är sjutton zoner på kroppen. Varje del är ett skal eller ett tyg som formas efter zonen och följer samma skelett. Viktklassen bestämmer tjocklek och täckning. | En kropp, ett skelett, zonernas gränser, tygets fall |
| **Karaktärer** | En grundkropp med reglage för byggnad och ansikte | Grundkroppen, reglagen, hår |
| **Rörelser** | Ett skelett och ett begränsat antal rörelser för alla människor. Händerna läggs mot greppens fästpunkter, så varje genererat vapen går att hålla. | Rörelserna |
| **Fordon** | Redan modulära (avsnitt 6.1). Chassit genereras ur last och antal axlar, skrovet spänns mellan spant, modulerna sitter på fästpunkter. | Spantprofiler, hjul, band, moduler som delgeneratorer |
| **Hus och strukturer** | En grammatik på ett rutnät: stomme, vägg, tak, öppning, detalj. Planetens byggspråk (avsnitt 14.6) är en uppsättning delgeneratorer, fraktionens stil en annan. | Fem byggspråk, fyra fraktionsstilar |
| **Städer** | Distrikt, kvarter, tomt, hus, i den ordningen (avsnitt 14.5), med samma husgrammatik som spelarnas | Reglerna för distrikt och gator |
| **Djur** | En kroppsplan (ryggrad, benpar, huvud, svans) som ett recept. Kroppen formas kring skelettet, och gången räknas ut ur benens längd och antal i stället för att animeras för hand. Arten följer av biomen. | Ett fåtal kroppsplaner, gångmodellen |
| **Maskiner och drönare** | Som fordon och vapen: delar på fästpunkter | Delgeneratorer |
| **Inredning** | Som vapen: en grammatik per möbelslag | Profiler |
| **Slitage** | Ett lager ovanpå ytan som följer föremålets skick: repor, sot, lagningar | Ett materialprogram |

Storleksordningen är några hundra delgeneratorer och grammatiker för hela spelet, i stället för tiotusentals
modeller. Det är fortfarande mycket arbete, men det växer med antalet *slag* av saker, inte med antalet saker.

### 2.4 Tillverkarens prägel

Hantverkaren har två budgetar. Toleransbudgeten (avsnitt 7.7) flyttar föremålets egenskaper. **Formbudgeten**
flyttar dess utseende, och den påverkar aldrig egenskaperna.

- **Proportioner inom ritningens gränser.** Kolvens vinkel, handskyddets längd, takets resning, fönstrens rytm.
- **Val bland delar.** Ritningen tillåter flera delar i samma plats: tre slags kolvar, fyra slags tak.
- **Ytbehandling.** Borstad, blånerad, målad, oljad, rå. Färger ur de pigment materialen ger.
- **Mönster.** Ett genererat mönster med egna inställningar: räfflor, nitrader, sömmar, vävar.
- **Stämpeln.** Tillverkarens märke, ritat i en enkel redigerare av grundformer, sitter fysiskt på föremålet.
- **Stilmallen.** Alla valen sparas som tillverkarens stil och kan läggas på nästa föremål med ett grepp. En känd
  smed går att känna igen på en pistol, en dräkt och ett hus.

Fraktionens ritning ger grundstilen (Meridian slät, Järnfacket svetsat), planetens byggspråk ger materialen, och
tillverkaren lägger sin prägel ovanpå. Tre lager, och alla tre syns.

**Gränsen:** det som bär läsbarhet går inte att ändra. Silhuetten visar vapentyp och viktklass, storleken visar
egenskaperna. Prägeln är allt däremellan.

### 2.5 Hur det körs i Godot

- Formerna byggs i bakgrundstrådar och läggs in när de är klara. Fram till dess visas en grov form ur samma recept.
- Färdiga former sparas på disk med receptet som nyckel.
- Lika former ritas i mängd i ett anrop: växter, stenar, exemplar ur samma serie.
- Ett fåtal materialprogram delas av allt, så antalet varianter grafikkortet måste byta mellan hålls lågt.
- På håll ersätts en form av en enklare ur samma generator, och längst bort av en platt bild.
- Generatorerna ligger i samma C#-bibliotek som reglerna, så att servern kan läsa mått och fotavtryck ur samma
  recept utan att bygga formen.

**Samma resultat överallt.** Allt som påverkar spelet (mått, vikt, fotavtryck, markens höjd) räknas så att alla
maskiner får exakt samma svar. Det som bara syns behöver inte vara lika på bitnivå.

---

## Risker

1. **Indelningen är det svåraste i nätverket.** Rörliga gränser, överlämning och strid över en gräns är var för sig
   lösta problem, men tillsammans det som brukar ta längst tid. Ett fast rutnät där rutor tilldelas servrar efter
   last ger nästan samma nytta och är enklare. Det är reträtten om Voronoi-indelningen visar sig för dyr.
2. **Genererade saker kan se genererade ut.** Kvaliteten avgörs av profilerna och materialprogrammen, och de görs
   för hand av någon med öga för form. Generering tar inte bort det arbetet, den koncentrerar det.
3. **Djur och rörelse är den svåraste delen av genereringen.** Kroppar som formas kring ett skelett och gångar som
   räknas ut ser lätt stela eller underliga ut. Få kroppsplaner som fungerar är bättre än många som nästan gör det.
4. **Kläder på en kropp som rör sig.** Sjutton lager som inte får gå igenom varandra är ett känt svårt problem.
   Zoner med fasta gränser och bestämd ordning mellan lagren håller det hanterbart.
5. **Stämpeln kan missbrukas.** Allt spelare får rita kräver anmälan och granskning.
6. **Ingenting här är mätt.** Talen i 1.3 är riktvärden. En cellservers verkliga tak avgörs av mätning.

## Öppna val

1. **Servrarnas körmiljö:** fristående .NET med delat regelbibliotek (förslaget), eller Godot utan fönster.
2. **Indelning:** Voronoi med rörliga punkter (förslaget), eller fast rutnät med rörlig tilldelning.
3. **En värld eller flera:** alla spelare i samma kluster (förslaget), eller flera parallella kluster.
4. **NPC-beslut:** regler och nytta, språkmodell bara för text (förslaget), eller språkmodell också i beslut.
5. **Formernas grund:** delgeneratorer och grammatik (förslaget), handgjorda delar som kombineras, eller former
   ur volymer som skärs och slås ihop.
6. **Prägelns frihet:** proportioner, delar, yta, mönster och stämpel (förslaget), eller bara yta och stämpel.
7. **Djurens ambition:** ett fåtal kroppsplaner med uträknad gång (förslaget), eller handgjorda djur.
8. **Plattform:** dator först, handkontroll från början (avsnitt 2.5), konsol senare eller aldrig.
