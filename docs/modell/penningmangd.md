# Pengar som är bränsle: penningmängden på papper

Prövning av punkt 17 i [spelkonceptet](../spelkoncept.md), avsnitt 15: *Pengar som är bränsle håller prisnivån.*
Frågan är: tar pengarna slut när världen arbetar hårt, och sparar spelare celler i stället för att använda sin
utrustning?

- Modellen: [`penningmodell.py`](penningmodell.py). Körs med
  `python3 docs/modell/penningmodell.py > docs/modell/utdata-pengar.txt`.
- Utdata som texten bygger på: [`utdata-pengar.txt`](utdata-pengar.txt).
- Energibehovet och kapaciteterna läses ur [ekonomimodellen](ekonomi-och-skala.md) (`ekonomimodell.py` och
  `ekonomimodell2.py`).

**Det här är en modell på antagna tal, inte en mätning.** Det finns inget spel att mäta på. Modellen kan inte
säga vad en cell ska vara värd. Den kan visa var reglernas form bär och var den brister, och jag säger för varje
fynd om det står kvar när ett antagande halveras eller fördubblas.

## Svaret i korthet

**Utslag: Delvis.**

| Fråga | Svar |
|---|---|
| Håller prisnivån genom ett vanligt år? | **Ja**, vid 50 och vid 5 000. Priserna rör sig mellan 0,94 och 1,11 över årstiderna. |
| Tar pengarna slut när världen arbetar hårt? | **Ja, för en tid.** En belägring som eldar dubbelt eller en blockad som stoppar Meridian i två veckor sänker priserna med 29–37 % på två veckor. De kommer tillbaka inom året efter. |
| Svarar laddningen när cellen blir mer värd (ankaret)? | **Inte av sig själv.** Att ladda en sigillerad cell kostar 2 % av dess värde i energi. Hur mycket som laddas är Meridians beslut, och konceptet ger Meridian ingen regel. Vid 5 000 räcker inte kapaciteten ens med en bra regel. |
| Parkerar spelare sin utrustning för att bränslet är pengar? | **Bara några dygn, och bara under en kris.** Det lönar sig när priserna faller mer än 23 % på en vecka. Det händer upp till fem dygn under en belägring, blockad eller dubbel skörd, aldrig ett vanligt år. |
| Hamstrar spelare celler? | Om de gör det är det **ofarligt vid 50 och ett problem vid 5 000**: en tredjedel av inkomsten sparad sänker priserna till 0,79 på ett år, och de stannar där så länge sparandet fortsätter. |
| Är kontokrediterna täckta? | Konceptet säger det inte rakt ut. Med full täckning eller hälften händer inget. Med en femtedel tar valvet slut under en blockad. |
| Vad gör skeppet med penningmängden? | **Nästan inget.** Det flyttar som mest 9 % av dygnets förbrukning vid 50 och 0,3 % vid 5 000. |

De tre tal som bär utslaget:

1. **Penningmängden räcker 27 dygns förbrukning.** En blockad på 14 dygn tar hälften, om inget annat laddar.
2. **Vid 5 000 kan världen ladda 1,22 gånger vad den förbrukar i snitt.** En belägring kräver 2 gånger.
3. **En sigillerad cell kostar 2 % av sitt värde att ladda.** Ingen kostnad håller emot. Laddningen är politik.

## Vad modellen gör

Modellen stegar dygn för dygn genom tre årscykler à 56 dygn: ett år för att komma i takt, året som prövas och ett
år efter för att se om priserna kommer tillbaka. Den följer:

- **laddning:** sigillerade celler hos Meridian och osigillerade i spelarkraftverk;
- **bränsle:** celler som eldas upp av fordon, skördare, fabriker och vapen. Osigillerade eldas först, eftersom de
  inte går att sätta in;
- **konton:** kontokrediter och cellerna i Meridians valv bakom dem;
- **skeppet:** nettoflödet av celler på Skytteldagen, en gång i veckan;
- **hamstring:** celler som läggs undan och inte används;
- **varor:** det som tillverkas, och en **prisnivå** P ur penningmängden mot varorna.

P = 1,00 i utgångsläget. P under 1 är deflation: en cell köper mer. Cellens värde i varor är 1/P.

Tre saker styr dynamiken:

- När cellen blir mer värd eldar världen något mindre (energin har blivit dyrare).
- När cellen blir mer värd laddas mer, upp till kapaciteten (konceptets ankare).
- Om priserna faller fortare än vinsten på en cykel lönar det sig att parkera, och halva utrustningen står still
  de dygnen.

Fallen som prövas, alla i år två:

| Fall | Vad som händer |
|---|---|
| a) Grundfall | Bara årstiderna: vinter 0,85, vår 1,05, sommar 1,00, höst 1,10 i aktivitet |
| b) Dubbel skörd | Hösten dubbel aktivitet: dubbelt bränsle och dubbelt med varor |
| c) Belägring | Hösten dubbelt bränsle, inga fler varor |
| d) Blockad | Meridians reaktorer laddar inget dygn 14–27 (våren) |
| e) Hamstring | Spelarna lägger en tredjedel av sin inkomst på hög som celler, och använder den inte under året |
| f) Skeppet tar ut pengar | Världen köper mer av skeppet än den säljer: 20 % av handeln lämnar varje vecka |

## Antaganden

Alla står med kommentar överst i `penningmodell.py`.

| Antagande | Värde | Varifrån |
|---|---|---|
| Förbrukning per dygn, utgångsläget | 22 600 celler vid 50, 733 000 vid 5 000 | Ekonomimodellens energibehov, minus megastadens grundlast (ström direkt, inga celler), minus 10 % via byars elnät (mitt antagande) |
| Meridians laddkapacitet | 150 000 vid 50; 815 000 vid 5 000 | 150 platser för högrena isotoper (ekonomimodellen). Vid 5 000: utbyggd med nytt steg vid 85 % utnyttjande (`ekonomimodell2.py`) |
| Spelarkraftverkens kapacitet | 2 000 vid 50; 80 500 vid 5 000 | 982 platser för låggradigt bränsle à 40 celler (ekonomimodellen), fler med navstäderna. Utbyggt i takt med spelarna upp till 1 000 (mitt antagande). Går till hälften vid normalt värde (mitt) |
| Pengar som hålls | 21 dygns omsättning, det är 27 dygns förbrukning | Mitt antagande |
| Omsättning | 1,3 gånger energin som eldas | Ekonomimodellen, del G |
| Andel pengar på konto | Hälften | Mitt antagande (8.2: staden betalar med konto) |
| Valvets täckning | En cell per kredit | Konceptet säger det inte uttryckligen, se fynd 6 |
| Bränt svarar på värdet | 0,3 | Mitt antagande (verklig energi på kort sikt: 0,1–0,3) |
| Laddning svarar på värdet | 2 | Mitt antagande |
| Cykel och vinst | 7 dygn från bränsle till såld vara, 30 % påslag | Påslaget ur ekonomimodellen, cykeln mitt antagande |
| Årstider | 14 dygn var, aktivitet 0,85 / 1,05 / 1,00 / 1,10 | Längden ur 4.4, utslagen mina |
| Skeppet | 30 000 celler handel åt vardera hållet i veckan; nettot högst hälften, fullt vid 20 % prisskillnad | 5 000 ton bulk (ekonomimodellen) à 3 celler, gånger två för annat gods. Resten mitt antagande |
| Spelarnas andel av inkomsten | 12 % vid 50, 65 % vid 5 000 | Spelarnas andel av energin i ekonomimodellen |

## Fynd 1. Ett vanligt år håller

Årstid för årstid, grundfallet. P vid årstidens slut.

| Årstid | Aktivitet | P vid 50 | P vid 5 000 |
|---|---|---|---|
| Vinter | 0,85 | 1,11 | 1,11 |
| Vår | 1,05 | 0,97 | 0,97 |
| Sommar | 1,00 | 0,99 | 0,99 |
| Höst | 1,10 | 0,94 | 0,94 |

Över året, i celler:

| | 50 | 5 000 |
|---|---|---|
| Laddat, sigillerat | 1 213 000 | 38 856 000 |
| Laddat, osigillerat | 55 000 | 2 258 000 |
| Eldat | 1 265 000 | 41 048 000 |
| Skeppet, netto | −1 300 | −1 600 |
| Penningmängd, start och slut | 616 000 → 617 000 | 19,78 → 19,84 miljoner |

- Allt som laddas eldas upp inom året. Penningmängden står still.
- Vintern ger lite inflation och hösten lite deflation, omkring 10 %. Det är en puls, inte en drift.
- Mönstret är detsamma vid 50 och 5 000 eftersom ingen kapacitet tar slut under ett vanligt år.

## Fynd 2. När världen eldar dubbelt tar pengarna slut för en tid

Året med påfrestningen. P min och P efter ett år; förlust = andel varor som inte blev av; veckofall = största
prisfall på en vecka; parkera = dygn då drift ger förlust.

| Fall | N | P min | P efter | Förlust | Veckofall | Parkera |
|---|---|---|---|---|---|---|
| b) Dubbel skörd | 50 | 0,68 | 0,96 | 7 % | 29 % | 4 |
| c) Belägring | 50 | 0,71 | 0,94 | 1 % | 20 % | 0 |
| d) Blockad | 50 | 0,70 | 0,94 | 3 % | 24 % | 2 |
| b) Dubbel skörd | 5 000 | 0,58 | 0,95 | 9 % | 32 % | 5 |
| c) Belägring | 5 000 | 0,63 | 0,93 | 2 % | 24 % | 1 |
| d) Blockad | 5 000 | 0,70 | 0,94 | 6 % | 24 % | 3 |

- **Belägringen är det renaste provet.** Den eldar dubbelt och gör inga fler varor. Vid 5 000 krymper
  penningmängden från 19,8 till 11,5 miljoner celler under hösten, och priserna faller med 37 %.
- **Blockaden tar hälften av pengarna vid 50.** Meridian laddar 21 600 celler om dygnet, och fjorton dygn utan det
  är 300 000 av 617 000. Spelarkraftverken laddar 2 000 om dygnet och fyller inte gapet.
- **Den dubbla skörden är mest varornas sak.** Med pengar som inte är bränsle (jämförelsen i fynd 3) faller
  priserna nästan lika mycket, till 0,65–0,67. Dubbelt så mycket varor för samma pengar ger lägre priser i vilken
  valuta som helst. Bränslet gör fallet 7 punkter djupare vid 5 000.
- **Priserna kommer tillbaka.** Ett år efter står de på 0,93–0,96 i alla tre fallen, samma som i grundfallet. Det
  finns ingen spiral nedåt, bara en grop.

## Fynd 3. Ankaret är en regel som saknas, inte en kostnad

Konceptet säger att varje kilowattimme har kostat arbete, och att för mycket pengar blir energi. Tanken är att
pengar som blir dyra gör det lönsamt att ladda mer. Men enligt ekonomimodellens tal kostar laddningen nästan inget:

- En skördare på högrena isotoper ger 1 000 celler om dygnet och drar 20. **Energin i en sigillerad cell kostar 2 %
  av dess värde**, plus arbete och slitage.
- En skördare på låggradigt bränsle ger 60 och drar 20. **En osigillerad cell kostar 33 %.**

Räknat i energi tjänar Meridian alltså omkring 98 % på varje cell. Inget pris på isotoper eller arbete håller emot. Hur mycket som
laddas är Meridians beslut, och konceptet säger inte vad Meridian beslutar.

Jag prövade fem sätt för Meridian att ladda, och en jämförelse där pengar inte är bränsle. P min / P efter ett år:

| Fall | N | Följer värdet (texten i dag) | Utan osigillerat | Monopol: laddar lika mycket | Laddar för att hålla P = 1 | Som förra, med lager | Pengar som inte är bränsle |
|---|---|---|---|---|---|---|---|
| Belägring | 50 | 0,71 / 0,94 | 0,71 / 0,94 | 0,64 / 0,86 | **0,96 / 0,98** | 0,96 / 0,98 | 0,95 / 0,95 |
| Blockad | 50 | 0,70 / 0,94 | 0,70 / 0,94 | 0,68 / 0,89 | 0,65 / 0,98 | **0,88 / 0,98** | 0,95 / 0,95 |
| Belägring | 5 000 | 0,63 / 0,93 | 0,62 / 0,93 | 0,63 / 0,78 | 0,64 / 0,95 | **0,87 / 0,98** | 0,95 / 0,95 |
| Blockad | 5 000 | 0,70 / 0,94 | 0,67 / 0,94 | 0,67 / 0,83 | 0,62 / 0,97 | **0,86 / 0,98** | 0,95 / 0,95 |
| Hamstring | 5 000 | 0,79 / 0,78 | 0,78 / 0,77 | 0,67 / 0,62 | 0,80 / 0,78 | **0,98 / 0,85** | 0,59 / 0,38 |

- **Vid 50 finns kapaciteten.** Meridian kan ladda 6,7 gånger vad världen eldar. En regel som laddar för att hålla
  priserna klarar belägringen helt (0,96). Svaret "laddningen följer värdet" är för trögt: cellen måste bli 40 %
  mer värd innan laddningen har fördubblats.
- **Vid 5 000 finns den inte.** Meridian är utbyggt för medelbehovet med 18 % marginal. Ingen regel för hur
  mycket som laddas hjälper när reaktorerna redan går för fullt. Det som hjälper är ett **lager av laddade celler**,
  tio dygns förbrukning, fyllt med ledig kapacitet under lugna årstider och släppt när cellerna blir dyra.
- **Ett monopol som håller igen** gör gropen något djupare och, viktigare, gör att priserna inte kommer tillbaka:
  0,78–0,89 ett år efter i stället för 0,93–0,94.
- **En blockad är ett penningproblem bara för pengar som är bränsle.** Med pengar som inte är bränsle stoppar en blockad energin men
  inte pengarna, och priserna rör sig inte. Det är bränslet som gör blockaden till en penningkris.
- Lagret vid 5 000 är 7,3 miljoner celler. Den lediga kapaciteten fyller det på omkring 60 dygn, ett år. Efter en
  kris är det inte fullt igen förrän nästa år.

## Fynd 4. Parkering lönar sig bara i en kris, och då bara några dygn

En spelare som eldar en kassett får tillbaka 1,3 gånger värdet en cykel senare. Om priserna under tiden har fallit
med mer än 23 % (0,3/1,3) hade hen tjänat mer på att låta cellen ligga. Då lönar det sig att parkera.

| Fall | Största veckofall vid 50 | vid 5 000 | Dygn då parkering lönar sig |
|---|---|---|---|
| Grundfall | 8 % | 8 % | 0 |
| Dubbel skörd | 29 % | 32 % | 4 och 5 |
| Belägring | 20 % | 24 % | 0 och 1 |
| Blockad | 24 % | 24 % | 2 och 3 |
| Hamstring | 9 % | 10 % | 0 |

- **Ett vanligt år parkerar ingen.** Vinsten på en cykel är tre gånger det största veckofallet.
- **I en kris ligger fallet nära tröskeln.** Några dygn lönar det sig att vänta, precis när världen behöver mest
  arbete.
- **Tröskeln är vinsten per cykel.** Med 15 % vinst i stället för 30 % ligger den på 13 % i veckan, och då parkerar
  folk också under förslaget med lager. Ju hårdare konkurrensen pressar vinsterna, desto känsligare blir världen.
- Parkering stoppar sig själv: det som står still eldar inget, och pengarna slutar försvinna. Det blir ingen spiral
  i modellen.

## Fynd 5. Hamstring är ofarlig vid 50 och ett problem vid 5 000

En tredjedel av spelarnas inkomst läggs undan som celler hela året.

| | 50 | 5 000 |
|---|---|---|
| Hamstrat under året | 65 000 celler (10 % av pengarna) | 10,2 miljoner (51 %) |
| P min under året | 0,93 | 0,79 |
| P ett år efter | 0,93 | 0,78 |

- **Vid 50 står spelarna för 12 % av ekonomin.** NPC-aktörerna bär resten, och deras pengar rör sig.
- **Vid 5 000 står spelarna för 65 %.** Det de sparar måste laddas nytt, och Meridian är redan nära taket.
  Priserna faller långsamt (högst 10 % i veckan) och kommer inte tillbaka så länge sparandet fortsätter.
- Hamstringen ger ingen parkering. Den ger en långsam deflation som belönar den som sparar, och det är en
  inbjudan att spara mer.
- Ekonomimodellens del G räknade med att löpande avgifter på förmögenhet håller högarna stilla. En sådan avgift
  når konton, men inte celler i fickan, som är ospårbara (8.2). Den som hamstrar celler slipper den.

## Fynd 6. Kontokrediterna: konceptet säger inte om de är täckta

Vad konceptet säger:

- En sigillerad cell "kan sättas in på konto" (8.2). En osigillerad kan inte.
- Kontokrediter finns hos Meridians bank och är "säkra, spårbara, kan frysas" (8.2).
- "Att växla mellan dem kostar och lämnar spår" (8.2). Det antyder att en kredit kan tas ut som celler, men det står
  inte.
- "Varje kredit och varje gram har en namngiven källa och ett slut" (3.5). Huvudboken är den enda som får skapa
  eller förstöra något (16.2).
- Spelare kan låna ut kapital mot ränta (7). Det flyttar pengar som redan finns.

Vad det inte säger: om den insatta cellen ligger kvar i ett valv, om Meridian får elda den eller låna ut den, och
om Meridian kan ge krediter utan celler. Regeln om källor läser jag som att en kredit inte får uppstå utan en cell.
Men inget hindrar att cellen eldas efteråt, och då är krediten ett löfte, inte en cell.

Blockaden med olika täckning:

| Celler i valvet per kredit | Valvets lägsta vid 50 | vid 5 000 | Dygn då uttag nekas, 50 / 5 000 |
|---|---|---|---|
| 1,0 (full täckning) | 187 000 | 6,1 miljoner | 0 / 0 |
| 0,5 | 26 000 | 857 000 | 0 / 0 |
| 0,2 | 0 | 0 | 15 / 35 |

- **Med full täckning eller hälften håller valvet** genom en blockad på två veckor.
- **Med en femtedel tar valvet slut.** Den som vill ta ut celler för att köra sina maskiner får inte, i två till
  fem veckor. Det är en bankrusning. Det kan vara en historia, men det bryter mot "varje kredit har en källa".
- Täckningen ändrar inte prisnivån i modellen. Den avgör bara om staden och vildmarken håller ihop när cellerna är
  knappa.

## Fynd 7. Skeppet är för litet för att röra penningmängden

| | 50 | 5 000 |
|---|---|---|
| Skeppets största nettoflöde, celler per dygn | 2 100 | 2 100 |
| Som andel av förbrukningen | 9 % | 0,3 % |
| Netto under året, blockaden | +38 000 | +67 000 |
| Netto under året, världen köper mer än den säljer | −44 000 (7 % av pengarna) | −49 000 (0,25 %) |

- **Vid 50 är skeppet en svag stötdämpare.** När cellerna är dyra här säljer världen mer till skeppet och får celler
  tillbaka. Det tar udden av en kris men räddar den inte.
- **Vid 5 000 syns det inte.** Skeppets lastrum är fast, ekonomin är 32 gånger större.
- Konceptet säger inte vad skeppet betalar med, celler eller krediter, och inte om handeln måste gå jämnt ut. Om
  världen köper mer än den säljer går pengar ut med skeppet, men så långsamt att det inte spelar roll.
- Avsnitt 8.4 kallar skeppet "ventilen" mot en fattig megastad. För varor kan det stämma. För pengar är det ingen
  ventil.

## Fynd 8. Osigillerad laddning ändrar nästan inget

Med och utan spelarkraftverken (fynd 3, kolumn två) skiljer det högst 3 punkter i P min. Kraftverken kan ladda
2 000 celler om dygnet vid 50 och 80 500 vid 5 000, det är 9–11 % av förbrukningen. De är för få för att bära en
kris. Ekonomimodellen kom fram till samma sak från ett annat håll: platserna för låggradigt bränsle räcker till
högst en femtedel av behovet.

Konceptet säger att spelarkraftverken håller världen igång under en energibrist (4.5). Med de här talen gör de det
inte. För att bära en blockad vid 5 000 på egen hand skulle de behöva ladda omkring nio gånger så mycket.

## Vad utslaget beror på

Varje antagande halverat och fördubblat (tabell G i utdata). P min och utslag:

- **Utslagen för belägring, blockad och dubbel skörd är Nej under varje variation**, med två undantag:
  - Om alla håller dubbelt så mycket pengar (42 dygns omsättning) blir blockaden Delvis vid båda storlekarna (0,80
    och 0,81), och belägringen vid 5 000 likaså (0,75).
  - Med dubbelt så hög vinst per cykel blir blockaden vid 50 Delvis, eftersom parkering lönar sig mindre.
- **P min för belägringen vid 5 000 ligger mellan 0,56 och 0,75** över alla variationer.
- **Hamstringen vid 5 000 är Nej under alla variationer** (0,71–0,85).
- **Förslaget med lager och prisregel håller blockaden vid 5 000** (0,86) under de flesta variationer. Det blir
  Delvis om pengarna som hålls halveras (0,77), om Meridians marginal halveras (0,82), om priserna rör sig dubbelt
  så fort eller om årstiderna svänger dubbelt så mycket. Det blir Nej om vinsten per cykel halveras, för att
  parkering då lönar sig.

Två antaganden bär alltså utslaget: **hur mycket pengar som finns mot förbrukningen**, och **vinsten per cykel**,
som sätter tröskeln för parkering. Resten flyttar talen men inte utslaget. Att laddningen inte har någon kostnad
som håller emot, och att kapaciteten vid 5 000 är 1,22 gånger snittet, följer av ekonomimodellens tal och står
kvar under alla variationer.

## Utslag

**Delvis.** Pengar som är bränsle håller prisnivån genom ett vanligt år, vid 50 och vid 5 000 spelare. Skeppet och
osigillerad laddning spelar nästan ingen roll för det.

**Det brister när världen eldar mer än den kan ladda.** En belägring, en blockad av Meridians reaktorer eller en
dubbel skörd sänker priserna med 29–42 % på två veckor. Några dygn lönar det sig då att parkera utrustningen.
Priserna kommer tillbaka inom ett år. Det är en grop, inte en spiral.

Det brister under två villkor:

1. **Pengarna räcker färre dygn än krisen varar.** Med 27 dygns förbrukning i omlopp tar två veckors stopp hälften.
2. **Laddningen kan inte öka.** Vid 50 finns kapaciteten, men konceptet ger Meridian ingen regel att använda den.
   Vid 5 000 finns den inte.

Hamstring av en tredjedel av inkomsten är ofarlig vid 50 och ger en långsam, fortsatt deflation vid 5 000.

## Förslag

Högst fyra. Varje förslag har alternativ att välja mellan.

| # | Förslag | Alternativ | Vad modellen säger |
|---|---|---|---|
| 1 | **Skriv Meridians laddregel.** Konceptet säger inte hur mycket Meridian laddar, och kostnaden håller inte emot. | **A.** Meridian laddar för att hålla prisnivån stilla. Det är Meridians uppdrag och skälet till sigillet. **B.** Laddningen följer marknaden, som texten antyder i dag. **C.** Meridian håller igen för att cellerna ska vara värda mycket. | A klarar belägringen vid 50 (0,96). B ger 30 % gropar. C ger djupare gropar och priser som inte kommer tillbaka (0,78–0,89 ett år efter). |
| 2 | **En buffert för toppen.** Vid 5 000 räcker kapaciteten 1,22 gånger snittet. | **A.** Meridian håller ett lager laddade celler på omkring tio dygns förbrukning, fyllt under lugna årstider och släppt när cellerna blir dyra. **B.** Megastaden bygger reaktorer för toppen i stället för snittet: dubbel kapacitet, som står still större delen av året. **C.** Mer pengar i omlopp, så att en kris tar en mindre del: dubbelt så mycket som i dag. | A håller belägring och blockad vid båda storlekarna (0,86–0,96), men inte en dubbel skörd. C ger blockaden 0,80. B är inte körd; ekonomimodellen varnade för reaktorer som ingen behöver (fynd 10). |
| 3 | **Säg att en kontokredit är en cell i valvet.** | **A.** Full täckning: varje kredit är en cell som ligger kvar, och Meridian får inte elda den. Följer av regeln om källor. **B.** Minst hälften i valvet, och en kö för uttag när det tar slut. **C.** Meridian får låna ut fritt, och en bankrusning blir en händelse i världen. | Med A eller B händer inget under en blockad. Med en femtedel nekas uttag i 15–35 dygn. C bryter mot 3.5. |
| 4 | **Låt utbyggnaden följa laddningen, inte förbrukningen**, så att sparande ger ny kapacitet. | **A.** Megastadens regel om nytt reaktorsteg (vid 85 %) mäts på det som laddas, sparat inräknat. **B.** Rederiet säljer laddade celler från klustrets andra världar när celler är dyra här, så att skeppet blir en ventil för pengar. **C.** Låt det vara: sparande ger långsam deflation, och den som sparar tjänar på det. | Vid 5 000 sänker hamstring priserna till 0,79 och vidare med Meridian vid taket. A och B är inte körda. Skeppet i dag är för litet (0,3 % av förbrukningen) för att B ska fungera utan ett större lastrum för celler. |

## Begränsningar

- **Alla tal är antaganden.** Särskilt pengarna som hålls (27 dygns förbrukning) och vinsten per cykel bär utslaget,
  och ingen av dem går att veta innan spelet finns.
- **Ekonomin är en enda pott.** Megastaden, vildmarken, NPC-aktörerna och spelarna har inga egna kassor. En kris som
  slår olika hårt på staden och vildmarken syns inte.
- **Prisnivån är en enda siffra.** Celler i vildmarken och krediter i staden har samma värde i modellen. I spelet
  kan de skilja sig, särskilt under en blockad.
- **Megastaden bygger inte ut under året.** Kapaciteten är fast. Ekonomimodellen räknade med ett nytt reaktorsteg på
  tre veckor, vilket skulle mildra hamstringen över flera månader men inte en kris på två veckor.
- **Spelarnas beteende är mitt.** Hur mycket pengar folk håller, när de parkerar och hur de sparar är rimliga
  gissningar. Vad som är roligt, och vem som slutar spela under en kris, går inte att räkna på.
- **Den dubbla skörden blandar två saker.** Fler varor sänker priserna med vilka pengar som helst. Belägringen är
  det rena provet av bränslet.
- **Modellen är körd, inte granskad.** Ingen annan har läst koden.

## Omräkning efter ägarens beslut

Ägaren har beslutat fyra regler (spelkoncept 8.2 och 4.5). Meridian laddar för att hålla prisnivån stilla. Meridian
har ett lager laddade celler för tio dygns förbrukning. En kontokredit är en cell i valvet. Och nu också: **regeln
för ett nytt reaktorsteg räknar det som laddas till pengar, inte bara det som eldas.** Den sista är räknad här, i
del H av modellen. Ett steg ger 50 000 celler om dygnet och tar 21 dygn att bygga, ett i taget
(`ekonomimodell2.py`). Megastaden bygger när årssnittet av det Meridian vill ladda når 85 % av kapaciteten.
Spelarna sparar i fyra år och slutar sedan. Det är fortfarande antagna tal, inte en mätning.

**Utslag för sparregeln: Delvis.** Den tar bort gropen från sparande upp till en tredjedel av inkomsten. Men den
bygger reaktorer som sedan står still, och den skyddar inte mot att de sparade pengarna kommer tillbaka.

Vid 5 000 spelare:

| Sparkvot | Regel | P min | Dygn under 0,95 | Steg byggda | Kapacitet använd när sparandet slutat | P max om högen tas ut på ett år |
|---|---|---|---|---|---|---|
| En sjättedel | gammal (bara bränt) | 0,98 | 0 | 0 | 85 % | – |
| En sjättedel | ny | 0,98 | 0 | 3 | 72 % | 1,06 |
| En tredjedel | gammal | 0,78 | 115 | 0 | 85 % | – |
| En tredjedel | ny | 0,98 | 0 | 5 | 65 % | 1,28 |
| Hälften | gammal | 0,68 | 198 | 0 | 85 % | – |
| Hälften | ny | 0,92 | 15 | 8 | 57 % | 1,82 |

Byggtiden avgör hur länge gropen varar. P min / dygn under 0,95 / lagrets lägsta, ny regel:

| Byggtid | En sjättedel | En tredjedel | Hälften |
|---|---|---|---|
| 21 dygn | 0,98 / 0 / 84 % | 0,98 / 0 / 39 % | 0,92 / 15 / 0 % |
| 42 dygn | 0,98 / 0 / 76 % | 0,98 / 0 / 9 % | 0,79 / 107 / 0 % |
| 60 dygn | 0,98 / 0 / 65 % | 0,93 / 7 / 0 % | 0,75 / 167 / 0 % |

Med alla fyra reglerna mot de tre besluten utan den nya (P min, steg byggda, kapacitet använd året efter):

| Fall vid 5 000 | Tre beslut | Alla fyra |
|---|---|---|
| Vanligt år | 0,98, 0 steg, 85 % | 0,98, 1 steg, 80 % |
| Belägring | 0,87, 0 steg, 85 % | 0,89, 4 steg, 68 % |
| Blockad | 0,86, 0 steg, 85 % | 0,87, 2 steg, 76 % |
| Dubbel skörd (avsedd) | 0,62, 0 steg, 85 % | 0,62, 5 steg, 65 % |

Vid 50 spelare händer inget. Meridian kan ladda 6,7 gånger förbrukningen, så sparandet ryms och inget steg byggs.
Där är priserna desamma med och utan den nya regeln i alla fall.

Vad utslaget vilar på:

- **Lagret bär gropen medan megastaden bygger.** Vid en tredjedel sparat går lagret ner till 39 % av sitt mål. En
  belägring under de åren möter ett tunt lager.
- **Byggtiden.** Med 21 dygn klarar regeln en tredjedel. Med 60 dygn kommer en liten grop (0,93), och vid hälften
  sparat blir gropen 107–167 dygn lång.
- **Ingenting lägger ner ett steg.** När sparandet slutar står 3–8 steg still, och kapaciteten används till
  57–72 % i stället för 85 %. Det är samma sak som ekonomimodellens fynd 10.
- **Regeln räknar också återfyllnaden efter en kris.** Därför bygger den efter belägring, blockad och dubbel skörd,
  och ett steg redan ett vanligt år, eftersom världen ligger precis vid 85 %. Priserna blir inte sämre någonstans.
  Det som blir sämre är att reaktorerna står still.
- **Meridian kan sluta ladda men inte ta bort pengar.** Om spelarna tar ut en hög på en tredjedel under ett år
  stiger priserna till 1,28. Bara bränsle förstör celler.

Tre alternativ, som också går att kombinera (prövade i del H; inget av dem står i konceptet):

| | Alternativ | Vad modellen visar |
|---|---|---|
| A | **Malpåse.** Ett steg som inte behövs läggs i malpåse, prövat en gång per årscykel. Att ta det i drift igen tar byggtiden. | Vid en tredjedel sparat står 1 steg kvar i stället för 5, och 80 % av kapaciteten används. Priserna ändras inte. |
| B | **Räkna sparandet men inte återfyllnaden efter en kris.** Regeln mäter bränsle plus sparande. | Samma hjälp mot sparande. Efter en blockad eller ett vanligt år byggs inget. Efter belägring och dubbel skörd byggs 3 steg i stället för 4 och 5. |
| C | **Upptag.** När pengarna är fler än priset behöver tar Meridian celler till lagret, genom att betala ut mindre, och använder dem före ny laddning. | När en hög på en tredjedel tas ut stiger priserna till 1,11 i stället för 1,28. Vid hälften 1,20 i stället för 1,82. |
