# Strukturer och hantverk på papper

Prövning av avsnitt 10.3 och 7.7 i [spelkonceptet](../spelkoncept.md). Modellen är
[strukturmodell.py](strukturmodell.py), utdata [utdata-struktur.txt](utdata-struktur.txt). Den läser sina
grundtal ur [ekonomimodellen](ekonomi-och-skala.md). Alla tal är antaganden; prövningen söker fel i reglernas
form, inte balansvärden.

## Svaren

| Fråga | Svar |
|---|---|
| Räcker tio tomträtter till en by på fem hushåll? | Ja, med marginal |
| Kostar elnät en bråkdel av kassetter? | Ja, omkring en hundradel. Det är för lite. |
| Står kassetternas gräns för malmen kvar på ett elnät? | Bara så länge ingen anställd tömmer silon |
| Håller verktygsslitaget massproduktionen i schack? | Nej. Det är ett påslag på några procent. |
| Dör en mall när ådran sinar? | Inte med de här talen |

## Fynd 1. Tio tomträtter räcker

| Hushåll | Strukturer | Tomträtter | Ström per dygn |
|---|---|---|---|
| Prospektör | Bostad, tre skördare, depå | 5 | 65 |
| Bonde | Bostad, sex odlingar, vattenverk | 8 | 40 |
| Hantverkare | Bostad, verkstad, två fabriker, butik | 10 | 495 |
| Handlare | Bostad, två butiker, två lager, cantina | 6 | 17 |
| Stridsfolk | Bostad, depå | 2 | 5 |
| Ensam med hela kedjan | Bostad, tre skördare, odling, verkstad, fabrik | 10 | 317 |

- En by med ett hushåll av varje slag använder 37 av 50 tomträtter, med kraftverk, klinik och terminal räknade.
  En stad med fem av varje använder 188 av 250.
- Hantverkaren är den enda som slår i taket. Två fabrikslinjer och en butik är vad en person kan ha.
- En ensam spelare kan ha hela kedjan en gång. Det går, men i liten skala.
- **Konceptet säger inte vem som bär tomträtterna för det gemensamma** (kraftverk, klinik, terminal, mur). Här är
  de räknade mot invånarnas, och det ryms.

## Fynd 2. Ett hushåll är ett konto

Fem hushåll är fem konton. En person med fem konton har femtio tomträtter och är en by ensam, med elnät,
terminal och klinik. Tröskeln på fem hushåll mäter då inte att fem personer valt att bo ihop.

## Fynd 3. Elnätet är nästan gratis, och då flyttar all tillverkning till byn

Byns kraftverk går på låggradigt bränsle ur egna skördare. En bränsleskördare ger 40 celler netto om dygnet och
kostar 0,03 delar i slitage, alltså under en hundradels cell per cell. En kassett kostar en cell per cell.

| | På kassetter | På byns elnät |
|---|---|---|
| Ström till byn, fabrikerna i gång en tredjedel av tiden | 2 300 celler i veckan | Åtta bränsleskördare |
| Kostnad för att göra en del (kraft, malm, verktyg) | 15,4 celler | 5,3 celler |

- En fabrik på elnät gör samma vara till en tredjedel av kostnaden. Verkstaden på fri mark och fabriken i
  megastadens industridistrikt kan inte konkurrera om de betalar fullt pris för strömmen.
- Cellen är också valutan. En by med bränsleskördare gör sina egna pengar till nästan ingen kostnad. Ekonomimodellen
  räknar redan med spelarkraft (osigillerade celler), men där var den begränsad av antalet platser för låggradigt
  bränsle, inte av en bys behov.
- **Fabrikerna är byns stora last.** Två linjer som går dygnet runt drar 480 av byns 647 celler om dygnet. Då behövs
  sexton bränsleskördare, och byns fem hushåll har plats för tolv utöver malmskördarna. Skördartaket blir alltså
  gränsen för hur mycket en by kan tillverka. Det är en gräns ingen har valt.

## Fynd 4. En anställd som tömmer silon tar bort kassetternas gräns

Kassetterna bestämdes för att utvinningen skulle följa hur ofta skördaren får besök (ekonomi och skala, fynd 11).

| Ägaren besöker var | Drifttid på kassetter | På elnät, silon som gräns | På elnät med anställd NPC |
|---|---|---|---|
| 1,5 dygn | 100 % | 100 % | 100 % |
| 3 dygn | 50 % | 50 % | 100 % |
| 7 dygn | 21 % | 21 % | 100 % |
| 14 dygn | 11 % | 11 % | 100 % |

- På elnät tar silon över kassettens roll, och gränsen står kvar om silon rymmer lika många dygn som kassetterna
  räcker.
- Avsnitt 10.3 låter NPC-invånare anställas för att tömma utlastning och sköta rundan. Då går skördaren jämt. Med
  alla spelarskördare i jämn drift blir malmkapaciteten 16 gånger behovet vid 500 samtidiga och 33 gånger vid 5 000.
- Samma sak gäller fabriken: med en anställd som fyller på och tömmer är bara kraft och material gräns.

## Fynd 5. Verktygsslitaget är ett påslag, inte en broms

En linje gör 24 delar om dygnet och drar sex skördares malm.

| Samtidiga | Behov, delar per dygn | Linjer som behövs | Linjer som kan finnas (5 % hantverkare, två var) | Överkapacitet |
|---|---|---|---|---|
| 50 | 115 | 5 | 30 | 6 gånger |
| 500 | 199 | 8 | 300 | 36 gånger |
| 5 000 | 1 364 | 57 | 3 000 | 53 gånger |

- Om en verktygssats kostar tre delar och räcker hundra exemplar är påslaget 3 %. Vid tjugo exemplar är det 15 %.
  Ingen av dem håller tillbaka en linje.
- Det som begränsar är efterfrågan. Det kan finnas tiotals gånger fler linjer än världen behöver, så de flesta står
  stilla och priset på vardagsvaror faller mot kostnaden. Det liknar förebilden, där tillverkare tävlar om kvalitet
  och läge, och det stämmer med billig vardag.
- Behovet i modellen är bara ersättning av slitage. Nybyggen, ammunition och inredning är inte räknade, så
  överkapaciteten är överskattad, men knappast med en faktor trettio.

## Fynd 6. Med de här talen dör ingen mall

En ådra på 2 000 ton där 30 % håller ett smalt band räcker till 30 000 föremål om vart och ett tar 20 kg fint
material. "Ingen mall är för evigt" gäller bara om det fina materialet är sällsynt på riktigt: små fickor på tiotals
ton, eller en egenskap som varierar inom ådran så att bara en liten del håller bandet.

## Vad som behöver bestämmas

1. Vad ett hushåll är, så att fem konton hos en person inte är en by.
2. Vad strömmen ur ett elnät ska kosta mot kassetter. En hundradel gör byn till enda platsen att tillverka på.
3. Om bränsleskördare räknas mot skördartaket, eller om kraftverket har en egen källa.
4. Om anställda NPC:er får tömma skördare och fylla fabriker, och vad det i så fall kostar.
5. Om verktygsslitaget ska vara en broms eller bara en marknad.
6. Hur sällsynt det fina materialet är.

## Beslut

| Fråga | Beslut |
|---|---|
| Hushåll | En bostad räknas som hushåll så länge ägaren varit i den under den senaste månaden |
| Elnätets pris | Kraftverket drar bränsle och delar. Nätström ska kosta omkring en tredjedel av kassetter. |
| Kraftverkets källa | Planetens egen: geotermi, vind, tidvatten, sol eller bränsle. Skördartaket rörs inte. |
| Anställda | Fyller på och tömmer fabrik, butik och gård. Skördarens silo töms bara av spelare eller åkare på kontrakt. |
| Verktygsslitage | En marknad, ingen broms. Efterfrågan begränsar. |
| Fint material | Ådran varierar inuti. En ficka på några tiotal ton håller toppvärden. |
| Det gemensamma | Står på platsens egna tomträtter, fler ju fler hushåll |

Besluten är införda i konceptet (avsnitt 10.3 och 7.7) och inte prövade en gång till.

## Antaganden

- Ström per struktur, tomträtter per struktur och hushållens uppsättningar är satta för prövningen.
- En linje gör 24 delar om dygnet. En del är ekonomimodellens enhet: 5 ton malm och 10 celler.
- Malm kostar en cell per ton i kostnadsjämförelsen.
- Fem procent av kontona är hantverkare med två linjer var.

## Begränsningar

Gården, beställningar, legotillverkning, isärtagning och garanti är inte prövade. Modellen räknar inte priser, bara
kapacitet och kostnad. Spelarstädernas inkomster är prövade för sig ([städer](../provning/stader.md)).
