# Förslag: teknisk beskrivning

Ett förslag, inte ett beslut, och inte infört i [spelkonceptet](../spelkoncept.md). Det beskriver hela visionen,
inte en första prototyp. Motorn är Godot. Två saker specificeras: nätverksmodellen och modellen för procedurell
generering. Alla tal är riktvärden och ingenting här är mätt. Sist står riskerna, de val som är gjorda och det
som ska mätas tidigt.

Förslaget bygger på en genomgång av vad som redan finns: [befintliga resurser](befintliga-resurser.md), med
underlaget i [underlag/](underlag/), och [klusterramverk](klusterramverk.md) för hur klustret körs. Principen är att ta färdigt det som går och bygga bara det som är spelets
eget. Vid varje del står därför vad som **tas färdigt**, vad som **görs efter förebild** och vad som **byggs**.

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
     │  UDP, pålitliga och opålitliga kanaler (LiteNetLib)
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
 │           strukturer och produktion · delta-lagret · socialt · sparning       │
 └───────────────────────────────────────────────────────────────────────────────┘
     │
 klustertjänster (delas av alla planeter): konton, karaktärer, skytteltrafik, databas
```

**Tre slags program från första dagen.** Varje ruta i bilden är en egen modul med sin egen gräns, och den kan gå
som en egen process på en egen maskin. Men bara de fogar som är dyra att lägga in i efterhand finns från början:

| Program | Innehåller | Antal från början |
|---|---|---|
| **Gateway** | Anslutning, inloggning, omkoppling | En |
| **Cellserver** | Simuleringen | Minst två, alltid, också på utvecklarens dator |
| **Tjänstevärden** | Världsservern med cellhanteraren, och alla långsamma tjänster som moduler | En |

Bredvid dem går PostgreSQL och NATS. Det är allt som startas, med ett kommando.

- **Två cellservrar, alltid.** Gränser, skuggor, överlämning, ägarregister och löpnummer är då verkliga från
  första dagen och prövas av varje test. Det är den svåraste delen av klustret (risk 1), och den går inte att
  lägga till efteråt.
- **Tjänsterna bor ihop, men talar som främlingar.** Modulerna i tjänstevärden når varandra, och nås av
  cellservrarna, bara genom meddelanden som går att skicka över en ledning: inga delade objekt, inget delat
  minne, alltid med väntan på svar. Ett test håller regeln. Att flytta ut en modul till eget program är då att
  ändra var den startas, inte att skriva om den.
- **Varje tjänst skrivs som Orleans vill ha den,** fast utan Orleans: en ägare per sak (en struktur, ett
  kontrakt, ett gille), som läses in, svarar och sparas. Orleans tas in den dag tjänsterna ska spridas över
  flera maskiner, och koden passar då redan.
- **Varje natt körs den fulla formen.** Samma kod startas då med varje modul som eget program och med tre
  cellservrar i stället för två, mot låtsasklienter (1.14). Tre cellservrar ger ett hörn där tre möts och en
  ruta som byter server medan en tredje ser på, vilket två aldrig ger. Fogarna inne i tjänstevärden prövas
  alltså av drift varje dygn, inte bara av ett test. Utvecklingsdatorn har rum för det (2.10).
- **Det som väntar på en mätning:** att köra den fulla formen också på dagen, Orleans, k3s och fler maskiner.
  Bilden och tabellerna nedan visar formen när allt är utflyttat.

### 1.2 Tjänsterna

| Tjänst | Ansvar | Tillstånd |
|---|---|---|
| **Gateway** | Håller klientens anslutning. Kontrollerar inloggning, begränsar takt, kopplar klienten till rätt cellserver och byter cell utan att klienten märker det. Klienten ser aldrig klustrets inre. | Inget eget |
| **Världsserver** (en per planet) | Äger indelningen i celler, registret över vilken cell som äger vilken entitet, världens klocka, väder och årstid. Innehåller cellhanteraren (1.11), som startar och stoppar cellservrar och bestämmer vem som har vilken ruta. | Litet, i minnet; ägarregistret ligger i databasen |
| **Cellserver** (flera per planet) | Simulerar allt i sin cell som finns nära en spelare: rörelse, strid, fältarbete, förkroppsligade NPC:er. Har sista ordet om allt i cellen. | Entiteterna i cellen |
| **NPC-strategi** | Fraktioner, småfraktioner och persistenta NPC-aktörer i stort: kassor, mål, rutter, beslut. Går i minuter, inte i bildrutor. | Aktörernas minne och planer |
| **Ekonomi och huvudbok** | Varje överföring av celler och varor, bokförd med källa och slut. Den enda som får skapa eller förstöra något. | Huvudboken |
| **Kontrakt och marknad** | Kontrakt, order, panter, butikers lager, regionala handelsnät. | Kontrakt och order |
| **Strukturer och produktion** | Skördare, gårdar, fabriker, kraftverk, arrende. Räknar ut vad som hänt sedan sist när någon frågar. | Strukturernas tillstånd |
| **Delta-lagret** | Allt spelare har ändrat i världen, uppdelat rumsligt och versionerat. Ett lager på servern som cellservrarna läser ur, inte en egen ström till klienterna (1.4). | Deltan |
| **Socialt** | Gillen och deras bok, grupper, post, samtal. | Gillen, post |
| **Sparning** | Den enda som skriver läge och tillstånd till lagringen. Cellservrarna skickar sitt tillstånd hit och skriver aldrig själva. | Skrivkön |
| **Konton och karaktärer** (kluster) | Inloggning, en karaktär per konto, den neurala registreringen. | Konton |
| **Skytteltrafik** (kluster) | Flyttar en karaktär och containrar mellan två planeters världsservrar. | Resor |

**Huvudboken är konceptets regel om källor och slut i kod.** Ingen annan tjänst kan ändra ett saldo eller ett
lager. De begär en överföring, och huvudboken godkänner eller vägrar. Det gör regeln möjlig att kontrollera: summan
av allt som finns är summan av källorna minus sluten, och ett fel syns som en differens.

**Vad som tas färdigt och vad som byggs.**

| Del | Tas färdigt | Efter förebild | Byggs |
|---|---|---|---|
| Gateway | LiteNetLib (MIT), MessagePack-CSharp | Albion: UDP mot klienten, TCP inåt | Inloggning och kryptering ovanpå, omkopplingen |
| Cellserver | Arch (ECS, Apache-2.0) | BigWorld: verklig entitet och skugga | Simuleringen, ur regelbiblioteket |
| Kontrakt, strukturer, socialt | Orleans (virtuella aktörer, lagrade i PostgreSQL) | — | Tjänsternas innehåll |
| NPC-strategi | — | Ryzom Core: AI som egen tjänst per region | Allt |
| Huvudbok | PostgreSQL | Dubbel bokföring i en transaktion, med nyckel mot dubbel leverans (pgledger, Formance) | Huvudboken |
| Sparning | PostgreSQL | Photon och Ryzom: en enda ägare av skrivningen | Sparningstjänsten |
| Händelser mellan tjänster | NATS med JetStream (Apache-2.0) | — | — |
| Konton | OpenIddict med ASP.NET Identity | — | Den neurala registreringen |
| Drift och mätning | Docker Compose, OpenTelemetry, Prometheus | OpenMU: allt i en process för en liten värld | — |

Orleans passar det som räknas ut i efterhand (1.7): en strukturs aktör väcks, räknar vad som hänt sedan sist och
somnar. Det passar inte simuleringen, så cellservrarna ligger utanför. Koden i SWGEmu Core3, Ryzom Core,
ACEmulator (AGPL) och TrinityCore (GPL) får läsas men aldrig kopieras. SpacetimeDB väljs bort: licensen tillåter
en instans i drift, och logiken körs inne i databasen.

### 1.3 Dynamisk indelning: ett rutnät som kan delas

En planet delas i celler, och varje cell har en cellserver. Indelningen följer var spelarna är.

Det som fungerar i drift (BigWorld, EVE, Albion, New World) är rutnät, raka snitt eller fasta noder med
tilldelning efter last. Förslaget gör likadant. Voronoi-celler, som finns i forskning men inte i något spel i
drift, är strukna: ett rutnät som kan delas ger samma följsamhet med enklare geometri.

- **En fråga, ett svar.** All annan kod ställer en enda fråga till indelningen: *vem äger den här punkten?*
  Gateway, tjänster och cellservrar vet ingenting om hur svaret räknas ut. Det som räknar ut svaret kan bytas
  utan att något annat ändras.
- **Ett rutnät som kan delas.** Planetens mark är platt (2.6) och delas i stora rutor (riktvärde 2 km). En ruta
  över sitt tak delas i fyra, och de i fyra igen, ned till ett minsta mått (riktvärde 250 m, större än vapnens
  räckvidd). Fyra rutor med låg last blir en igen. Det är få gränser där det är tomt och fler där det behövs.
- **Rutor tilldelas servrar.** Världsservern tilldelar varje ruta en cellserver efter last (spelare,
  förkroppsligade NPC:er, strider). En cellserver äger en sammanhängande grupp rutor. En server över sitt tak
  lämnar rutor i kanten till en granne eller till en ny server. En megastad kan ha tjugo servrar och en hel
  kontinent vildmark en.
- **Den minsta rutan kan bli full.** Då sänks takten, och inte bara i den: den överfulla rutan och alla rutor
  inom skotthåll från den saktar in lika mycket, så att alla som kan påverka varandra lever i samma tid.
  Spelarna ser hur mycket tiden är sänkt (förebild: EVE, som saktar in ett helt system). Det är nödbromsen, inte
  det vanliga.
- **Tröghet.** Tilldelningen ändras långsamt, och en entitet byter ägare först när den är en bit in hos grannen.
  Annars studsar den som står på gränsen fram och tillbaka.

**Över gränsen.**

- **Skuggor.** Varje cellserver får en läskopia av de entiteter som ligger nära gränsen hos grannen. En spelare
  ser och kan markera ett mål i grannens cell.
- **Händelser, inte fysik.** En förmåga mot ett mål i en annan cell skickas som en händelse till den cellserver
  som äger målet, och den avgör utfallet. Det fungerar därför att striden är målbaserad.
- **Sällskap hålls ihop genom ett ankare.** Rutnätet avgör var en ensam entitet hör hemma. Ett sällskap (en
  besättning, en grupp i strid, ett jobb med flera händer) har ett ankare: fordonet, gruppens ledare eller
  jobbet. Alla i sällskapet ägs av den cellserver som äger ankarets ruta, också den som står en bit in i
  grannens. Grannen ser dem som skuggor. Sällskapet byter server som en enhet, när ankaret gör det. Den som går
  längre från ankaret än ett bestämt avstånd (riktvärde 150 m) räknas som ensam igen.
- **Överlämning.** När en entitet byter cell skickar den gamla ägaren hela tillståndet till den nya, och gateway
  kopplar om klienten. Klienten märker ingenting.

**Stora strider.** En belägring med flera hundra spelare på en liten yta delas i mindre rutor mitt i striden.
Belägringens tre till fem noder (avsnitt 10.4) sprider spelarna, och reglerna mot klungan (avsnitt 3.7) gör
detsamma. Indelningen behöver alltså inte klara en enda punkt med alla, och om det ändå händer finns nödbromsen ovan.

| Riktvärde | Tal |
|---|---|
| Spelare per cellserver | 150–300 |
| Simuleringstakt i en cell | 10 gånger i sekunden, 20 för fordon i fart |
| Samtidiga spelare per planet | 500–5 000 |
| Cellservrar per planet | 5–40 |
| Rutans sida | 2 km som störst, 250 m som minst |
| NPC:er med kropp per cellserver | högst 300, och högst två per spelare i närheten |

### 1.4 Vad klienten får veta: signaturen som filter

Servern skickar en entitet till en klient bara om klienten kan uppfatta den: den är nära, eller dess signatur når
klientens sensorer. Det gör tre saker på en gång.

- **Bandbredd.** En klient får det den kan se, inte allt inom en radie.
- **Fusk.** Klienten kan inte visa det den inte har fått. En släckt crawler bakom en ås finns inte i klientens
  minne, så inget fuskprogram kan rita ut den.
- **Regeln blir sann.** Det spelet säger om signatur är bokstavligen vad nätverket gör.

Fjärran, starka signaturer (en fabrik, en konvoj, en strid) skickas som en grov markering i låg takt, och
detaljerna kommer när avståndet krymper.

**Byggnader är undantaget.** Det som står byggt i världen skickas till alla inom en radie (riktvärde 1 km),
oavsett sikt och signatur, så att klienten kan rita landskapet utan luckor. Filtret gäller det som rör sig och
det som pågår: spelare, NPC:er, fordon, drift, strid, och vad en byggnad innehåller. En byggnad går alltså inte
att gömma för ett fuskprogram, bara det som händer i den. Den som vill gömma en bas gömmer den bakom terräng och
avstånd, inte bakom signaturen.

**Hur det räknas.** Vem som uppfattar vem räknas en till två gånger i sekunden, inte varje varv. Ett rutnät över
cellen ger kandidaterna i närheten, signaturregeln ur regelbiblioteket avgör räckvidden, och sikten prövas mot en
grov höjdkarta. Det som en gång uppfattats stannar kvar ett par sekunder, så att inget blinkar vid en åskam.
Rörelse och strid för det klienten redan ser går i full takt. Det första steget är ett känt mönster; signaturen
och sikten byggs.

### 1.5 Servern har sista ordet

- Klienten skickar avsikter: gå hit, markera den, använd förmågan, välj *fort* i det här steget.
- **Klienten rör, servern kontrollerar.** Klienten flyttar sin karaktär och sitt fordon med Godots fysik. Servern
  kör ingen fysikmotor. Den kontrollerar varje steg mot regler: högsta fart för fordonet och lasten, markens
  lutning, strukturers volymer, räckvidd. Det som bryter reglerna rättas tillbaka, och upprepade brott loggas.
- **Fordon mot fordon avgörs av en regel,** inte av fysik: fart och vikt ger skadan och vem som stannar. Servern
  avgör, klienterna visar.
- **Allt som har verkan avgörs på servern:** träff, skada, steg i ett jobb, last. Klientens fysik bestämmer bara
  var den själv är, inom reglerna.
- **Klient och server genererar samma mark ur samma seed** (avsnitt 14.2). Servern genererar bara det den
  behöver: höjd, framkomlighet och strukturers fotavtryck. Aldrig det som bara syns.
- **Planetens stora drag bakas en gång.** Kedjan i 14.2 (plattor, erosion, klimat, biom, ådror) kan inte räknas
  ruta för ruta, eftersom en flod beror på hela sitt avrinningsområde. Den körs en gång när planeten skapas, till
  en grov karta som servern och alla klienter har som data. Detaljen ovanpå räknas ur fröet där den behövs.
- **Läget är heltal.** En plats på planeten anges i hela centimetrar från kartans hörn. Servern räknar aldrig med
  flyttal för var något är, och klienten ritar världen kring kameran som nollpunkt, så att noggrannheten är
  densamma överallt.
- **Samma mark inom centimetrar, och servern avgör.** Klient och server kör samma kod och får samma mark så när
  som på bråkdelar av en millimeter. Servern kontrollerar rörelse med några centimeters marginal. Där något ska
  stå exakt (en struktur, en plan) gäller serverns tal, och de skickas till klienten. En uppsättning kända svar
  testas på varje plattform, och skillnaden ska hålla sig under marginalen.

### 1.6 NPC:er i tre nivåer

| Nivå | Var | Takt | Vad |
|---|---|---|---|
| **Strategi** | NPC-strategitjänsten | Minuter | Fraktionens budget, en åkares nästa uppdrag, ett rånarbands val av led. Aktören finns som en post med kassa, minne och en plats i nätet av leder. |
| **Resa** | NPC-strategitjänsten | Sekunder | Aktörer som är på väg men inte nära någon spelare flyttas längs leden utan att simuleras i detalj. |
| **Kropp** | Cellservern | Simuleringstakten | När en aktör kommer nära en spelare får den en kropp i cellen: sinnen, strid, fältarbete. När spelaren är borta blir den en post igen. |

En cellserver ger kropp åt ett begränsat antal aktörer åt gången (riktvärden i 1.3). Är fler i närheten får de
närmaste och de som spelare har med att göra kropp först, och resten fortsätter på resenivån. I en megastad är
folkmassan på gatan därför inte aktörer utan utsmyckning på klienten, utan tillstånd och utan verkan.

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

- **Huvudboken äger sakerna.** Varje föremål och alla celler (valutan) står i huvudboken. Ett ägarbyte gäller
  först när huvudboken har bokfört det: byten, kontrakt, panter, tillverkning, plundring. Cellservern har bara en
  kopia av vad en spelare bär.
- **Cellservern äger förbrukningen.** Det som går åt i strid och arbete (ammunition, kassetters laddning, slitage)
  räknas i cellservern och bokförs i klump med några sekunders mellanrum. Faller servern däremellan förlorar ingen
  något: några skott blir ogjorda, och ingenting kan finnas två gånger.
- **Läge och tillstånd sparas löpande**, med några sekunders mellanrum. Cellservrarna skickar till
  sparningstjänsten, som ensam skriver. Två processer skriver aldrig var sin halva av samma händelse.
- **En cellserver som faller** ersätts: världsservern ger cellen till en ny process eller delar den mellan
  grannarna, och entiteterna läses in från senaste sparade läge. Spelarna i cellen tappar några sekunder, inget av
  värde.
- **Världsservern går att starta om** utan att något går förlorat. Vem som äger vilken ruta står i ägarregistret
  i databasen (1.11), och det är den enda sanningen. Cellservrarna för inget eget register.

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
| Klient till gateway | LiteNetLib: UDP med pålitliga och opålitliga kanaler, samma kod i klient och server. Inte Godots eget nätverkslager och inte ENet. |
| Meddelanden | MessagePack-CSharp för det som kommer från klienter |
| Simulering | Arch som ECS i cellservern |
| Långsamma tjänster | Moduler i tjänstevärden först, skrivna med en ägare per sak. Orleans när de sprids över flera maskiner. |
| Mellan program | NATS från första dagen: anrop, händelser, upptäckt och rapporter om last. Skuggor mellan grannceller går direkt eller genom NATS; båda mäts först. |
| Lagring | PostgreSQL för huvudbok, kontrakt, karaktärer och aktörernas tillstånd. Deltan och sparade lägen per område. |
| Drift | Gateway, två cellservrar, tjänstevärden, NATS och PostgreSQL, startade med ett kommando (Docker Compose). k3s (Kubernetes) när det blir fler maskiner. |

### 1.11 Hur klustret körs

Klustret finns i liten form från första dagen (1.1): gateway, två cellservrar, tjänstevärden, NATS och
PostgreSQL. Ägarregistret, löpnumret och cellhanteraren är därför verkliga från början. Det som tas in senare,
efter mätning, är Orleans och k3s.

Inget klusterramverk skrivs, och inget färdigt ramverk bär hela klustret. Orleans, Akka.NET, Proto.Actor och Dapr
är byggda för många små saker som svarar då och då, inte för ett program som räknar en stad tio gånger i sekunden,
och inget spel hittades som kör en sådan simulering i dem. Fyra färdiga program gör därför var sin sak, och
cellservrarna är vanliga program utanför dem.

| Uppgift | Vem | Liknelse |
|---|---|---|
| Vem äger vilken ruta | **Ägarregistret:** en tabell i PostgreSQL med varje rutas cellserver, och varje cellservers löpnummer | Fastighetsregistret |
| Hitta varandra, tala med varandra, rapportera last | NATS | Telefonväxeln |
| Starta program, och starta om dem som fallit | Docker Compose på en maskin från början, k3s på flera | Vaktmästaren |
| Kontrakt, marknad, strukturer, socialt | Tjänstevärden först. Senare Orleans, i två eller tre egna processer, med cellservrar och gateway som klienter. | Kontoret |
| Simuleringen | Cellservern: ett vanligt .NET-program med egen tråd för sin takt | — |

**Cellhanteraren** är det enda som byggs utöver spelet. Den sitter i världsservern, läser lasten som cellservrarna
rapporterar, bestämmer vilken cellserver som ska ha vilken ruta, skriver det i ägarregistret och ber vaktmästaren
starta eller stänga cellservrar. Den talar med vaktmästaren genom ett enda gränssnitt, så att bytet från Docker
Compose till k3s är en klass.

**Löpnumret skyddar mot dubbla ägare.** Varje cellserver får ett löpnummer när den startas, och ett nytt varje
gång dess rutor ändras. Allt en cellserver vill spara eller bokföra bär dess nummer, och sparningen, huvudboken
och gateway vägrar det som bär ett gammalt. Numret sitter på cellservern och inte på rutan, eftersom ett
sällskap kan ägas av en server som inte äger rutan de står i (1.3). En cellserver som har hängt sig, blivit
ersatt och vaknar igen blir alltså avvisad och stänger sig. Ingenting kan finnas två gånger för att två servrar
trodde sig äga samma sak.

**Tre förlopp.**

1. *En spelare loggar in.* Gateway läser i registret vem som äger rutan och kopplar klienten dit.
2. *En stad fylls.* Cellservern rapporterar hög last. Cellhanteraren låter starta en cellserver till, skriver över
   några rutor på den, och den gamla lämnar över det som finns i rutorna (1.3).
3. *En cellserver faller.* Vaktmästaren startar en ny. Cellhanteraren skriver in den som ägare med nytt löpnummer,
   och den läser in senast sparade läge.

**Orleans står vid sidan, när det tas in.** Cellservrar och gateway blir då klienter till Orleans, inte medlemmar
i dess kluster, och anropar tjänsterna med Orleans egna anrop i stället för över NATS. En klient kan inte röstas
ut av tjänsternas felvakt, hur hårt lastad den än är. NATS bär då bara händelser, upptäckt och rapporter om last.

**Uppdatering.** Cellservrarna byts i ett kort, annonserat stopp per planet, några minuter, och spelarna loggas ut
enligt reglerna i avsnitt 3.4. Gateway och de långsamma tjänsterna byts ett program i taget utan stopp.

**En maskin räcker för servern.** De sex programmen startas med ett kommando på utvecklingsdatorn, och klienten
ansluter från måldatorn över det lokala nätet (2.10).

Reserven, om provet nedan visar att uppsättningen inte håller, är Orleans för allt med en egen placeringsklass för
rutorna, och i tredje hand Akka.NET. Nomad och Consul väljs bort för licensens skull (BSL).

### 1.12 Inloggning, kryptering och skydd

- **Inloggning** går över HTTPS till kontotjänsten, som ger klienten en biljett med kort livslängd och en nyckel
  för sessionen. Gateway släpper bara in den som visar en giltig biljett i sitt första paket, och svarar inte alls
  på något annat. Det gör gateway dyr att överbelasta med falska anslutningar.
- **Trafiken krypteras** paket för paket med sessionens nyckel. LiteNetLib har ingen kryptering, så ett tunt lager
  läggs ovanpå, med .NET:s inbyggda krypto. Ingen egen algoritm uppfinns.
- **Takt och storlek begränsas** per klient i gateway. Överbelastning utifrån möts i första hand av
  värdleverantörens skydd.
- **Klienten litas aldrig på.** Det den inte får veta skickas inte (1.4), och det den påstår kontrolleras (1.5).
- **Servern loggar det som avslöjar fusk och botar:** rättade rörelser, omöjliga takter, dygn utan paus, och varje
  bokning i huvudboken. Loggen är också ekonomins mätare (avsnitt 15).

### 1.13 Säkerhetskopior och återställning

En databas bär hela världen, så den får inte kunna gå förlorad.

- **Löpande kopia.** Databasens ändringslogg arkiveras fortlöpande till en annan plats, och en hel kopia tas varje
  natt. Världen kan återställas till vilken tidpunkt som helst.
- **En reserv står varm.** En andra databas följer den första och kan ta över.
- **Riktvärden:** vid en olycka förloras högst en minut, och världen är uppe igen inom en timme.
- **Hela världen eller ingenting.** En återställning gäller alla planeter och huvudboken till samma ögonblick.
  Aldrig en del, eftersom det skulle skapa eller förstöra värde.
- **Återställningen övas** på en kopia, regelbundet. En kopia som aldrig prövats räknas inte.

### 1.14 Testning med låtsasklienter

En låtsasklient är ett program utan bild som loggar in genom gateway och spelar som en spelare: går, strider,
arbetar, handlar. Den använder samma regelbibliotek och samma nätverkskod som den riktiga klienten.

- **Last:** hundratals åt gången mot en cellserver, tusentals mot en planet. Det är så riktvärdena i 1.3 mäts.
- **Överlämning och fall:** låtsasklienter som korsar gränser medan cellservrar flyttas, fryses och dödas.
- **Ekonomi:** låtsasklienter med yrken som kör veckor av spel på timmar, mot huvudboken, och prövar det som
  pappersmodellerna har räknat på.
- **Varje natt:** en liten värld med låtsasklienter körs mot dagens kod, och summan i huvudboken ska stämma.

Låtsasklienten byggs tidigt, före det mesta av spelet. Alla mätningar i *Att mäta tidigt* behöver den.

### 1.15 Spelledarverktyg

Ett verktyg vid sidan av spelet, för dem som driver världen.

- **Se:** en karta över planeten med rutor, cellservrar, last och spelare, och huvudbokens flöden.
- **Rätta:** flytta en karaktär som sitter fast, återföra ett föremål genom huvudboken med angiven orsak, stänga
  av ett konto.
- **Granska:** anmälda stämplar, namn och samtal (risk 5).
- **Allt en spelledare gör bokförs** med namn och orsak. Ingenting skapas vid sidan av huvudboken, inte heller av
  en spelledare.

### 1.16 Vad som skickas

Avsnitten ovan säger vilka program som finns. Det här säger vad som går på ledningen mellan cellserver och
klient. Alla tal är riktvärden.

**Tre slags trafik.**

| Slag | Exempel | Hur | Takt |
|---|---|---|---|
| **Läge** | Var något är, åt vilket håll, i vilken fart | Opålitligt: det senaste gäller, ett tappat paket skickas inte om | Nära 10 gånger i sekunden, på medelhåll 5, på långt håll 1 |
| **Verkan** | Förmåga, träff, skada, steg i ett jobb, värme | Pålitligt och i ordning | När det händer |
| **Sällan** | Utrustningens recept, namn, en struktur, en plan | Pålitligt, en gång när saken kommer in i klientens värld, sedan bara ändringar | När det ändras |

- **In och ut ur klientens värld.** Signaturfiltret (1.4) avgör när en sak börjar och slutar skickas. Klienten får
  då hela saken en gång, och ett besked när den försvinner. Klienten vet ingenting om det som aldrig kommit in.
- **Klienten visar världen en aning i efterhand** (150 ms) och jämnar ut rörelsen mellan två kända lägen. Sin
  egen karaktär visar den genast.
- **Uppåt skickar klienten sitt läge** 10 till 20 gånger i sekunden, opålitligt, och sina avsikter pålitligt.
  Servern svarar med en rättning bara när läget bryter mot reglerna (1.5).
- **Varje meddelande bär serverns varvnummer,** så att klient och server menar samma ögonblick.
- **Lägen packas** som heltal i centimeter räknat från rutans hörn: omkring 14 byte för ett läge.

**Bandbredd per klient.**

| | Ned till klienten | Upp från klienten |
|---|---|---|
| Vildmark | 5 kB/s | 2 kB/s |
| Stad eller strid | 20 kB/s | 2 kB/s |
| Tak | 30 kB/s | 4 kB/s |

- **När taket nås glesas läge ut, aldrig verkan.** Det avlägsna skickas mer sällan först. En träff eller ett steg
  i ett jobb kommer alltid fram.
- **Protokollet har ett versionsnummer.** En klient av fel version släpps inte in av gateway.

Hundra saker i närheten tio gånger i sekunden är 14 kB/s, så talen går ihop på papper. De mäts i mätning 1.

---

## Del 2. Procedurell generering

### 2.1 Principen: allt är ett recept

Inget tillverkat i världen är en färdig modell. Varje sak är ett **recept**: några tiotal tal som en generator gör
om till form och yta.

**Gränsen mellan genererat och handgjort.** Allt tillverkat genereras helt ur delgeneratorer: vapen, verktyg,
dräktens hårda delar, fordon, maskiner, hus, inredning. Det levande har en handgjord grund som formas av tal:
kropp, ansikte, händer, hår, djurens riggmallar och delar, växternas blad och bark. Svarvning och svepning gör
plåt och rör väl, och ansikten illa.

**Det handgjorda tas ur fria bibliotek.** Allt levande och allt inspelat tas i första hand färdigt och fritt
(CC0): kropp ur MPFB2, rörelser och djur ur Quaternius, ytor ur ambientCG och Poly Haven, ljudlager ur fria
samlingar. Profiler, grammatiker och byggspråk skrivs som tal och text, så att de kan göras och ändras utan
modelleringsprogram och bedömas på stillbilder. Det som inte finns fritt förs upp på en köplista. Inget i spelet
får kräva en anställd modellerare.

**Bildstilen är sann och stram.** Riktiga proportioner, riktiga material, enkelt ljus. Spelet byggs för en dator
utan grafikkort (2.10). Fotorealism är riktningen för framtiden, när det finns en dator att pröva den på.
Stilen ställer fyra krav på allt genererat:

- Ingen kant är skarp, eftersom verkliga ting fångar ljus i kanten. Rundningen görs i ytan och inte i formen,
  så att den inte kostar trianglar.
- Ytorna bygger på uppmätta material (ambientCG och Poly Haven, CC0) som materialprogrammen blandar och färgar
  efter materialets egenskaper.
- Varje form får sin egen karta över hålor och kanter, räknad när formen byggs, så att smuts samlas i vrår och
  slitage sitter på kanter.
- Ljuset räknas i stunden. Ingenting kan förberedas, eftersom allt är genererat och världen ändras.

```
recept = ritning + material + tillverkarens val + frö
                │
           generator (samma på alla klienter)
                │
        form, yta, kollision, detaljnivåer
```

- **Nätverket skickar receptet,** inte modellen: några tiotal byte per föremål.
- **Måtten fryses, utseendet följer med.** Det som påverkar spelet (mått, vikt, fotavtryck, plan, fästpunkter)
  räknas en gång när föremålet tillverkas och sparas som tal i föremålet. Det ändras aldrig. Utseendet inom de
  måtten följer den senaste generatorn: när en generator blir bättre blir varje föremål den har gjort bättre,
  också de gamla. Ett hus kan få finare fasad, aldrig en flyttad vägg. Varje ändring av en generator jämförs mot
  godkända stillbilder av befintliga serier innan den släpps (2.9), och en ändring som gör ett känt föremål
  oigenkännligt släpps inte.
- **Klienten bygger formen** när den behövs och sparar den, med receptet som nyckel.
- **En serie är en form.** Alla exemplar ur samma mall (avsnitt 7.7) har samma recept och delar samma form i
  minnet. Massproduktion är billig också för grafikkortet.
- **Servern bygger aldrig det som syns.** Den behöver bara mått, vikt, fotavtryck och plan, och de står som
  frysta tal i föremålet.

Receptet är samma sak som konceptets ritning med platser (avsnitt 7.7). Det hantverkaren gör i verkstaden är
bokstavligen att fylla i receptet.

### 2.2 Fyra lager

**1. Delgeneratorer.** I stället för modeller byggs ett litet antal generatorer, var och en för ett slags del:
en pipa, en kolv, en vägg, en axel, en plåt. En generator tar mått och en profil och ger en form genom att
svarva, dra ut, svepa eller spänna en yta mellan spant. Den ger också sina egna detaljnivåer, eftersom samma
profil kan dras med färre segment.

Det här är förslagets största egna bygge. Skeppade spel (Borderlands, No Man's Sky, Warframe) får sin variation
ur handgjorda delar som byts i platser, och inget färdigt bibliotek för att svarva och svepa i Godot hittades.
Därför prövas det, ett slag av sak i taget:

- **Ordningen:** först vapen, sedan dräkt, fordon och hus.
- **Provet:** de första generatorerna för slaget ritas som stillbilder på måldatorn, och ägaren godkänner dem
  eller inte. Inget slag byggs ut före sitt prov.
- **Stoppregeln:** ett slag som faller två gånger går över till reträtten för just det slaget: fria färdiga
  delar (CC0) i ritningens platser, som sträcks och skalas av föremålets tal. Receptet, grammatiken och de
  frysta måtten är desamma, så inget annat ändras.

Generatorerna byggs alltså själva, i regelbiblioteket, med Godots ArrayMesh som mottagare. Godots egna
CSGPolygon3D (svarva, svepa) duger för att pröva profiler men inte för drift. geometry3Sharp (Boost) finns för
det tyngre nätarbetet.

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
| **Mark och planet** | Den kausala kedjan i avsnitt 14.2, bakad en gång för hela planeten till en grov karta (1.5), med detalj ur fröet (2.6). Tas färdigt: Terrain3D som ritar marken på klienten, FastNoiseLite. Förebilder att föra över till C#: mapgen4, WorldEngine. | Kedjans regler, materialprogram för mark, det delade markbiblioteket |
| **Växter** | Varje art är ett recept för en växtgrammatik: förgrening, bladform, höjd. Arten följer av biomen. Formerna byggs en gång per art och ritas i mängd. | Grammatiken, ett tjugotal bladformer och barkmönster |
| **Vapen och verktyg** | Delgeneratorer och en grammatik per vapentyp (tretton typer, avsnitt 7.3) | Profiler och fästpunkter per typ, greppens läge för händerna |
| **Dräkt och kläder** | Sjutton platser är sjutton zoner på kroppen. Varje del är ett skal eller ett tyg som formas efter zonen och följer samma skelett. Viktklassen bestämmer tjocklek och täckning. Det som ligger under ett plagg döljs i stället för att hållas isär (förebild: geosets i World of Warcraft), efter en tabell över vad varje plats döljer och i vilken ordning lagren ligger. Mantlar och remmar: Godots SpringBoneSimulator3D. | En kropp, ett skelett, zonernas gränser, tabellen, tygets fall |
| **Karaktärer** | En handgjord grundkropp (ur MPFB2, det exporterade är CC0) med uppmätt hud. **Byggnaden styrs av skelettet:** längd, axelbredd, benlängd och kraftighet ändras genom att skelettets ben skalas, så att alla sjutton plagg följer med av sig själva. Ansiktet har egna reglage, som bakas till en fast form när karaktären är skapad. | Reglagen, hår, hudens material |
| **Rörelser** | Ett skelett och ett begränsat antal rörelser för alla människor. Händerna läggs mot greppens fästpunkter, så varje genererat vapen går att hålla. Tas färdigt: Godots inbyggda IK (4.6), Quaternius rörelsebibliotek (CC0) som grund. | Spelets egna rörelser |
| **Fordon** | Redan modulära (avsnitt 6.1). Chassit genereras ur last och antal axlar, skrovet spänns mellan spant, modulerna sitter på fästpunkter. | Spantprofiler, hjul, band, moduler som delgeneratorer |
| **Hus och strukturer** | **Planen är sanningen, formen är klädsel.** Grammatiken ger först en plan på ett rutnät: rum, väggar, dörrar, trappor, våningar. Planen räknas i det delade biblioteket, och det är den servern kontrollerar rörelse, sikt och lås mot. Klienten klär planen med form: stomme, vägg, tak, öppning, detalj. Tillverkarens prägel ändrar klädseln, aldrig planen. Planetens byggspråk (avsnitt 14.6) är en uppsättning delgeneratorer, fraktionens stil en annan. | Fem byggspråk, fyra fraktionsstilar |
| **Städer** | Distrikt, kvarter, tomt, hus, i den ordningen (avsnitt 14.5), med samma husgrammatik som spelarnas. DeBroglie (MIT, C#) för att lägga delar som passar ihop. Ingen färdig stadsgenerator för Godot finns. | Reglerna för distrikt och gator |
| **Djur** | Fyra till sex handgjorda riggmallar (fyrbent, tvåbent, sexbent, ormlik, flygande), var och en med delvarianter som skalas per art. Gången räknas ut ur benens längd med IK i stället för att animeras för hand. Arten följer av biomen. Förebilder: No Man's Sky, Spore. | Riggmallarna, delvarianterna, gångmodellen |
| **Maskiner och drönare** | Som fordon och vapen: delar på fästpunkter | Delgeneratorer |
| **Inredning** | Som vapen: en grammatik per möbelslag | Profiler |
| **Slitage** | Ett lager ovanpå ytan som följer föremålets skick: repor, sot, lagningar | Ett materialprogram |
| **Ytor** | Material Maker för att ta fram materialprogrammen, ambientCG och Poly Haven (CC0) som underlag | Materialprogrammen |

Storleksordningen är några hundra delgeneratorer och grammatiker för hela spelet, i stället för tiotusentals
modeller. Det är fortfarande mycket arbete, men det växer med antalet *slag* av saker, inte med antalet saker.

### 2.4 Tillverkarens prägel

Hantverkaren har två budgetar. Toleransbudgeten (avsnitt 7.7) flyttar föremålets egenskaper. **Formbudgeten**
flyttar dess utseende, och den påverkar aldrig egenskaperna.

- **Proportioner inom ritningens gränser.** Kolvens vinkel, handskyddets längd, takets resning, fönstrens rytm.
- **Val bland delar.** Ritningen tillåter flera delar i samma plats: tre slags kolvar, fyra slags tak.
- **Ytbehandling.** Borstad, blånerad, målad, oljad, rå. Färger ur de pigment materialen ger.
- **Mönster.** Ett genererat mönster med egna inställningar: räfflor, nitrader, sömmar, vävar.
- **Stämpeln.** Tillverkarens märke sätts ihop av ett bibliotek av grundformer, inte med fri teckning, och
  sitter fysiskt på föremålet. Det håller granskningen hanterbar (förebild: EVE:s SKINR).
- **Stilmallen.** Alla valen sparas som tillverkarens stil och kan läggas på nästa föremål med ett grepp. En känd
  smed går att känna igen på en pistol, en dräkt och ett hus.

Fraktionens ritning ger grundstilen (Meridian slät, Järnfacket svetsat), planetens byggspråk ger materialen, och
tillverkaren lägger sin prägel ovanpå. Tre lager, och alla tre syns.

**Gränsen:** det som bär läsbarhet går inte att ändra. Silhuetten visar vapentyp och viktklass, storleken visar
egenskaperna. Prägeln är allt däremellan.

### 2.5 Hur det körs i Godot

- Formerna räknas i bakgrundstrådar som rena talfält, och själva nätet skapas och läggs in på huvudtråden när
  det är klart. Fram till dess visas en grov form ur samma recept.
- Färdiga former sparas på disk i användarens mapp, med receptet som nyckel.
- Detaljnivåerna kommer ur generatorn. Godots automatiska detaljnivåer finns bara för importerade modeller.
- Per exemplar varierar bara några tal (färg, slitage, stämpelns nummer), högst sexton per materialprogram.
- Lika former ritas i mängd i ett anrop: växter, stenar, exemplar ur samma serie.
- Ett fåtal materialprogram delas av allt, så antalet varianter grafikkortet måste byta mellan hålls lågt.
- På håll ersätts en form av en enklare ur samma generator, och längst bort av en platt bild.
- **En karaktär är en form.** När en karaktär byter utrustning slås alla delar ihop till en form och en yta, en
  gång. Nära visas den fullt. På medelhåll visas en enklare form ur samma recept, och långt bort bara silhuetten:
  viktklass, vapentyp och färger. Det är nog för att läsa en främling, vilket är vad silhuetten är till för.
- **Trängsel har ett tak.** Klienten bygger de närmaste först och visar ett begränsat antal karaktärer fullt
  samtidigt (2.10). Vem som syns och går att markera ändras aldrig av det, bara hur detaljerat de ritas.
- Generatorerna ligger i samma C#-bibliotek som reglerna, så att servern kan läsa mått och fotavtryck ur samma
  recept utan att bygga formen.

**Samma resultat överallt.** Det som påverkar spelet räknas en gång på servern och gäller: föremålens mått är
frysta tal (2.1), och markens höjd är lika inom centimetrar med servern som domare (1.5). Det som bara syns
behöver inte vara lika mellan maskiner.

### 2.6 Planetens mark

En planet i spelet är ett stycke platt mark med hav eller ödemark runt om. Klotet är struket: det krävde en egen
markritning, och gav på en så liten planet en horisont på några hundra meter.

- **Storlek.** Marken är 60 gånger 60 km (riktvärde): 3 600 km². En lastad crawler i 60 km/h korsar den på en
  timme, ett lätt fordon i 150 km/h på under en halvtimme. Måttet ryms i det färdiga verktyget, som klarar 65 km
  per sida.
- **Kanten.** Marken slutar i hav, eller i ödemark som inget fordon tar sig över. Skytteln landar inne på
  kartan, så ingen behöver någonsin till kanten.
- **Markritningen tas färdig.** Terrain3D ritar marken på klienten, med finare rutor nära kameran. Servern
  använder det inte; den räknar höjd och framkomlighet ur det delade markbiblioteket (1.5).
- **Den grova kartan täcker hela planeten.** Kedjan i 14.2 räknas en gång: plattor, vindar, regnskugga, floder.
  Planetens grunddata (avstånd till stjärnan, axellutning, andel vatten) styr klimatet som förut; spelets mark
  är den bit av planeten där folk bor.
- **Sikten är verklig.** Utan klotets rundning syns en ås eller en mast på mils avstånd, som på en riktig planet.
  Höjd, terräng och avstånd avgör vad som syns, och signaturens regler (avsnitt 3.5) gör resten.
- **Tom mark kostar inga servrar.** Bara rutor med spelare har en cellserver. Med rutor på 2 km har en planet
  niohundra.

### 2.7 Ljud ur recept

Ett genererat föremål låter som sina tal, på samma sätt som det ser ut som dem.

- **Ljud sätts ihop ur lager.** Ett litet bibliotek av inspelade lager (smäll, mekanik, eko, motorvarv, steg,
  läte) blandas, stäms och formas av receptet: kaliber och pipans längd för ett vapen, vikt och drivning för ett
  fordon, storlek och kroppsplan för ett djur.
- **Material hörs.** Steg, slag och släp låter efter underlaget och efter det som slår.
- **Ljud är signatur.** Det spelaren hör följer samma regel som det sensorerna ser (avsnitt 3.5): det högljudda
  hörs långt.
- För hand görs lagren och reglerna, inte ett ljud per föremål.

### 2.8 Ikoner och förhandsvisning

- **Ikonen ritas ur receptet.** Varje föremål i lager, butik och kontrakt visas med en liten bild som klienten
  ritar av föremålets form och sparar med receptet som nyckel. Ingen ikon görs för hand.
- **Verkstaden visar föremålet medan det formas.** Varje val i toleransbudgeten och formbudgeten syns direkt på
  föremålet, i handen eller på kroppen, innan något material har gått åt.
- **Butiken visar varan som den är.** Den som handlar ser exemplaret, inte en bild av typen.

### 2.9 Verktyg och tester för generatorer

Generatorerna är spelets största egna bygge, och de får inte bedömas för hand en i taget.

- **Ett provbord.** Ett verktyg där en generator prövas med reglage, och där tusentals slumpade recept visas sida
  vid sida.
- **Tester som hittar trasiga former:** hål i ytan, delar som går igenom varandra, ett vapen som inte går att
  hålla, ett plagg som inte täcker sin zon, en dörr som inte går att gå igenom.
- **Stillbilder mot godkända.** Varje generator har en uppsättning godkända stillbilder. Vid varje ändring ritas
  de om och jämförs, och det som har flyttat sig visas för den som godkänner. Det är skyddet för regeln att alla
  föremål följer senaste generatorn (2.1).
- **Planen prövas för sig.** Husens planer (2.3) testas utan bild: varje rum går att nå, varje trappa leder
  någonstans.

### 2.10 Måldatorn

**Spelet byggs för en AMD Ryzen 5 5600G utan grafikkort.** Sex kärnor, inbyggd grafik som delar minne med resten
av datorn, 16 GB. Det är den enda bildnivå som byggs och prövas nu. Den är speltestets dator; servern går på
utvecklingsdatorn (se sist i avsnittet).

| | Mål |
|---|---|
| Bild | 1920×1080, räknad i lägre upplösning och förstorad; 30 bilder i sekunden |
| Ljus | Sol, himmel och en skugga på nära håll |
| Former | Få segment, kort siktdjup för detaljer |
| Godots ritare | En enda. Vilken avgörs av en mätning på måldatorn: den lätta (Mobile) eller den fulla (Forward+) med låga inställningar. |

**Tak.** Riktvärden, och de ska mätas på måldatorn.

| Budget | Tak |
|---|---|
| Karaktärer i full detalj samtidigt | 12 |
| Trianglar för en karaktär i full detalj | 12 000 |
| Arbete på huvudtråden för att lägga in nya former | 3 ms per bild |
| Tid att bygga ett föremåls form i bakgrunden | 100 ms |
| Minne för genererade former och ytor | 1 GB |
| Klientens hela minne, grafikens del inräknad | 10 GB |
| Servern på utvecklingsdatorn, liten värld, i den fulla formen | 4 GB |
| Servern på utvecklingsdatorn under lasttest | 8 GB |

**Regler som håller vägen öppen för högre bild.** Högre bildnivåer beskrivs och byggs när det finns en dator att
pröva dem på. Tre regler gör att det då är inställningar och inte ett nytt spel:

- **Detaljnivån är ett tal i generatorn.** Samma recept ger en form med fler segment och en yta med högre
  upplösning. Ingenting görs i två utgåvor.
- **Bilden ändrar aldrig spelet.** Vem som syns, går att markera och på vilket avstånd beror inte på
  inställningar (1.4).
- **Stämplar, mönster och slitage ritas i ytan,** inte som lösa dekaler, så att de fungerar i båda ritarna.

**Två datorer.**

| | Utvecklingsdatorn | Måldatorn |
|---|---|---|
| Roll | Servern, byggen, tester, stillbilder | Klienten och speltestet |
| Processor | Intel i5-10500T, 6 kärnor och 12 trådar, lågeffekt | AMD Ryzen 5 5600G, 6 kärnor och 12 trådar |
| Minne | 16 GB (14 användbara), varav 9–10 lediga för servern | 16 GB, delat med grafiken |
| Grafik | Inbyggd Intel UHD 630, svagare än måldatorns | Inbyggd Radeon |
| System | Ubuntu 26.04, .NET 10, Docker, NATS, Godot | Windows |

Klient och server delar aldrig minne eller processor, och varje speltest går över ett riktigt nät.

- **Klienten byggs för Windows först, servern för Linux.** Klienten byggs på utvecklingsdatorn och hämtas till
  måldatorn med ett kommando. Regelbiblioteket och låtsasklienten går på båda systemen, eftersom de är ren .NET.
- **Varje speltest prövar båda systemen mot varandra.** Windows-klienten och Linux-servern ska få samma mark
  inom marginalen (mätning 2), och det visar sig då i varje speltest, inte bara i ett test.

- **Bild och klient mäts på måldatorn:** mätning 3, 9, 10 och 11. Utvecklingsdatorn ritar stillbilder för
  granskning av form och yta, men dess grafik är svagare, så bildtakt bedöms aldrig där.
- **Servern mäts på utvecklingsdatorn.** Dess processor är en lågeffektmodell, så tak som mäts där är försiktiga:
  en hyrd server klarar mer.
- **Lasten går på samma dator som servern, med kärnorna delade.** Måldatorn är bara igång när den speltestas, så
  låtsasklienterna (1.14) går på utvecklingsdatorn. Servern binds till fyra kärnor och låtsasklienterna till de
  två övriga, så att de inte tävlar om samma processor och talen går att upprepa. Taken gäller då en server på
  fyra lågeffektkärnor och är försiktiga.
- **Ett lasttest från måldatorn är ett speltest.** Någon gång per större steg körs låtsasklienterna från
  måldatorn över nätet, på dagen, startat av ägaren som vilket speltest som helst. Det är det talet som räknas
  när ett tak för en cellserver slås fast.
- **Det lokala nätet är snabbare och jämnare än spelares.** Fördröjning och tappade paket läggs därför på med
  avsikt i testerna.
- **Den fulla formen ryms.** Elva moduler som egna program, tre cellservrar, gateway, NATS och databasen
  beräknas ta 3–4 GB för en liten värld. Det går bredvid dagens arbete, men inte bredvid ett lasttest.

---

## Risker

1. **Indelningen är det svåraste i nätverket.** Tilldelning som ändras, överlämning och strid över en gräns är
   var för sig lösta problem, men tillsammans det som brukar ta längst tid. Rutnätet är det enklaste som håller.
2. **Genererade saker kan se genererade ut.** Stoppregeln i 2.2 är skyddet. Kvaliteten avgörs av profilerna och materialprogrammen, och de görs
   för hand av någon med öga för form. Generering tar inte bort det arbetet, den koncentrerar det. Rena
   delgeneratorer för allt har ingen skeppad förebild. Reträtten är handgjorda delar i platserna, som sträcks
   och skalas av föremålets tal; receptet och grammatiken är desamma, så bytet kan göras slag för slag.
   Stilen är därför sann och stram, inte fotorealistisk, tills det finns något att mäta den på.
3. **Djur och rörelse är den svåraste delen av genereringen.** Kroppar som formas kring ett skelett och gångar som
   räknas ut ser lätt stela eller underliga ut. Få kroppsplaner som fungerar är bättre än många som nästan gör det.
4. **Kläder på en kropp som rör sig.** Sjutton lager som inte får gå igenom varandra är ett känt svårt problem.
   Zoner med fasta gränser och bestämd ordning mellan lagren håller det hanterbart.
5. **Stämpeln kan missbrukas.** Allt spelare får rita kräver anmälan och granskning.
6. **Ingenting här är mätt.** Talen i 1.3 är riktvärden. En cellservers verkliga tak avgörs av mätning.
7. **.NET i simuleringen är obelagt i den här skalan.** En studio (Photon) uppger att skräpsamlarens pauser fick
   dem att lämna C#, utan siffror. Inget skeppat MMO på Godot hittades, och ingen mätning av LiteNetLib i den
   här storleken. Se *Att mäta tidigt*.
8. **Licenser.** Det som tas färdigt är MIT, Apache eller CC0. Varje nytt beroende kontrolleras i sin egen
   licensfil innan det tas in; flera uppgifter i genomgången är från andra hand.
9. **Orleans är oprövat tills det tas in.** Fogarna mellan alla moduler prövas varje natt i den fulla formen
   (1.1), men tjänsterna går då som vanliga program, inte i Orleans. Att koden är skriven med en ägare per sak
   gör bytet litet, inte ofarligt. Mätning 8 görs därför tidigt, som ett prov med en enda tjänst.
10. **Delningen byggs före spelet.** Två cellservrar på samma planet, med skuggor och sömlös överlämning, finns
    från första dagen. Det är arkitekturens dyraste del, och den löser en last som kommer först när en planet
    har fler spelare än ett program klarar. Den är vald för att klustret ska vara verkligt från början. Priset
    är att det svåraste byggs innan något går att spela.
11. **Föremål kan ändra utseende.** Måtten är frysta, men utseendet följer senaste generatorn. Skyddet är
    jämförelsen mot godkända stillbilder (2.9), och det skyddet är bara så bra som den som godkänner.
12. **Måldatorn är svag.** Inbyggd grafik ska rita en genererad värld. Det som räddar det är att detaljnivån är
    ett tal i generatorn. Om 30 bilder i sekunden inte nås på ett torg sänks taken i 2.10, aldrig reglerna för
    vem som syns.
13. **Planeten är liten mot det konceptet lovar.** 3 600 km² ska rymma megastad, vildmark, leder, femhundra till
    femtusen spelare och tiotusentals strukturer. Långa, lugna sträckor (avsnitt 3.3) blir en timme, inte dagar.
    Det ska prövas mot konceptets avstånd innan det förs in där.
14. **En byggnad går inte att gömma.** Byggnader skickas till alla inom en radie. Ett fuskprogram kan alltså visa
    varje bas inom en kilometer, också den som ligger bakom en ås. Det som händer i den är fortfarande dolt.
15. **Det fria räcker kanske inte.** Fria bibliotek har människor, vanliga djur och allmänna rörelser. Spelets
    egna rörelser (fältarbete, tretton vapentyper) och ovanliga kroppsplaner finns troligen inte, och hamnar på
    köplistan.
16. **Ingen ordning är satt.** Dokumentet säger vad som ska finnas, inte i vilken ordning. Allt som mäts tidigt
    är teknik, och inget säger när strid och fältarbete första gången går att spela. Ordningen sätts när
    delmålen bryts ut, och till dess står risken kvar att tekniken byggs före spelet.

## Gjorda val

| Val | Beslut |
|---|---|
| Servrarnas körmiljö | Fristående .NET med delat regelbibliotek. Inte Godot utan fönster. |
| Tjänsternas uppdelning | Tre slags program från början: gateway, minst två cellservrar, och en tjänstevärd med alla långsamma tjänster som moduler. NATS och PostgreSQL från början. Varje natt körs den fulla formen: varje modul som eget program och tre cellservrar. Orleans och k3s efter mätning. |
| Klustret | Färdiga delar och en egen cellhanterare: ägarregister i PostgreSQL, NATS, Docker Compose och k3s, Orleans för de långsamma tjänsterna |
| Uppdatering | Kort planerat stopp för cellservrarna, övrigt rullande |
| Skuggor mellan grannceller | Direkt eller genom NATS: mäts innan det väljs |
| Vägen till Orleans | Cellservrar och gateway är Orleans-klienter och anropar direkt |
| Sällskap | Ägs av den cellserver som äger sällskapets ankare |
| Rutnätet | Rutor som delas i fyra, 2 km till 250 m |
| Nödbromsen | Den överfulla rutan och alla rutor inom skotthåll saktar in tillsammans |
| Löpnumret | Sitter på cellservern, inte på rutan |
| Samma mark | Lika inom centimetrar; servern avgör där något ska stå exakt |
| Byggnader | Alltid kända inom en radie (1 km); filtret gäller det som rör sig och pågår |
| Det handgjorda | Fria bibliotek först, profiler som tal och text, resten på en köplista |
| Det en spelare bär | Huvudboken äger sakerna, cellservern förbrukningen |
| Signaturfiltret | En till två gånger i sekunden, med tröghet, mot grov höjdkarta |
| Rörelse | Klienten rör, servern kontrollerar mot regler |
| Indelning | Ett delbart rutnät med tilldelning efter last. Voronoi är struket. |
| En värld eller flera | En värld, alla i samma kluster |
| NPC-beslut | Regler och nytta. Språkmodell bara för text, aldrig för beslut. |
| Formernas grund | Delgeneratorer och grammatik, prövade ett slag i taget; ett slag som faller två gånger får fria färdiga delar |
| Prägelns frihet | Proportioner, delar, yta, mönster, stilmall och stämpel. Stämpeln ur grundformer. |
| Genererat och handgjort | Allt tillverkat genereras; det levande har handgjord grund som formas av tal |
| Bildstil | Sann och stram. Fotorealism är riktningen för framtiden. |
| Måldator | AMD Ryzen 5 5600G utan grafikkort, 1080p i 30 bilder i sekunden. En bildnivå och en ritare byggs nu. Servern går på utvecklingsdatorn. |
| Receptens version | Måtten fryses i föremålet; utseendet följer senaste generatorn |
| Hus inuti | Planen är sanningen och räknas i det delade biblioteket; formen är klädsel |
| Planeten | Platt mark, 60 gånger 60 km, med hav eller ödemark runt om. Klotet är struket. Terrain3D ritar marken. |
| Kropp och plagg | Byggnaden styrs av skelettet, så plaggen följer med |
| Trängsel | En sammanslagen form per karaktär, enklare på håll, tak för antal i full detalj |
| Djurens ambition | Fyra till sex riggmallar med delvarianter och uträknad gång |
| Plattform | Klienten för Windows först, Linux därefter; servern för Linux. Handkontroll från början. Ingen konsol planeras, ingen webbläsare. |

## Att mäta tidigt

1. **En cellserver under last:** 300 låtsasklienter mot en .NET-cellserver med LiteNetLib och Arch, tio gånger i
   sekunden. Det som mäts är tiden per varv, skräpsamlarens längsta paus och bandbredden per klient.
2. **Samma mark:** kända svar för höjd och framkomlighet på Windows och Linux, i klient och server, med
   skillnaden under marginalen.
3. **De första delgeneratorerna:** provet för det första slaget, vapen, på stillbilder från måldatorn, med
   stoppregeln i 2.2.
4. **Överlämning:** en entitet som byter cellserver mitt i en strid, utan att något av värde finns två gånger
   eller ingen gång.
5. **Löpnumret:** en cellserver fryses, dess ruta ges till en annan, och den frysta släpps. Ingenting den
   försöker spara eller bokföra får gå igenom.
6. **Från fall till spelbart:** tiden från att en cellserver dödas tills spelarna i rutan spelar igen.
7. **Skuggor:** direkt förbindelse mellan grannceller mot NATS, i fördröjning och bandbredd vid tio gånger i
   sekunden.
8. **Orleans bredvid last:** tjänsterna på samma maskin som en fullt lastad cellserver, utan att någon av dem
   störs.
9. **Marken:** en planet i Terrain3D med genererad mark, från en hög ås ned till marken utan hack, på
   måldatorn.
10. **Trängsel:** 300 karaktärer med genererad utrustning på ett torg, på måldatorn, mot taken i 2.10.
11. **Ritaren:** samma scen i Godots lätta och fulla ritare på måldatorn. Den som håller 30 bilder i sekunden
    med bäst bild väljs, och bara den byggs för.

Alla kan göras från början. Mätning 1 görs på utvecklingsdatorn med kärnorna delade, och slås fast med
låtsasklienterna från måldatorn vid ett speltest.
Mätning 8 görs tidigt som ett prov: en enda tjänst (strukturer) i Orleans bredvid en lastad cellserver.
